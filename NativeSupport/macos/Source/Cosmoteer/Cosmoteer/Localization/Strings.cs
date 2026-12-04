using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Application;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectText;
using Steamworks;

namespace Cosmoteer.Localization;

/// <summary>
/// Provides access to localized strings.
/// </summary>
internal static class Strings
{
	private static readonly List<AbsolutePath> s_stringFolders;

	private static List<OTFile> s_defaultStrings;

	private static List<OTFile>? s_loadedStrings;

	private static List<FileSystemWatcher> s_loadedStringsWatchers;

	private static int s_reloadScheduled;

	private static string? s_curLang;

	private static ReadOnlyCollection<LanguageInfo>? s_availableLanguages;

	private static readonly ConcurrentDictionary<string, string> s_cachedStrings;

	private static readonly ConcurrentDictionary<string, KeyString> s_cachedStringKeys;

	/// <summary>
	/// Gets the current user interface language.
	/// </summary>
	public static LanguageInfo CurrentLanguage => GetAvailableLanguages().First((LanguageInfo lang) => lang.ID.Equals(s_curLang, StringComparison.OrdinalIgnoreCase));

	/// <summary>
	/// Gets whether the strings have been loaded.
	/// </summary>
	[MemberNotNullWhen(true, "s_loadedStrings")]
	public static bool IsLoaded
	{
		[MemberNotNullWhen(true, "s_loadedStrings")]
		get
		{
			List<OTFile>? list = s_loadedStrings;
			if (list == null)
			{
				return false;
			}
			return list.Count > 0;
		}
	}

	/// <summary>
	/// Invoked when a language has been loaded.
	/// </summary>
	public static event EventHandler<EventArgs>? LanguageLoaded;

	/// <summary>
	/// Static Initializer.
	/// </summary>
	static Strings()
	{
		s_loadedStringsWatchers = new List<FileSystemWatcher>();
		s_cachedStrings = new ConcurrentDictionary<string, string>();
		s_cachedStringKeys = new ConcurrentDictionary<string, KeyString>();
		s_stringFolders = new List<AbsolutePath> { Paths.StringsFolder };
		s_defaultStrings = ReadLanguageFiles("en");
	}

	/// <summary>
	/// Should be called after mods have been applied.
	/// </summary>
	public static void AfterModsApplied()
	{
		if (string.IsNullOrEmpty(Settings.Language) || !SupportsLanguageID(Settings.Language))
		{
			s_curLang = GetCurrentLanguage();
		}
		else
		{
			s_curLang = Settings.Language;
		}
		Reload();
	}

	/// <summary>
	/// Returns the KeyString object associated with the specified key.
	/// The KeyString will always contain the current localized string, even
	/// after a new different language is loaded.
	/// </summary>
	public static KeyString KeyString(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		return s_cachedStringKeys.GetOrAdd(key, (string s) => new KeyString(s));
	}

	/// <summary>
	/// Returns the string matching the specified key.
	/// </summary>
	public static string GetText(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (!IsLoaded)
		{
			throw new InvalidOperationException("Cannot call GetText() before strings are loaded.");
		}
		if (!s_cachedStrings.TryGetValue(key, out string ret))
		{
			if (TryFindString(s_loadedStrings, key, out OTFieldNode node, allowEmptyString: false) || TryFindString(s_defaultStrings, key, out node, allowEmptyString: true))
			{
				ret = node.Value;
			}
			else
			{
				_ = GameApp.Assets.HasMods;
				ret = key;
			}
			s_cachedStrings.TryAdd(key, ret);
		}
		return ret;
	}

	/// <summary>
	/// Attempts to retrieve the text matching the specified key.
	/// </summary>
	public static bool TryGetText(string key, [MaybeNullWhen(false)] out string text)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		if (!IsLoaded)
		{
			throw new InvalidOperationException("Cannot call GetText() before strings are loaded.");
		}
		if (!s_cachedStrings.TryGetValue(key, out text))
		{
			if (!TryFindString(s_loadedStrings, key, out OTFieldNode node, allowEmptyString: false) && !TryFindString(s_defaultStrings, key, out node, allowEmptyString: true))
			{
				text = null;
				return false;
			}
			text = node.Value;
			s_cachedStrings.TryAdd(key, text);
		}
		return true;
	}

	/// <summary>
	/// Returns the result of formatting the string matching the specified key with the specified args.
	/// </summary>
	public static string FormatText(string key, params object?[] args)
	{
		string unformatted = GetText(key);
		try
		{
			return string.Format(unformatted, args);
		}
		catch (Exception)
		{
			return unformatted;
		}
	}

	/// <summary>
	/// Returns the result of formatting the string matching the specified key with the specified args.
	/// </summary>
	public static string NamedFormatText(string key, IDictionary<string, object?> args)
	{
		if (args == null)
		{
			throw new ArgumentNullException("args");
		}
		string unformatted = GetText(key);
		try
		{
			object[] argsList = new object[args.Count];
			int index = 0;
			foreach (var (name, arg) in args)
			{
				Regex re = new Regex("\\{" + name + "(:.*)?\\}");
				unformatted = re.Replace(unformatted, (Match match) => $"{{{index}{match.Groups[1].Value}}}");
				argsList[index] = arg;
				index++;
			}
			return string.Format(unformatted, argsList);
		}
		catch (Exception)
		{
			return unformatted;
		}
	}

	/// <summary>
	/// Returns a FormattedKeyString that uses the specified arguments to format the string
	/// associated with the specified key.
	/// </summary>
	public static FormattedKeyString KeyStringFmt(string key, params object?[] args)
	{
		return new FormattedKeyString(key, args);
	}

	/// <summary>
	/// Returns a NameFormattedKeyString that uses the specified named arguments to format the string
	/// associated with the specified key.
	/// </summary>
	public static NameFormattedKeyString KeyStringNamedFmt(string key, IDictionary<string, object?> args)
	{
		return new NameFormattedKeyString(key, args);
	}

	/// <summary>
	/// Loads the specified language.
	/// </summary>
	public static void LoadLanguage(LanguageInfo lang)
	{
		if (lang == null)
		{
			throw new ArgumentNullException("lang");
		}
		LoadLanguage(lang.ID);
	}

	/// <summary>
	/// Loads the language with the specified ID.
	/// </summary>
	public static void LoadLanguage(string id)
	{
		ArgumentNullException.ThrowIfNull(id);
		if (!id.Equals(s_curLang, StringComparison.OrdinalIgnoreCase))
			ApplyLanguage(id, s_defaultStrings);
	}

	private static void ApplyLanguage(string id, List<OTFile> defaultStrings)
	{
		List<OTFile> loadedStrings = id.Equals("en", StringComparison.OrdinalIgnoreCase) ? defaultStrings : ReadLanguageFiles(id);
		UpdateStringWatchers(defaultStrings.Concat(loadedStrings));
		s_defaultStrings = defaultStrings;
		s_loadedStrings = loadedStrings;
		s_cachedStrings.Clear();
		s_curLang = id;
		Settings.Language = id;
		LanguageLoaded?.Invoke(null, EventArgs.Empty);
		Logger.Log("Loaded language '" + id + "'.");
	}

	private static void UpdateStringWatchers(IEnumerable<OTFile> files)
	{
		var watchers = new List<FileSystemWatcher>();
		try
		{
			if (GameApp.IsDeveloperMode)
			{
				// The strings may live on a volume with different casing rules than the temporary directory.
				foreach (string path in files.Select(file => ResolvePath(file.FilePath)).Distinct(StringComparer.Ordinal))
				{
					var watcher = new FileSystemWatcher(Path.GetDirectoryName(path)!, Path.GetFileName(path))
					{
						NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite,
					};
					watchers.Add(watcher);
					watcher.Changed += OnStringsChanged;
					watcher.Created += OnStringsChanged;
					watcher.Renamed += OnStringsChanged;
					watcher.EnableRaisingEvents = true;
				}
			}
		}
		catch
		{
			foreach (FileSystemWatcher watcher in watchers)
				watcher.Dispose();
			throw;
		}
		foreach (FileSystemWatcher watcher in s_loadedStringsWatchers)
			watcher.Dispose();
		s_loadedStringsWatchers = watchers;
	}

	private static async void OnStringsChanged(object sender, FileSystemEventArgs args)
	{
		if (App.Director is not Director director || Interlocked.Exchange(ref s_reloadScheduled, 1) != 0)
			return;
		await Task.Delay(500).ConfigureAwait(false);
		director.ExecuteOnMainThread(() =>
		{
			Interlocked.Exchange(ref s_reloadScheduled, 0);
			try
			{
				Reload();
			}
			catch (Exception error)
			{
				Logger.LogError("Could not reload localization: " + error.Message);
			}
		});
	}

	/// <summary>
	/// Adds the specified folder as a place where string files can be found.
	/// </summary>
	public static void AddStringsFolder(AbsolutePath folder)
	{
		if (folder == null)
		{
			throw new ArgumentNullException("folder");
		}
		s_stringFolders.Add(folder);
		s_availableLanguages = null;
	}

	/// <summary>
	/// Returns all of the languages that are currently available for the player to choose.
	/// </summary>
	public static ReadOnlyCollection<LanguageInfo> GetAvailableLanguages()
	{
		if (s_availableLanguages == null)
		{
			List<LanguageInfo> list = new List<LanguageInfo>();
			HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (AbsolutePath folder in s_stringFolders)
			{
				string sourceFolder = ResolvePath(folder);
				var candidates = Directory.EnumerateFiles(sourceFolder)
					.Where(path => Path.GetExtension(path).Equals(".rules", StringComparison.OrdinalIgnoreCase))
					.GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase);
				foreach (var files in candidates)
				{
					string id = files.Key;
					string path = files.First();
					if (files.Skip(1).Any())
					{
						// Use the conventional lowercase filename if the volume also contains case-only aliases.
						id = id.ToLowerInvariant();
						path = Path.Combine(sourceFolder, id + ".rules");
						if (!File.Exists(path))
							continue;
					}
					if (ids.Contains(id))
						continue;
					StringBuilder sb = new StringBuilder();
					using (StreamReader reader = new StreamReader(File.OpenRead(path)))
					{
						string line1 = reader.ReadLine() ?? "";
						string line2 = reader.ReadLine() ?? "";
						if (!line1.StartsWith("__Name", StringComparison.Ordinal) || !line2.StartsWith("__DebugOnly", StringComparison.Ordinal))
						{
							continue;
						}
						sb.AppendLine(line1);
						sb.AppendLine(line2);
					}
					OTFile otf = new OTFile(new StringReader(sb.ToString()));
					if (App.ObjectTextSerializer.ReadOptionalFromPath(otf, "__DebugOnly", defaultValue: false))
					{
						continue;
					}
					if (App.ObjectTextSerializer.TryReadFromPath<string>(otf, "__Name", out var name))
					{
						ids.Add(id);
						if (id.Equals("en", StringComparison.OrdinalIgnoreCase))
						{
							list.Insert(0, new LanguageInfo(id, name));
						}
						else
						{
							list.Add(new LanguageInfo(id, name));
						}
					}
				}
			}
			s_availableLanguages = list.AsReadOnly();
		}
		return s_availableLanguages;
	}

	/// <summary>
	/// Reloads the currently-loaded language.
	/// </summary>
	public static void Reload() => ApplyLanguage(s_curLang ?? "en", ReadLanguageFiles("en"));

	/// <summary>
	/// Returns the ID of the language to load if there is not already a language set in the preferences.
	/// </summary>
	private static string GetCurrentLanguage()
	{
		string curLang = null;
		if (Steam.IsInitialized)
		{
			string steamLang = SteamApps.GetCurrentGameLanguage();
			curLang = ConvertLanguageCodeFromSteam(steamLang);
		}
		if (curLang == null)
		{
			curLang = CultureInfo.CurrentUICulture.Name;
		}
		while (curLang.Length > 0)
		{
			if (SupportsLanguageID(curLang))
			{
				return curLang;
			}
			int index = curLang.LastIndexOf('-');
			if (index <= 0)
			{
				break;
			}
			curLang = curLang.Substring(0, index);
		}
		return "en";
	}

	/// <summary>
	/// Returns whether the specified language is supported.
	/// </summary>
	private static bool SupportsLanguageID(string id)
	{
		return GetPathsForID(id).Count > 0;
	}

	private static List<OTFile> ReadLanguageFiles(string id) => GetPathsForID(id).ConvertAll(path => new OTFile(path));

	private static string ResolvePath(string path) => App.Platform?.ResolveAssetPath(path) ?? path;

	/// <summary>
	/// Returns the file path for the specified language ID.
	/// </summary>
	private static List<string> GetPathsForID(string id)
	{
		List<string> ret = new List<string>();
		foreach (AbsolutePath folder in s_stringFolders)
		{
			string file = folder / (id + ".rules");
			if (File.Exists(ResolvePath(file)))
			{
				ret.Add(file);
			}
		}
		return ret;
	}

	/// <summary>
	/// Attempts to find the specified string in any of the specified files.
	/// </summary>
	private static bool TryFindString(List<OTFile> files, string key, [MaybeNullWhen(false)] out OTFieldNode node, bool allowEmptyString)
	{
		for (int i = files.Count - 1; i >= 0; i--)
		{
			if (files[i].TryFindAtPath(key, out IOTNode n))
			{
				node = (OTFieldNode)n;
				if (allowEmptyString || node.Value.Length > 0)
				{
					return true;
				}
			}
		}
		node = null;
		return false;
	}

	/// <summary>
	/// Converts a Steam language code to a Cosmoteer language code, or null if it can be converted.
	/// </summary>
	private static string? ConvertLanguageCodeFromSteam(string steamLang)
	{
		return steamLang switch
		{
			"arabic" => "ar", 
			"bulgarian" => "bg", 
			"schinese" => "zh-CN", 
			"tchinese" => "zh-TW", 
			"czech" => "cs", 
			"danish" => "da", 
			"dutch" => "nl", 
			"english" => "en", 
			"finnish" => "fi", 
			"french" => "fr", 
			"german" => "de", 
			"greek" => "el", 
			"hungarian" => "hu", 
			"italian" => "it", 
			"japanese" => "ja", 
			"koreana" => "ko", 
			"norwegian" => "no", 
			"polish" => "pl", 
			"portuguese" => "pt", 
			"brazilian" => "pt-BR", 
			"romanian" => "ro", 
			"russian" => "ru", 
			"spanish" => "es", 
			"latam" => "es-419", 
			"swedish" => "sv", 
			"thai" => "th", 
			"turkish" => "tr", 
			"ukrainian" => "uk", 
			"vietnamese" => "vn", 
			_ => null, 
		};
	}
}

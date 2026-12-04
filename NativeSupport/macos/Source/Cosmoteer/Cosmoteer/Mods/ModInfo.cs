using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.IO;
using Halfling.Logging;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Steamworks;

namespace Cosmoteer.Mods;

/// <summary>
/// Stores information about a single mod.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ModInfo
{
	/// <summary>
	/// A ship library added by a mod.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class ModShipLibrary
	{
		[Serialize]
		public AbsolutePath Folder;

		[Serialize]
		public string NameKey;

		[Serialize(Optional = true)]
		public string? TooltipKey;
	}

	public readonly AbsolutePath Folder;

	public readonly ModInstallSource InstallSource;

	public readonly string? SteamID;

	[Serialize]
	public string ID;

	[Serialize]
	public string Name;

	[Serialize(Optional = true)]
	public string? Version;

	[Serialize(Optional = true)]
	public string[]? CompatibleGameVersions;

	[Serialize(Optional = true, AlternateAliases = new string[] { "ModifiesMultiplayer" })]
	public bool ModifiesGameplay = true;

	[Serialize(Optional = true)]
	public string? Author;

	[Serialize(Optional = true)]
	public string? Description;

	[Serialize(Optional = true)]
	public AbsolutePath? Logo;

	[Serialize(Optional = true)]
	public AbsolutePath? StringsFolder;

	[Serialize(Optional = true)]
	public ModShipLibrary[]? ShipLibraries;

	public readonly List<ModAction>? Actions;

	/// <summary>
	/// Reads a new ModInfo from the specified GenericSerialReader.
	/// </summary>
	private ModInfo(AbsolutePath folder, ModInstallSource installSource, string? steamID, GenericSerialReader reader, bool readActions)
	{
		Folder = folder;
		InstallSource = installSource;
		SteamID = steamID;
		reader.ReflectiveRead(this);
		Name = TextUtils.SanitizeModName(Name);
		int dotIndex = ID.IndexOf('.');
		if (dotIndex < 1 || dotIndex >= ID.Length - 1)
		{
			throw new Exception("Mod ID '" + ID + "' must be in the form of 'author_name.mod_name'.");
		}
		if (readActions && reader.TryReadFromPath<List<ModAction>>("Actions", out var actions))
		{
			Actions = actions;
		}
	}

	/// <summary>
	/// Called before the game is fully loaded to apply modifications to the rules files.
	/// </summary>
	public void ApplyPreLoadMods(OTFile rulesFile)
	{
		try
		{
			if (StringsFolder != null)
			{
				Strings.AddStringsFolder(StringsFolder);
			}
			if (Actions == null)
			{
				return;
			}
			foreach (ModAction action in Actions)
			{
				action.ApplyAction(rulesFile);
			}
		}
		catch (Exception innerException)
		{
			throw new Exception("Error loading mod: " + Name, innerException);
		}
	}

	/// <summary>
	/// Called after the game is fully loaded to apply modifications to the loaded game data.
	/// </summary>
	public void ApplyPostLoadMods()
	{
		try
		{
			if (ShipLibraries != null)
			{
				ModShipLibrary[] shipLibraries = ShipLibraries;
				foreach (ModShipLibrary msl in shipLibraries)
				{
					string sourceFolder = App.Platform?.ResolveAssetPath(msl.Folder) ?? msl.Folder;
					if (!Directory.Exists(sourceFolder))
					{
						continue;
					}
					KeyString name = Strings.KeyString(msl.NameKey);
					KeyString tooltip = ((msl.TooltipKey != null) ? Strings.KeyString(msl.TooltipKey) : null);
					ShipLibrary.Libraries.Add(new ShipLibrary.Params(name, tooltip, new AbsolutePath(sourceFolder), showInLibrary: true, allowModifications: false, ShipLibrary.WorkshopUpload.Disallow, usesCloud: false));
				}
			}
		}
		catch (Exception innerException)
		{
			throw new Exception("Error loading mod: " + Name, innerException);
		}
	}

	/// <summary>
	/// Returns whether this mod is listed as being compatible with the game version.
	/// </summary>
	public bool IsCompatibleWithGameVersion()
	{
		if (CompatibleGameVersions == null)
		{
			return false;
		}
		if (CompatibleGameVersions.Contains("0.30.5a"))
		{
			return true;
		}
		string[] modCompatibleGameVersions = Versions.ModCompatibleGameVersions;
		foreach (string v in modCompatibleGameVersions)
		{
			if (CompatibleGameVersions.Contains(v))
			{
				return true;
			}
		}
		return false;
	}

	internal static void RefreshEnabledModPaths()
	{
		foreach (AbsolutePath savedPath in Settings.EnabledMods.ToArray())
		{
			string resolvedPath = App.Platform?.ResolveAssetPath(savedPath) ?? savedPath;
			if (!Directory.Exists(resolvedPath))
			{
				Settings.EnabledMods.Remove(savedPath);
			}
			else if (!string.Equals(savedPath, resolvedPath, StringComparison.Ordinal))
			{
				Settings.EnabledMods.Remove(savedPath);
				Settings.EnabledMods.Add(new AbsolutePath(resolvedPath));
			}
		}
	}

	/// <summary>
	/// Returns all of the installed mods as ModInfo objects.
	/// </summary>
	/// <param name="loadActions">If true, the mod's list of mod actions will be loaded. If false, it will be skipped, which will improve loading performance and reduce memory usage.</param>
	/// <param name="enabledOnly">If true, only those mods that have been enabled by the player will be loaded.</param>
	/// <param name="autoDisable">If true, any mods that aren't compatible with the current game version will be automatically disabled.</param>
	/// <param name="errorList">A list into which mod loading errors will be added.</param>
	public static List<ModInfo> LoadMods(bool loadActions, bool enabledOnly, bool autoDisable, out bool autoDisabled, IList<(string ModID, string Error)>? errorList = null)
	{
		autoDisabled = false;
		List<ModInfo> ret = new List<ModInfo>();
		foreach (var (folder, installSource, workshopID) in GetAllModFolders())
		{
			if ((!enabledOnly || Settings.EnabledMods.Contains(folder)) && TryLoadMod(folder, installSource, workshopID, loadActions, out ModInfo modInfo, errorList))
			{
				if (autoDisable && !modInfo.IsCompatibleWithGameVersion())
				{
					Settings.EnabledMods.Remove(modInfo.Folder);
					autoDisabled = true;
				}
				else
				{
					ret.Add(modInfo);
				}
			}
		}
		ret.Sort((ModInfo mi1, ModInfo mi2) => string.Compare(mi1.ID, mi2.ID, StringComparison.Ordinal));
		return ret;
	}

	/// <summary>
	/// Attempts to load the mod in the specified folder.
	/// </summary>
	public static bool TryLoadMod(string modFolder, ModInstallSource installSource, string? steamID, bool loadActions, [MaybeNullWhen(false)] out ModInfo modInfo, IList<(string ModID, string Error)>? errorList = null)
	{
		AbsolutePath path = new AbsolutePath(modFolder);
		AbsolutePath modInfoPath = GetModInfoPath(path);
		if (modInfoPath == null)
		{
			modInfo = null;
			return false;
		}
		try
		{
			OTFile otFile = new OTFile(modInfoPath);
			modInfo = new ModInfo(path, installSource, steamID, App.ObjectTextSerializer.CreateGenericSerialReader(otFile), loadActions);
			return true;
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
			if (errorList != null)
			{
				errorList.Add((path.Filename, ex.ToString()));
				modInfo = null;
				return false;
			}
			throw;
		}
	}

	internal static AbsolutePath ResolveModInstallDirectory(AbsolutePath path)
	{
		string resolvedPath = App.Platform?.ResolveAssetPath(path) ?? path;
		if (!Directory.Exists(resolvedPath))
		{
			string? parent = Path.GetDirectoryName(resolvedPath);
			if (parent != null && Directory.Exists(parent) && Directory.EnumerateFileSystemEntries(parent)
				.Any(entry => string.Equals(Path.GetFileName(entry), path.Filename, StringComparison.OrdinalIgnoreCase)))
			{
				throw new IOException($"The mod install directory '{path}' conflicts with an existing filesystem entry.");
			}
		}
		return new AbsolutePath(resolvedPath);
	}

	/// <summary>
	/// Returns all of the folders for every installed mod.
	/// </summary>
	private static IEnumerable<(AbsolutePath Folder, ModInstallSource InstallSource, string? workshopID)> GetAllModFolders()
	{
		string builtInFolder = App.Platform?.ResolveAssetPath(Paths.BuiltInModsFolder) ?? Paths.BuiltInModsFolder;
		AbsolutePath? userFolder = null;
		try
		{
			userFolder = ResolveModInstallDirectory(Paths.UserModsFolder);
			Directory.CreateDirectory(userFolder);
		}
		catch (Exception ex)
		{
			Logger.Log(ex.ToString());
		}
		if (Directory.Exists(builtInFolder) && new AbsolutePath(builtInFolder) != userFolder)
		{
			string[] directories = Directory.GetDirectories(builtInFolder);
			foreach (string path in directories)
			{
				yield return (Folder: (AbsolutePath?)path, InstallSource: ModInstallSource.BuiltIn, workshopID: null);
			}
		}
		if (userFolder != null && Directory.Exists(userFolder))
		{
			string[] directories = Directory.GetDirectories(userFolder);
			foreach (string path2 in directories)
			{
				yield return (Folder: (AbsolutePath?)path2, InstallSource: ModInstallSource.User, workshopID: null);
			}
		}
		if (!Steam.IsInitialized)
		{
			yield break;
		}
		uint count = SteamUGC.GetNumSubscribedItems();
		if (count == 0)
		{
			yield break;
		}
		PublishedFileId_t[] fileIDs = new PublishedFileId_t[count];
		count = SteamUGC.GetSubscribedItems(fileIDs, (uint)fileIDs.Length);
		for (int i = 0; i < count; i++)
		{
			PublishedFileId_t id = fileIDs[i];
			if ((SteamUGC.GetItemState(id) & 4) != 0 && SteamUGC.GetItemInstallInfo(id, out var _, out var folder, 10240u, out var _))
			{
				AbsolutePath modFolder = new AbsolutePath(folder);
				if (GetModInfoPath(modFolder) != null)
				{
					yield return (Folder: (AbsolutePath?)folder, InstallSource: ModInstallSource.Workshop, workshopID: id.ToString());
				}
			}
		}
	}

	/// <summary>
	/// Returns the path to the mod.rules file for the specified mod folder, or null if there is no such file.
	/// </summary>
	private static AbsolutePath? GetModInfoPath(AbsolutePath modFolder)
	{
		string folder = App.Platform?.ResolveAssetPath(modFolder) ?? modFolder;
		List<AbsolutePath> paths =
		[
			..GetModInfoPaths(folder, "mod.rules", name => name == "mod.rules"),
			..GetModInfoPaths(folder, "mod_*.rules", name =>
				name.StartsWith("mod_", StringComparison.Ordinal) && name.EndsWith(".rules", StringComparison.Ordinal))
		];
		if (paths.Count == 0)
		{
			return null;
		}
		if (paths.Count == 1)
		{
			return paths[0];
		}
		try
		{
			AbsolutePath bestPath = null;
			int bestPriority = int.MinValue;
			foreach (AbsolutePath path in paths)
			{
				int? num = _TryGetModInfoPriority(path);
				if (num.HasValue)
				{
					int priority = num.GetValueOrDefault();
					if (priority > bestPriority)
					{
						bestPath = path;
						bestPriority = priority;
					}
				}
			}
			return bestPath;
		}
		catch (Exception ex)
		{
			Logger.LogError(ex.Message);
			return null;
		}
		static int? _TryGetModInfoPriority(AbsolutePath absolutePath)
		{
			try
			{
				OTFile otf = new OTFile(absolutePath);
				if (!App.ObjectTextSerializer.HasPath(otf, "ID") || !App.ObjectTextSerializer.HasPath(otf, "Name"))
				{
					return null;
				}
				if (App.ObjectTextSerializer.TryReadFromPath<HashSet<string>>(otf, "CompatibleGameVersions", out var compatibleVersions))
				{
					if (compatibleVersions.Contains("0.30.5a"))
					{
						return 3;
					}
					if (compatibleVersions.Overlaps(Versions.ModCompatibleGameVersions))
					{
						return 2;
					}
					if (App.ObjectTextSerializer.ReadOptionalFromPath(otf, "UseThisFileIfNoVersionMatch", defaultValue: false))
					{
						return 1;
					}
					return -1;
				}
				if (string.Equals(absolutePath.FilenameWithoutExtension, "mod", StringComparison.OrdinalIgnoreCase))
				{
					return 0;
				}
				return null;
			}
			catch (Exception ex2)
			{
				Logger.LogError(ex2.Message);
				return null;
			}
		}
	}

	private static IEnumerable<AbsolutePath> GetModInfoPaths(string folder, string pattern, Func<string, bool> hasExactSpelling)
	{
		string[] files = Directory.GetFiles(folder, pattern, SearchOption.AllDirectories);
		// Only case aliases within the same directory compete for a marker name.
		var siblings = files.GroupBy(Path.GetDirectoryName, StringComparer.Ordinal)
			.SelectMany(directory => directory.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase));
		var selected = new HashSet<string>(StringComparer.Ordinal);
		foreach (var group in siblings)
		{
			var candidates = group.Count() == 1 ? group : group.Where(file => hasExactSpelling(Path.GetFileName(file)));
			using var candidate = candidates.GetEnumerator();
			if (candidate.MoveNext())
			{
				string file = candidate.Current;
				if (!candidate.MoveNext())
					selected.Add(file);
			}
		}

		// Preserve the existing order when distinct markers have equal version priority.
		foreach (string file in files)
		{
			if (selected.Contains(file))
				yield return new AbsolutePath(file);
		}
	}
}

using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Cosmoteer.Localization;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Platforms;
using Steamworks;

namespace Cosmoteer;

/// <summary>
/// Contains various path constants.
/// </summary>
internal static class Paths
{
	public static AbsolutePath IconFile = DataFolder / "icon.ico";

	public static AbsolutePath UserInitFolder = DataFolder / "user_init";

	public const string ModInfoFilename = "mod.rules";

	public const string ModInfoFilenamePattern = "mod_*.rules";

	public const string FleetInfoFilename = "fleet.rules";

	public const string DecalWhitelistFilename = "whitelist.txt";

	public const string StableVersionCheckUrl = "https://cosmoteer.net/version.txt";

	public const string UnstableVersionCheckUrl = "https://cosmoteer.net/rc_version.txt";

	public const string ErrorReportUrl = "https://cosmoteer.net/error_report.php";

	public const string FeedbackReportUrl = "https://cosmoteer.net/feedback_report.php";

	public const string IpCheckDomain = "cosmoteer.net";

	public const string IpCheckPage = "http://{0}/icanhazip.php";

	public const string DynamicConfigUrl = "https://cosmoteer.net/dynamic_config.rules";

	public const string DiscordUrl = "https://discord.gg/cosmoteer";

	public const string SteamCommunityUrl = "http://steamcommunity.com/app/799600?utm_source=cosmoteer_client";

	public const string RedditUrl = "https://www.reddit.com/r/Cosmoteer/";

	public const string SteamStoreUrl = "https://store.steampowered.com/app/799600?utm_source=cosmoteer_client";

	public const string RoadmapUrl = "https://roadmap.cosmoteer.net";

	public const string DefaultLanguage = "en";

	public static readonly AbsolutePath RootSavePath = GetOverrideRootSavePath() ?? GetDefaultRootSavePath();

	public static readonly AbsolutePath[] OldRootSavePaths = Array.Empty<AbsolutePath>();

	public static readonly AbsolutePath RootCachePath = GetOverrideRootCachePath() ?? new AbsolutePath("./Caches");

	public static readonly AbsolutePath SettingsFile = RootSavePath / "settings.rules";

	public static readonly AbsolutePath OldSettingsFile = RootSavePath / "settings.txt";

	public static readonly AbsolutePath SavedGamesFolder = RootSavePath / "Saved Games";

	public static readonly AbsolutePath AutoSavesFolder = SavedGamesFolder / "Auto Saves";

	public static readonly AbsolutePath QuickSavesFolder = SavedGamesFolder / "Quick Saves";

	public static readonly AbsolutePath SavedShipsFolder = RootSavePath / "Saved Ships";

	public static readonly AbsolutePath LostShipsFolder = RootSavePath / "Lost Ships";

	public static readonly AbsolutePath ScreenshotsFolder = RootSavePath / "Screenshots";

	public static readonly AbsolutePath GifsFolder = RootSavePath / "Gifs";

	public static readonly AbsolutePath LogsFolder = RootSavePath / "Logs";

	public static readonly AbsolutePath MPRecordingsFolder = LogsFolder;

	public static readonly AbsolutePath UserModsFolder = RootSavePath / "Mods";

	public static readonly AbsolutePath TextureCacheFolder = RootCachePath / "TextureCache";

	public static readonly AbsolutePath ShaderCacheFolder = RootCachePath / "ShaderCache";

	public static readonly AbsolutePath ShipsCacheFolder = RootCachePath / "ShipsCache";

	public static readonly AbsolutePath ClassicShipsFolder = (App.Platform.TryGetSpecialFolder(SpecialFolder.Documents, out AbsolutePath documents) ? (documents / "My Games") : App.Platform.GetSpecialFolder(SpecialFolder.RoamingAppData)) / "Cosmoteer" / "Saved Ships";

	public static AbsolutePath DataFolder => (AbsolutePath?)(GameApp.IsDemo ? "DemoData" : "Data");

	public static AbsolutePath StringsFolder => DataFolder / "strings";

	public static AbsolutePath RulesFile => DataFolder / "cosmoteer.rules";

	public static AbsolutePath CreditsFile => DataFolder / "credits.txt";

	public static AbsolutePath LoadingScreenFile => DataFolder / "gui" / "loading_screen.rules";

	public static AbsolutePath InitSavedShipsFolder => UserInitFolder / "Saved Ships";

	public static AbsolutePath BuiltInModsFolder => (AbsolutePath?)"Standard Mods";

	public static string NewsUrl
	{
		get
		{
			if (!GameApp.IsDemo)
			{
				return "https://cosmoteer.net/news.rules";
			}
			return "https://cosmoteer.net/demo_news.rules";
		}
	}

	public static string BanListUrl => Path.GetFullPath("https://cosmoteer.net/banned_players.txt");

	public static string MuteListUrl => Path.GetFullPath("https://cosmoteer.net/muted_players.txt");

	/// <summary>
	/// Opens the specified url in the browser.
	/// </summary>
	public static async Task OpenUrl(string url, bool dontConfirm = false)
	{
		bool flag = dontConfirm;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("Misc/OpenUrlConfirm")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			App.Window.IsMinimized = true;
			try
			{
				Util.ShellExecute(url);
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(ex.Message);
			}
		}
	}

	/// <summary>
	/// Returns the root save path to use as overridden on the command-line, or null if it is not overridden.
	/// </summary>
	private static AbsolutePath? GetOverrideRootSavePath()
	{
		string[] args = Environment.GetCommandLineArgs();
		int i = Array.IndexOf(args, "--rootsavepath");
		if (i < 0)
		{
			return null;
		}
		return new AbsolutePath(args[i + 1]);
	}

	/// <summary>
	/// Returns the default root save path to use if not overridden on the command line.
	/// </summary>
	private static AbsolutePath GetDefaultRootSavePath()
	{
		AbsolutePath hardcodedPath = _GetFullSavePath(App.Platform.GetSpecialFolder(SpecialFolder.UserHome) / "Saved Games");
		if (Directory.Exists(hardcodedPath))
		{
			return hardcodedPath;
		}
		if (App.Platform.TryGetSpecialFolder(SpecialFolder.SavedGames, out AbsolutePath savedGamesPath))
		{
			return _GetFullSavePath(savedGamesPath);
		}
		return hardcodedPath;
		static AbsolutePath _GetFullSavePath(AbsolutePath rootPath)
		{
			AbsolutePath path = rootPath / "Cosmoteer";
			if (Steam.IsInitialized)
			{
				string id = SteamUser.GetSteamID().m_SteamID.ToString(CultureInfo.InvariantCulture);
				path /= id;
			}
			return path;
		}
	}

	/// <summary>
	/// Returns the root cache path to use as overridden on the command-line, or null if it is not overridden.
	/// </summary>
	private static AbsolutePath? GetOverrideRootCachePath()
	{
		string[] args = Environment.GetCommandLineArgs();
		int i = Array.IndexOf(args, "--rootcachepath");
		if (i < 0)
		{
			return null;
		}
		return new AbsolutePath(args[i + 1]);
	}
}

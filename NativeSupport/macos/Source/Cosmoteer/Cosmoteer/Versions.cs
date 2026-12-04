namespace Cosmoteer;

/// <summary>
/// Contains various version constants.
/// </summary>
internal static class Versions
{
	public const string GameName = "Cosmoteer";

	public const string GameVersion = "0.30.5a";

	public const int TextureCacheBuster = 2;

	public const int ShaderCacheBuster = 0;

	public const int ShipMetricsCacheBuster = 4;

	public static readonly string[] ModCompatibleGameVersions = new string[22]
	{
		"0.30.0", "0.30.0a", "0.30.0b", "0.30.0c", "0.30.0d", "0.30.0e", "0.30.1", "0.30.1a", "0.30.1b", "0.30.2",
		"0.30.2a", "0.30.2b", "0.30.3", "0.30.3a", "0.30.3b", "0.30.3c", "0.30.3d", "0.30.4", "0.30.4a", "0.30.4b",
		"0.30.4c", "0.30.5"
	};

	public static readonly string Copyright = $"{"Cosmoteer"}™ Copyright © 2011-{BuildInfo.BuildDate.Year} Walternate Realities™ LLC. All Rights Reserved.";

	public const int SavedGameVersion = 10;

	public const int SavedSimVersion = 0;

	public const int SaveShipVersion = 3;

	public const string GameVersionBuild = "0.30.5a_steam";

	public static string MPGameVersion
	{
		get
		{
			if (!GameApp.IsDeveloperMode)
			{
				return "0.30.5a";
			}
			return "0.30.5a-dev";
		}
	}
}

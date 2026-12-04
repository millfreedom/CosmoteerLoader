namespace Halfling.Platforms;

/// <summary>
/// Identifies a special folder whose location is given by the operating system.
/// Use Platform.GetSpecialFolder() to retrieve the actual path to a folder.
/// </summary>
public enum SpecialFolder
{
	/// <summary>
	/// The user's home directory.
	/// </summary>
	UserHome,
	/// <summary>
	/// The folder containing the files on the user's desktop.
	/// </summary>
	Desktop,
	/// <summary>
	/// The folder containing the user's documents.
	/// </summary>
	Documents,
	/// <summary>
	/// The folder containing the user's downloads.
	/// </summary>
	Downloads,
	/// <summary>
	/// The folder containing the user's music.
	/// </summary>
	Music,
	/// <summary>
	/// The folder containing the user's pictures.
	/// </summary>
	Pictures,
	/// <summary>
	/// The folder containing the user's applications.
	/// </summary>
	ProgramFiles,
	/// <summary>
	/// The folder containing user-specific local application data.
	/// </summary>
	LocalAppData,
	/// <summary>
	/// The folder containing user-specific roaming application data.
	/// </summary>
	RoamingAppData,
	/// <summary>
	/// The folder containing the user's saved games.
	/// </summary>
	SavedGames,
	/// <summary>
	/// A folder in which temporary files can be stored.
	/// </summary>
	Temp
}

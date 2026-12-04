namespace Cosmoteer.Mods;

/// <summary>
/// Identifies where the mod was installed from
/// </summary>
internal enum ModInstallSource
{
	/// <summary>
	/// The user installed the mod.
	/// </summary>
	User,
	/// <summary>
	/// The mod was included with the game.
	/// </summary>
	BuiltIn,
	/// <summary>
	/// The mod was installed through the Steam Workshop.
	/// </summary>
	Workshop
}

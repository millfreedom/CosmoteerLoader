namespace Cosmoteer.Game;

/// <summary>
/// Specifies which button will be displayed for part toggles that have multiple active states.
/// </summary>
internal enum PartToggleDisplayOrder
{
	/// <summary>
	/// The first option that is used by any selected toggles will be displayed.
	/// </summary>
	First,
	/// <summary>
	/// The last option that is used by any selected toggles will be displayed.
	/// </summary>
	Last
}

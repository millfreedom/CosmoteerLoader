namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Specifies how the on/off states of multiple toggle components should be combined.
/// </summary>
internal enum MultiToggleMode
{
	/// <summary>
	/// All of the toggles must be on for the multi-toggle to be on.
	/// </summary>
	All,
	/// <summary>
	/// Any of the toggles must be on for the multi-toggle to be on.
	/// </summary>
	Any,
	/// <summary>
	/// Exactly one of the toggles must be on for the multi-toggle to be on.
	/// </summary>
	One,
	/// <summary>
	/// All of the toggles must be off for the multi-toggle to be on.
	/// </summary>
	None
}

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Specifies which type of part rectangle should be checked.
/// </summary>
public enum PartRectType
{
	/// <summary>
	/// The part's normal, full rectangle should be checked.
	/// </summary>
	Normal,
	/// <summary>
	/// Only the part's physical rectangle should be checked.
	/// </summary>
	Physical
}

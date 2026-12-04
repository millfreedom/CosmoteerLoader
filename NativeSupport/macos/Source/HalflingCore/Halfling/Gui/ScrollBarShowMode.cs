namespace Halfling.Gui;

/// <summary>
/// Specifies under what circumstances a ScrollBar is shown.
/// </summary>
public enum ScrollBarShowMode
{
	/// <summary>
	/// The ScrollBar is always shown even when it is not needed.
	/// </summary>
	Always,
	/// <summary>
	/// The ScrollBar is only shown when it is needed.
	/// </summary>
	WhenNeeded,
	/// <summary>
	/// The ScrollBar is always hidden even when it is needed.
	/// </summary>
	Never
}

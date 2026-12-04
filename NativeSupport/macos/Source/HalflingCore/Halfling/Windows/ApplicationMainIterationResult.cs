namespace Halfling.Windows;

/// <summary>
/// Stores information about the result of a single application loop iteration.
/// </summary>
public struct ApplicationMainIterationResult
{
	/// <summary>
	/// If true, the window will not present the current frame.
	/// </summary>
	public bool DontPresent;
}

namespace Halfling.Application;

/// <summary>
/// Controls when the state pop task will be "completed".
/// </summary>
public enum PopTaskMode
{
	/// <summary>
	/// The task will be completed immediately when PopState() or PopDevState() is called.
	/// </summary>
	Immediate,
	/// <summary>
	/// The task will be completed at the end of the frame after the state is popped.
	/// </summary>
	EndOfFrame,
	/// <summary>
	/// The task will be completed once the state is no longer in limbo.
	/// If the state is never in limbo, then this option behaves identically to EndOfFrame.
	/// </summary>
	AfterLimbo
}

namespace Halfling.Graphics;

/// <summary>
/// Specifies how an animation should be wrapped.
/// </summary>
public enum AnimationWrapMode
{
	/// <summary>
	/// The animation will loop back to the beginning upon reaching the end.
	/// This is the default.
	/// </summary>
	Loop,
	/// <summary>
	/// The animation will stop at the final frame.
	/// </summary>
	Clamp,
	/// <summary>
	/// The animation will reverse direction upon reaching either end.
	/// </summary>
	PingPong
}

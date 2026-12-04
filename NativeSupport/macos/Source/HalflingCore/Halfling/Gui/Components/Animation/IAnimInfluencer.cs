namespace Halfling.Gui.Components.Animation;

/// <summary>
/// Exposes methods that alter the value of the position, rotation, scale, or color of a Widget.
/// </summary>
public interface IAnimInfluencer
{
	/// <summary>
	/// Returns whether the animated widget should be rendered even when it is inactive so long as this influencer isn't done.
	/// </summary>
	bool ForceWidgetRendering { get; }

	/// <summary>
	/// Will be called when this influencer should add property values to be animated.
	/// </summary>
	/// <returns>True if this influencer is still influenceing the animation state of the Widget, or false if it is done and can be removed.</returns>
	bool AddPropertyValues(IAnimatorPropertyValues values);
}

namespace Halfling.Gui;

/// <summary>
/// Specifies whether and how a sprite will be stretched or scaled to match the size of its containing rect.
/// </summary>
public enum SpriteScaleMode
{
	/// <summary>
	/// The sprite's size will always match the specified DesiredSize.
	/// </summary>
	None,
	/// <summary>
	/// Stretches each dimension of the sprite independently to exactly match the containing rect.
	/// Does not maintain the aspect ratio of the specified DesiredSize.
	/// </summary>
	StretchNoAspect,
	/// <summary>
	/// Scales the sprite so that it is as large as possible without exceeding the boundaries of the containing rect.
	/// Maintains the aspect ratio of the specified DesiredSize.
	/// </summary>
	FitMaintainAspect,
	/// <summary>
	/// Shrinks the sprite if necessary so that it is as large as possible without exceeding the boundaries of the containing rect.
	/// Maintains the aspect ratio of the specified DesiredSize.
	/// </summary>
	ShrinkFitMaintainAspect,
	/// <summary>
	/// Scales the sprite so that the entire area of the containing rect is filled, even if the sprite exceeds the containing rect's boundaries.
	/// Maintains the aspect ratio of the specified DesiredSize.
	/// </summary>
	FillMaintainAspect
}

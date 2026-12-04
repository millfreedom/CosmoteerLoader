namespace Halfling.Gui.Animation;

/// <summary>
/// A delegate that returns the weight of the animation influencer, or null if the influencer is done and can be removed.
/// </summary>
public delegate float? InfluencerWeightFunc();

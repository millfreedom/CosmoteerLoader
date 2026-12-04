using System;

namespace Halfling.Gui.Animation;

/// <summary>
/// Identifies the dimensions that should be animated.
/// </summary>
[Flags]
public enum DimensionMask
{
	X = 1,
	Y = 2,
	All = X | Y
}

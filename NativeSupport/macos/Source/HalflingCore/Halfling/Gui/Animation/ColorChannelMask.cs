using System;

namespace Halfling.Gui.Animation;

/// <summary>
/// Identifies the color channels that should be animated.
/// </summary>
[Flags]
public enum ColorChannelMask
{
	R = 1,
	G = 2,
	B = 4,
	A = 8,
	All = R | G | B | A
}

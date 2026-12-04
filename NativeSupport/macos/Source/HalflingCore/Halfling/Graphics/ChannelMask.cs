using System;

namespace Halfling.Graphics;

/// <summary>
/// Bitwise-combinable flags that identify a combination of color channels.
/// </summary>
[Flags]
public enum ChannelMask : byte
{
	None = 0,
	Red = 1,
	Green = 2,
	Blue = 4,
	Alpha = 8,
	Colors = Red | Green | Blue,
	All = Colors | Alpha
}

using System;

namespace Halfling.Gui;

/// <summary>
/// Bitwise-combinable flags that specify which sprites of the nine-slice are rendered.
/// </summary>
[Flags]
public enum NineSliceFlags
{
	None = 0,
	Left = 1,
	Top = 2,
	Right = 4,
	Bottom = 8,
	Center = 0x10,
	Borders = Left | Top | Right | Bottom,
	All = Borders | Center
}

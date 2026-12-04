using System;

namespace Halfling.Gui;

/// <summary>
/// Flags for the edges of a rectangle.
/// </summary>
[Flags]
public enum Edges
{
	None = 0,
	Left = 1,
	Right = 2,
	Top = 4,
	Bottom = 8,
	All = Left | Right | Top | Bottom
}

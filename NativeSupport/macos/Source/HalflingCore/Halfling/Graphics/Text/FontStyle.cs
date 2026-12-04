using System;

namespace Halfling.Graphics.Text;

/// <summary>
/// Specifies the style in which text is rendered.
/// </summary>
[Flags]
public enum FontStyle
{
	Regular = 0,
	Bold = 1,
	Italic = 2,
	Underline = 4,
	Strikeout = 8
}

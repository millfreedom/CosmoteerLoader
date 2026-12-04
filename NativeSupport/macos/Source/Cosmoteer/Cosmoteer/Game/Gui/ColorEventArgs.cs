using System;
using Halfling.Graphics;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Contains information about a ColorPicker event.
/// </summary>
internal class ColorEventArgs : EventArgs
{
	/// <summary>
	/// Gets or sets the color that was selected before the user started adjusting the color.
	/// Setting the property will override the InitColor in subsequent events.
	/// </summary>
	public Color InitColor { get; set; }

	/// <summary>
	/// Gets the color that is now selected by the user.
	/// </summary>
	public Color NewColor { get; }

	/// <summary>
	/// Creates a new ColorEventArgs.
	/// </summary>
	public ColorEventArgs(Color initColor, Color newColor)
	{
		InitColor = initColor;
		NewColor = newColor;
	}
}

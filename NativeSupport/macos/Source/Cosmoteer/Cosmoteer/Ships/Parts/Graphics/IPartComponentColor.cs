using System;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// Exposes a color property and an event that is invoked when the color changes.
/// </summary>
internal interface IPartComponentColor
{
	/// <summary>
	/// Gets the current color.
	/// </summary>
	Color Color { get; }

	/// <summary>
	/// Invoked when the Color property changes.
	/// </summary>
	event EventHandler<EventArgs> ColorChanged;
}

using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// Stores custom icons for a StasisLandmark.
/// </summary>
internal class StasisLandmarkIcons(ISprite normal, ISprite highlighted, ISprite pressed, Direction flightDirection)
{
	public readonly ISprite Normal = normal;

	public readonly ISprite Highlighted = highlighted;

	public readonly ISprite Pressed = pressed;

	public readonly Direction FlightDirection = flightDirection;
}

using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Networks;

public class ComponentDrawData((RotRect, Color)[] toDraw)
{
	public (RotRect, Color)[] ToDraw = toDraw;

	public RotRect ConnectionsRect;
}

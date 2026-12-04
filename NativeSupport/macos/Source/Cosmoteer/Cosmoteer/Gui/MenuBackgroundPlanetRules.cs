using Cosmoteer.Data;
using Cosmoteer.Simulation.Doodads;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Gui;

/// <summary>
/// Stores information about a planet rendered in the background of a menu screen.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MenuBackgroundPlanetRules
{
	[Serialize]
	public ID<DoodadRules> DoodadID;

	[Serialize(Optional = true)]
	public uint Seed;

	[Serialize(Optional = true)]
	public Vector2 Location;

	[Serialize(Optional = true)]
	public Direction Rotation;

	[Serialize(Optional = true)]
	public float Scale = 1f;
}

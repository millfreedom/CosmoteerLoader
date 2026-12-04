using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Repairs.Graphics;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Repairs;

/// <summary>
/// A single door that has been destroyed and can be repaired.
/// </summary>
internal class DestroyedDoor : CommonBaseDoor, IGeometryRefreshable
{
	private ManagedShipQuad? _quad;

	/// <summary>
	/// Gets the physical door matching this destroyed door, or null if there is no matching physical part.
	/// </summary>
	public Door? MatchingPhysicalDoor => Ship?.Doors.GetMatchingDoor(this);

	/// <summary>
	/// Gets the blueprint door matching this destroyed door, or null if there is no matching blueprint door.
	/// </summary>
	public BlueprintDoor? MatchingBlueprintDoor => Ship?.BlueprintDoors.GetMatchingDoor(this);

	/// <summary>
	/// Creates a new DestroyedDoor.
	/// </summary>
	public DestroyedDoor(DoorRules rules, DoorLocation loc)
		: base(rules, loc)
	{
	}

	/// <summary>
	/// Will be called before the ship is rendered to refresh this object's render geometry.
	/// </summary>
	void IGeometryRefreshable.RefreshGeometry(Ship callingShip)
	{
		OnAttached();
	}

	/// <summary>
	/// Called when this door is attached to a ship.
	/// </summary>
	protected sealed override void OnAttached()
	{
		RedprintRenderer rr = Ship.OptionalRedprintRenderer;
		if (rr != null)
		{
			_quad = new ManagedShipQuad(rr.DoorQuads, Rules.GetBlueprintAtlasSprite(Location.Orientation), 0, flipU: false, Location.Center, Vector2.Zero, Direction.Zero, Ship.WorldUniformScale, Color.White, 0f, 1f, Ship.Root?.Clock);
		}
	}

	/// <summary>
	/// Called when this door is about to be detached from a ship.
	/// </summary>
	protected sealed override void OnDetaching()
	{
		if (_quad != null)
		{
			_quad.Sprite = null;
			_quad = null;
		}
	}
}

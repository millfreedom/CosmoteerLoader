using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a point of interest doodad that also has a ring around its area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RingedPOI")]
[ReflectivePortableHashing(Explicit = true)]
internal class RingedPOIDoodadRules : POIDoodadRules
{
	[Serialize]
	public CircleRenderer RingCircle;

	[Serialize]
	public float DefaultScale;

	[Serialize(Optional = true)]
	public bool CameraRelativeThickness;

	[Serialize(Optional = true)]
	public float? DynamicUPerCircumference;

	[Serialize(Optional = true)]
	public float MinimapThickness;

	[Serialize(Optional = true)]
	public Color MouseHoverColorFactor = Color.White;

	[Serialize(Optional = true)]
	public Time MouseHoverColorTweenTime;

	[Serialize(Optional = true)]
	public Time DiscoveredAlphaTweenTime;

	[Serialize(Optional = true)]
	public Range<float> FadeOutSizeRange;

	/// <summary>
	/// Reads a RingedPOIDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public RingedPOIDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlaceRingedPOIDoodadState(game, this);
	}

	/// <summary>
	/// Creates the actual POIDoodad instance.
	/// May be overridden to create subtype instances.
	/// </summary>
	protected override POIDoodad CreateDoodad(Vector2 loc, float scale, Parameters? parameters, ObjectID id, ObjectID? autoRemoveWhenLandmarkDiscovered, List<ObjectiveTargetShip>? autoRemoveWhenShipsDestroyed, HashSet<ID<SimObjectSpawner>>? spawnTags = null)
	{
		return new RingedPOIDoodad(this, loc, scale, parameters, id, autoRemoveWhenLandmarkDiscovered, autoRemoveWhenShipsDestroyed, spawnTags);
	}
}

using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Planets;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a planet doodad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Planet")]
[ReflectivePortableHashing(Explicit = true)]
internal class PlanetDoodadRules : DoodadRules
{
	/// <summary>
	/// Stores rules for any proximity effects caused by a planet.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ProximityEffectsRules
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public float? InstantKillRadiusFactor;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? EffectsRadiusFactor;

		[Serialize(Optional = true)]
		[PortableHash]
		public float EffectsRadiusFactorShipQueryBuffer;

		[Serialize(Optional = true)]
		[PortableHash]
		public float RaycastsPerDiameterPerSecond;

		[Serialize(Optional = true)]
		[PortableHash]
		public MultiHitEffectRules? HitOperationalEffects;

		[Serialize(Optional = true)]
		[PortableHash]
		public MultiHitEffectRules? HitStructuralEffects;

		[Serialize(Optional = true)]
		[PortableHash]
		public MultiHitEffectRules? HitShieldEffects;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<float> EffectsScaleOverDistance = new Range<float>(1f, 0f);

		[Serialize(Optional = true)]
		[PortableHash]
		public float EffectsDistanceExponent = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<ShipRules>>? IgnoreShipTypes;

		[Serialize(Optional = true)]
		public MultiMediaEffectRules? MediaEffects;

		[Serialize(Optional = true)]
		public CircleRenderer? WarningCircle;

		[Serialize(Optional = true)]
		public float WarningCircleThicknessZoomExponent = 1f;

		[Serialize(Optional = true)]
		public CircleRenderer? WarningMinimapCircle;
	}

	/// <summary>
	/// Specifies which render layer a planet should be rendered on.
	/// </summary>
	public enum PlanetRenderStage
	{
		Lower,
		Upper
	}

	[Serialize]
	public ID<PlanetStyleRules> StyleID;

	[Serialize]
	public IntVector2 TextureSize;

	[Serialize]
	public Range<float> ScaleRange;

	[Serialize]
	public float DefaultScale;

	[Serialize(Optional = true)]
	public Range<float>? RandomScaleRange;

	[Serialize(Optional = true)]
	public Range<float> DistanceRange;

	[Serialize(Optional = true)]
	public Range<float>? RandomDistanceRange;

	[Serialize(Optional = true)]
	public float DefaultDistance;

	[Serialize(Optional = true)]
	public PlanetRenderStage RenderStage;

	[Serialize(Optional = true)]
	public bool IsLightSource;

	[Serialize(Optional = true)]
	public Color MinimapColorScale = Color.White;

	[Serialize(Optional = true)]
	[PortableHash]
	public ProximityEffectsRules? ProximityEffects;

	/// <summary>
	/// Reads a new PlanetDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public PlanetDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Returns whether a doodad of this type can be spawned directly into stasis using a stasis spawner.
	/// </summary>
	public override bool CanSpawnIntoStasis(DoodadParameters? parameters)
	{
		return false;
	}

	/// <summary>
	/// Spawns a doodad of this type into the specified simulation at the specified location.
	/// </summary>
	public override SimObject SpawnAt(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, SpawnedObjectCollection? spawnedObjects, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? tags = null)
	{
		float scale = rand.Single(RandomScaleRange ?? ScaleRange) * scaleFactor;
		float dist = rand.Single(RandomDistanceRange ?? DistanceRange);
		float textureScale = Mathx.Min(scale / DefaultScale * ((DistanceRange.Min > 0f) ? (DefaultDistance / dist) : 1f), 1f);
		PlanetDoodad doodad = new PlanetDoodad(this, rand.UInt32(), loc, scale, dist, loadInstantly, isForMenu: false, textureScale, id, tags);
		doodad.Rotation = rot;
		sim.Doodads.Add(doodad);
		return doodad;
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlacePlanetDoodadState(game, this);
	}
}

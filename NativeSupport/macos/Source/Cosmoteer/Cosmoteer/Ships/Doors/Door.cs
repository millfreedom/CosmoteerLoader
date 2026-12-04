using System;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// A single door on the ship that can be opened or closed.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class Door : CommonBaseDoor, ShipCrew.IDoorMembers, IGenericSerializable, IEffectAnchor
{
	private ManagedShipQuad? _quad;

	private ManagedShipQuad? _stencilQuad;

	private int _openCount;

	/// <summary>
	/// Gets or sets flags indicating the current state of this door.
	/// </summary>
	public DoorFlags Flags { get; set; }

	/// <summary>
	/// Gets the blueprint door that matches this door, or null if there is no matching blueprint door.
	/// </summary>
	public BlueprintDoor? MatchingBlueprintDoor => Ship?.BlueprintDoors.GetMatchingDoor(this);

	/// <summary>
	/// Gets whether this door is currently under-construction.
	/// </summary>
	public bool IsUnderConstruction => (Flags & DoorFlags.UnderConstruction) != 0;

	/// <summary>
	/// Gets whether this door was built by the human player.
	/// </summary>
	public bool IsBuiltByPlayer => (Flags & DoorFlags.BuiltByPlayer) != 0;

	/// <summary>
	/// Gets the roof opacity that should be passed via the effect's parameters, or null if it shouldn't be passed.
	/// </summary>
	float? IEffectAnchor.RoofOpacity => Ship.Renderer.RoofOpacity;

	/// <summary>
	/// Gets the intensity dampen factor that should be passed via the effect's parameters.
	/// </summary>
	float IEffectAnchor.IntensityDampenFactor => Ship.Renderer.IntensityDampenFactor;

	/// <summary>
	/// Creates a new Door.
	/// </summary>
	public Door(DoorRules rules, DoorLocation loc, DoorFlags flags)
		: base(rules, loc)
	{
		Flags = flags;
		if ((flags & DoorFlags.UnderConstruction) != 0)
		{
			DoorConstructionTracker.AttachConstructionTracker(this);
		}
	}

	/// <summary>
	/// Reads a new door from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected Door(GenericSerialReader reader)
		: this(LoadRules(reader), reader.ReadFromPath<DoorLocation>("Location"), reader.ReadOptionalFromPath("Flags", DoorFlags.None))
	{
		if ((Flags & DoorFlags.UnderConstruction) != 0 && reader.HasPath("ConstructionTracker"))
		{
			DoorConstructionTracker tracker = DoorConstructionTracker.GetConstructionTracker(this);
			reader.ReadContentFromPath("ConstructionTracker", tracker);
		}
	}

	/// <summary>
	/// Generates the integrity hash for this Door.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Location.Cell.GetIntegrityHash(iHash);
		((int)Location.Orientation).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether this door exists in the specified simulation.
	/// </summary>
	public bool ExistsInSim(SimRoot? sim, bool allowNullSim = false)
	{
		if (sim == null && !allowNullSim)
		{
			return false;
		}
		return Sim == sim;
	}

	/// <summary>
	/// Plays a one-shot media effect at this door's current location.
	/// </summary>
	public void PlayOneShotMediaEffects(MultiMediaEffectRules? mediaEffects, float intensity = 1f, bool anchored = false, bool parentToShip = false, Vector2 locOffset = default(Vector2), Angle rotOffset = default(Angle), Vector2? sourceLoc = null)
	{
		if (mediaEffects == null)
		{
			return;
		}
		Ship? ship = Ship;
		if (ship == null || !ship.IsActive)
		{
			return;
		}
		SimRoot sim = Sim;
		if (sim.IsDoingParallelUpdate || SerialState.CurrentOperation != null)
		{
			Vector2 loc = (parentToShip ? (LocalCenter + locOffset) : Ship.TransformPointToWorld(LocalCenter + locOffset));
			Direction rot = (parentToShip ? (Location.Direction + rotOffset) : Ship.TransformRotationToWorld(Location.Direction + rotOffset));
			Vector2 frameOfReference = (parentToShip ? Vector2.Zero : ((Vector2)Ship.Physics.Body.GetLinearVelocityFromWorldPoint(loc)));
			float intensityDampenFactor = Ship.Renderer.IntensityDampenFactor;
			Ship ship2 = Ship;
			sim.EnqueueNonDeterministic(() =>
			{
				MultiMediaEffectNode multiMediaEffectNode = (parentToShip ? MultiMediaEffectNode.Alloc(mediaEffects, ship2, loc, rot) : MultiMediaEffectNode.Alloc(mediaEffects, sim, loc, rot, ship2.WorldUniformScale));
				multiMediaEffectNode.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
				multiMediaEffectNode.Parameters.Intensity = (anchored ? (intensity * intensityDampenFactor) : intensity);
				multiMediaEffectNode.Parameters.FrameOfReference = frameOfReference;
				multiMediaEffectNode.Parameters.WorldVelocity = frameOfReference;
				multiMediaEffectNode.Parameters.SourceShip = ship2;
				multiMediaEffectNode.Parameters.SourceLocation = sourceLoc;
				multiMediaEffectNode.Parameters.HitShip = ship2;
				if (anchored)
				{
					multiMediaEffectNode.SetAnchor(this, locOffset, rotOffset, null, null, !parentToShip, !parentToShip);
				}
				multiMediaEffectNode.PlayOneShot();
			});
		}
		else
		{
			Vector2 loc2 = (parentToShip ? (LocalCenter + locOffset) : Ship.TransformPointToWorld(LocalCenter + locOffset));
			Direction rot2 = (parentToShip ? (Location.Direction + rotOffset) : Ship.TransformRotationToWorld(Location.Direction + rotOffset));
			Vector2 frameOfReference2 = (parentToShip ? Vector2.Zero : ((Vector2)Ship.Physics.Body.GetLinearVelocityFromWorldPoint(loc2)));
			Ship ship3 = Ship;
			MultiMediaEffectNode effectNode = (parentToShip ? MultiMediaEffectNode.Alloc(mediaEffects, ship3, loc2, rot2) : MultiMediaEffectNode.Alloc(mediaEffects, sim, loc2, rot2, ship3.WorldUniformScale));
			effectNode.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
			effectNode.Parameters.Intensity = (anchored ? (intensity * Ship.Renderer.IntensityDampenFactor) : intensity);
			effectNode.Parameters.FrameOfReference = frameOfReference2;
			effectNode.Parameters.WorldVelocity = frameOfReference2;
			effectNode.Parameters.SourceShip = ship3;
			effectNode.Parameters.SourceLocation = sourceLoc;
			effectNode.Parameters.HitShip = ship3;
			if (anchored)
			{
				effectNode.SetAnchor(this, locOffset, rotOffset, null, null, !parentToShip, !parentToShip);
			}
			effectNode.PlayOneShot();
		}
	}

	/// <summary>
	/// Writes the current state of this Door to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("ShipRulesID", Rules.ShipRules.ID);
		writer.WriteToPath("RulesID", Rules.ID);
		writer.WriteToPath("Location", Location);
		writer.WriteToPath("Flags", Flags);
		if ((Flags & DoorFlags.UnderConstruction) != 0)
		{
			DoorConstructionTracker tracker = DoorConstructionTracker.GetConstructionTracker(this);
			writer.WriteToPath("ConstructionTracker", tracker);
		}
	}

	/// <summary>
	/// Increases the number of crew holding this door open by one.
	/// If that number is at least one then the door will be rendered as open.
	/// </summary>
	void ShipCrew.IDoorMembers.OpenDoor()
	{
		_openCount++;
		if (_openCount == 1 && Ship != null && _quad != null)
		{
			AtlasSprite doorOpenedSprite = Rules.GetAtlasSprite(Location.Orientation, open: true);
			_quad.Sprite = doorOpenedSprite;
			AtlasSprite doorClosedSprite = Rules.GetAtlasSprite(Location.Orientation, open: false);
			Time now = Ship.Sim.Clock.Time;
			float t = Mathx.InverseLerp(_quad.AnimationStartTime, _quad.AnimationStartTime + doorClosedSprite.AnimationDuration, now);
			_quad.AnimationStartTime = now - (1f - t) * (float)doorOpenedSprite.AnimationDuration;
		}
	}

	/// <summary>
	/// Decreases the number of crew holding this door open by one.
	/// If that number is zero then the door will be rendered as closed.
	/// </summary>
	void ShipCrew.IDoorMembers.CloseDoor()
	{
		_openCount--;
		if (_openCount < 0)
		{
			throw new InvalidOperationException("CloseDoor() called too many times.");
		}
		if (_openCount == 0 && Ship != null && _quad != null)
		{
			AtlasSprite doorClosedSprite = Rules.GetAtlasSprite(Location.Orientation, open: false);
			_quad.Sprite = doorClosedSprite;
			AtlasSprite doorOpenedSprite = Rules.GetAtlasSprite(Location.Orientation, open: true);
			Time now = Ship.Sim.Clock.Time;
			float t = Mathx.InverseLerp(_quad.AnimationStartTime, _quad.AnimationStartTime + doorOpenedSprite.AnimationDuration, now);
			_quad.AnimationStartTime = now - (1f - t) * (float)doorClosedSprite.AnimationDuration;
		}
	}

	/// <summary>
	/// Returns whether this object exists within the specified scene.
	/// </summary>
	bool IEffectAnchor.ExistsInScene(SceneRoot root)
	{
		return Ship?.Root == root;
	}

	/// <summary>
	/// Returns the world-relative location at which effects with the specified offset should appear.
	/// </summary>
	Vector2 IEffectAnchor.GetWorldLocation(Vector2 locOffset)
	{
		return Ship.TransformPointToWorld(LocalCenter + locOffset);
	}

	/// <summary>
	/// Returns the world-relative rotation at which effects with the specified offset should appear.
	/// </summary>
	Direction IEffectAnchor.GetWorldRotation(Angle rotOffset)
	{
		return Ship.TransformRotationToWorld(Location.Direction + rotOffset);
	}

	/// <summary>
	/// Returns the world-relative linear velocity of this object at the specified world-relative point.
	/// </summary>
	Vector2 IEffectAnchor.GetLinearVelocityFromWorldPoint(Vector2 worldPoint)
	{
		Vector2 localPoint = Ship.TransformPointFromWorld(worldPoint);
		return Ship.Physics.Body.GetLinearVelocityFromLocalPoint(localPoint);
	}

	/// <summary>
	/// Called when this door is attached to a ship.
	/// </summary>
	protected sealed override void OnAttached()
	{
		if (!IsUnderConstruction)
		{
			float shipScale = Ship.WorldUniformScale;
			_quad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.Layer), Rules.GetAtlasSprite(Location.Orientation, open: false), 0, flipU: false, Location.Center, Vector2.Zero, Direction.Zero, shipScale, Color.White, Ship.Rules.RenderLayers[Rules.Layer].Inflate, 1f, Ship.Root?.Clock);
			_stencilQuad = new ManagedShipQuad(Ship.Renderer.GetLayerQuads(Rules.StencilLayer), Rules.GetStencilAtlasSprite(Location.Orientation), 0, flipU: false, Location.Center, Vector2.Zero, Direction.Zero, shipScale, Color.White, Ship.Rules.RenderLayers[Rules.StencilLayer].Inflate, 1f, Ship.Root?.Clock);
		}
	}

	/// <summary>
	/// Called when this door is about to be detached from a ship.
	/// </summary>
	protected sealed override void OnDetaching()
	{
		if (!IsUnderConstruction)
		{
			_quad.Sprite = null;
			_quad = null;
			_stencilQuad.Sprite = null;
			_stencilQuad = null;
		}
	}

	/// <summary>
	/// Called by the constructor to load the door rules.
	/// </summary>
	private static DoorRules LoadRules(GenericSerialReader reader)
	{
		ID<ShipRules> shipID = reader.ReadFromPath<ID<ShipRules>>("ShipRulesID");
		if (!GameApp.Rules.TryGetShipRules(shipID, out ShipRules shipRules))
		{
			throw new DeserializeAsNullException();
		}
		ID<DoorRules> doorID = reader.ReadFromPath<ID<DoorRules>>("RulesID");
		if (!shipRules.DoorsByID.TryGetValue(doorID, out DoorRules rules))
		{
			throw new DeserializeAsNullException();
		}
		return rules;
	}
}

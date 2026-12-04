using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// The base class for part sub-components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class PartComponent : IPartComponent<Part>, Part.IPartComponentMethods, IComparable<PartComponent>, IEffectAnchor
{
	/// <summary>
	/// Gets the part that contains this part component.
	/// </summary>
	public Part? Part { get; private set; }

	/// <summary>
	/// Gets the ship that contains the part containing this part component.
	/// </summary>
	public Ship? Ship => Part?.Ship;

	/// <summary>
	/// Gets the simulation containing the ship that contains this part component.
	/// </summary>
	public SimRoot? Sim => Part?.Sim;

	/// <summary>
	/// Gets the game containing the ship that contains this part component.
	/// </summary>
	public GameRoot? Game => Part?.Game;

	/// <summary>
	/// Gets the ship's random number generator.
	/// </summary>
	public Rand Rand => Ship?.Rand ?? throw new Exception("Not attached to a ship.");

	/// <summary>
	/// Gets the rules for this part component.
	/// </summary>
	public PartComponentRules Rules { get; }

	/// <summary>
	/// Gets the rules-relative location of this part component.
	/// Sprites and other effects may be positioned relative to this location.
	/// </summary>
	public virtual Halfling.Geometry.Vector2 RulesLocation => Part.Rules.Size / 2;

	/// <summary>
	/// Gets the ship-relative location of this part component.
	/// Sprites and other effects may be positioned relative to this location.
	/// </summary>
	public Halfling.Geometry.Vector2 ShipLocation => Part.TransformPointFromRules(RulesLocation);

	/// <summary>
	/// Gets the world-relative location of this part component.
	/// Sprites and other effects may be positioned relative to this location.
	/// </summary>
	public Halfling.Geometry.Vector2 WorldLocation => Ship.TransformPointToWorld(ShipLocation);

	/// <summary>
	/// Gets the world-relative deterministic location of this part component.
	/// </summary>
	public Halfling.Geometry.Vector2 DetWorldLocation => Ship.DetTransformPointToWorld(ShipLocation);

	/// <summary>
	/// Gets the rules-relative rotation of this part component.
	/// Sprites and other effects may be positioned relative to this rotation.
	/// </summary>
	public virtual Direction RulesRotation => Direction.Zero;

	/// <summary>
	/// Gets the ship-relative direction that this component is pointing.
	/// Sprites and other effects may be positioned relative to this direction.
	/// </summary>
	public Direction ShipDirection => Part.TransformDirectionFromRules(RulesRotation);

	/// <summary>
	/// Gets the ship-relative angular offset of this component.
	/// Sprites and other effects may be positioned relative to this angle.
	/// </summary>
	public Angle ShipAngle => Part.TransformAngleFromRules(RulesRotation);

	/// <summary>
	/// Gets the world-relative direction that this component is pointing.
	/// Sprites and other effects may be positioned relative to this direction.
	/// </summary>
	public Direction WorldDirection => Ship.TransformRotationToWorld(ShipDirection);

	/// <summary>
	/// Gets the deterministic world-relative direction that this component is pointing.
	/// </summary>
	public Direction DetWorldDirection => Ship.DetTransformRotationToWorld(ShipDirection);

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public virtual bool HasSaveState => false;

	/// <summary>
	/// Gets the roof opacity that should be passed via the effect's parameters, or null if it shouldn't be passed.
	/// </summary>
	float? IEffectAnchor.RoofOpacity => Ship.Renderer.RoofOpacity;

	/// <summary>
	/// Gets the intensity dampen factor that should be passed via the effect's parameters.
	/// </summary>
	float IEffectAnchor.IntensityDampenFactor => Ship.Renderer.IntensityDampenFactor;

	/// <summary>
	/// Initializes a new part component.
	/// </summary>
	protected PartComponent(PartComponentRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public virtual void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Compares this PartComponent to the specified PartComponent for the purposes of consistent ordering when transmitting state.
	/// </summary>
	public int CompareTo(PartComponent? pc)
	{
		if (pc == null)
		{
			return 1;
		}
		int ret = Part.Location.CompareTo(pc.Part.Location);
		if (ret == 0)
		{
			return Rules.ID.CompareTo(pc.Rules.ID);
		}
		return ret;
	}

	/// <summary>
	/// Returns all of the jobs controlled by this PartComponent.
	/// The order of the returned jobs is NOT deterministic!
	/// </summary>
	public virtual IEnumerable<Job> GetJobs()
	{
		return Enumerable.Empty<Job>();
	}

	/// <summary>
	/// Returns the string representation of this PartComponent.
	/// </summary>
	public override string ToString()
	{
		return $"{{{GetType().Name}, \"{Rules.ID}\", {Part}}}";
	}

	/// <summary>
	/// Returns any additional information to display next to this component's name in the part debugger.
	/// </summary>
	public virtual string GetDebuggerInlineInfo()
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (this is IComponentTriggerProvider trigger)
			{
				_AppendComma();
				PartDebugger.GetInlineTriggerInfo(sb, trigger);
			}
			if (this is IResourceStorage storage)
			{
				_AppendComma();
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(16, 2, stringBuilder);
				handler.AppendLiteral("<white>");
				handler.AppendFormatted(storage.Resources);
				handler.AppendLiteral("/");
				handler.AppendFormatted(storage.MaxResources);
				handler.AppendLiteral("</white>");
				stringBuilder2.Append(ref handler);
			}
			if (this is IPartComponentMode mode)
			{
				_AppendComma();
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder3 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(19, 1, stringBuilder);
				handler.AppendLiteral("<yellow>[");
				handler.AppendFormatted(mode.Mode);
				handler.AppendLiteral("]</yellow>");
				stringBuilder3.Append(ref handler);
			}
			if (this is IPartComponentToggle toggle)
			{
				_AppendComma();
				PartDebugger.GetInlineToggleInfo(sb, toggle.IsToggleOn, toggle.IsToggleOnAnticipated);
			}
			if (this is IPartComponentValue value)
			{
				_AppendComma();
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder4 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(13, 1, stringBuilder);
				handler.AppendLiteral("<cyan>");
				handler.AppendFormatted(value.Value, "0.00#");
				handler.AppendLiteral("</cyan>");
				stringBuilder4.Append(ref handler);
			}
			return sb.ToString();
		}
		void _AppendComma()
		{
			if (sb.Length > 0)
			{
				sb.Append(", ");
			}
		}
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public virtual void DoExpandedDebugGui(QuickGui gui)
	{
		gui.Label("No additional info.");
	}

	void Part.IPartComponentMethods.SetAttachedPart(Part? part)
	{
		Part = part;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	void Part.IPartComponentMethods.OnAddedToPart(Part part)
	{
		OnAddedToPart(part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	void Part.IPartComponentMethods.OnRemovedFromPart(Part part)
	{
		OnRemovedFromPart(part);
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	void Part.IPartComponentMethods.OnPartAttaching(Ship ship)
	{
		OnPartAttaching(ship);
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	void Part.IPartComponentMethods.OnPartAttached()
	{
		OnPartAttached();
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	void Part.IPartComponentMethods.OnPartDetaching()
	{
		OnPartDetaching();
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	void Part.IPartComponentMethods.OnPartDetached(Ship ship)
	{
		OnPartDetached(ship);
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
	Halfling.Geometry.Vector2 IEffectAnchor.GetWorldLocation(Halfling.Geometry.Vector2 locOffset)
	{
		return Ship.TransformPointToWorld(ShipLocation + locOffset.RotateAroundOrigin(ShipDirection));
	}

	/// <summary>
	/// Returns the world-relative rotation at which effects with the specified offset should appear.
	/// </summary>
	Direction IEffectAnchor.GetWorldRotation(Angle rotOffset)
	{
		return Ship.TransformRotationToWorld(ShipDirection + rotOffset);
	}

	/// <summary>
	/// Returns the world-relative linear velocity of this object at the specified world-relative point.
	/// </summary>
	Halfling.Geometry.Vector2 IEffectAnchor.GetLinearVelocityFromWorldPoint(Halfling.Geometry.Vector2 worldPoint)
	{
		Halfling.Geometry.Vector2 localPoint = Ship.TransformPointFromWorld(worldPoint);
		return Ship.Physics.Body?.GetLinearVelocityFromLocalPoint(localPoint) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected virtual void OnAddedToPart(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart(Part part)
	{
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected virtual void OnPartAttaching(Ship ship)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected virtual void OnPartAttached()
	{
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected virtual void OnPartDetaching()
	{
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected virtual void OnPartDetached(Ship ship)
	{
	}

	/// <summary>
	/// Plays a one-shot media effect at this component's current location.
	/// </summary>
	protected void PlayOneShotMediaEffects(MultiMediaEffectRules? mediaEffects, float intensity = 1f, bool anchored = false, bool parentToShip = false, Halfling.Geometry.Vector2 locOffset = default(Halfling.Geometry.Vector2), Angle rotOffset = default(Angle), Halfling.Geometry.Vector2? sourceLoc = null, bool checkInView = true)
	{
		if (mediaEffects == null || !Part.IsActive || !Ship.IsActive || !Ship.IsWithinSightOfLocalPlayer || (checkInView && !Ship.IsInView))
		{
			return;
		}
		SimRoot sim = Sim;
		if (sim.IsDoingParallelUpdate || SerialState.CurrentOperation != null)
		{
			Halfling.Geometry.Vector2 loc = (parentToShip ? (ShipLocation + locOffset) : Ship.TransformPointToWorld(ShipLocation + locOffset));
			Direction rot = (parentToShip ? (ShipDirection + rotOffset) : Ship.TransformRotationToWorld(ShipDirection + rotOffset));
			Halfling.Geometry.Vector2 frameOfReference = (parentToShip ? Halfling.Geometry.Vector2.Zero : ((Halfling.Geometry.Vector2)Ship.Physics.Body.GetLinearVelocityFromWorldPoint(loc)));
			float intensityDampenFactor = Ship.Renderer.IntensityDampenFactor;
			Part part = Part;
			Ship ship = Ship;
			sim.EnqueueNonDeterministic(() =>
			{
				MultiMediaEffectNode multiMediaEffectNode = (parentToShip ? MultiMediaEffectNode.Alloc(mediaEffects, ship, loc, rot) : MultiMediaEffectNode.Alloc(mediaEffects, sim, loc, rot, ship.WorldUniformScale));
				multiMediaEffectNode.Parameters.AddBuffs(part.Buffs);
				multiMediaEffectNode.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
				multiMediaEffectNode.Parameters.Intensity = (anchored ? (intensity * intensityDampenFactor) : intensity);
				multiMediaEffectNode.Parameters.FrameOfReference = frameOfReference;
				multiMediaEffectNode.Parameters.WorldVelocity = frameOfReference;
				multiMediaEffectNode.Parameters.SourceShip = ship;
				multiMediaEffectNode.Parameters.SourceLocation = sourceLoc;
				multiMediaEffectNode.Parameters.HitShip = ship;
				multiMediaEffectNode.Parameters.HitPart = part;
				if (anchored)
				{
					multiMediaEffectNode.SetAnchor(this, locOffset, rotOffset, null, null, !parentToShip, !parentToShip);
				}
				multiMediaEffectNode.PlayOneShot();
			});
		}
		else
		{
			Halfling.Geometry.Vector2 loc2 = (parentToShip ? (ShipLocation + locOffset) : Ship.TransformPointToWorld(ShipLocation + locOffset));
			Direction rot2 = (parentToShip ? (ShipDirection + rotOffset) : Ship.TransformRotationToWorld(ShipDirection + rotOffset));
			Halfling.Geometry.Vector2 frameOfReference2 = (parentToShip ? Halfling.Geometry.Vector2.Zero : ((Halfling.Geometry.Vector2)Ship.Physics.Body.GetLinearVelocityFromWorldPoint(loc2)));
			Part part2 = Part;
			Ship ship2 = Ship;
			MultiMediaEffectNode effectNode = (parentToShip ? MultiMediaEffectNode.Alloc(mediaEffects, ship2, loc2, rot2) : MultiMediaEffectNode.Alloc(mediaEffects, sim, loc2, rot2, ship2.WorldUniformScale));
			effectNode.Parameters.AddBuffs(part2.Buffs);
			effectNode.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
			effectNode.Parameters.Intensity = (anchored ? (intensity * Ship.Renderer.IntensityDampenFactor) : intensity);
			effectNode.Parameters.FrameOfReference = frameOfReference2;
			effectNode.Parameters.WorldVelocity = frameOfReference2;
			effectNode.Parameters.SourceShip = ship2;
			effectNode.Parameters.SourceLocation = sourceLoc;
			effectNode.Parameters.HitShip = ship2;
			effectNode.Parameters.HitPart = part2;
			if (anchored)
			{
				effectNode.SetAnchor(this, locOffset, rotOffset, null, null, !parentToShip, !parentToShip);
			}
			effectNode.PlayOneShot();
		}
	}

	/// <summary>
	/// Performs a one-shot hit effect at this component's current location.
	/// </summary>
	protected void DoHitEffects(MultiHitEffectRules? hitEffects, float scale = 1f, Halfling.Geometry.Vector2 locOffset = default(Halfling.Geometry.Vector2), Angle rotOffset = default(Angle))
	{
		if (hitEffects == null || !Part.IsActive || !Ship.IsActive)
		{
			return;
		}
		Halfling.Geometry.Vector2 shipLoc = ShipLocation;
		Halfling.Geometry.Vector2 worldLoc = Ship.DetTransformPointToWorld(shipLoc + locOffset);
		using HitEffectParams parameters = HitEffectParams.Alloc(Sim, worldLoc, Part.Buffs);
		parameters.HitShip = Ship;
		parameters.HitPart = Part;
		parameters.SourceShip = Ship;
		parameters.SourcePlayerIndex = Ship.Metadata.PlayerIndex;
		parameters.SourcePart = Part;
		parameters.SourceShipRelativePoint = shipLoc;
		parameters.CurrentActionSourcePlayer = Sim.CurrentActionSourcePlayer ?? new ActionSourcePlayer(Ship.Metadata.PlayerIndex, Sim.LogicalTime);
		parameters.EffectScale = scale;
		parameters.FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(worldLoc);
		parameters.WorldDirection = Ship.DetTransformRotationToWorld(ShipDirection);
		if (parameters.CurrentActionSourcePlayer != null && !parameters.CurrentActionSourcePlayer.IsForgivable && parameters.CurrentActionSourcePlayer.PlayerId != Ship.Metadata.PlayerIndex)
		{
			parameters.CurrentActionSourcePlayer.IsForgivable = Sim.Mode.AreEnemies(parameters.CurrentActionSourcePlayer.PlayerId, Ship.Metadata.PlayerIndex);
		}
		Sim.EnqueueDeterministic(Ship.UniqueID, hitEffects, parameters);
	}

	/// <summary>
	/// Returns true if the current call stack is part of a game load operation.
	/// </summary>
	protected static bool IsLoading()
	{
		return SerialState.CurrentOperation != null;
	}

	/// <summary>
	/// Gets a hash of the specified rules-relative cell mixed with the ship's unique ID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected int GetRulesCellHash(int rulesX, int rulesY)
	{
		return GetRulesCellHash(new IntVector2(rulesX, rulesY));
	}

	/// <summary>
	/// Gets a hash of the specified rules-relative cell mixed with the ship's unique ID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected int GetRulesCellHash(IntVector2 rulesCell)
	{
		IntVector2 shipCell = Part.Rules.GetShipRelativeCell(rulesCell, Part.Location, Part.Rotation, Part.FlipX);
		return GetShipCellHash(shipCell);
	}

	/// <summary>
	/// Gets a hash of the specified ship-relative cell mixed with the ship's unique ID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected int GetShipCellHash(int shipX, int shipY)
	{
		return GetShipCellHash(new IntVector2(shipX, shipY));
	}

	/// <summary>
	/// Gets a hash of the specified ship-relative cell mixed with the ship's unique ID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	protected int GetShipCellHash(IntVector2 shipCell)
	{
		return HashCode.Combine(shipCell.X, shipCell.Y);
	}
}

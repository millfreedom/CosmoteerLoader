using System;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Nebulas;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Resources;

/// <summary>
/// A single "nugget" of resource floating in space that can be picked up by crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class Nugget : SimObject, SimNuggetManager.INuggetMembers, IGenericSerializable, IResourceSource, IDeletableSimObject, ITransformableSimObject, ISelectableSimObject, IGameObjectToolTip, ITarget, SimNebulasManager.INuggetMembers, SimNuggetManager.INuggetDotInfo
{
	/// <summary>
	/// Contains members of SimNuggetManager that should only be called by Nugget.
	/// </summary>
	public interface ISimNuggetManagerMembers
	{
		/// <summary>
		/// Will be called when a nugget becomes static.
		/// </summary>
		void ConvertToStatic(Nugget nugget);

		/// <summary>
		/// Will be called when a nugget becomes dynamic.
		/// </summary>
		void ConvertToDynamic(Nugget nugget);

		/// <summary>
		/// Will be called when the specified nugget's quantity has changed.
		/// </summary>
		void OnQuantityChanged(Nugget nugget);

		/// <summary>
		/// Will be called when the specified nugget's visual location has changed.
		/// </summary>
		void OnVisualLocationChanged(Nugget nugget, Vector2 oldLoc, Vector2 newLoc, int? oldHidden, int? newHidden);

		/// <summary>
		/// Will be called when the specified nugget's deterministic location has changed.
		/// </summary>
		void OnDetLocationChanged(Nugget nugget);
	}

	/// <summary>
	/// Contains members of SimStasisManager that should only be called by Nugget.
	/// </summary>
	public interface ISimStasisManagerMembers
	{
		/// <summary>
		/// Will be called when the specified nugget is about to be moved to a new location.
		/// </summary>
		void OnNuggetMoving(Nugget n, Vector2 oldLoc, Vector2 newLoc);
	}

	private Vector2 _prevDetWorldLoc;

	/// <summary>
	/// Gets the global nugget rules.
	/// </summary>
	public NuggetRules Rules => GameApp.Rules.Nuggets;

	/// <summary>
	/// Gets the type of resource contained in this nugget.
	/// </summary>
	public ID<ResourceRules> ResourceType { get; }

	/// <summary>
	/// Gets the rules for the type of resource contained in this nugget.
	/// </summary>
	public ResourceRules ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Gets or sets the number of resources contained in this nugget.
	/// </summary>
	public int Quantity
	{
		get;
		set
		{
			if (value <= 0)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			value = Mathx.Min(value, ResourceTypeRules.MaxPerNugget);
			if (value != field)
			{
				field = value;
				((ISimNuggetManagerMembers)(Sim?.Nuggets))?.OnQuantityChanged(this);
			}
		}
	}

	/// <summary>
	/// Gets or sets the deterministic world-relative location of this resource nugget.
	/// </summary>
	public Vector2 DetWorldLocation
	{
		get;
		set
		{
			((ISimStasisManagerMembers)(Sim?.Stasis))?.OnNuggetMoving(this, field, value);
			field = value;
			((ISimNuggetManagerMembers)(Sim?.Nuggets))?.OnDetLocationChanged(this);
		}
	}

	/// <summary>
	/// Gets or sets the current linear velocity of this nugget.
	/// </summary>
	public Vector2 LinearVelocity
	{
		get;
		set
		{
			if (value.Equals(in field))
			{
				return;
			}
			bool wasStatic = IsStatic;
			field = value;
			bool isStatic = IsStatic;
			if (Sim != null)
			{
				if (wasStatic && !isStatic)
				{
					((ISimNuggetManagerMembers)Sim.Nuggets).ConvertToDynamic(this);
				}
				else if (!wasStatic & isStatic)
				{
					((ISimNuggetManagerMembers)Sim.Nuggets).ConvertToStatic(this);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the current angular velocity of this nugget.
	/// </summary>
	public Angle AngularVelocity
	{
		get;
		set
		{
			if (value.Equals(field))
			{
				return;
			}
			bool wasStatic = IsStatic;
			field = value;
			bool isStatic = IsStatic;
			if (Sim != null)
			{
				if (wasStatic && !isStatic)
				{
					((ISimNuggetManagerMembers)Sim.Nuggets).ConvertToDynamic(this);
				}
				else if (!wasStatic & isStatic)
				{
					((ISimNuggetManagerMembers)Sim.Nuggets).ConvertToStatic(this);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the flags indicating the current state of this nugget.
	/// </summary>
	public NuggetFlags Flags { get; set; }

	/// <summary>
	/// Gets the visual world-relative selection circle for this nugget.
	/// </summary>
	public Circle WorldSelectionCircle => new Circle(WorldLocation, Rules.SelectionRadius * Sim.Camera.WorldUniformScale);

	/// <summary>
	/// Gets whether this nugget is currently within sight of the local player's ships.
	/// </summary>
	public bool IsWithinSightOfLocalPlayer => IsWithinSightOfTeam(Game.LocalPlayerState.Team);

	/// <summary>
	/// Gets whether this nugget is non-moving and thus doesn't need to be updated.
	/// </summary>
	public bool IsStatic
	{
		get
		{
			if (LinearVelocity == Vector2.Zero)
			{
				return AngularVelocity == Angle.Zero;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this nugget is inside a nebula that hides it to outside observers not with the same index.
	/// </summary>
	public int? IsHiddenToSight
	{
		get;
		private set
		{
			if (value != field)
			{
				int? prevHidden = field;
				field = value;
				((ISimNuggetManagerMembers)Sim.Nuggets).OnVisualLocationChanged(this, Location, Location, prevHidden, value);
			}
		}
	}

	/// <summary>
	/// Gets or sets whether this nugget is inside a nebula that hides it to outside observers not within the same index.
	/// </summary>
	int? SimNebulasManager.INuggetMembers.IsHiddenToSight
	{
		get
		{
			return IsHiddenToSight;
		}
		set
		{
			IsHiddenToSight = value;
		}
	}

	Vector2 SimNuggetManager.INuggetDotInfo.Location
	{
		get
		{
			return Location;
		}
		set
		{
			Location = value;
		}
	}

	/// <summary>
	/// Gets or sets the index of this nugget within the dot batch
	/// </summary>
	int SimNuggetManager.INuggetDotInfo.DotBatchIndex
	{
		get;
		set
		{
			field = value;
		}
	} = -1;

	/// <summary>
	/// Gets or sets if this nugget has been scanned, and therefor would have its dot revealed
	/// </summary>
	[field: Serialize(Optional = true, Alias = "IsScanned")]
	[field: PortableHash]
	bool SimNuggetManager.INuggetDotInfo.IsScanned
	{
		get;
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// Gets or sets the rarity of this nugget within its dot render batch.
	/// </summary>
	ID<ResourceRarity> SimNuggetManager.INuggetDotInfo.ResourceRarity => GameApp.Rules.GetResourceRules(ResourceType).Rarity;

	/// <summary>
	/// Gets or sets the index of this nugget within the master list of all nuggets.
	/// </summary>
	int SimNuggetManager.INuggetMembers.Index
	{
		get;
		set
		{
			field = value;
		}
	} = -1;

	/// <summary>
	/// Gets or sets the index of this nugget within its render batch.
	/// </summary>
	int SimNuggetManager.INuggetMembers.BatchIndex
	{
		get;
		set
		{
			field = value;
		}
	} = -1;

	/// <summary>
	/// Gets the amount of resources currently available for pickup.
	/// </summary>
	int IResourceSource.Resources => Quantity;

	/// <summary>
	/// Gets the priority at which resources are supplied by this source.
	/// Resources can only be supplied from this source to a resource sink of greater priority.
	/// </summary>
	int IResourceSource.SortPriority => -65536;

	/// <summary>
	/// Gets the world-relative visual center of this source.
	/// </summary>
	Vector2 IResourceSource.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets whether crew can pickup resources from this source from the outside of its ship.
	/// </summary>
	bool IResourceSource.AllowExternalPickup => true;

	/// <summary>
	/// Gets the world-relative selection rectangle that should be rendered when this object is selected.
	/// </summary>
	RotRect ISelectableSimObject.SelectionRect => WorldSelectionCircle.BoundingRect.RotateAroundCenter(Rotation);

	/// <summary>
	/// Gets the world-relative center of this object.
	/// </summary>
	Vector2 ITransformableSimObject.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets the world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.WorldScale => WorldUniformScale;

	/// <summary>
	/// Gets whether this object can be scaled.
	/// </summary>
	bool ITransformableSimObject.CanScale => false;

	/// <summary>
	/// Gets the text to display on the tool-tip.
	/// </summary>
	ITextProvider IGameObjectToolTip.ToolTipText
	{
		get
		{
			ResourceRules rr = ResourceTypeRules;
			string valueText = rr.GetTooltipValueText(Sim);
			return Strings.KeyStringFmt("ResourcesBox/TypeTipFmt", (Quantity > 1) ? (rr.PluralNameKey ?? rr.NameKey) : rr.NameKey, rr.DescriptionKey, valueText);
		}
	}

	/// <summary>
	/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
	/// </summary>
	RotRect IGameObjectToolTip.WorldRect => WorldSelectionCircle.BoundingRect;

	/// <summary>
	/// Gets whether this game object should display a tool-tip.
	/// </summary>
	bool IGameObjectToolTip.IsValid => Game != null;

	/// <summary>
	/// Gets the target's deterministic world-relative center.
	/// </summary>
	Vector2 ITarget.DetWorldCenter => DetWorldLocation;

	/// <summary>
	/// Gets the target's visually-interpolated world-relative center.
	/// </summary>
	Vector2 ITarget.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets the target's deterministic world-relative rotation.
	/// </summary>
	Direction ITarget.DetWorldRotation => Direction.Zero;

	/// <summary>
	/// Gets the target's world-relative velocity.
	/// </summary>
	Vector2 ITarget.WorldVelocity => LinearVelocity;

	/// <summary>
	/// Gets the target's current world-relative acceleration.
	/// </summary>
	Vector2 ITarget.WorldAcceleration => Vector2.Zero;

	/// <summary>
	/// Gets the target's current world-relative angular acceleration.
	/// </summary>
	Angle ITarget.AngularAcceleration => Angle.Zero;

	/// <summary>
	/// Gets the target's world-relative center of mass.
	/// </summary>
	Vector2 ITarget.WorldCenterOfMass => DetWorldLocation;

	/// <summary>
	/// Gets the linear drag acting on the target.
	/// </summary>
	ILinearDragSolver? ITarget.LinearDragSolver => new ViscousLinearDragSolver(Rules.LinearDamping);

	/// <summary>
	/// Gets the angular drag acting on the target.
	/// </summary>
	IAngularDragSolver ITarget.AngularDragSolver => new ViscousAngularDragSolver(Rules.AngularDamping);

	/// <summary>
	/// Gets the ship of which this target is a a subset. This can be null.
	/// </summary>
	Ship? ITarget.Ship => null;

	/// <summary>
	/// Creates a new resource nugget with the specified type and amount of resources.
	/// </summary>
	public Nugget(ID<ResourceRules> resourceType, int quantity, Vector2 worldLoc, Direction worldRot, NuggetFlags flags = NuggetFlags.None, Vector2 linearVelocity = default(Vector2), Angle angularVelocity = default(Angle), ObjectID id = default(ObjectID), bool isScanned = false)
		: base(id)
	{
		ResourceType = resourceType;
		Quantity = quantity;
		Location = worldLoc;
		DetWorldLocation = worldLoc;
		_prevDetWorldLoc = worldLoc;
		Rotation = worldRot;
		LinearVelocity = linearVelocity;
		AngularVelocity = angularVelocity;
		Flags = flags;
		((SimNuggetManager.INuggetDotInfo)this).IsScanned = isScanned;
	}

	/// <summary>
	/// Reads a new Nugget from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected Nugget(GenericSerialReader reader)
		: this(reader.ReadFromPath<ID<ResourceRules>>("ResourceType"), reader.ReadFromPath<int>("Quantity"), reader.ReadFromPath<Vector2>("Location"), reader.ReadFromPath<Direction>("Rotation"), reader.ReadOptionalFromPath("Flags", NuggetFlags.None), reader.ReadOptionalFromPath("LinearVelocity", Vector2.Zero), reader.ReadOptionalFromPath("AngularVelocity", Angle.Zero), reader.ReadOptionalFromPath<ObjectID>("UniqueID", default), reader.ReadOptionalFromPath("IsScanned", defaultValue: false))
	{
	}

	/// <summary>
	/// Generates the integrity hash for this resource nugget.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		ResourceType.GetIntegrityHash(iHash);
		Quantity.GetIntegrityHash(iHash);
		DetWorldLocation.GetIntegrityHash(iHash);
		LinearVelocity.GetIntegrityHash(iHash);
		AngularVelocity.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("ResourceType", ResourceType);
		writer.WriteToPath("Quantity", Quantity);
		writer.WriteToPath("Location", DetWorldLocation);
		writer.WriteToPath("Rotation", Rotation);
		writer.WriteToPath("Flags", Flags);
		writer.WriteToPath("LinearVelocity", LinearVelocity);
		writer.WriteToPath("AngularVelocity", AngularVelocity);
		writer.WriteToPath("UniqueID", UniqueID);
		writer.WriteToPath("IsScanned", ((SimNuggetManager.INuggetDotInfo)this).IsScanned);
	}

	/// <summary>
	/// Returns whether this nugget is within sight of any of the specified team's ships.
	/// </summary>
	public bool IsWithinSightOfTeam(int team)
	{
		if (team == -5)
		{
			return true;
		}
		return Sim.Ships.TeamSightCirclesContains(team, DetWorldLocation, deterministic: true, IsHiddenToSight);
	}

	/// <summary>
	/// Attempts to remove the specified number of resources from this source.
	/// </summary>
	/// <returns>The actual number of resources removed.</returns>
	public int SubtractResources(int amount)
	{
		amount = Mathx.Min(Quantity, amount);
		int newQuantity = Quantity - amount;
		if (newQuantity <= 0)
		{
			Sim.Nuggets.RemoveNugget(this);
		}
		else
		{
			Quantity = newQuantity;
		}
		return amount;
	}

	/// <summary>
	/// Returns the string representation of this Nugget.
	/// </summary>
	public override string ToString()
	{
		return $"{{Nugget {ResourceType} x{Quantity} at {DetWorldLocation}}}";
	}

	/// <summary>
	/// Initialises the specified nugget quad for rendering this nugget.
	/// </summary>
	public void InitializeQuad(SimRoot sim, out CrewQuadCombined quad)
	{
		AtlasSprite sprite = ResourceTypeRules.GetAtlasSprite(Quantity);
		Vector3 lightNormal = sim.Rendering.GetLightNormal(Location, useStandardLightHeight: true);
		lightNormal.XY = lightNormal.XY.RotateAroundOrigin(0f - (float)(sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.Camera.Node : sim.Camera).WorldRotation);
		quad = new CrewQuadCombined(Location, Rotation, Vector2.Zero, 0f, 0f, lightNormal, sprite, -sprite.Offset);
	}

	/// <summary>
	/// Updates this nugget at a variable rate.
	/// </summary>
	void SimNuggetManager.INuggetMembers.UpdateDynamic(float t, float dt)
	{
		Vector2 oldLoc = Location;
		Location = Vector2.Lerp(in _prevDetWorldLoc, DetWorldLocation, t);
		Rotation += (float)AngularVelocity * dt;
		((ISimNuggetManagerMembers)Sim.Nuggets).OnVisualLocationChanged(this, oldLoc, Location, IsHiddenToSight, IsHiddenToSight);
	}

	/// <summary>
	/// Updates this nugget at a fixed rate.
	/// </summary>
	void SimNuggetManager.INuggetMembers.FixedUpdateDynamic(float dt)
	{
		_prevDetWorldLoc = DetWorldLocation;
		DetWorldLocation += LinearVelocity * dt;
		LinearVelocity -= LinearVelocity * Rules.LinearDamping * dt;
		if (LinearVelocity.LengthSquared < 0.01f.Squared())
		{
			LinearVelocity = Vector2.Zero;
		}
		AngularVelocity = (float)AngularVelocity - (float)AngularVelocity * Rules.AngularDamping * dt;
		if (Mathx.Abs(AngularVelocity) < 0.01f)
		{
			AngularVelocity = Angle.Zero;
		}
	}

	/// <summary>
	/// Attempts to give resources to the specified crew.
	/// </summary>
	/// <returns>The amount of resources that were given.</returns>
	int IResourceSource.GiveResources(CrewSoul crew, float dt, int maxToGive, bool playSound)
	{
		int amount = Mathx.Min(Quantity, maxToGive);
		if (amount <= 0)
		{
			return 0;
		}
		if (playSound)
		{
			MultiMediaEffectRules effect = ResourceTypeRules.NuggetPickupMediaEffects;
			if (effect != null)
			{
				MultiMediaEffectNode effectNode = MultiMediaEffectNode.Alloc(effect, Sim, WorldLocation, WorldRotation);
				effectNode.Parameters.FrameOfReference = LinearVelocity;
				effectNode.PlayOneShot();
			}
		}
		crew.CarriedResource = crew.CarriedResource.AddOrReplace(amount, ResourceType);
		int newQuantity = Quantity - amount;
		if (newQuantity <= 0)
		{
			Sim.Nuggets.RemoveNugget(this);
		}
		else
		{
			Quantity = newQuantity;
		}
		return amount;
	}

	/// <summary>
	/// Returns the destination to which crew should go to pick up resources from this source.
	/// </summary>
	Destination IResourceSource.GetPickUpDestination()
	{
		return new Destination(this);
	}

	/// <summary>
	/// Returns the location from which to start searching outward for crew.
	/// </summary>
	Destination IResourceSource.GetCrewSearchOrigin()
	{
		return new Destination(this);
	}

	/// <summary>
	/// Returns whether the specified sink can be reached by crew from this source.
	/// </summary>
	bool IResourceSource.IsSinkReachable(IResourceSink sink, bool allowDifferentShips, bool allowAirlockTraversal)
	{
		if (!allowDifferentShips)
		{
			return false;
		}
		if (sink.Ship != null)
		{
			Vector2 nuggetLoc = DetWorldLocation;
			Circle sinkShipCircle = sink.Ship.DetWorldBoundingCircle;
			sinkShipCircle.Radius += GameApp.Rules.Crew.LoseHomeShipWarningDistance;
			if (!sinkShipCircle.Contains(in nuggetLoc))
			{
				return false;
			}
			if (sink.Part != null && !sink.AllowExternalDelivery)
			{
				IntVector2? shipCell = sink.GetDeliveryDestination(null, new Destination(this)).ShipCell;
				if (shipCell.HasValue)
				{
					IntVector2 cell = shipCell.GetValueOrDefault();
					if (!Airlock.HasContiguousWith(sink.Part, cell))
					{
						return false;
					}
				}
				else if (!Airlock.HasContiguousWith(sink.Part))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the visual location of this source in the specified ship's coordinate space.
	/// </summary>
	Vector2 IResourceSource.GetVisualLocationOnShip(Ship ship)
	{
		return ship.TransformPointFromWorld(WorldLocation);
	}

	/// <summary>
	/// Returns whether this object intersects with the specified world-relative RotRect.
	/// </summary>
	bool ISelectableSimObject.IntersectsWith(RotRect rr)
	{
		return WorldSelectionCircle.IntersectsWith(in rr);
	}

	/// <summary>
	/// Causes this object to remove itself from the game simulation.
	/// </summary>
	void IDeletableSimObject.DeleteSelf()
	{
		Sim.Nuggets.RemoveNugget(this);
	}

	/// <summary>
	/// Attempts to set this object's local center, rotation, and scale. Use GetLocalTransform() to convert world coordinates to local coordinates.
	/// </summary>
	/// <returns>Whether the transform was successful.</returns>
	bool ITransformableSimObject.SetLocalTransform(Vector2 localCenter, Direction localRot, float localScale)
	{
		Vector2 oldLoc = Location;
		Location = localCenter;
		DetWorldLocation = localCenter;
		_prevDetWorldLoc = localCenter;
		Rotation = localRot;
		((ISimNuggetManagerMembers)Sim.Nuggets).OnVisualLocationChanged(this, oldLoc, Location, IsHiddenToSight, IsHiddenToSight);
		return true;
	}

	/// <summary>
	/// Draws a "ghost" of this object at the specified location and rotation.
	/// </summary>
	void ITransformableSimObject.DrawGhost(Vector2 worldCenter, Direction worldRot, float worldScale, Color color)
	{
		InitializeQuad(Sim, out var quad);
		Vector3 center = new Vector3(in worldCenter, worldRot);
		quad.V1.Center = center;
		quad.V2.Center = center;
		quad.V3.Center = center;
		quad.V4.Center = center;
		App.Graphics.SetToMaterial(GameApp.Rules.Crew.SpaceCrewAtlasMaterial);
		GraphicsManager graphics = App.Graphics;
		graphics.Color *= new Color(1f, 1f, 1f, 0.5f);
		App.Graphics.Draw(in quad);
	}

	/// <summary>
	/// Returns whether this target exists in the specified simulation.
	/// </summary>
	bool ITarget.ExistsInSim(SimRoot? sim, bool allowNullSim)
	{
		if (sim == null && !allowNullSim)
		{
			return false;
		}
		return Sim == sim;
	}

	/// <summary>
	/// Returns whether this target can be attacked by the specified ship.
	/// </summary>
	/// <param name="allowSelfTarget">If true, the ship can target itself if the game mode allows ships to target same-player ships.</param>
	bool ITarget.CanBeAttackedBy(Ship ship, bool allowSelfTarget)
	{
		return true;
	}

	/// <summary>
	/// Returns whether this target is enemies with the specified ship.
	/// </summary>
	bool ITarget.IsEnemiesWith(Ship ship)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this target is within radar range of any of the specified team's ships.
	/// </summary>
	bool ITarget.IsWithinRadarOfTeam(int team)
	{
		return IsWithinSightOfTeam(team);
	}
}

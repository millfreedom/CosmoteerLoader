using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Crew;

/// <summary>
/// Tracks information that's common to a crew regardless of what form it's taking.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[TrackMultipleReferences]
internal class CrewSoul : IGenericSerializable, IFocusTarget, IResourceSource, ShipCrewManager.ICrewSoulMembers, SimCrewManager.ICrewSoulMembers, CrewSource.ICrewSoulMembers, Job.ICrewSoulMembers
{
	/// <summary>
	/// Exposes members common to all crew form implementations.
	/// </summary>
	[SerialBaseType]
	public interface ICrewForm : IFocusTarget
	{
		/// <summary>
		/// Gets the SimRoot containing this crew.
		/// </summary>
		SimRoot? Sim { get; }

		/// <summary>
		/// Gets the parent node of this crew.
		/// </summary>
		SceneNode? Parent { get; }

		/// <summary>
		/// Gets the world-relative visual location of this crew.
		/// </summary>
		Vector2 WorldVisualLocation { get; }

		/// <summary>
		/// Gets the world-relative visual rotation of this crew.
		/// </summary>
		Direction WorldVisualRotation { get; }

		/// <summary>
		/// Gets the deterministic world-relative location of this crew.
		/// </summary>
		Vector2 DetWorldLocation { get; }

		/// <summary>
		/// Gets the deterministic world-relative rotation of this crew.
		/// </summary>
		Direction DetWorldRotation { get; }

		/// <summary>
		/// Gets the world-relative velocity of this crew.
		/// </summary>
		new Vector2 WorldVelocity { get; }

		/// <summary>
		/// Gets the ObjectID that should be used for enqueuing deterministic callbacks for this crew.
		/// </summary>
		ObjectID EnqueueDeterministicID { get; }

		/// <summary>
		/// Gets the random number generator that can be used from the crew's current thread.
		/// </summary>
		FastRand Rand { get; }

		/// <summary>
		/// Removes this crew from the game.
		/// </summary>
		void Remove();

		/// <summary>
		/// Returns the visual location of this crew in the specified ship's frame of reference.
		/// </summary>
		Vector2 GetVisualLocationOnShip(Ship ship);

		/// <summary>
		/// Returns the visual rotation of this crew in the specified ship's frame of reference.
		/// </summary>
		Direction GetVisualRotationOnShip(Ship ship);

		/// <summary>
		/// Outputs the quad information for this crew.
		/// </summary>
		void GetQuad(out CrewQuadCombined quad);

		/// <summary>
		/// Should be called when something external has changed such that this crew needs to refresh its graphics.
		/// </summary>
		void OnGraphicsRefreshNeeded();

		/// <summary>
		/// Will be called when the CrewSoul's destination has changed.
		/// </summary>
		void OnDestinationChanged();
	}

	private static readonly ConditionalWeakTable<CrewSoul, CrewSoul> s_favorites = new ConditionalWeakTable<CrewSoul, CrewSoul>();

	private static readonly ConditionalWeakTable<CrewSoul, Wrapper<Time>> s_nextHomeSearchTimes = new ConditionalWeakTable<CrewSoul, Wrapper<Time>>();

	private DistanceWarningIndicatorSource? _distWarning;

	/// <summary>
	/// Gets the SimRoot containing this crew's current form, or null if it has no form or its form is not contained in a SimRoot.
	/// </summary>
	public SimRoot? Sim => Form?.Sim;

	/// <summary>
	/// Gets the GameRoot containing this crew's current form, or null if it has no form or its form is not contained in a GameRoot.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Gets the ObjectID that uniquely identifies this crew within the game simulation.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID UniqueID { get; private set; }

	/// <summary>
	/// Gets or sets the ObjectID that uniquely identifies this crew within the game simulation.
	/// </summary>
	ObjectID SimCrewManager.ICrewSoulMembers.UniqueID
	{
		get
		{
			return UniqueID;
		}
		set
		{
			UniqueID = value;
		}
	}

	/// <summary>
	/// Gets or sets the name of this crew.
	/// </summary>
	public string Name { get; set; }

	/// <summary>
	/// Gets or sets the seed used to generate the crew's appearance.
	/// </summary>
	public uint AppearanceSeed
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Form?.OnGraphicsRefreshNeeded();
			}
		}
	}

	/// <summary>
	/// Gets the seed used to pick the crew's body type.
	/// </summary>
	public uint BodyTypeSeed
	{
		get
		{
			return AppearanceSeed & 0xFF;
		}
		set
		{
			AppearanceSeed = (value & 0xFF) | (AppearanceSeed & 0xFFFFFF00u);
		}
	}

	/// <summary>
	/// Gets the index into the body type array for this crew.
	/// </summary>
	public uint BodyTypeIndex
	{
		get
		{
			return BodyTypeSeed % (uint)Rules.BodyTypes.Length;
		}
		set
		{
			BodyTypeSeed = value;
		}
	}

	/// <summary>
	/// Gets the index into the suit type array for this crew.
	/// </summary>
	public uint SuitTypeIndex => BodyTypeSeed % (uint)Rules.SuitTypes.Length;

	/// <summary>
	/// Gets the seed used to pick the crew's skin color.
	/// </summary>
	public uint SkinColorSeed
	{
		get
		{
			return (AppearanceSeed >> 8) & 0xFF;
		}
		set
		{
			AppearanceSeed = ((value & 0xFF) << 8) | (AppearanceSeed & 0xFFFF00FFu);
		}
	}

	/// <summary>
	/// Gets the index into the skin color array for this crew.
	/// </summary>
	public uint SkinColorIndex
	{
		get
		{
			return SkinColorSeed % (uint)Rules.BodyTypes[BodyTypeIndex].SkinColors.Length;
		}
		set
		{
			SkinColorSeed = value;
		}
	}

	/// <summary>
	/// Gets the seed used to pick the crew's hair color.
	/// </summary>
	public uint HairColorSeed
	{
		get
		{
			return (AppearanceSeed >> 16) & 0xFF;
		}
		set
		{
			AppearanceSeed = ((value & 0xFF) << 16) | (AppearanceSeed & 0xFF00FFFFu);
		}
	}

	/// <summary>
	/// Gets the index into the hair color array for this crew.
	/// </summary>
	public uint HairColorIndex
	{
		get
		{
			return HairColorSeed % (uint)Rules.BodyTypes[BodyTypeIndex].HairColors.Length;
		}
		set
		{
			HairColorSeed = value;
		}
	}

	/// <summary>
	/// Gets or sets whether this crew is a "favorite".
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsFavorite
	{
		get
		{
			CrewSoul value;
			return s_favorites.TryGetValue(this, out value);
		}
		set
		{
			if (value)
			{
				s_favorites.AddOrUpdate(this, this);
			}
			else
			{
				s_favorites.Remove(this);
			}
		}
	}

	/// <summary>
	/// Gets the rules for the crew.
	/// </summary>
	public CrewRules Rules => GameApp.Rules.Crew;

	/// <summary>
	/// Gets or sets the current form object for this crew.
	/// </summary>
	[Serialize]
	public ICrewForm? Form
	{
		get;
		set
		{
			if (value != null)
			{
				field = value;
			}
			else
			{
				field = null;
			}
		}
	}

	/// <summary>
	/// Gets the current ShipCrew form for this crew, or null if it is not in ShipCrew form.
	/// </summary>
	public ShipCrew? ShipCrew => Form as ShipCrew;

	/// <summary>
	/// Gets the current SpaceCrew form of this crew, or null if it is not in SpaceCrew form.
	/// </summary>
	public SpaceCrew? SpaceCrew => Form as SpaceCrew;

	/// <summary>
	/// Gets the ship on which this crew is currently present, or null if they are not on a ship.
	/// </summary>
	public Ship? CurrentShip => ShipCrew?.Ship;

	/// <summary>
	/// Gets whether this crew is currently on a ship.
	/// </summary>
	[MemberNotNullWhen(true, "ShipCrew")]
	[MemberNotNullWhen(false, "SpaceCrew")]
	public bool IsOnShip
	{
		[MemberNotNullWhen(true, "ShipCrew")]
		[MemberNotNullWhen(false, "SpaceCrew")]
		get
		{
			return Form is ShipCrew;
		}
	}

	/// <summary>
	/// Gets or sets the ship that is this crew's home and assigns it jobs.
	/// </summary>
	public Ship? HomeShip
	{
		get;
		private set
		{
			if (value != field)
			{
				if (value != null && value.Metadata.PlayerIndex != -3)
				{
					PlayerIndex = value.Metadata.PlayerIndex;
				}
				else if (field != null && field.Metadata.PlayerIndex != -3)
				{
					PlayerIndex = field.Metadata.PlayerIndex;
				}
				field = value;
				Form?.OnGraphicsRefreshNeeded();
			}
		}
	}

	/// <summary>
	/// Gets the ship that is this crew's home and assigns it jobs.
	/// </summary>
	Ship? ShipCrewManager.ICrewSoulMembers.HomeShip
	{
		get
		{
			return HomeShip;
		}
		set
		{
			HomeShip = value;
		}
	}

	/// <summary>
	/// Gets whether this crew is currently on board its home ship.
	/// </summary>
	[MemberNotNullWhen(true, "ShipCrew")]
	public bool IsOnHomeShip
	{
		[MemberNotNullWhen(true, "ShipCrew")]
		get
		{
			return ShipCrew?.IsOnHomeShip ?? false;
		}
	}

	/// <summary>
	/// Gets or sets the allegiance of this crew, which should be the same as the allegiance of its current or most-recent non-junk home ship.
	/// </summary>
	[Serialize(Optional = true)]
	public int PlayerIndex { get; set; }

	/// <summary>
	/// Gets or sets the location of this crew's CrewSource component on its home ship.
	/// There may not actually be a part or CrewSource component at that location.
	/// </summary>
	[Serialize(Optional = true)]
	public IntVector2 CrewSourceLoc { get; private set; } = new IntVector2(int.MinValue, int.MinValue);

	/// <summary>
	/// Sets this crew's current crew source location.
	/// </summary>
	IntVector2 CrewSource.ICrewSoulMembers.CrewSourceLoc
	{
		set
		{
			CrewSourceLoc = value;
		}
	}

	/// <summary>
	/// Gets the CrewSource component to which this crew is assigned, or null if it is not
	/// actively assigned to an existing CrewSource component.
	/// </summary>
	public CrewSource? CrewSource { get; private set; }

	/// <summary>
	/// Sets this crew's current CrewSource.
	/// </summary>
	CrewSource? CrewSource.ICrewSoulMembers.CrewSource
	{
		set
		{
			CrewSource = value;
		}
	}

	/// <summary>
	/// Gets or sets the ID of this crew's role. If the ID doesn't match an actual role, the first (default) role will be used.
	/// </summary>
	public int RoleID
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Form?.OnGraphicsRefreshNeeded();
			}
		}
	}

	/// <summary>
	/// Gets the role currently assigned to this crew, or null if this crew doesn't have a home ship.
	/// </summary>
	public Role? Role
	{
		get
		{
			Role role = HomeShip?.Roles.GetRoleByID(RoleID);
			if (role == null)
			{
				Ship? homeShip = HomeShip;
				if (homeShip == null)
				{
					return null;
				}
				role = homeShip.Roles.DefaultRole;
			}
			return role;
		}
	}

	/// <summary>
	/// Gets the color of this crew's shirt.
	/// </summary>
	public Color ShirtColor
	{
		get
		{
			Color? color = Role?.Color.Displayed;
			if (color.HasValue)
			{
				return field = color.GetValueOrDefault();
			}
			return field;
		}
	}

	/// <summary>
	/// Gets the job that this crew is working,
	/// or null if he is not working a job.
	/// </summary>
	public Job? Job { get; private set; }

	/// <summary>
	/// Gets or sets the current destination of this crew.
	/// </summary>
	public Destination Destination
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				Form?.OnDestinationChanged();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount and type of resources being carried by this crew.
	/// The value may only be changed by the crew's owner.
	/// </summary>
	[Serialize(Optional = true)]
	public CarriedResource CarriedResource
	{
		get;
		set
		{
			if (value.Quantity > 0)
			{
				ResourceRules resourceRules = value.Type.GetResourceRules();
				value.Quantity = Mathx.Clamp(value.Quantity, 0, resourceRules.MaxPerNugget);
			}
			if (value != field)
			{
				if (field.Quantity > 0)
				{
					ShipCrew?.Ship?.Resources.UpdateCarriedResourceTotal(field.Type, -field.Quantity, Job);
				}
				field = value;
				if (field.Quantity > 0)
				{
					ShipCrew?.Ship?.Resources.UpdateCarriedResourceTotal(field.Type, field.Quantity, Job);
				}
				Form?.OnGraphicsRefreshNeeded();
			}
		}
	}

	/// <summary>
	/// Gets whether this crew is controlled by the local player.
	/// </summary>
	public bool IsLocalPlayerCrew
	{
		get
		{
			if (Game.LocalPlayerIndex != -4)
			{
				return Game.LocalPlayerIndex == PlayerIndex;
			}
			return true;
		}
	}

	/// <summary>
	/// Returns the current distance to this crew's home ship, or NaN if it has no home ship.
	/// </summary>
	public float DistanceToHomeShip
	{
		get
		{
			if (HomeShip == null)
			{
				return float.NaN;
			}
			ICrewForm form = Form;
			if (!(form is SpaceCrew { DetWorldLocation: var detWorldLocation }))
			{
				if (form is ShipCrew shipCrew)
				{
					if (shipCrew.Ship == HomeShip)
					{
						return 0f;
					}
					return shipCrew.Ship.DetWorldBoundingCircle.DistanceTo(HomeShip.DetWorldBoundingCircle);
				}
				throw new ArgumentOutOfRangeException("Form");
			}
			return detWorldLocation.DistanceTo(HomeShip.DetWorldBoundingCircle);
		}
	}

	/// <summary>
	/// Gets whether this crew is currently at the "warning" distance from its home ship. (Will be false if it doesn't have a home ship.)
	/// </summary>
	public bool HasDistanceWarning => DistanceToHomeShip > Rules.LoseHomeShipWarningDistance;

	/// <summary>
	/// Gets whether this crew is currently selected by the player in the crew editor.
	/// </summary>
	public bool IsSelectedInCrewToolbox
	{
		get
		{
			if (Game?.Gui.GetSelectionState() is SelectCrewState scs)
			{
				return scs.SelectedCrew.Contains(this);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the type of resource supplied by this source.
	/// This is expected to not change during the lifetime of this source.
	/// </summary>
	ID<ResourceRules> IResourceSource.ResourceType => CarriedResource.Type;

	/// <summary>
	/// Gets the rules for the type of resource supplied by this source.
	/// </summary>
	ResourceRules? IResourceSource.ResourceTypeRules => CarriedResource.TypeRules;

	/// <summary>
	/// Gets the amount of resources currently available for pickup.
	/// </summary>
	int IResourceSource.Resources => CarriedResource.Quantity;

	/// <summary>
	/// Gets the priority at which resources are supplied by this source.
	/// Resources can only be supplied from this source to a resource sink of greater priority.
	/// </summary>
	int IResourceSource.SortPriority => int.MinValue;

	/// <summary>
	/// Gets the ship that owns this source, or null if it is not owned by a source.
	/// </summary>
	Ship? IResourceSource.Ship => ShipCrew?.Ship;

	/// <summary>
	/// Gets the part that owns this source, or null if it is not owned by a source.
	/// </summary>
	Part? IResourceSource.Part => ShipCrew?.CurrentPart;

	/// <summary>
	/// Gets the ship-relative visual center of this source.
	/// </summary>
	Vector2 IResourceSource.Center => (ShipCrew ?? throw new NotSupportedException()).VisualLocation;

	/// <summary>
	/// Gets the world-relative visual center of this source.
	/// </summary>
	Vector2 IResourceSource.WorldCenter => Form.WorldVisualLocation;

	/// <summary>
	/// Gets whether crew can pickup resources from this source from the outside of its ship.
	/// </summary>
	bool IResourceSource.AllowExternalPickup => true;

	/// <summary>
	/// Gets whether pickups from this source should be included in the ship-wide resource deltas.
	/// </summary>
	bool IResourceSource.IncludeInShipDeltas => false;

	/// <summary>
	/// Gets the world-relative location of this object.
	/// </summary>
	Vector2 IFocusTarget.WorldCenter => Form.WorldCenter;

	/// <summary>
	/// Gets the world-relative velocity of this object.
	/// </summary>
	Vector2 IFocusTarget.WorldVelocity => Form.WorldVelocity;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFocusTarget.IsSignificant => Form.IsSignificant;

	/// <summary>
	/// Invoked when this source's part is added to a contiguous path set.
	/// </summary>
	event Action<ContiguousPathSet, IntRect> IResourceSource.AddedToContiguousPathSet
	{
		add
		{
			throw new NotSupportedException();
		}
		remove
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Invoked when this source's part is removed from a contiguous path set.
	/// </summary>
	event Action<ContiguousPathSet, IntRect> IResourceSource.RemovedFromContiguousPathSet
	{
		add
		{
			throw new NotSupportedException();
		}
		remove
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Creates a new CrewSoul.
	/// </summary>
	public CrewSoul(string? name, uint appearanceSeed, int roleID = 0, int playerIndex = -1)
	{
		ShirtColor = Color.White;
		uint appearanceSeed2 = appearanceSeed;
		CrewSoul crewSoul = this;
		AppearanceSeed = appearanceSeed2;
		Name = name ?? _GenerateName();
		RoleID = roleID;
		PlayerIndex = playerIndex;
		string _GenerateName()
		{
			using TempFastRand rand = TempFastRand.Alloc(appearanceSeed2);
			return Rules.NameGenerator.GenerateName(rand, 30);
		}
	}

	/// <summary>
	/// Reads a new CrewSoul from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected CrewSoul(GenericSerialReader reader)
		: this(reader.ReadOptionalFromPath<string>("Name", null), reader.ReadOptionalFromPath("AppearanceSeed", 0u), reader.ReadOptionalFromPath("RoleID", 0))
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		using SerialState ss = SerialState.BeginOperation();
		ss.TrackObject(reader.SourceKey, this, reader.CreateTrackingContext());
		ss.SetCustomObject(this);
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Generates the integrity hash for this crew.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		UniqueID.GetIntegrityHash(iHash);
		(HomeShip?.UniqueID ?? default(ObjectID)).GetIntegrityHash(iHash);
		CrewSourceLoc.GetIntegrityHash(iHash);
		Job job = Job;
		if (job != null && !job.IsNonActive)
		{
			Job.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		Destination.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Name", Name);
		writer.WriteToPath("AppearanceSeed", AppearanceSeed);
		writer.WriteToPath("RoleID", RoleID);
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Resets the position of this crew back to its CrewSource.
	/// </summary>
	/// <returns>Whether the crew had a source to reset to.</returns>
	public bool ResetToSource()
	{
		CrewSource source = CrewSource;
		if (source == null)
		{
			return false;
		}
		Job?.UnassignCrew(this);
		ResetCarriedResources();
		Vector2 loc = source.GetIdleLocation();
		if (!IsOnShip)
		{
			Form?.Remove();
			Form = null;
			Form = new ShipCrew(this, loc, Direction.Zero);
			source.Ship.Crew.AddCrew(ShipCrew);
		}
		else if (ShipCrew.Ship != source.Ship)
		{
			ShipCrew.Ship.Crew.RemoveCrew(ShipCrew, unregisterWithSim: false);
			ShipCrew.SetLocation(loc, lerpFromPrevious: false, queueGeometryRefresh: false, clearPath: false);
			source.Ship.Crew.AddCrew(ShipCrew, registerWithSim: false);
		}
		else
		{
			ShipCrew.SetLocation(loc, lerpFromPrevious: false, queueGeometryRefresh: true, clearPath: true);
		}
		return true;
	}

	/// <summary>
	/// Deletes this crew from the game.
	/// </summary>
	/// <param name="killed">If true, the count of killed crew will be incremented by one.</param>
	public void Delete(bool killed)
	{
		Form?.Remove();
		Form = null;
		HomeShip?.Crew.UnassignCrew(this, killed);
		Job?.UnassignCrew(this);
	}

	/// <summary>
	/// Immediately kills this crew. The crew must be locally owned.
	/// </summary>
	public void Kill(DeathCause cause)
	{
		MultiMediaEffectRules effect;
		SceneNode parent;
		float scale;
		switch (cause)
		{
		case DeathCause.LostInSpace:
			effect = Rules.LostInSpaceDeathMediaEffects;
			parent = Sim;
			scale = Form.Parent.WorldUniformScale;
			break;
		case DeathCause.Fire:
			effect = Rules.FireDeathMediaEffects;
			parent = Form.Parent;
			scale = 1f;
			break;
		default:
			throw new ArgumentOutOfRangeException("cause", cause, null);
		}
		if (effect != null)
		{
			Vector2 loc = parent.TransformPointFromWorld(Form.WorldVisualLocation);
			Direction rot = parent.TransformRotationFromWorld(Form.WorldVisualRotation);
			MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(effect, parent, loc, rot, scale);
			if (parent == Sim)
			{
				fx.Parameters.FrameOfReference = Form.WorldVelocity;
			}
			if (IsOnShip)
			{
				fx.Parameters.HitShip = CurrentShip;
				fx.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
			}
			using (DataStack.PushStackFrame(this))
			{
				fx.PlayOneShot();
			}
		}
		if (CarriedResource.Quantity > 0)
		{
			RotRect worldRect = new RotRect(Form.DetWorldLocation, in Vector2.Zero, Direction.Zero);
			bool isPlayer = Game?.Mode.IsHumanPlayerIndex(PlayerIndex) ?? false;
			Sim.Nuggets.DropNuggets(CarriedResource.Type, CarriedResource.Quantity, worldRect, NuggetDropSource.Crew, 0f, destroyed: false, isPlayer, null, Form.WorldVelocity);
		}
		SimRoot sim = Sim;
		Vector2 worldLoc = Form.DetWorldLocation;
		Ship onShip = ShipCrew?.Ship;
		Ship homeShip = HomeShip;
		sim.Crew.OnCrewKilled(this, cause);
		Delete(killed: true);
		sim.Mode.OnCrewKilled(this, worldLoc, onShip, homeShip);
	}

	/// <summary>
	/// Refreshes this crew's CrewSource depending on whether it is reachable by this crew.
	/// </summary>
	public void RefreshSource(bool allowNoPath = false)
	{
		if (CrewSource != null && (CrewSource.Part == null || !CrewSource.Part.ExistsInSim(Sim) || CrewSource.Ship != CurrentShip))
		{
			CrewSource.UnassignCrew(this);
		}
		if (CrewSource != null || HomeShip == null)
		{
			return;
		}
		Part part = HomeShip.Parts[CrewSourceLoc];
		if (_AssignToPart(part) || (IsOnHomeShip && _AssignToPart(ShipCrew.CurrentPart)))
		{
			return;
		}
		foreach (CrewSource source in from cs in Cosmoteer.Ships.Parts.Crew.CrewSource.GetAllOnShip(HomeShip)
			orderby cs.Role.AssignmentPriority descending
			select cs)
		{
			if (source.RemainingCapacity > 0 && (allowNoPath || HasPathTo(source)))
			{
				source.AssignCrew(this);
				break;
			}
		}
		bool _AssignToPart(Part? part2)
		{
			if (part2 == null || part2.Rules.CrewCapacity == 0)
			{
				return false;
			}
			CrewSource source2 = Cosmoteer.Ships.Parts.Crew.CrewSource.GetOnPart(part2);
			if (source2 == null || source2.RemainingCapacity <= 0 || !HasPathTo(source2))
			{
				return false;
			}
			source2.AssignCrew(this);
			return true;
		}
	}

	/// <summary>
	/// Returns whether there is a path from this CrewSoul to the specified CrewSource.
	/// </summary>
	public bool HasPathTo(CrewSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		Part sourcePart = source.Part;
		if (sourcePart == null)
		{
			return false;
		}
		ICrewForm form = Form;
		if (!(form is SpaceCrew))
		{
			if (form is ShipCrew sc)
			{
				return sc.CurrentPart.HasPathTo(sc.CurrentCell, sourcePart, allowAirlockTraversal: true);
			}
			throw new ArgumentOutOfRangeException("Form");
		}
		return Airlock.HasContiguousWith(sourcePart);
	}

	/// <summary>
	/// Returns the string representation of this crew.
	/// </summary>
	public override string ToString()
	{
		return $"{{CrewSoul {UniqueID}}}";
	}

	/// <summary>
	/// Returns all of the "favorite" crew in existence.
	/// </summary>
	public static IEnumerable<CrewSoul> GetFavorites()
	{
		foreach (KeyValuePair<CrewSoul, CrewSoul> item in (IEnumerable<KeyValuePair<CrewSoul, CrewSoul>>)s_favorites)
		{
			item.Deconstruct(out var key, out var _);
			yield return key;
		}
	}

	/// <summary>
	/// Returns all of the "favorite" crew that are assigned to the specified ship (or null for homeless favorites).
	/// </summary>
	public static IEnumerable<CrewSoul> GetFavorites(Ship ship)
	{
		foreach (var (c, _) in (IEnumerable<KeyValuePair<CrewSoul, CrewSoul>>)s_favorites)
		{
			if (c.HomeShip == ship)
			{
				yield return c;
			}
		}
	}

	/// <summary>
	/// Creates an appearance seed from the specified body type, skin color, and hair color indexes.
	/// </summary>
	public static uint CreateAppearanceSeed(uint bodyTypeSeed, uint skinColorSeed, uint hairColorSeed)
	{
		return (bodyTypeSeed & 0xFF) | ((skinColorSeed & 0xFF) << 8) | ((hairColorSeed & 0xFF) << 16);
	}

	/// <summary>
	/// Returns the destination to which crew should go to pick up resources from this source.
	/// </summary>
	Destination IResourceSource.GetPickUpDestination()
	{
		SpaceCrew spaceCrew = SpaceCrew;
		if (spaceCrew != null)
		{
			return new Destination(spaceCrew.DetWorldLocation);
		}
		ShipCrew shipCrew = ShipCrew;
		if (shipCrew != null)
		{
			return new Destination(shipCrew.CurrentPart, shipCrew.Location);
		}
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the location from which to start searching outward for crew.
	/// </summary>
	Destination IResourceSource.GetCrewSearchOrigin()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Attempts to give resources to the specified crew.
	/// </summary>
	/// <returns>The amount of resources that were given.</returns>
	int IResourceSource.GiveResources(CrewSoul crew, float dt, int maxToGive, bool playSound)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Attempts to remove the specified number of resources from this source.
	/// </summary>
	/// <returns>The actual number of resources removed.</returns>
	int IResourceSource.SubtractResources(int amount)
	{
		int removed = Mathx.Min(amount, CarriedResource.Quantity);
		try
		{
			CarriedResource = CarriedResource.SubtractQuantity(amount);
			return removed;
		}
		catch
		{
			Logger.Log($"Amount subtracted: {amount}");
			Logger.Log($"Amount carried: {CarriedResource.Quantity}");
			throw;
		}
	}

	/// <summary>
	/// Returns whether this source is within sight of any of the specified team's ships.
	/// </summary>
	bool IResourceSource.IsWithinSightOfTeam(int team)
	{
		return ShipCrew?.Ship.IsWithinSightOfTeam(team) ?? SpaceCrew?.IsWithinSightOfTeam(team) ?? false;
	}

	/// <summary>
	/// Called synchronously to update this crew's job.
	/// </summary>
	void ShipCrewManager.ICrewSoulMembers.UpdateJob(Rand rand)
	{
		UpdateJob(rand);
	}

	/// <summary>
	/// Called synchronously to update this crew's job.
	/// </summary>
	void SimCrewManager.ICrewSoulMembers.UpdateJob(Rand rand)
	{
		UpdateJob(rand);
	}

	/// <summary>
	/// Called when this crew is registered with the game simulation.
	/// </summary>
	void SimCrewManager.ICrewSoulMembers.OnRegistered(SimRoot sim)
	{
		if (_distWarning != null)
		{
			sim.Components.Add(_distWarning);
		}
	}

	/// <summary>
	/// Called when this crew is unregistered from the game simulation.
	/// </summary>
	void SimCrewManager.ICrewSoulMembers.OnUnregistered(SimRoot sim)
	{
		if (_distWarning != null)
		{
			sim.Components.Remove(_distWarning);
		}
	}

	/// <summary>
	/// Returns whether this object currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		return Form?.ExistsInScene(scene) ?? false;
	}

	/// <summary>
	/// Should be called ONLY BY A JOB when this crew is assigned to that Job.
	/// </summary>
	void Job.ICrewSoulMembers.OnAssignedToJob(Job job)
	{
		if (CarriedResource.Quantity > 0)
		{
			ShipCrew?.Ship?.Resources.UpdateCarriedResourceTotal(CarriedResource.Type, -CarriedResource.Quantity, null);
		}
		Job = job;
		if (CarriedResource.Quantity > 0)
		{
			ShipCrew?.Ship?.Resources.UpdateCarriedResourceTotal(CarriedResource.Type, CarriedResource.Quantity, job);
		}
	}

	/// <summary>
	/// Should be called ONLY BY A JOB when this crew is unassigned from its Job.
	/// </summary>
	void Job.ICrewSoulMembers.OnUnassignedFromJob()
	{
		bool discardCarried = false;
		if (CarriedResource.Quantity > 0)
		{
			ShipCrew?.Ship?.Resources.UpdateCarriedResourceTotal(CarriedResource.Type, -CarriedResource.Quantity, Job);
			if (Job.Ship != null && Job.Ship != HomeShip)
			{
				discardCarried = true;
			}
		}
		Job = null;
		Destination = default;
		if (CarriedResource.Quantity > 0)
		{
			ShipCrew?.Ship?.Resources.UpdateCarriedResourceTotal(CarriedResource.Type, CarriedResource.Quantity, null);
			if (discardCarried)
			{
				Sim?.EnqueueDeterministic(UniqueID, _DiscardCarried);
			}
		}
		void _DiscardCarried()
		{
			if (Job == null && Sim != null)
			{
				DiscardCarriedResources();
			}
		}
	}

	/// <summary>
	/// Called synchronously to update this crew's job.
	/// </summary>
	private void UpdateJob(Rand rand)
	{
		bool hasDistanceWarning = false;
		Wrapper<Time> nextSearchTime;
		if (HomeShip != null)
		{
			if (HomeShip.Metadata.PlayerIndex != -3)
			{
				PlayerIndex = HomeShip.Metadata.PlayerIndex;
			}
			if (CurrentShip != HomeShip)
			{
				if (Form.DetWorldLocation.DistanceTo(HomeShip.DetWorldBoundingCircle) > Rules.LoseHomeShipDistance)
				{
					Ship oldHomeShip = HomeShip;
					HomeShip.Crew.UnassignCrew(this, killed: true);
					Sim.Crew.OnCrewAbandoned(this, oldHomeShip);
				}
				else
				{
					hasDistanceWarning = HasDistanceWarning;
				}
			}
		}
		else if (!s_nextHomeSearchTimes.TryGetValue(this, out nextSearchTime) || Sim.LogicalTime >= nextSearchTime)
		{
			FindNewHomeShip();
			Time t = Sim.LogicalTime + rand.Time(Rules.NewHomeSearchInterval);
			if (nextSearchTime == null)
			{
				nextSearchTime = new Wrapper<Time>(t);
				s_nextHomeSearchTimes.Add(this, nextSearchTime);
			}
			else
			{
				nextSearchTime.Value = t;
			}
		}
		if (hasDistanceWarning)
		{
			if (_distWarning == null)
			{
				_CreateDistWarning();
			}
		}
		else if (_distWarning != null)
		{
			_DestroyDistWarning();
		}
		if (Destination.Type != DestinationType.Part && !(Job is RefillO2Job) && Sim.Crew.RefillO2Job.IsValidFor(this))
		{
			if (CarriedResource.Quantity > 0 && Job is ResourceTransferJob rtj && rtj.ResourceType == CarriedResource.Type && rtj.Sink.Ship != null)
			{
				if (rtj.Source != this && rtj.TradeType == TradeType.None)
				{
					Job?.UnassignCrew(this);
					HomeShip?.Resources.CarriedResourceTransfer(this, rtj.Sink, CarriedResource.Quantity);
				}
			}
			else
			{
				Job?.UnassignCrew(this);
				Sim.Crew.RefillO2Job.AssignCrew(this);
			}
		}
		else
		{
			Job job = Job;
			bool flag = ((job == null || job is IdleJob) ? true : false);
			if (flag && CarriedResource.Quantity > 0)
			{
				Sim.EnqueueDeterministic(UniqueID, ReturnCarriedResources);
			}
			else if (Job == null)
			{
				if (HomeShip != null)
				{
					HomeShip.Jobs.IdleJob.AssignCrew(this);
				}
				else
				{
					Sim.Crew.HomelessJob.AssignCrew(this);
				}
			}
		}
		if (Job != null)
		{
			if (!Job.ExistsInSim(Sim) || !Job.IsValidFor(this))
			{
				Job.UnassignCrew(this);
			}
			else if (Destination.HasDestination)
			{
				Destination newDest = Destination;
				Job.UpdateDestinationOf(this, ref newDest);
				Destination = newDest;
			}
			else
			{
				Destination = Job.GetDestination(this);
			}
		}
		void _CreateDistWarning()
		{
			DistanceWarningIndicatorSource distWarning = (_distWarning = new DistanceWarningIndicatorSource(this));
			Sim.EnqueueNonDeterministic(() =>
			{
				Sim.Components.Add(distWarning);
			});
			if (Game != null && Sim.Crew.LocalPlayerCrewWithWarningIndicator.Count < 1 && HomeShip != null && HomeShip.IsLocalPlayerShip)
			{
				Sim.Crew.LocalPlayerCrewWithWarningIndicator.Add(this);
				App.Audio.Play(Game.Gui.Rules.CrewDistanceWarningSound, AudioGroups.Interface);
			}
		}
		void _DestroyDistWarning()
		{
			DistanceWarningIndicatorSource distWarning = _distWarning;
			_distWarning = null;
			Sim.EnqueueNonDeterministic(() =>
			{
				Sim.Components.Remove(distWarning);
			});
			Sim.Crew.LocalPlayerCrewWithWarningIndicator.Remove(this);
		}
	}

	/// <summary>
	/// Attempts to find a new ship to call home.
	/// </summary>
	private void FindNewHomeShip()
	{
		Vector2 ourLoc = Form.DetWorldLocation;
		Circle search = new Circle(in ourLoc, Rules.NewHomeSearchDistance);
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		Sim.Ships.DetFindIntersectingWith(search, ships, approximate: true, false);
		Ship closest = null;
		float closestDist = float.PositiveInfinity;
		foreach (Ship ship in ships)
		{
			if (ship.Metadata.PlayerIndex == PlayerIndex && ship.Crew.RemainingCrewCapacity > 0)
			{
				float dist = ourLoc.DistanceSquaredTo(ship.DetWorldBoundingCircle);
				if (dist < closestDist)
				{
					closest = ship;
					closestDist = dist;
				}
			}
		}
		closest?.Crew.AssignCrew(this);
	}

	/// <summary>
	/// Resets any resources carried by this crew back to a viable storage. If no storage can be found for them, the resources are lost forever.
	/// </summary>
	private void ResetCarriedResources()
	{
		if (CarriedResource.Quantity == 0)
		{
			return;
		}
		if (CarriedResource.TypeRules.ReturnToStorage)
		{
			Ship ship = HomeShip;
			if (ship != null)
			{
				int amountRemaining = CarriedResource.Quantity;
				while (amountRemaining > 0)
				{
					bool externalDelivery = CurrentShip != ship;
					IResourceSink sink = ship.Resources.GetBestReceivingSink(CarriedResource.Type, amountRemaining, MPValueType.Confirmed, out var capacity, includeAnticipatedDeliveries: true, externalDelivery);
					if (sink == null)
					{
						break;
					}
					int amount = Mathx.Min(amountRemaining, capacity);
					sink.ReceiveResources(CarriedResource.Type, amount, isCrewDelivery: true, sticky: false);
					amountRemaining -= amount;
				}
			}
		}
		CarriedResource = CarriedResource.None;
	}

	/// <summary>
	/// If possible, returns any resourced carried by this crew back to a storage.
	/// If that's not possible, the resources will be thrown out an airlock or dropped into space.
	/// If there are no available airlocks and the crew is not in space, the resources will simply be deleted.
	/// </summary>
	private void ReturnCarriedResources()
	{
		if (CarriedResource.Quantity == 0)
		{
			return;
		}
		if (!CarriedResource.TypeRules.ReturnToStorage)
		{
			CarriedResource = default;
			return;
		}
		Ship ship = HomeShip ?? CurrentShip;
		if (ship != null)
		{
			IResourceSink sink = ship.Resources.GetBestReceivingSink(this, CarriedResource.Quantity, MPValueType.Confirmed, out var capacity, allowDifferentShips: true, allowAirlockTraversal: false, excludeDeconstructionQueued: false, ignoreAllowManualReceiveToggles: false);
			if (sink != null)
			{
				int amount = Mathx.Min(CarriedResource.Quantity, capacity);
				Job?.UnassignCrew(this);
				ship.Resources.CarriedResourceTransfer(this, sink, amount);
				return;
			}
		}
		DiscardCarriedResources();
	}

	/// <summary>
	/// Discards any carried resources by dropping them in space or throwing them out an airlock.
	/// If there are no available airlocks and the crew is not in space, the resources will simply be deleted.
	/// </summary>
	private void DiscardCarriedResources()
	{
		if (CarriedResource.Quantity == 0)
		{
			return;
		}
		if (!CarriedResource.TypeRules.ReturnToStorage)
		{
			CarriedResource = default;
			return;
		}
		SpaceCrew spaceCrew = SpaceCrew;
		if (spaceCrew != null)
		{
			ID<ResourceRules> type = CarriedResource.Type;
			int quantity = CarriedResource.Quantity;
			Vector2 detWorldLocation = spaceCrew.DetWorldLocation;
			Direction detWorldRotation = spaceCrew.DetWorldRotation;
			Ship? homeShip = HomeShip;
			Nugget n = new Nugget(type, quantity, detWorldLocation, detWorldRotation, (homeShip != null && homeShip.IsHumanPlayerShip) ? NuggetFlags.BelongsToPlayer : NuggetFlags.None, spaceCrew.Physics.Body.LinearVelocity);
			Sim.Nuggets.AddNugget(n);
			CarriedResource = default;
			HomeShip?.OptionalConstructionManager?.RegisterDeconstructionNugget(n);
			return;
		}
		Ship curShip = CurrentShip;
		if (curShip != null)
		{
			ShipCrew shipCrew = ShipCrew;
			Airlock a = Airlock.GetNearestContiguousWith(shipCrew.Ship, shipCrew.CurrentCell);
			if (a != null)
			{
				Job?.UnassignCrew(this);
				curShip.Resources.CarriedResourceTransfer(this, a, CarriedResource.Quantity);
			}
			else if (Sim.Mode.AllowDeleteCarriedResource(this))
			{
				CarriedResource = default;
			}
			else if (Job != curShip.Jobs.IdleJob)
			{
				Job?.UnassignCrew(this);
				curShip.Jobs.IdleJob.AssignCrew(this);
			}
		}
		else
		{
			CarriedResource = default;
		}
	}
}

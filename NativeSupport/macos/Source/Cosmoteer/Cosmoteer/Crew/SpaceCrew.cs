using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Nebulas;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Scene2D.Physics;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Crew;

/// <summary>
/// Represents a single crew flying in space (not on a ship).
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType]
internal class SpaceCrew : SimObject, CrewSoul.ICrewForm, IFocusTarget, SimCrewManager.ISpaceCrewMembers, IGenericSerializable, IDeletableSimObject, ITransformableSimObject, ISelectableSimObject, IConfigurableSimObject, ITarget, SimNebulasManager.ISpaceCrewMembers
{
	/// <summary>
	/// Compares crew update times.
	/// </summary>
	public class UpdateTimeComparer : IComparer<SpaceCrew>
	{
		public static readonly UpdateTimeComparer Instance = new UpdateTimeComparer();

		private UpdateTimeComparer()
		{
		}

		public int Compare(SpaceCrew? x, SpaceCrew? y)
		{
			int ret = x.NextUpdateAt.CompareTo(y.NextUpdateAt);
			if (ret == 0)
			{
				return x.Soul.UniqueID.CompareTo(y.Soul.UniqueID);
			}
			return ret;
		}
	}

	/// <summary>
	/// Culls SpaceCrew for rendering, queuing the crew with the SimCrewManager if it should be rendered.
	/// </summary>
	private class SpaceCrewCuller : SceneComponent
	{
		/// <summary>
		/// Creates a new SpaceCrewCuller.
		/// </summary>
		public SpaceCrewCuller()
		{
			RenderBucket = 3170;
			RenderLayer = 6;
		}

		/// <summary>
		/// Called when this SceneComponent has been activated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentActivated()
		{
			Node.LocalTransformChanged += OnTransformChanged;
		}

		/// <summary>
		/// Called when this SceneComponent has been deactivated.
		/// This method will be called before events are fired.
		/// </summary>
		protected override void OnComponentDeactivated()
		{
			Node.LocalTransformChanged -= OnTransformChanged;
		}

		/// <summary>
		/// Called when the transform of the attached node has changed.
		/// </summary>
		private void OnTransformChanged(object? sender, EventArgs e)
		{
			SetNeedsReBound();
		}

		/// <summary>
		/// Returns the world-relative bounding rect containing the renderable portions of this component.
		/// Returns null if this component should not be rendered.
		/// </summary>
		protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			return Rect.CenteredOn(Node.Location, new Halfling.Geometry.Vector2(1.44f, 1.44f));
		}

		/// <summary>
		/// Draws this component onto the screen. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
		/// </summary>
		protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
		{
			SpaceCrew sc = (SpaceCrew)Node;
			if (sc.IsWithinSightOfLocalPlayer)
			{
				((ISimCrewManagerMembers)((SimRoot)RootNode).Crew).QueueRender(sc);
			}
		}
	}

	/// <summary>
	/// Contains members of SimCrewManager that should only be called by SpaceCrew.
	/// </summary>
	public interface ISimCrewManagerMembers
	{
		/// <summary>
		/// Queues the specified SpaceCrew to be rendered this frame.
		/// </summary>
		void QueueRender(SpaceCrew sc);
	}

	/// <summary>
	/// Stores information about a single salvage beam.
	/// </summary>
	private class BeamInfo
	{
		public readonly MultiMediaEffectNode BeamEffect;

		public MultiMediaEffectNode? HitEffect;

		public readonly Time StartTime;

		public BeamInfo(MultiMediaEffectNode beamEffect)
		{
			BeamEffect = beamEffect;
			StartTime = App.Clock.Time;
		}
	}

	private readonly List<MultiMediaEffectNode> _jets = new List<MultiMediaEffectNode>();

	private readonly List<BeamInfo> _salvageBeams = new List<BeamInfo>();

	private int _salvageBeamsTick = int.MinValue;

	private readonly List<BeamInfo> _constructionBeams = new List<BeamInfo>();

	private int _constructionBeamsTick = int.MinValue;

	private CrewQuadCombined _quad;

	private CrewQuadCombined _carriedQuad;

	private Airlock? _destAirlock;

	private Destination _intermediateDest;

	private bool _unassignJob;

	private Halfling.Geometry.Vector2 _accel;

	private O2WarningIndicatorSource? _o2Warning;

	/// <summary>
	/// Gets the CrewSoul object for this crew.
	/// </summary>
	public CrewSoul Soul { get; }

	/// <summary>
	/// Gets the rules for the crew.
	/// </summary>
	public CrewRules Rules => GameApp.Rules.Crew;

	/// <summary>
	/// Gets teh ScenePhysicsWrapper that wraps the underlying Farseer physics body.
	/// </summary>
	public ScenePhysicsWrapper Physics { get; }

	/// <summary>
	/// Gets the deterministic location of this crew.
	/// </summary>
	public Halfling.Geometry.Vector2 DetWorldLocation => Physics.Location;

	/// <summary>
	/// Gets the deterministic collision circle of this crew.
	/// </summary>
	public Circle DetWorldCircle => new Circle(DetWorldLocation, Rules.Radius);

	/// <summary>
	/// Gets the visual collision circle of this crew.
	/// </summary>
	public Circle WorldCircle => new Circle(WorldLocation, Rules.Radius);

	/// <summary>
	/// Gets the deterministic rotation of this crew.
	/// </summary>
	public Direction DetWorldRotation => Physics.Rotation;

	/// <summary>
	/// Tracks the "time" (as tracked by the SimCrewManager, *not* the GameRoot.Clock) at which this crew will next update.
	/// </summary>
	public double NextUpdateAt { get; private set; } = double.NaN;

	/// <summary>
	/// Tracks the "time" (as tracked by the SimCrewManager, *not* the GameRoot.Clock) at which this crew will next update.
	/// </summary>
	double SimCrewManager.ISpaceCrewMembers.NextUpdateAt
	{
		get
		{
			return NextUpdateAt;
		}
		set
		{
			NextUpdateAt = value;
		}
	}

	/// <summary>
	/// Gets whether this ship is currently selected by the creative mode object selection tool.
	/// </summary>
	public bool IsSelectedBySelectTool
	{
		get
		{
			if (!(Game?.Mode is CreativeGameModeManager mode))
			{
				return false;
			}
			return mode.SelectObjectsState.IsObjectSelected(this);
		}
	}

	/// <summary>
	/// Gets the next world-relative visual destination of this SpaceCrew, or null if it doesn't have one.
	/// </summary>
	public Halfling.Geometry.Vector2? NextVisualDestination
	{
		get
		{
			Airlock destAirlock = _destAirlock;
			if (destAirlock != null && destAirlock.Ship != null)
			{
				return _destAirlock.VisualWorldEnterExitPoint;
			}
			Halfling.Geometry.Vector2? spacePoint = Soul.Destination.SpacePoint;
			if (spacePoint.HasValue)
			{
				Halfling.Geometry.Vector2 spacePoint2 = spacePoint.GetValueOrDefault();
				return spacePoint2 + (spacePoint2 - WorldLocation).Normalize() * Soul.Destination.Distance;
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the next deterministic world-relative visual destination of this SpaceCrew, or null if it doesn't have one.
	/// </summary>
	public Halfling.Geometry.Vector2? DetNextDestination
	{
		get
		{
			Airlock destAirlock = _destAirlock;
			if (destAirlock != null && destAirlock.Ship != null)
			{
				return _destAirlock.DetWorldEnterExitPoint;
			}
			Halfling.Geometry.Vector2? spacePoint = Soul.Destination.SpacePoint;
			if (spacePoint.HasValue)
			{
				Halfling.Geometry.Vector2 spacePoint2 = spacePoint.GetValueOrDefault();
				return spacePoint2 + (DetWorldLocation - spacePoint2).Normalize() * Soul.Destination.Distance;
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the airlock whose outer door is currently being held open by this crew.
	/// </summary>
	public CrewDestinationProximityToggle? CurrentOpenedToggle
	{
		get;
		private set
		{
			if (field != value)
			{
				field?.Close();
				field = value;
				field?.Open();
			}
		}
	}

	/// <summary>
	/// Gets the current health of this crew, which is currently always 1 if it's in the game sim.
	/// </summary>
	[Serialize(Optional = true)]
	public int Health
	{
		get;
		set
		{
			field = Mathx.Clamp(value, 0, Rules.MaxHealth);
			if (field <= 0)
			{
				Soul.Kill(DeathCause.LostInSpace);
			}
		}
	} = GameApp.Rules.Crew.MaxHealth;

	/// <summary>
	/// Gets the amount of O2 remaining as a value between 0 (empty) and 1 (full).
	/// </summary>
	[Serialize(Optional = true)]
	public float Oxygen { get; private set; } = 1f;

	/// <summary>
	/// Gets whether this SpaceCrew is currently within sight of the local player's ships.
	/// </summary>
	public bool IsWithinSightOfLocalPlayer
	{
		get
		{
			if (Game != null)
			{
				return IsWithinSightOfTeam(Game.LocalPlayerState.Team);
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this SpaceCrew is inside a nebula that hides it to outside observers not within the same index.
	/// </summary>
	public int? IsHiddenToSight { get; private set; }

	/// <summary>
	/// Gets or sets whether this SpaceCrew is inside a nebula that hides it to outside observers.
	/// </summary>
	int? SimNebulasManager.ISpaceCrewMembers.IsHiddenToSight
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

	/// <summary>
	/// Gets the ObjectID that should be used for enqueuing deterministic callbacks for this crew.
	/// </summary>
	ObjectID CrewSoul.ICrewForm.EnqueueDeterministicID => UniqueID;

	/// <summary>
	/// Gets the random number generator that can be used from the crew's current thread.
	/// </summary>
	FastRand CrewSoul.ICrewForm.Rand => Sim.Rand;

	/// <summary>
	/// Gets the world-relative visual location of this crew.
	/// </summary>
	Halfling.Geometry.Vector2 CrewSoul.ICrewForm.WorldVisualLocation => Location;

	/// <summary>
	/// Gets the world-relative visual rotation of this crew.
	/// </summary>
	Direction CrewSoul.ICrewForm.WorldVisualRotation => Rotation;

	/// <summary>
	/// Gets the world-relative velocity of this crew.
	/// </summary>
	Halfling.Geometry.Vector2 CrewSoul.ICrewForm.WorldVelocity => Physics.LinearVelocity;

	/// <summary>
	/// Gets the world-relative location of this object.
	/// </summary>
	Halfling.Geometry.Vector2 IFocusTarget.WorldCenter => WorldLocation;

	/// <summary>
	/// Gets the world-relative velocity of this object.
	/// </summary>
	Halfling.Geometry.Vector2 IFocusTarget.WorldVelocity => Physics.LinearVelocity;

	/// <summary>
	/// Gets whether this object is "significant".
	/// Objects that were significant and become insignificant will automatically lose focus.
	/// </summary>
	bool IFocusTarget.IsSignificant => true;

	/// <summary>
	/// Gets the world-relative selection rectangle that should be rendered when this object is selected.
	/// </summary>
	RotRect ISelectableSimObject.SelectionRect => WorldCircle.BoundingRect.RotateAroundCenter(Rotation);

	/// <summary>
	/// Gets the world-relative center of this object.
	/// </summary>
	Halfling.Geometry.Vector2 ITransformableSimObject.WorldCenter => Location;

	/// <summary>
	/// Gets the world-relative scale of this object.
	/// </summary>
	float ITransformableSimObject.WorldScale => WorldUniformScale;

	/// <summary>
	/// Gets whether this object can be scaled.
	/// </summary>
	bool ITransformableSimObject.CanScale => false;

	Halfling.Geometry.Vector2 ITarget.DetWorldCenter => DetWorldLocation;

	Halfling.Geometry.Vector2 ITarget.WorldCenter => WorldLocation;

	Halfling.Geometry.Vector2 ITarget.WorldVelocity => Physics.LinearVelocity;

	Angle ITarget.AngularVelocity => Physics.AngularVelocity;

	Halfling.Geometry.Vector2 ITarget.WorldAcceleration => Physics.Body.LinearAcceleration;

	Angle ITarget.AngularAcceleration => Physics.Body.AngularAcceleration;

	Halfling.Geometry.Vector2 ITarget.WorldCenterOfMass => DetWorldLocation;

	ILinearDragSolver? ITarget.LinearDragSolver => Physics.Body?.LinearDragSolver;

	IAngularDragSolver? ITarget.AngularDragSolver => Physics.Body?.AngularDragSolver;

	Ship? ITarget.Ship => null;

	/// <summary>
	/// Creates a new SpaceCrew.
	/// </summary>
	public SpaceCrew(CrewSoul soul, Halfling.Geometry.Vector2 worldLoc, Direction worldRot, ObjectID id = default(ObjectID))
		: base(id)
	{
		if (soul == null)
		{
			throw new ArgumentNullException("soul");
		}
		Soul = soul;
		Location = worldLoc;
		Rotation = worldRot;
		Physics = new ScenePhysicsWrapper(CreateBody)
		{
			Interpolate = true,
			FixedUpdateBucket = 0
		};
		Components.Add(Physics);
		foreach (CrewRules.JetRules jetRules in Rules.Jets)
		{
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(jetRules.MediaEffects, this, jetRules.Location, jetRules.Rotation);
			node.Activated += delegate
			{
				node.PlayContinuous();
			};
			_jets.Add(node);
		}
		Components.Add(new SpaceCrewCuller());
		UpdateQuads();
		Unparenting += OnUnparenting;
	}

	/// <summary>
	/// Reads a new SpaceCrew from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected SpaceCrew(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<CrewSoul>(), reader.ReadFromPath<Halfling.Geometry.Vector2>("Location"), reader.ReadFromPath<Direction>("Rotation"), reader.ReadOptionalFromPath<ObjectID>("UniqueID", default))
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		using SerialState ss = SerialState.BeginOperation();
		ss.TrackObject(reader.SourceKey, this, reader.CreateTrackingContext());
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<Halfling.Geometry.Vector2>("LinearVelocity", out var linearVel))
		{
			Physics.LinearVelocity = linearVel;
		}
		if (reader.TryReadFromPath<Angle>("AngularVelocity", out var angVel))
		{
			Physics.AngularVelocity = angVel;
		}
		if (Oxygen <= Rules.OxygenWarningLevel)
		{
			_o2Warning = new O2WarningIndicatorSource(this);
			Components.Add(_o2Warning);
		}
	}

	/// <summary>
	/// Generates the integrity hash for this crew.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		Soul.GetIntegrityHash(iHash);
		DetWorldLocation.GetIntegrityHash(iHash);
		DetWorldRotation.GetIntegrityHash(iHash);
		Physics.LinearVelocity.GetIntegrityHash(iHash);
		Physics.AngularVelocity.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Converts this SpaceCrew to a ShipCrew, removing it from the simulation and adding it to the specified ship.
	/// </summary>
	public ShipCrew ConvertToShipCrew(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Halfling.Geometry.Vector2 loc = ship.DetTransformPointFromWorld(DetWorldLocation);
		Direction rot = ship.DetTransformRotationFromWorld(DetWorldRotation);
		Sim.Crew.RemoveSpaceCrew(this, unregisterWithSim: false);
		Soul.Form = null;
		ShipCrew sc = new ShipCrew(Soul, loc, rot);
		Soul.Form = sc;
		ship.Crew.AddCrew(sc, registerWithSim: false);
		return sc;
	}

	/// <summary>
	/// Returns whether this SpaceCrew exists in the specified simulation.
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
	/// Returns whether this SpaceCrew is enemies with the specified ship.
	/// </summary>
	public bool IsEnemiesWith(Ship ship)
	{
		Ship homeShip = Soul.HomeShip;
		if (homeShip == null)
		{
			return ship.IsEnemiesWith(Soul.PlayerIndex);
		}
		return ship.IsEnemiesWith(homeShip);
	}

	/// <summary>
	/// Returns whether this SpaceCrew is within sight of any of the specified team's ships.
	/// </summary>
	public bool IsWithinSightOfTeam(int team)
	{
		if (team == -5)
		{
			return true;
		}
		return Sim.Ships.TeamSightCirclesIntersectWith(team, DetWorldCircle, deterministic: true, IsHiddenToSight);
	}

	/// <summary>
	/// Returns whether this crew should be targeted by the specified ship's weapons.
	/// </summary>
	public bool ShouldBeTargetedBy(Ship ship)
	{
		if (ship != Soul.HomeShip)
		{
			return Sim.Mode.AreEnemies(ship.Metadata.PlayerIndex, Soul.PlayerIndex);
		}
		return false;
	}

	/// <summary>
	/// Called when this crew is hit by an enemy weapon.
	/// </summary>
	public void OnHit(int damage)
	{
		Health -= damage;
	}

	/// <summary>
	/// Should be called every tick while salvaging to renew the salvage beam effects.
	/// </summary>
	public void RenewSalvageBeams(Part salvagingPart)
	{
		if (salvagingPart == null)
		{
			throw new ArgumentNullException("salvagingPart");
		}
		if (!IsWithinSightOfLocalPlayer)
		{
			return;
		}
		_salvageBeamsTick = Sim.Tick;
		if (_salvageBeams.Count == 0)
		{
			for (int i = 0; i < Rules.SalvageBeams.Count; i++)
			{
				CrewRules.CrewBeamRules rules = Rules.SalvageBeams[i];
				MultiMediaEffectNode effect = MultiMediaEffectNode.Alloc(rules.BeamMediaEffects, this, rules.Location, rules.Rotation);
				BeamInfo beam = new BeamInfo(effect);
				UpdateCrewBeam(beam, salvagingPart, rules);
				_salvageBeams.Add(beam);
				effect.PlayContinuous();
			}
		}
		else
		{
			for (int j = 0; j < Rules.SalvageBeams.Count; j++)
			{
				UpdateCrewBeam(_salvageBeams[j], salvagingPart, Rules.SalvageBeams[j]);
			}
		}
	}

	/// <summary>
	/// Should be called every tick while constructing/repairing to renew the construction beam effects.
	/// </summary>
	public void RenewConstructionBeams(Part constructingPart)
	{
		if (constructingPart == null)
		{
			throw new ArgumentNullException("constructingPart");
		}
		if (!IsWithinSightOfLocalPlayer)
		{
			return;
		}
		_constructionBeamsTick = Sim.Tick;
		if (_constructionBeams.Count == 0)
		{
			for (int i = 0; i < Rules.ConstructionBeams.Count; i++)
			{
				CrewRules.CrewBeamRules rules = Rules.ConstructionBeams[i];
				MultiMediaEffectNode effect = MultiMediaEffectNode.Alloc(rules.BeamMediaEffects, this, rules.Location, rules.Rotation);
				BeamInfo beam = new BeamInfo(effect);
				UpdateCrewBeam(beam, constructingPart, rules);
				_constructionBeams.Add(beam);
				effect.PlayContinuous();
			}
		}
		else
		{
			for (int j = 0; j < Rules.ConstructionBeams.Count; j++)
			{
				UpdateCrewBeam(_constructionBeams[j], constructingPart, Rules.ConstructionBeams[j]);
			}
		}
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Location", DetWorldLocation);
		writer.WriteToPath("Rotation", DetWorldRotation);
		writer.WriteToPath("UniqueID", UniqueID);
		writer.ReflectiveWrite(this);
		writer.WriteToPath("LinearVelocity", Physics.LinearVelocity);
		writer.WriteToPath("AngularVelocity", Physics.AngularVelocity);
	}

	/// <summary>
	/// Returns the string representation of this crew.
	/// </summary>
	public override string ToString()
	{
		return $"{{SpaceCrew {Soul.UniqueID} at {DetWorldLocation}}}";
	}

	/// <summary>
	/// Removes this crew from the game.
	/// </summary>
	void CrewSoul.ICrewForm.Remove()
	{
		Sim.Crew.RemoveSpaceCrew(this);
	}

	/// <summary>
	/// Returns the visual location of this crew in the specified ship's frame of reference.
	/// </summary>
	Halfling.Geometry.Vector2 CrewSoul.ICrewForm.GetVisualLocationOnShip(Ship ship)
	{
		return ship.TransformPointFromWorld(Location);
	}

	/// <summary>
	/// Returns the visual rotation of this crew in the specified ship's frame of reference.
	/// </summary>
	Direction CrewSoul.ICrewForm.GetVisualRotationOnShip(Ship ship)
	{
		return ship.TransformRotationFromWorld(Rotation);
	}

	/// <summary>
	/// Outputs the quad information for this crew.
	/// </summary>
	void CrewSoul.ICrewForm.GetQuad(out CrewQuadCombined quad)
	{
		quad = _quad;
	}

	/// <summary>
	/// Should be called when something external has changed such that this crew needs to refresh its graphics.
	/// </summary>
	void CrewSoul.ICrewForm.OnGraphicsRefreshNeeded()
	{
		UpdateQuads();
	}

	/// <summary>
	/// Will be called when the CrewSoul's destination has changed.
	/// </summary>
	void CrewSoul.ICrewForm.OnDestinationChanged()
	{
		_destAirlock = null;
		_intermediateDest = default;
	}

	/// <summary>
	/// Returns whether this object currently exists in the specified scene and should be followed.
	/// </summary>
	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		return Root == scene;
	}

	/// <summary>
	/// Renders this SpaceCrew to the screen in world space.
	/// This method assumes that the crew atlas material has already been set.
	/// </summary>
	void SimCrewManager.ISpaceCrewMembers.Draw()
	{
		Halfling.Geometry.Vector3 center = new Halfling.Geometry.Vector3(Location, Rotation);
		Halfling.Geometry.Vector3 lightNormal = Sim.Rendering.GetLightNormal(Location, useStandardLightHeight: true);
		lightNormal.XY = lightNormal.XY.RotateAroundOrigin(0f - (float)(Sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.Camera.Node : Sim.Camera).WorldRotation);
		_quad.V1.Center = center;
		_quad.V1.LightNormal = lightNormal;
		_quad.V2.Center = center;
		_quad.V2.LightNormal = lightNormal;
		_quad.V3.Center = center;
		_quad.V3.LightNormal = lightNormal;
		_quad.V4.Center = center;
		_quad.V4.LightNormal = lightNormal;
		App.Graphics.Draw(in _quad);
		if (Soul.CarriedResource.Quantity > 0)
		{
			_carriedQuad.V1.Center = center;
			_carriedQuad.V1.LightNormal = lightNormal;
			_carriedQuad.V2.Center = center;
			_carriedQuad.V2.LightNormal = lightNormal;
			_carriedQuad.V3.Center = center;
			_carriedQuad.V3.LightNormal = lightNormal;
			_carriedQuad.V4.Center = center;
			_carriedQuad.V4.LightNormal = lightNormal;
			App.Graphics.Draw(in _carriedQuad);
		}
	}

	/// <summary>
	/// Updates the jet media effects of this SpaceCrew.
	/// Will only be called while being rendered.
	/// </summary>
	void SimCrewManager.ISpaceCrewMembers.UpdateJets()
	{
		for (int i = 0; i < _jets.Count; i++)
		{
			MultiMediaEffectNode jetNode = _jets[i];
			Halfling.Geometry.Vector2 nrml = -Halfling.Geometry.Vector2.FromAngle(jetNode.WorldRotation);
			Halfling.Geometry.Vector2 jetAccel = _accel + (Halfling.Geometry.Vector2)Physics.Body.GetLinearVelocityFromWorldPoint(jetNode.WorldLocation) - (Halfling.Geometry.Vector2)Physics.Body.LinearVelocity;
			jetNode.Parameters.Intensity = Mathx.Clamp01(jetAccel.ScalarProjectOnto(in nrml));
			jetNode.Parameters.WorldVelocity = Physics.LinearVelocity;
			jetNode.Parameters.FrameOfReference = Physics.LinearVelocity;
		}
	}

	/// <summary>
	/// Called asynchronously to update this crew's destination and path.
	/// </summary>
	void SimCrewManager.ISpaceCrewMembers.UpdateDestinationAsync()
	{
		Destination dest = Soul.Destination;
		Halfling.Geometry.Vector2 curLoc = DetWorldLocation;
		Part destPart = dest.Part;
		if (destPart != null)
		{
			if (!_IsAirlockValid())
			{
				Ship destShip = destPart.Ship;
				_destAirlock = (destPart.ExistsInSim(Sim) ? Airlock.GetNearestOnShip(destShip, curLoc, dest.Part, dest.ShipCell) : null);
				_intermediateDest = default;
				if (_destAirlock == null)
				{
					Soul.Destination = default;
					_unassignJob = true;
				}
			}
		}
		else
		{
			_destAirlock = null;
			_intermediateDest = default;
		}
		if (_destAirlock != null)
		{
			_intermediateDest = new Destination(_destAirlock.Ship, _destAirlock.LocalEnterExitPoint);
		}
		else if (Soul.Destination.HasDestination)
		{
			_intermediateDest = Soul.Destination;
		}
		else
		{
			_intermediateDest = default;
		}
		CrewDestinationProximityToggle toggleToOpen = null;
		if (_intermediateDest.Type == DestinationType.ShipRelativeSpacePoint && !(Soul.Job is SalvageJob))
		{
			Part destSpacePart = _intermediateDest.SpacePointAnchorShip.Parts.GetPartUnderShipPoint(_intermediateDest.SpecificPoint.Value);
			if (destSpacePart != null)
			{
				CrewDestinationProximityToggle destToggle = CrewDestinationProximityToggle.GetOnPart(destSpacePart);
				if (destToggle != null && curLoc.DistanceSquaredTo(_intermediateDest.SpacePoint.Value) < destToggle.Rules.Distance.Squared())
				{
					toggleToOpen = CrewDestinationProximityToggle.GetOnPart(destSpacePart);
				}
			}
		}
		if (toggleToOpen != CurrentOpenedToggle)
		{
			Sim.EnqueueDeterministic(UniqueID, () =>
			{
				CurrentOpenedToggle = toggleToOpen;
			});
		}
		bool _IsAirlockValid()
		{
			if (_destAirlock == null)
			{
				return false;
			}
			Part part = _destAirlock.Part;
			if (part?.Ship == null)
			{
				return false;
			}
			if (!part.ExistsInSim(Sim))
			{
				return false;
			}
			if (IsEnemiesWith(part.Ship))
			{
				return false;
			}
			if (!part.HasPathTo(dest.Part))
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Called synchronously to update this SpaceCrew every tick.
	/// </summary>
	void SimCrewManager.ISpaceCrewMembers.Update()
	{
		Oxygen -= Sim.FixedUpdater.Interval / Rules.OxygenSupply;
		if (Oxygen <= 0f)
		{
			Soul.Kill(DeathCause.LostInSpace);
			return;
		}
		if (Oxygen <= Rules.OxygenWarningLevel)
		{
			if (_o2Warning == null)
			{
				_o2Warning = new O2WarningIndicatorSource(this);
				Components.Add(_o2Warning);
			}
		}
		else if (_o2Warning != null)
		{
			Components.Remove(_o2Warning);
			_o2Warning = null;
		}
		if (_unassignJob)
		{
			Soul.Job?.UnassignCrew(Soul);
			_unassignJob = false;
		}
		if (_destAirlock != null)
		{
			Part destAirlockPart = _destAirlock.Part;
			if (destAirlockPart != null && destAirlockPart.ExistsInSim(Sim) && !IsEnemiesWith(destAirlockPart.Ship))
			{
				Halfling.Geometry.Vector2 target = _destAirlock.DetWorldEnterExitPoint;
				if (DetWorldLocation.DistanceSquaredTo(in target) <= Rules.AirlockArriveDistance.Squared())
				{
					Sim.EnqueueDeterministic(Soul.UniqueID, this, (object? data) =>
					{
						SpaceCrew spaceCrew = (SpaceCrew)data;
						if (spaceCrew._destAirlock.Ship != null)
						{
							spaceCrew.ConvertToShipCrew(spaceCrew._destAirlock.Ship);
							spaceCrew._destAirlock.OnCrewEnter();
							CrewDestinationProximityToggle.GetOnPart(spaceCrew._destAirlock.Part)?.OpenForDuration(spaceCrew.Rules.AirlockEnterOpenTime);
						}
					});
				}
			}
		}
		else
		{
			Halfling.Geometry.Vector2? spacePoint = Soul.Destination.SpacePoint;
			if (spacePoint.HasValue)
			{
				Halfling.Geometry.Vector2 spacePoint2 = spacePoint.GetValueOrDefault();
				if (DetWorldLocation.DistanceSquaredTo(in spacePoint2) <= (Rules.SpaceDestinationArriveDistance + Soul.Destination.Distance).Squared())
				{
					bool arrived = true;
					Direction? spaceRot = Soul.Destination.SpaceRot;
					if (spaceRot.HasValue)
					{
						Direction spaceRot2 = spaceRot.GetValueOrDefault();
						Direction curRot = DetWorldRotation;
						Angle deltaAngle = curRot.AngleTo(spaceRot2);
						float absDeltaAngle = Mathx.Abs(deltaAngle);
						Physics.AngularVelocity = Mathx.Min(Rules.RotSpeed, absDeltaAngle / Sim.FixedUpdater.Interval) * (float)Mathx.Sign(deltaAngle);
						arrived = (float)curRot.AngularDistanceTo(spaceRot2) <= (float)Rules.SpaceDestinationArriveAngle;
					}
					if (arrived)
					{
						Sim.EnqueueDeterministic(Soul.UniqueID, this, (object? data) =>
						{
							SpaceCrew spaceCrew = (SpaceCrew)data;
							Job job = spaceCrew.Soul.Job;
							if (job != null && job.ExistsInSim(spaceCrew.Sim))
							{
								job.OnCrewArrived(spaceCrew.Soul, spaceCrew.Sim.FixedUpdater.Interval, out var newDest);
								spaceCrew.Soul.Destination = newDest;
							}
						});
					}
				}
			}
		}
		if (Sim.Tick > _salvageBeamsTick + 1 && _salvageBeams.Count > 0)
		{
			ClearSalvageBeams();
		}
		if (Sim.Tick > _constructionBeamsTick + 1 && _constructionBeams.Count > 0)
		{
			ClearConstructionBeams();
		}
	}

	/// <summary>
	/// Called asynchronously to update this SpaceCrew every tick.
	/// </summary>
	void SimCrewManager.ISpaceCrewMembers.UpdateAsync()
	{
		Halfling.Geometry.Vector2? spacePoint = _intermediateDest.SpacePoint;
		if (spacePoint.HasValue)
		{
			Halfling.Geometry.Vector2 originalWorldDest = spacePoint.GetValueOrDefault();
			Halfling.Geometry.Vector2 curLoc = DetWorldLocation;
			Direction curRot = DetWorldRotation;
			Halfling.Geometry.Vector2 worldDest = originalWorldDest;
			if (_intermediateDest.Distance != 0f)
			{
				worldDest += (curLoc - worldDest).Normalize() * _intermediateDest.Distance;
			}
			Direction dirToTarget = curLoc.DirectionTo(in worldDest);
			float distToTarget = curLoc.DistanceTo(in worldDest);
			Halfling.Geometry.Vector2 destVelocity = _intermediateDest.SpacePointVelocity ?? Halfling.Geometry.Vector2.Zero;
			float minDesiredVelocity = Rules.MinDesiredVelocity;
			if (_destAirlock != null)
			{
				minDesiredVelocity = Rules.MinDesiredVelocityEnteringAirlock;
			}
			else if (_intermediateDest.Type == DestinationType.Nugget)
			{
				minDesiredVelocity = Rules.MinDesiredVelocityGrabbingNugget;
			}
			Halfling.Geometry.Vector2 desiredVelocity = ((distToTarget > 0f) ? (Halfling.Geometry.Vector2.FromAngle(dirToTarget) * Mathx.Max(distToTarget * Rules.DesiredVelocityPerDistance, minDesiredVelocity)) : Halfling.Geometry.Vector2.Zero);
			if ((desiredVelocity + destVelocity).LengthSquared > minDesiredVelocity.Squared())
			{
				desiredVelocity += destVelocity;
			}
			Halfling.Geometry.Vector2 relVel = Physics.LinearVelocity;
			Halfling.Geometry.Vector2 accel = desiredVelocity - relVel;
			if (accel.LengthSquared > 1f)
			{
				accel = accel.Normalize();
			}
			CarriedResource carried = Soul.CarriedResource;
			float speedFactor = ((carried.Quantity > 0) ? carried.Type.GetResourceRules().CarrySpeed : 1f);
			float deceleration = Mathx.Lerp(Rules.DecelerationOverDistance, Mathx.InverseLerp(Rules.DecelerationOverDistanceRange, distToTarget));
			float scalarProject = relVel.ScalarProjectOnto(in accel);
			float accelFactor = ((!(scalarProject < 0f) || !((deceleration * speedFactor).Squared() < (Physics.LinearVelocity * (0f - scalarProject)).LengthSquared)) ? Mathx.Lerp(Rules.AccelerationOverDistance, Mathx.InverseLerp(Rules.AccelerationOverDistanceRange, distToTarget)) : deceleration);
			Physics.Body.LinearVelocity += (System.Numerics.Vector2)accel * accelFactor * speedFactor * Sim.FixedUpdater.Interval;
			_accel = accel;
			if (curLoc.DistanceSquaredTo(in originalWorldDest) <= (_intermediateDest.Distance + 0.1f).Squared())
			{
				dirToTarget = curLoc.DirectionTo(in originalWorldDest);
			}
			Angle deltaAngle = curRot.AngleTo(dirToTarget);
			float absDeltaAngle = Mathx.Abs(deltaAngle);
			Physics.AngularVelocity = Mathx.Min(Rules.RotSpeed, absDeltaAngle / Sim.FixedUpdater.Interval) * (float)Mathx.Sign(deltaAngle);
		}
	}

	/// <summary>
	/// Returns whether this object intersects with the specified world-relative RotRect.
	/// </summary>
	bool ISelectableSimObject.IntersectsWith(RotRect rr)
	{
		return WorldCircle.IntersectsWith(in rr);
	}

	/// <summary>
	/// Causes this object to remove itself from the game simulation.
	/// </summary>
	void IDeletableSimObject.DeleteSelf()
	{
		Soul.Delete(killed: false);
	}

	/// <summary>
	/// Attempts to set this object's local center, rotation, and scale. Use GetLocalTransform() to convert world coordinates to local coordinates.
	/// </summary>
	/// <returns>Whether the transform was successful.</returns>
	bool ITransformableSimObject.SetLocalTransform(Halfling.Geometry.Vector2 localCenter, Direction localRot, float localScale)
	{
		Location = localCenter;
		Rotation = localRot;
		return true;
	}

	/// <summary>
	/// Draws a "ghost" of this object at the specified location and rotation.
	/// </summary>
	void ITransformableSimObject.DrawGhost(Halfling.Geometry.Vector2 worldCenter, Direction worldRot, float worldScale, Color color)
	{
		Halfling.Geometry.Vector3 center = new Halfling.Geometry.Vector3(in worldCenter, worldRot);
		_quad.V1.Center = center;
		_quad.V2.Center = center;
		_quad.V3.Center = center;
		_quad.V4.Center = center;
		App.Graphics.SetToMaterial(Rules.SpaceCrewAtlasMaterial);
		GraphicsManager graphics = App.Graphics;
		graphics.Color *= new Color(1f, 1f, 1f, 0.5f);
		App.Graphics.Draw(in _quad);
	}

	/// <summary>
	/// Shows a window that allows the player to further configure this object.
	/// </summary>
	void IConfigurableSimObject.ShowConfigWindow()
	{
		if (CrewEditWindow.GetOpenWindowCount(Game) < 3)
		{
			CrewEditWindow.OpenWindow(Game, Soul);
		}
	}

	bool ITarget.CanBeAttackedBy(Ship ship, bool allowSelfTarget)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (allowSelfTarget || ship != Soul.HomeShip)
		{
			return Sim.Mode.CanAttack(ship.Metadata.PlayerIndex, Soul.PlayerIndex);
		}
		return false;
	}

	bool ITarget.IsWithinRadarOfTeam(int team)
	{
		return IsWithinSightOfTeam(team);
	}

	/// <summary>
	/// Called to create the physics Body object.
	/// </summary>
	private Body CreateBody(ScenePhysicsWrapper spw, Halfling.Geometry.Vector2 pos, Direction rot)
	{
		Body body = Sim.PhysicsWorld.CreateCircle(Rules.CollisionRadius, Rules.Density, pos, rot, BodyType.Dynamic);
		body.SleepingAllowed = false;
		body.LinearDragSolver = new ViscousLinearDragSolver(Rules.LinearDamping);
		body.AngularDragSolver = new ViscousAngularDragSolver(Rules.AngularDamping);
		body.UserData = this;
		body.FixtureList[0].UserData = this;
		body.IsBullet = true;
		body.CCDThresholdVelocity = GameApp.Rules.Simulation.CCDThresholdVelocity;
		body.SetCollisionCategories(Category.Cat10);
		body.SetCollidesWith(Category.Cat6);
		body.SetFriction(0f);
		return body;
	}

	/// <summary>
	/// Updates the static quad data according to the current state of the crew.
	/// </summary>
	private void UpdateQuads()
	{
		CrewRules.SuitType suitType = Rules.SuitTypes[Soul.SuitTypeIndex];
		_quad = suitType.FlyQuad;
		Color shirtColor = Soul.ShirtColor;
		_quad.V1.ShirtColor = shirtColor;
		_quad.V2.ShirtColor = shirtColor;
		_quad.V3.ShirtColor = shirtColor;
		_quad.V4.ShirtColor = shirtColor;
		CrewRules.BodyType bodyType = Rules.BodyTypes[Soul.BodyTypeIndex];
		Color skinColor = bodyType.SkinColors[Soul.SkinColorSeed % bodyType.SkinColors.Length];
		_quad.V1.SkinColor = skinColor;
		_quad.V2.SkinColor = skinColor;
		_quad.V3.SkinColor = skinColor;
		_quad.V4.SkinColor = skinColor;
		Color hairColor = Soul.HomeShip?.Metadata.RoofBaseColor ?? Color.White;
		_quad.V1.HairColor = hairColor;
		_quad.V2.HairColor = hairColor;
		_quad.V3.HairColor = hairColor;
		_quad.V4.HairColor = hairColor;
		CarriedResource carried = Soul.CarriedResource;
		int resources = carried.Quantity;
		if (resources > 0)
		{
			ResourceRules resourceRules = carried.Type.GetResourceRules();
			_carriedQuad = new CrewQuadCombined(default(CrewQuadDynamic), in resourceRules.GetBaseResourceQuad(resources));
		}
	}

	/// <summary>
	/// Updates the state of the specified crew beam.
	/// </summary>
	private void UpdateCrewBeam(BeamInfo beam, Part targetPart, CrewRules.CrewBeamRules rules)
	{
		beam.BeamEffect.Parameters.BeamLength = rules.Length + Mathx.MirrorWave(App.Clock.Time - beam.StartTime, rules.LengthOscillationInterval) * rules.LengthOscillationAmount;
		beam.BeamEffect.Rotation = rules.Rotation + Mathx.MirrorWave(App.Clock.Time - beam.StartTime, rules.OscillationInterval) * (float)rules.OscillationAmount;
		beam.BeamEffect.Parameters.FrameOfReference = Physics.Body.GetLinearVelocityFromWorldPoint(beam.BeamEffect.WorldLocation);
		beam.BeamEffect.Parameters.HitPart = targetPart;
		beam.BeamEffect.Parameters.HitShip = targetPart.Ship;
		if (rules.HitMediaEffects != null && targetPart.Ship != null)
		{
			Halfling.Geometry.Vector2 beamEnd = beam.BeamEffect.WorldLocation + Halfling.Geometry.Vector2.FromAngle(beam.BeamEffect.WorldRotation) * beam.BeamEffect.Parameters.BeamLength;
			MultiMediaEffectNode hitEffect = beam.HitEffect;
			if (hitEffect == null)
			{
				hitEffect = MultiMediaEffectNode.Alloc(rules.HitMediaEffects, Sim, beamEnd, beam.BeamEffect.WorldRotation);
			}
			else
			{
				hitEffect.Location = beamEnd;
				hitEffect.Rotation = beam.BeamEffect.WorldRotation;
			}
			hitEffect.Parameters.FrameOfReference = targetPart.Ship.Physics.Body.GetLinearVelocityFromWorldPoint(beamEnd);
			hitEffect.Parameters.HitShip = targetPart.Ship;
			hitEffect.Parameters.HitPart = targetPart;
			if (beam.HitEffect == null)
			{
				beam.HitEffect = hitEffect;
				hitEffect.PlayContinuous();
			}
		}
		else
		{
			beam.HitEffect?.EndContinuous();
			beam.HitEffect = null;
		}
	}

	/// <summary>
	/// Removes all active salvage beams.
	/// </summary>
	private void ClearSalvageBeams()
	{
		foreach (BeamInfo beam in _salvageBeams)
		{
			beam.BeamEffect.EndContinuous();
			beam.HitEffect?.EndContinuous();
		}
		_salvageBeams.Clear();
	}

	/// <summary>
	/// Removes all active construction beams.
	/// </summary>
	private void ClearConstructionBeams()
	{
		foreach (BeamInfo beam in _constructionBeams)
		{
			beam.BeamEffect.EndContinuous();
			beam.HitEffect?.EndContinuous();
		}
		_constructionBeams.Clear();
	}

	/// <summary>
	/// Called when this SpaceCrew is being removed from the simulation.
	/// </summary>
	private void OnUnparenting(object? sender, NodeEventArgs e)
	{
		CurrentOpenedToggle = null;
		ClearSalvageBeams();
		ClearConstructionBeams();
	}
}

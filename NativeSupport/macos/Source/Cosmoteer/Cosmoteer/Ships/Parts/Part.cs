using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// A single part on a ship.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class Part : CommonBasePart, PathContiguityManager.IPartMembers, ShipCrew.IPartMembers, ITarget, IGenericSerializable, IFocusTarget, IBuffReceiver, IStatusReceiver
{
	/// <summary>
	/// Contains methods for PartComponent that should only be called by Part.
	/// </summary>
	public interface IPartComponentMethods
	{
		/// <summary>
		/// Sets the component's attached part, which must be null when this method is called.
		/// Called immediately after this component is added to a part's component collection.
		/// </summary>
		void SetAttachedPart(Part? part);

		/// <summary>
		/// Called when this component is added to a part.
		/// </summary>
		void OnAddedToPart(Part part);

		/// <summary>
		/// Called when this component is removed from its part.
		/// </summary>
		void OnRemovedFromPart(Part part);

		/// <summary>
		/// Called when this component's part is about to be added to a ship.
		/// </summary>
		void OnPartAttaching(Ship ship);

		/// <summary>
		/// Called when this component's part has been added to a ship.
		/// </summary>
		void OnPartAttached();

		/// <summary>
		/// Called when this component's part is about to be detached from its ship.
		/// </summary>
		void OnPartDetaching();

		/// <summary>
		/// Called when this component's part has been detached from its ship.
		/// </summary>
		void OnPartDetached(Ship ship);
	}

	/// <summary>
	/// When disposed, processes the component modification queue.
	/// </summary>
	private readonly struct ComponentModQueueProcessor(Part part, GenericSerialReader? reader) : IDisposable
	{
		private readonly Part _part = part;

		private readonly GenericSerialReader? _reader = reader;

		public void Dispose()
		{
			_part.ProcessComponentModificationQueue(_reader);
		}
	}

	/// <summary>
	/// Stores the state of an active salvage progress effect.
	/// </summary>
	private class SalvageEffectsState
	{
		public readonly MultiMediaEffectNode Effects;

		public Time LastRenewTime;

		public SalvageEffectsState(MultiMediaEffectNode effects, Time time)
		{
			Effects = effects;
			LastRenewTime = time;
		}
	}

	private class SignificanceData
	{
		public IPartComponentToggle? Toggle;

		public bool IsSignificant
		{
			get;
			set
			{
				if (field != value)
				{
					field = value;
					SignificanceChanged?.Invoke(this, EventArgs.Empty);
				}
			}
		} = true;

		public event EventHandler<EventArgs>? SignificanceChanged;

		public void Update()
		{
			IsSignificant = Toggle.IsToggleOn;
		}
	}

	private static readonly ConditionalWeakTable<Part, PartScriptAccess> s_scriptAccess = new ConditionalWeakTable<Part, PartScriptAccess>();

	private static readonly ConditionalWeakTable<Part, SalvageEffectsState> s_salvageEffects = new ConditionalWeakTable<Part, SalvageEffectsState>();

	private readonly List<PartComponent> _components = new List<PartComponent>();

	private readonly Dictionary<ID<PartComponentRules>, PartComponent> _componentsByID = new Dictionary<ID<PartComponentRules>, PartComponent>();

	private TempList<(PartComponent Component, bool Added)>? _componentModQueue;

	private List<(ContiguousPathSet Set, IntRect SubPart)>? _contiguousPathSets;

	private List<ShipCrew>? _crewPresent;

	private Dictionary<BuffType, float>? _buffs;

	private Dictionary<StatusType, IStatusLocationInfo>? _statuses;

	private SignificanceData? _significance;

	private static readonly SparseEventKey E_HEALTH_CHANGED = new SparseEventKey();

	private static readonly SparseEventKey E_PART_HIT = new SparseEventKey();

	private static readonly SparseEventKey E_DESTROYING = new SparseEventKey();

	private static readonly SparseEventKey E_DESTROYED = new SparseEventKey();

	private static readonly SparseEventKey E_CREW_ENTERED = new SparseEventKey();

	private static readonly SparseEventKey E_CREW_LEFT = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_ADDED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_UPDATED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_REMOVED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_PROVIDER_ADDED = new SparseEventKey();

	private static readonly SparseEventKey E_BUFF_PROVIDER_REMOVED = new SparseEventKey();

	private static readonly SparseEventKey E_COMPONENT_ADDED = new SparseEventKey();

	private static readonly SparseEventKey E_COMPONENT_REMOVED = new SparseEventKey();

	private static readonly SparseEventKey E_ADDED_TO_CONTIGUOUS_PATH_SET = new SparseEventKey();

	private static readonly SparseEventKey E_REMOVED_FROM_CONTIGUOUS_PATH_SET = new SparseEventKey();

	private int p_health;

	private int p_salvageDamage;

	/// <summary>
	/// Gets all of the sub-components of this part.
	/// </summary>
	public IReadOnlyList<PartComponent> Components => _components;

	/// <summary>
	/// Whether the part should contribute to determining ship 'significance'.
	/// </summary>
	public bool IsSignificant => _significance?.IsSignificant ?? true;

	/// <summary>
	/// Gets or sets the health of this part, which will be clamped between 0 and its maximum health.
	/// If a part's health is 0, then it will be destroyed and completely removed from the ship.
	/// </summary>
	public int Health
	{
		get
		{
			return p_health;
		}
		set
		{
			value = Mathx.Clamp(value, 0, Rules.MaxHealth);
			if (value != p_health)
			{
				int old = p_health;
				p_health = value;
				int oldSalvageDamage = SalvageDamage;
				SalvageDamage = Mathx.Min(SalvageDamage, Rules.MaxHealth - value);
				OnHealthChanged(old, p_health, oldSalvageDamage, SalvageDamage);
			}
		}
	}

	/// <summary>
	/// Gets the amount of damage that has been caused to this part by salvaging.
	/// This determines the chance it will drop resources when destroyed.
	/// </summary>
	public int SalvageDamage
	{
		get
		{
			return p_salvageDamage;
		}
		set
		{
			value = Mathx.Clamp(value, 0, Rules.MaxHealth);
			if (value != p_health)
			{
				int old = p_salvageDamage;
				p_salvageDamage = value;
				OnHealthChanged(Health, Health, old, p_salvageDamage);
			}
		}
	}

	/// <summary>
	/// Gets whether this part has been completely destroyed.
	/// </summary>
	public bool IsDestroyed => Health == 0;

	/// <summary>
	/// Gets whether this part has been damaged.
	/// </summary>
	public bool IsDamaged => Health < Rules.MaxHealth;

	/// <summary>
	/// Gets the amount of damage taken by this part.
	/// </summary>
	public int Damage => Rules.MaxHealth - Health;

	/// <summary>
	/// Gets the amount of damage applied to this part as a fraction of its maximum health.
	/// </summary>
	public float DamageFraction => 1f - (float)Health / (float)Rules.MaxHealth;

	/// <summary>
	/// Gets the fraction of this part's maximum health that is salvage damage.
	/// This will always be 0 if the last hit wasn't a salvage hit.
	/// </summary>
	public float SalvageFraction
	{
		get
		{
			if ((Flags & PartFlags.Salvaged) == 0)
			{
				return 0f;
			}
			return (float)SalvageDamage / (float)Rules.MaxHealth;
		}
	}

	/// <summary>
	/// Gets the fraction of this part that is both health and salvaged damage, meaning the health if you didn't count salvage damage.
	/// </summary>
	public float HealthAndSalvageFraction => Mathx.Clamp01((float)(Health + SalvageDamage) / (float)Rules.MaxHealth);

	/// <summary>
	/// Gets the fraction of damage if you didn't count salvage damage.
	/// </summary>
	public float NonSalvageDamageFraction => 1f - HealthAndSalvageFraction;

	public bool NeedsHealthRepair => DamageFraction > 0f;

	public bool NeedsSoftRepair => PartRepairTracker.GetRepairTracker(this)?.NeedsSoftRepairs() ?? false;

	public bool NeedsRepair
	{
		get
		{
			if (!NeedsHealthRepair)
			{
				return NeedsSoftRepair;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the total cost to repair this part, or 0 if it is not damaged.
	/// </summary>
	public int CreditCostToRepair => (int)Mathx.Ceiling(NonSalvageDamageFraction * Rules.FractionalCostToRepair * (float)Rules.Cost);

	/// <summary>
	/// Gets or sets flags indicating the current state of this part.
	/// </summary>
	public PartFlags Flags { get; set; }

	/// <summary>
	/// Gets all of the crews currently present at this part.
	/// </summary>
	public IReadOnlyList<ShipCrew>? CrewPresent => _crewPresent;

	/// <summary>
	/// Gets the blueprint part that matches this part, or null if there is no matching blueprint part.
	/// </summary>
	public BlueprintPart? MatchingBlueprintPart => Ship?.BlueprintParts.GetMatchingPart(this);

	/// <summary>
	/// Gets the ContiguousPathSets of which this part is a member.
	/// </summary>
	public IReadOnlyList<(ContiguousPathSet Set, IntRect SubPart)>? ContiguousPathSets => _contiguousPathSets;

	/// <summary>
	/// Gets whether this part is currently within sight of the local player.
	/// </summary>
	public bool IsWithinSightOfLocalPlayer => IsWithinSightOfTeam(Game.LocalPlayerState.Team);

	/// <summary>
	/// Gets whether this part is currently selected by the local player.
	/// </summary>
	public bool IsSelected => Sim?.PlayerInput.IsPartSelected(this) ?? false;

	/// <summary>
	/// Gets the manager of this part's UI status bars.
	/// </summary>
	public PartStatusBarManager StatusBars { get; }

	/// <summary>
	/// Gets whether this part is currently alive, meaning it is attached
	/// to a ship that is in a game.
	/// </summary>
	public bool IsAlive => Ship?.Sim != null;

	/// <summary>
	/// Gets whether this part is currently under construction.
	/// </summary>
	public bool IsUnderConstruction => (Flags & PartFlags.UnderConstruction) != 0;

	/// <summary>
	/// Gets whether this part was built by the human player.
	/// </summary>
	public bool IsBuiltByPlayer => (Flags & PartFlags.BuiltByPlayer) != 0;

	/// <summary>
	/// Gets whether this part is underlying structure of a blueprint part.
	/// </summary>
	public bool IsUnderlyingOfBlueprint
	{
		get
		{
			BlueprintPart bp = Ship?.BlueprintParts[Location];
			if (bp != null)
			{
				return IsUnderlyingOf(bp);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this part is underlying structure of a destroyed part.
	/// </summary>
	public bool IsUnderlyingOfDestroyed
	{
		get
		{
			DestroyedPart dp = Ship?.DestroyedParts[Location];
			if (dp != null)
			{
				return IsUnderlyingOf(dp);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets a collection of the current buffs applied to this part with their values.
	/// </summary>
	public IReadOnlyDictionary<BuffType, float>? Buffs => _buffs;

	public IReadOnlyDictionary<StatusType, IStatusLocationInfo>? Statuses => _statuses;

	/// <summary>
	/// Returns the PartScriptAccess object for this Part.
	/// </summary>
	public PartScriptAccess ScriptAccess
	{
		get
		{
			if (!s_scriptAccess.TryGetValue(this, out PartScriptAccess psa))
			{
				s_scriptAccess.AddOrUpdate(this, psa = new PartScriptAccess(this));
			}
			return psa;
		}
	}

	/// <summary>
	/// Gets whether there is a currently active component modification queue that is guaranteed to be processed in short order.
	/// </summary>
	public bool HasActivationComponentModificationQueue => _componentModQueue != null;

	Direction ITarget.DetWorldRotation => Ship.DetTransformRotationToWorld(Direction);

	Direction ITarget.WorldRotation => Ship.TransformRotationToWorld(Direction);

	Vector2 ITarget.WorldVelocity => Ship.Physics.Body.LinearVelocity;

	Angle ITarget.AngularVelocity => Ship.Physics.Body.AngularVelocity;

	Vector2 ITarget.WorldAcceleration => Ship.Thrusters.WorldLinearAcceleration;

	Angle ITarget.AngularAcceleration => Ship.Thrusters.AngularAcceleration;

	Vector2 ITarget.WorldCenterOfMass => Ship.Physics.Body.WorldCenter;

	ILinearDragSolver? ITarget.LinearDragSolver
	{
		get
		{
			if (!Ship.Thrusters.HasZeroThrust)
			{
				return null;
			}
			return Ship.Physics.Body?.LinearDragSolver;
		}
	}

	IAngularDragSolver? ITarget.AngularDragSolver
	{
		get
		{
			if (!Ship.Thrusters.HasZeroThrust)
			{
				return null;
			}
			return Ship.Physics.Body?.AngularDragSolver;
		}
	}

	int? ITarget.IsHiddenToSight => Ship.IsHiddenToSight;

	Vector2 IFocusTarget.WorldVelocity => Ship.Physics.Body.GetLinearVelocityFromLocalPoint(LocalCenter);

	bool IFocusTarget.IsSignificant => true;

	/// <summary>
	/// Gets the ship-relative rectangle that will determine which buff providers
	/// will be able to buff this buff receiver. This value is assumed to not change
	/// for as long as this buff receiver is added to the BuffManager.
	/// </summary>
	IntRect IBuffReceiver.Rect => PhysicalRect;

	/// <summary>
	/// Gets the PartInfo for the part receiving the buff.
	/// </summary>
	PartInfo IBuffReceiver.PartInfo => this;

	IReadOnlyDictionary<ID<BuffType>, float>? IBuffReceiver.MinBuffValues => Rules.MinBuffValues;

	IReadOnlyDictionary<ID<BuffType>, float>? IBuffReceiver.MaxBuffValues => Rules.MaxBuffValues;

	/// <summary>
	/// Invoked when the health of this part has changed.
	/// </summary>
	public event Action<Part, int, int, int, int>? HealthChanged
	{
		add
		{
			_events.Add(E_HEALTH_CHANGED, value, (Action<Part, int, int, int, int>? cur, Action<Part, int, int, int, int> h) => (Action<Part, int, int, int, int>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_HEALTH_CHANGED, value, (Action<Part, int, int, int, int>? cur, Action<Part, int, int, int, int> h) => (Action<Part, int, int, int, int>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the part has been hit and any damage has been applied.
	/// </summary>
	public event EventHandler<PartHitArgs> PartHit
	{
		add
		{
			_events.Add(E_PART_HIT, value, (EventHandler<PartHitArgs>? cur, EventHandler<PartHitArgs> h) => (EventHandler<PartHitArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_PART_HIT, value, (EventHandler<PartHitArgs>? cur, EventHandler<PartHitArgs> h) => (EventHandler<PartHitArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this part is about to be completely destroyed.
	/// </summary>
	public event EventHandler<EventArgs>? Destroying
	{
		add
		{
			_events.Add(E_DESTROYING, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DESTROYING, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this part has been completely destroyed.
	/// </summary>
	public event EventHandler<EventArgs>? Destroyed
	{
		add
		{
			_events.Add(E_DESTROYED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_DESTROYED, value, (EventHandler<EventArgs>? cur, EventHandler<EventArgs> h) => (EventHandler<EventArgs>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a crew has entered this part.
	/// </summary>
	public event Action<ShipCrew>? CrewEntered
	{
		add
		{
			_events.Add(E_CREW_ENTERED, value, (Action<ShipCrew>? cur, Action<ShipCrew> h) => (Action<ShipCrew>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_CREW_ENTERED, value, (Action<ShipCrew>? cur, Action<ShipCrew> h) => (Action<ShipCrew>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a crew has left this part.
	/// </summary>
	public event Action<ShipCrew>? CrewLeft
	{
		add
		{
			_events.Add(E_CREW_LEFT, value, (Action<ShipCrew>? cur, Action<ShipCrew> h) => (Action<ShipCrew>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_CREW_LEFT, value, (Action<ShipCrew>? cur, Action<ShipCrew> h) => (Action<ShipCrew>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a buff is added to this part.
	/// </summary>
	public event Action<BuffType, float>? BuffAdded
	{
		add
		{
			_events.Add(E_BUFF_ADDED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_ADDED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when the value of a buff applied to this part has been updated.
	/// </summary>
	public event Action<BuffType, float>? BuffUpdated
	{
		add
		{
			_events.Add(E_BUFF_UPDATED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_UPDATED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a buff applied to this part has been removed.
	/// </summary>
	public event Action<BuffType, float>? BuffRemoved
	{
		add
		{
			_events.Add(E_BUFF_REMOVED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_REMOVED, value, (Action<BuffType, float>? cur, Action<BuffType, float> h) => (Action<BuffType, float>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a new buff provider is buffing this part.
	/// </summary>
	public event Action<BuffType, IBuffProvider>? BuffProviderAdded
	{
		add
		{
			_events.Add(E_BUFF_PROVIDER_ADDED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_PROVIDER_ADDED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a buff provider is no longer buffing this part.
	/// </summary>
	public event Action<BuffType, IBuffProvider>? BuffProviderRemoved
	{
		add
		{
			_events.Add(E_BUFF_PROVIDER_REMOVED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_BUFF_PROVIDER_REMOVED, value, (Action<BuffType, IBuffProvider>? cur, Action<BuffType, IBuffProvider> h) => (Action<BuffType, IBuffProvider>)Delegate.Remove(cur, h));
		}
	}

	public event EventHandler<StatusLocationEventArgs>? StatusInfoPopulated;

	public event EventHandler<StatusLocationEventArgs>? StatusInfoEmptied;

	public event EventHandler<StatusLocationEventArgs>? StatusInfoValueChanged;

	/// <summary>
	/// Invoked when a component is added to this part.
	/// </summary>
	public event Action<Part, PartComponent>? ComponentAdded
	{
		add
		{
			_events.Add(E_COMPONENT_ADDED, value, (Action<Part, PartComponent>? cur, Action<Part, PartComponent> h) => (Action<Part, PartComponent>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_COMPONENT_ADDED, value, (Action<Part, PartComponent>? cur, Action<Part, PartComponent> h) => (Action<Part, PartComponent>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when a component is removed from this part.
	/// </summary>
	public event Action<Part, PartComponent>? ComponentRemoved
	{
		add
		{
			_events.Add(E_COMPONENT_REMOVED, value, (Action<Part, PartComponent>? cur, Action<Part, PartComponent> h) => (Action<Part, PartComponent>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_COMPONENT_REMOVED, value, (Action<Part, PartComponent>? cur, Action<Part, PartComponent> h) => (Action<Part, PartComponent>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this part is added to a contiguous path set.
	/// </summary>
	public event Action<ContiguousPathSet, IntRect>? AddedToContiguousPathSet
	{
		add
		{
			_events.Add(E_ADDED_TO_CONTIGUOUS_PATH_SET, value, (Action<ContiguousPathSet, IntRect>? cur, Action<ContiguousPathSet, IntRect> h) => (Action<ContiguousPathSet, IntRect>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_ADDED_TO_CONTIGUOUS_PATH_SET, value, (Action<ContiguousPathSet, IntRect>? cur, Action<ContiguousPathSet, IntRect> h) => (Action<ContiguousPathSet, IntRect>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this part is removed from a contiguous path set.
	/// </summary>
	public event Action<ContiguousPathSet, IntRect>? RemovedFromContiguousPathSet
	{
		add
		{
			_events.Add(E_REMOVED_FROM_CONTIGUOUS_PATH_SET, value, (Action<ContiguousPathSet, IntRect>? cur, Action<ContiguousPathSet, IntRect> h) => (Action<ContiguousPathSet, IntRect>)Delegate.Combine(cur, h));
		}
		remove
		{
			_events.Remove(E_REMOVED_FROM_CONTIGUOUS_PATH_SET, value, (Action<ContiguousPathSet, IntRect>? cur, Action<ContiguousPathSet, IntRect> h) => (Action<ContiguousPathSet, IntRect>)Delegate.Remove(cur, h));
		}
	}

	/// <summary>
	/// Invoked when this part's <see cref="P:Cosmoteer.Ships.Parts.Part.IsSignificant" /> value changes.
	/// </summary>
	public event EventHandler<EventArgs>? SignificanceChanged
	{
		add
		{
			if (_significance != null)
			{
				_significance.SignificanceChanged += value;
			}
		}
		remove
		{
			if (_significance != null)
			{
				_significance.SignificanceChanged -= value;
			}
		}
	}

	/// <summary>
	/// Creates a new part.
	/// </summary>
	public Part(PartRules rules, IntVector2 loc, int rot, bool flipX, PartFlags flags = PartFlags.None, bool defaultToMinHealth = false, bool subtractSaveLocOffset = false)
		: base(rules, subtractSaveLocOffset ? loc - rules.GetSaveLocationOffset(rot, flipX) : loc, rot, flipX)
	{
		PartFlags flags2 = flags;
		PartRules rules2 = rules;
		int rot2 = rot;
		bool flipX2 = flipX;
		Part part = this;
		if ((flags2 & PartFlags.DebugSavingComponents) != 0)
		{
			flags2 &= ~PartFlags.DebugSavingComponents;
		}
		Flags = flags2;
		p_health = (defaultToMinHealth ? 1 : Rules.MaxHealth);
		StatusBars = new PartStatusBarManager(this);
		if (!flags2.HasFlag(PartFlags.NoComponents))
		{
			_InitComponents();
		}
		void _InitComponents()
		{
			bool isUnderConstruction = flags2.HasFlag(PartFlags.UnderConstruction);
			if (Rules.SignificanceToggle.HasValue && !isUnderConstruction)
			{
				_significance = new SignificanceData();
			}
			using TempList<PartComponent> components = TempList<PartComponent>.Alloc();
			foreach (PartComponentRules pcr in rules2.PhysicalComponents)
			{
				int? onlyWithRotation = pcr.OnlyWithRotation;
				if (onlyWithRotation.HasValue)
				{
					int onlyRot = onlyWithRotation.GetValueOrDefault();
					if (onlyRot != rot2)
					{
						continue;
					}
				}
				bool? onlyWithFlip = pcr.OnlyWithFlip;
				if (onlyWithFlip.HasValue)
				{
					bool onlyFlip = onlyWithFlip == true;
					if (onlyFlip != flipX2)
					{
						continue;
					}
				}
				if (isUnderConstruction)
				{
					if (!pcr.IncludeWhenUnderConstruction)
					{
						continue;
					}
				}
				else if (!pcr.IncludeWhenNotUnderConstruction)
				{
					continue;
				}
				components.Add(pcr.CreateComponent());
			}
			if (isUnderConstruction)
			{
				components.Add(new PartConstructionTracker(rules2));
				SalvageDamage = Rules.MaxHealth - Health;
			}
			AddComponents(components);
			if (_significance != null)
			{
				_significance.Toggle = GetComponent<IPartComponentToggle>(Rules.SignificanceToggle.Value);
			}
		}
	}

	/// <summary>
	/// Reads a new part from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected Part(GenericSerialReader reader)
		: this(LoadRules(reader, out var loadFlipped), reader.ReadFromPath<IntVector2>("Location"), reader.ReadOptionalFromPath("Rotation", 0), loadFlipped || reader.ReadOptionalFromPath("FlipX", defaultValue: false), reader.ReadOptionalFromPath("Flags", PartFlags.None), defaultToMinHealth: false, subtractSaveLocOffset: true)
	{
		using SerialState ss = SerialState.BeginOperation();
		ss.TrackObject(reader.SourceKey, this, reader.CreateTrackingContext());
		int healthNumerator = reader.ReadOptionalFromPath("HealthNumerator", Rules.MaxHealth);
		int healthDenominator = reader.ReadOptionalFromPath("HealthDenominator", Rules.MaxHealth);
		int salvageDamageNumerator = reader.ReadOptionalFromPath("SalvageDamageNumerator", 0);
		float healthFactor = (float)Rules.MaxHealth / (float)healthDenominator;
		Health = (int)((float)healthNumerator * healthFactor);
		SalvageDamage = (int)((float)salvageDamageNumerator * healthFactor);
		using (SetupComponentModificationQueue(reader))
		{
			foreach (PartComponent pc in _components)
			{
				if (pc.HasSaveState)
				{
					string path = "Components/" + pc.Rules.SerialID;
					if (reader.TryGetReaderForPath(path, out GenericSerialReader componentReader))
					{
						pc.ReadFrom(componentReader);
					}
				}
			}
		}
		if (Health < Rules.MaxHealth)
		{
			string path2 = "Components/" + PartRepairTracker.RepairTrackerRules.GetRulesForPart(Rules).SerialID;
			if (reader.TryGetReaderForPath(path2, out GenericSerialReader repairTrackerReader))
			{
				PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(this);
				tracker.ReadFrom(repairTrackerReader);
			}
		}
	}

	/// <summary>
	/// Called by the constructor to load the part rules.
	/// </summary>
	private static PartRules LoadRules(GenericSerialReader reader, out bool loadFlipped)
	{
		ID<ShipRules> shipID = reader.ReadFromPath<ID<ShipRules>>("ShipRulesID");
		if (!GameApp.Rules.TryGetShipRules(shipID, out ShipRules shipRules))
		{
			throw new DeserializeAsNullException();
		}
		ID<PartRules> partID = reader.ReadFromPath<ID<PartRules>>("RulesID");
		if (!shipRules.PartsByID.TryGetValue(partID, out PartRules rules))
		{
			throw new DeserializeAsNullException();
		}
		loadFlipped = rules.FlipWhenLoadingIDs?.Contains(partID) ?? false;
		return rules;
	}

	/// <summary>
	/// Generates the integrity hash for this part.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Location.GetIntegrityHash(iHash);
		Rotation.GetIntegrityHash(iHash);
		FlipX.GetIntegrityHash(iHash);
		Health.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called when this part is hit by an enemy weapon. Returns the gross <paramref name="damage" /> applied, which will be lower than the input value
	/// when the net (resistance adjusted) damage exceeds the part's remaining health.
	/// </summary>
	/// <param name="hitArea">The ship-relative rect that was considered to be 'hit', if applicable.</param>
	public int OnHit(int damage, ID<DamageType>? damageType = null, BaseCollider? hitCollider = null, bool spawnUnderlying = true, IntRect? hitArea = null)
	{
		if (damage == 0)
		{
			return 0;
		}
		SimRoot sim = Sim;
		Ship ship = Ship;
		bool isSalvageDamage = damageType == DamageType.Salvage;
		int oldNuggets = (isSalvageDamage ? (sim?.Nuggets.Count ?? 0) : 0);
		float resistance = ((!damageType.HasValue) ? 0f : GetDamageResistance(damageType.Value, hitCollider));
		int damageAfterResistance = (int)Mathx.Ceiling((float)damage * (1f - resistance));
		int salvageDamage = 0;
		if (damageAfterResistance > 0)
		{
			if (isSalvageDamage)
			{
				salvageDamage = damageAfterResistance;
				Flags |= PartFlags.Salvaged;
				if (IsUnderConstruction)
				{
					PartConstructionTracker.GetConstructionTracker(this).Progress -= (float)damage / (float)Rules.MaxHealth;
				}
			}
			else
			{
				Flags &= ~PartFlags.Salvaged;
			}
			if (spawnUnderlying)
			{
				Flags |= PartFlags.SpawnUnderlying;
			}
			else
			{
				Flags &= ~PartFlags.SpawnUnderlying;
			}
			if (damageAfterResistance >= Health)
			{
				damageAfterResistance = (Flags.HasFlag(PartFlags.DontKill) ? (Health - 1) : Health);
			}
		}
		AddDamageAndSalvage(damageAfterResistance, salvageDamage);
		if (isSalvageDamage && sim != null)
		{
			if (IsDestroyed)
			{
				SalvageJob.OnPartSalvaged(sim, this, ship, oldNuggets);
			}
			else if (Sim != null)
			{
				RenewSalvageProgressEffects();
			}
		}
		PartHitArgs hitArgs = new PartHitArgs
		{
			DamageType = damageType,
			Damage = damageAfterResistance,
			HitCollider = hitCollider,
			HitArea = hitArea
		};
		_events.Get<EventHandler<PartHitArgs>>(E_PART_HIT)?.Invoke(this, hitArgs);
		return (int)Mathx.Floor((float)damageAfterResistance / (1f - resistance));
	}

	/// <summary>
	/// Atomically adds the specified amounts of damage and salvage damage to this part.
	/// </summary>
	public void AddDamageAndSalvage(int damage, int salvageDamage)
	{
		SetHealthAndSalvageDamage(Health - damage, SalvageDamage + salvageDamage);
	}

	/// <summary>
	/// Atomically sets both health and salvage damage, producing only one HealthChanged event.
	/// </summary>
	public void SetHealthAndSalvageDamage(int health, int salvageDamage)
	{
		health = Mathx.Clamp(health, 0, Rules.MaxHealth);
		salvageDamage = Mathx.Min(salvageDamage, Rules.MaxHealth - health);
		if (health != p_health || salvageDamage != p_salvageDamage)
		{
			int oldHealth = p_health;
			p_health = health;
			int oldSalvageDamage = p_salvageDamage;
			p_salvageDamage = salvageDamage;
			OnHealthChanged(oldHealth, p_health, oldSalvageDamage, salvageDamage);
		}
	}

	/// <summary>
	/// Adds the specified component to this part.
	/// </summary>
	/// <remarks>
	/// When adding multiple components that may need to reference each other, use the AddComponents() method.
	/// </remarks>
	public void AddComponent(PartComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		if ((Flags & PartFlags.DebugSavingComponents) != 0)
		{
			throw new InvalidOperationException("Can't modify components while they are being saved.");
		}
		if (_componentModQueue != null)
		{
			_componentModQueue.Add((component, true));
			return;
		}
		_components.Add(component);
		_componentsByID.Add(component.Rules.ID, component);
		((IPartComponentMethods)component).SetAttachedPart(this);
		((IPartComponentMethods)component).OnAddedToPart(this);
		if (Ship != null)
		{
			((IPartComponentMethods)component).OnPartAttaching(Ship);
			((IPartComponentMethods)component).OnPartAttached();
		}
		_events.Get<Action<Part, PartComponent>>(E_COMPONENT_ADDED)?.Invoke(this, component);
	}

	/// <summary>
	/// Adds the specified components to this part.
	/// </summary>
	/// <remarks>
	/// The components' On*() methods will be called after all components are added
	/// so that each component can lookup the other components without worrying about order.
	/// </remarks>
	public void AddComponents(IList<PartComponent> components)
	{
		if (components == null)
		{
			throw new ArgumentNullException("components");
		}
		if ((Flags & PartFlags.DebugSavingComponents) != 0)
		{
			throw new InvalidOperationException("Can't modify components while they are being saved.");
		}
		if (_componentModQueue != null)
		{
			for (int i = 0; i < components.Count; i++)
			{
				_componentModQueue.Add((components[i], true));
			}
			return;
		}
		using (SetupComponentModificationQueue())
		{
			AddComponentsNoQueue(components);
		}
	}

	/// <summary>
	/// Removes the specified component from this part.
	/// </summary>
	public void RemoveComponent(PartComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		if ((Flags & PartFlags.DebugSavingComponents) != 0)
		{
			throw new InvalidOperationException("Can't modify components while they are being saved.");
		}
		if (_componentModQueue != null)
		{
			_componentModQueue.Add((component, false));
			return;
		}
		_components.Remove(component);
		_componentsByID.Remove(component.Rules.ID);
		if (Ship != null)
		{
			((IPartComponentMethods)component).OnPartDetaching();
			((IPartComponentMethods)component).OnPartDetached(Ship);
		}
		((IPartComponentMethods)component).OnRemovedFromPart(this);
		((IPartComponentMethods)component).SetAttachedPart((Part?)null);
		_events.Get<Action<Part, PartComponent>>(E_COMPONENT_REMOVED)?.Invoke(this, component);
	}

	/// <summary>
	/// Removes the specified components from this part.
	/// </summary>
	/// <remarks>
	/// The components' On*() methods will be called after all components are removed.
	/// </remarks>
	public void RemoveComponents(IList<PartComponent> components)
	{
		if (components == null)
		{
			throw new ArgumentNullException("components");
		}
		if ((Flags & PartFlags.DebugSavingComponents) != 0)
		{
			throw new InvalidOperationException("Can't modify components while they are being saved.");
		}
		if (_componentModQueue != null)
		{
			for (int i = 0; i < components.Count; i++)
			{
				_componentModQueue.Add((components[i], false));
			}
			return;
		}
		using (SetupComponentModificationQueue())
		{
			RemoveComponentsNoQueue(components);
		}
	}

	/// <summary>
	/// Returns the component of the specified type that matches the specified ID.
	/// </summary>
	public T GetComponent<T>(ID<PartComponentRules> id) where T : class
	{
		if (_componentsByID.TryGetValue(id, out PartComponent pc))
		{
			if (!(pc is T ret))
			{
				throw new InvalidOperationException($"Component '{id}' in part '{Rules.ID}' is not of type '{typeof(T)}'.");
			}
			return ret;
		}
		throw new InvalidOperationException($"No component named '{id}' in part '{Rules.ID}'.");
	}

	/// <summary>
	/// Attempts to output the component of the specified type that matches the specified ID.
	/// </summary>
	public bool TryGetComponent<T>(ID<PartComponentRules> id, [NotNullWhen(true)] out T? component) where T : class
	{
		if (_componentsByID.TryGetValue(id, out PartComponent pc) && pc is T ret)
		{
			component = ret;
			return true;
		}
		component = null;
		return false;
	}

	/// <summary>
	/// Returns the existing doors that border this part.
	/// </summary>
	public IEnumerable<Door> GetDoors()
	{
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(Rect))
		{
			Door door = Ship.Doors[doorLoc];
			if (door != null)
			{
				yield return door;
			}
		}
	}

	/// <summary>
	/// Returns the current crew speed factor for this part.
	/// </summary>
	/// <param name="congestion">The amount of congestion present in the cell.</param>
	/// <param name="travelDir">The direction in which the crew is traveling.</param>
	/// <param name="cell">The cell within the part to sample from.</param>
	public float GetCrewSpeedFactor(float congestion, TravelDirection travelDir, IntVector2 cell)
	{
		float factor = Mathx.Lerp(Rules.CrewSpeedFactor.GetSpeed(travelDir, Rotation, FlipX), Rules.CrewCongestedSpeedFactor.GetSpeed(travelDir, Rotation, FlipX), congestion);
		if (_statuses == null)
		{
			return factor;
		}
		foreach (IStatusLocationInfo statusInfo in _statuses.Values)
		{
			factor *= StatusType.GetCrewSpeedFactor(statusInfo, cell);
		}
		float minFactor = Rules.CrewMinimumSpeedFactor.GetSpeed(travelDir, Rotation, FlipX);
		return Mathx.Max(minFactor, factor);
	}

	/// <summary>
	/// Returns the current crew speed factor for this part.
	/// </summary>
	/// <param name="isCongested">Whether the cell is congested by other crew.</param>
	/// <param name="travelDir">The direction in which the crew is traveling.</param>
	/// <param name="cell">The cell within the part to sample from.</param>
	public float GetCrewSpeedFactor(bool isCongested, TravelDirection travelDir, IntVector2 cell)
	{
		float factor = (isCongested ? Rules.CrewCongestedSpeedFactor.GetSpeed(travelDir, Rotation, FlipX) : Rules.CrewSpeedFactor.GetSpeed(travelDir, Rotation, FlipX));
		if (_statuses == null)
		{
			return factor;
		}
		foreach (IStatusLocationInfo statusInfo in _statuses.Values)
		{
			factor *= StatusType.GetCrewSpeedFactor(statusInfo, cell);
		}
		float minFactor = Rules.CrewMinimumSpeedFactor.GetSpeed(travelDir, Rotation, FlipX);
		return Mathx.Max(minFactor, factor);
	}

	/// <summary>
	/// Returns the current initial penetration resistance for this part.
	/// </summary>
	public float GetInitialPenetrationResistance(BaseCollider? hitCollider)
	{
		Range<ModifiableFloat> penResist = hitCollider?.Rules.InitialPenetrationResistance ?? Rules.InitialPenetrationResistance;
		float resistance = Mathx.Lerp(penResist.Min.GetValue(this, 1f), penResist.Max.GetValue(this, 1f), DamageFraction);
		return ModifyPenetrationResistance(resistance);
	}

	/// <summary>
	/// Returns the current continuing penetration resistance for this part.
	/// </summary>
	public float GetContinuingPenetrationResistance()
	{
		float resistance = Mathx.Lerp(Rules.ContinuingPenetrationResistance.Min.GetValue(this, 1f), Rules.ContinuingPenetrationResistance.Max.GetValue(this, 1f), DamageFraction);
		return ModifyPenetrationResistance(resistance);
	}

	/// <summary>
	/// Returns the fraction of remaining explosive damage that can be applied to this part.
	/// </summary>
	public float GetExplosiveDamageAbsorption()
	{
		return Mathx.Lerp(Rules.ExplosiveDamageAbsorption.Min.GetValue(this, 1f), Rules.ExplosiveDamageAbsorption.Max.GetValue(this, 1f), DamageFraction);
	}

	/// <summary>
	/// Returns the damage resistance of this part.
	/// </summary>
	public float GetDamageResistance(ID<DamageType> damageType, BaseCollider? hitCollider)
	{
		float resistance = _GetBaseResistance();
		if (Statuses == null)
		{
			return resistance;
		}
		foreach (IStatusLocationInfo info in Statuses.Values)
		{
			if (info.Count != 0)
			{
				StatusType.SimpleResistanceRules resistanceRules = _GetResistanceRules(info.StatusType, damageType);
				if (resistanceRules != null)
				{
					resistance = resistanceRules.ModifyResistance(this, info, resistance);
				}
			}
		}
		return resistance;
		float _GetBaseResistance()
		{
			Dictionary<ID<DamageType>, Range<ModifiableFloat>> baseResistances = hitCollider?.Rules.DamageResistances ?? Rules.DamageResistances;
			if (!baseResistances.TryGetValue(damageType, out var baseResistance))
			{
				return 0f;
			}
			return Mathx.Lerp(baseResistance.Min.GetValue(this, 1f), baseResistance.Max.GetValue(this, 1f), DamageFraction);
		}
		static StatusType.SimpleResistanceRules? _GetResistanceRules(StatusType source, ID<DamageType> toResist)
		{
			Dictionary<ID<DamageType>, StatusType.SimpleResistanceRules> resistances = source.DamageResistances;
			if (resistances == null || !resistances.TryGetValue(toResist, out var rules))
			{
				return null;
			}
			return rules;
		}
	}

	/// <summary>
	/// Returns the status resistance of this part.
	/// </summary>
	public (float value, float duration) GetStatusResistance(ID<StatusType> statusType, BaseCollider? hitCollider)
	{
		var (valueResist, durationResist) = _GetBaseResistance();
		if (Statuses == null)
		{
			return (value: valueResist, duration: durationResist);
		}
		foreach (IStatusLocationInfo info in Statuses.Values)
		{
			if (info.Count != 0)
			{
				StatusType.StatusResistanceRules resistanceRules = _GetResistanceRules(info.StatusType, statusType);
				if (resistanceRules != null)
				{
					(valueResist, durationResist) = resistanceRules.ModifyResistances(this, info, valueResist, durationResist);
				}
			}
		}
		return (value: valueResist, duration: durationResist);
		(float value, float duration) _GetBaseResistance()
		{
			Dictionary<ID<StatusType>, StatusResistance> baseResistances = hitCollider?.Rules.StatusResistances ?? Rules.StatusResistances;
			if (baseResistances.TryGetValue(statusType, out var resistance))
			{
				return resistance.GetResistances(this);
			}
			return (value: 0f, duration: 0f);
		}
		static StatusType.StatusResistanceRules? _GetResistanceRules(StatusType source, ID<StatusType> toResist)
		{
			Dictionary<ID<StatusType>, StatusType.StatusResistanceRules> resistances = source.StatusResistances;
			if (resistances == null || !resistances.TryGetValue(toResist, out var rules))
			{
				return null;
			}
			return rules;
		}
	}

	/// <summary>
	/// Fills the specified providers list with any providers that are buffing this part.
	/// </summary>
	/// <returns>The total value of the buff being applied to this part, or null if it is not buffed.</returns>
	public float? GetBuffProviders(BuffType buffType, IList<IBuffProvider> providers)
	{
		return Ship.Parts.GetBuffManager(buffType).GetBuffProviders(this, providers);
	}

	/// <summary>
	/// Causes this part to self-destruct sometime between minTime and maxTime into the future.
	/// </summary>
	public async void SelfDestruct(Time minTime, Time maxTime)
	{
		using (Game.BlockGameSaving())
		{
			Flags |= PartFlags.SelfDestructing;
			Time time = Rand.Time(minTime, maxTime);
			if (time > Time.Zero)
			{
				await Sim.UntilLogicalTimeElapsed(time);
			}
			if (Ship?.Sim == null)
			{
				return;
			}
			foreach (IntVector2 item in from c in GetAdjacentCells(PartRectType.Physical, AdjacencyFlags.Left)
				where Ship.Parts.HasPartAt(c, PartRectType.Physical)
				select c)
			{
				IntVector2 cell = item;
				Ship.Physics.Body.ApplyLinearImpulse(new Vector2(0f - Ship.Rules.SelfDestructForce, 0f), Ship.DetTransformPointToWorld((Vector2)cell + Vector2.Half));
			}
			foreach (IntVector2 item2 in from c in GetAdjacentCells(PartRectType.Physical, AdjacencyFlags.Right)
				where Ship.Parts.HasPartAt(c, PartRectType.Physical)
				select c)
			{
				IntVector2 cell2 = item2;
				Ship.Physics.Body.ApplyLinearImpulse(new Vector2(Ship.Rules.SelfDestructForce, 0f), Ship.DetTransformPointToWorld((Vector2)cell2 + Vector2.Half));
			}
			foreach (IntVector2 item3 in from c in GetAdjacentCells(PartRectType.Physical, AdjacencyFlags.Top)
				where Ship.Parts.HasPartAt(c, PartRectType.Physical)
				select c)
			{
				IntVector2 cell3 = item3;
				Ship.Physics.Body.ApplyLinearImpulse(new Vector2(0f, 0f - Ship.Rules.SelfDestructForce), Ship.DetTransformPointToWorld((Vector2)cell3 + Vector2.Half));
			}
			foreach (IntVector2 item4 in from c in GetAdjacentCells(PartRectType.Physical, AdjacencyFlags.Bottom)
				where Ship.Parts.HasPartAt(c, PartRectType.Physical)
				select c)
			{
				IntVector2 cell4 = item4;
				Ship.Physics.Body.ApplyLinearImpulse(new Vector2(0f, Ship.Rules.SelfDestructForce), Ship.DetTransformPointToWorld((Vector2)cell4 + Vector2.Half));
			}
			OnHit(Health);
		}
	}

	/// <summary>
	/// Writes the current state of this Part to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? pt, MemberInfo? member)
	{
		writer.WriteToPath("ShipRulesID", Rules.ShipRules.ID);
		writer.WriteToPath("RulesID", Rules.ID);
		writer.WriteToPath("Location", Location + Rules.GetSaveLocationOffset(Rotation, FlipX));
		writer.WriteToPath("Rotation", Rotation);
		writer.WriteToPath("FlipX", FlipX);
		writer.WriteToPath("Flags", Flags & ~PartFlags.DebugSavingComponents);
		writer.WriteToPath("HealthNumerator", Health);
		writer.WriteToPath("HealthDenominator", Rules.MaxHealth);
		writer.WriteToPath("SalvageDamageNumerator", SalvageDamage);
		Flags |= PartFlags.DebugSavingComponents;
		try
		{
			foreach (PartComponent component in _components)
			{
				if (component.HasSaveState)
				{
					component.WriteTo(writer.GetWriterForPath("Components/" + component.Rules.SerialID));
				}
			}
		}
		finally
		{
			Flags &= ~PartFlags.DebugSavingComponents;
		}
	}

	/// <summary>
	/// Returns whether the specified part is reachable by crew from this part.
	/// </summary>
	/// <param name="allowAirlockTraversal">If true, this method will return true even if the parts aren't directly contiguous as long as their is an airlock path between them.</param>
	public bool HasPathTo(Part part, bool allowAirlockTraversal = false)
	{
		if (Ship != null && part.Ship != null)
		{
			if (!_IsDirectlyContiguous())
			{
				if (allowAirlockTraversal)
				{
					return _IsAirlockContiguous();
				}
				return false;
			}
			return true;
		}
		return false;
		bool _IsAirlockContiguous()
		{
			if (Airlock.HasContiguousWith(this))
			{
				return Airlock.HasContiguousWith(part);
			}
			return false;
		}
		bool _IsDirectlyContiguous()
		{
			if (Ship != part.Ship)
			{
				return false;
			}
			if (_contiguousPathSets == null || part._contiguousPathSets == null)
			{
				return false;
			}
			for (int i = 0; i < _contiguousPathSets.Count; i++)
			{
				ContiguousPathSet ourSet = _contiguousPathSets[i].Set;
				for (int j = 0; j < part._contiguousPathSets.Count; j++)
				{
					ContiguousPathSet theirSet = part._contiguousPathSets[j].Set;
					if (ourSet.ContiguityNumber == theirSet.ContiguityNumber)
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether the specified part is reachable by crew from this part.
	/// </summary>
	/// <param name="allowAirlockTraversal">If true, this method will return true even if the parts aren't directly contiguous as long as their is an airlock path between them.</param>
	public bool HasPathTo(IntVector2 ourCell, Part part, IntVector2 theirCell, bool allowAirlockTraversal = false)
	{
		if ((part != this || Rules.HasNonContiguousPathing) && !_IsDirectlyContiguous())
		{
			if (allowAirlockTraversal)
			{
				return _IsAirlockContiguous();
			}
			return false;
		}
		return true;
		bool _IsAirlockContiguous()
		{
			if (Airlock.HasContiguousWith(this, ourCell))
			{
				return Airlock.HasContiguousWith(part, theirCell);
			}
			return false;
		}
		bool _IsDirectlyContiguous()
		{
			if (Ship == null || Ship != part.Ship)
			{
				return false;
			}
			if (_contiguousPathSets == null || part._contiguousPathSets == null)
			{
				return false;
			}
			for (int i = 0; i < _contiguousPathSets.Count; i++)
			{
				if (_contiguousPathSets[i].SubPart.Contains(in ourCell))
				{
					ContiguousPathSet ourSet = _contiguousPathSets[i].Set;
					for (int j = 0; j < part._contiguousPathSets.Count; j++)
					{
						if (part._contiguousPathSets[j].SubPart.Contains(in theirCell))
						{
							ContiguousPathSet theirSet = part._contiguousPathSets[j].Set;
							if (ourSet.ContiguityNumber == theirSet.ContiguityNumber)
							{
								return true;
							}
						}
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether the specified part is reachable by crew from this part.
	/// </summary>
	/// <param name="allowAirlockTraversal">If true, this method will return true even if the parts aren't directly contiguous as long as their is an airlock path between them.</param>
	public bool HasPathTo(IntVector2 ourCell, Part part, bool allowAirlockTraversal = false)
	{
		if (part != this && !_IsDirectlyContiguous())
		{
			if (allowAirlockTraversal)
			{
				return _IsAirlockContiguous();
			}
			return false;
		}
		return true;
		bool _IsAirlockContiguous()
		{
			if (Airlock.HasContiguousWith(this, ourCell))
			{
				return Airlock.HasContiguousWith(part);
			}
			return false;
		}
		bool _IsDirectlyContiguous()
		{
			if (Ship == null || Ship != part.Ship)
			{
				return false;
			}
			if (_contiguousPathSets == null || part._contiguousPathSets == null)
			{
				return false;
			}
			for (int i = 0; i < _contiguousPathSets.Count; i++)
			{
				if (_contiguousPathSets[i].SubPart.Contains(in ourCell))
				{
					ContiguousPathSet ourSet = _contiguousPathSets[i].Set;
					for (int j = 0; j < part._contiguousPathSets.Count; j++)
					{
						ContiguousPathSet theirSet = part._contiguousPathSets[j].Set;
						if (ourSet.ContiguityNumber == theirSet.ContiguityNumber)
						{
							return true;
						}
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether the specified part is reachable by crew from this part.
	/// </summary>
	/// <param name="allowAirlockTraversal">If true, this method will return true even if the parts aren't directly contiguous as long as their is an airlock path between them.</param>
	public bool HasPathTo(Part part, IntVector2 theirCell, bool allowAirlockTraversal = false)
	{
		if (!_IsDirectlyContiguous())
		{
			if (allowAirlockTraversal)
			{
				return _IsAirlockContiguous();
			}
			return false;
		}
		return true;
		bool _IsAirlockContiguous()
		{
			if (Airlock.HasContiguousWith(this))
			{
				return Airlock.HasContiguousWith(part, theirCell);
			}
			return false;
		}
		bool _IsDirectlyContiguous()
		{
			if (Ship == null || Ship != part.Ship)
			{
				return false;
			}
			if (_contiguousPathSets == null || part._contiguousPathSets == null)
			{
				return false;
			}
			for (int i = 0; i < _contiguousPathSets.Count; i++)
			{
				ContiguousPathSet ourSet = _contiguousPathSets[i].Set;
				for (int j = 0; j < part._contiguousPathSets.Count; j++)
				{
					if (part._contiguousPathSets[j].SubPart.Contains(in theirCell))
					{
						ContiguousPathSet theirSet = part._contiguousPathSets[j].Set;
						if (ourSet.ContiguityNumber == theirSet.ContiguityNumber)
						{
							return true;
						}
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether this part is within sight of any of the specified team's ships.
	/// </summary>
	public bool IsWithinSightOfTeam(int team)
	{
		if (team == -5)
		{
			return true;
		}
		if (Sim != null)
		{
			if (!Ship.GivesSightFor(team) || !Sim.Mode.DoesShipHaveSight(Ship))
			{
				return Sim.Ships.TeamSightCirclesIntersectWith(team, RotRect.CenteredOn(Ship.DetTransformPointToWorld(LocalCenter), WorldSize, Ship.DetRotation), deterministic: true, Ship.IsHiddenToSight);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Part exists in the specified simulation and has not been destroyed.
	/// </summary>
	public bool ExistsInSim(SimRoot? sim, bool allowNullSim = false)
	{
		if (sim == null && !allowNullSim)
		{
			return false;
		}
		if (Sim == sim)
		{
			return !IsDestroyed;
		}
		return false;
	}

	/// <summary>
	/// Returns the current intensity of any salvage media effects on this part, or 0 if there are none.
	/// </summary>
	public float GetSalvageEffectIntensity()
	{
		if (s_salvageEffects.TryGetValue(this, out SalvageEffectsState state))
		{
			return state.Effects.Parameters.Intensity;
		}
		return 0f;
	}

	/// <summary>
	/// Gets whether this part can be salvaged by the local player.
	/// </summary>
	public bool CanBeSalvagedByLocalPlayer(bool allowSalvageOwnShip)
	{
		return Sim.Mode.CanSalvage(Game.LocalPlayerIndex, Ship, allowSalvageOwnShip);
	}

	bool ITarget.CanBeAttackedBy(Ship ship, bool allowSelfTarget)
	{
		return Ship.CanBeAttackedBy(ship, allowSelfTarget);
	}

	bool ITarget.IsEnemiesWith(Ship ship)
	{
		return Ship.IsEnemiesWith(ship);
	}

	bool ITarget.IsWithinRadarOfTeam(int team)
	{
		return IsWithinSightOfTeam(team);
	}

	bool IFocusTarget.ExistsInScene(SceneRoot scene)
	{
		if (Ship != null)
		{
			return ((IFocusTarget)Ship).ExistsInScene(scene);
		}
		return false;
	}

	/// <summary>
	/// Adds the specified ContiguousPathSet as a set that this part belongs to.
	/// </summary>
	void PathContiguityManager.IPartMembers.AddContiguousPathSet(ContiguousPathSet set, IntRect subPart)
	{
		if (_contiguousPathSets == null)
		{
			_contiguousPathSets = new List<(ContiguousPathSet, IntRect)>();
		}
		_contiguousPathSets.Add((set, subPart));
		_events.Get<Action<ContiguousPathSet, IntRect>>(E_ADDED_TO_CONTIGUOUS_PATH_SET)?.Invoke(set, subPart);
	}

	/// <summary>
	/// Removes the specified ContiguousPathSet as a set that this part belongs to.
	/// </summary>
	void PathContiguityManager.IPartMembers.RemoveContiguousPathSet(ContiguousPathSet set, IntRect subPart)
	{
		bool removed = _contiguousPathSets.Remove((set, subPart));
		_events.Get<Action<ContiguousPathSet, IntRect>>(E_REMOVED_FROM_CONTIGUOUS_PATH_SET)?.Invoke(set, subPart);
	}

	/// <summary>
	/// Should be called ONLY BY A crew when that crew enters this part.
	/// </summary>
	void ShipCrew.IPartMembers.OnCrewEntered(ShipCrew crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (_crewPresent == null)
		{
			_crewPresent = new List<ShipCrew>();
		}
		_crewPresent.Add(crew);
		_events.Get<Action<ShipCrew>>(E_CREW_ENTERED)?.Invoke(crew);
	}

	/// <summary>
	/// Should be called ONLY BY A crew when that crew leaves this part.
	/// </summary>
	void ShipCrew.IPartMembers.OnCrewLeft(ShipCrew crew)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		_crewPresent.Remove(crew);
		_events.Get<Action<ShipCrew>>(E_CREW_LEFT)?.Invoke(crew);
	}

	/// <summary>
	/// Will be called when this buff receiver receives a new buff that it didn't already have.
	/// </summary>
	/// <param name="buffType">The type of buff received.</param>
	/// <param name="buffValue">The value of the buff received.</param>
	void IBuffReceiver.OnBuffAdded(BuffType buffType, float buffValue)
	{
		if (_buffs == null)
		{
			_buffs = new Dictionary<BuffType, float>();
		}
		_buffs.Add(buffType, buffValue);
		_events.Get<Action<BuffType, float>>(E_BUFF_ADDED)?.Invoke(buffType, buffValue);
	}

	/// <summary>
	/// Will be called when the value of a buff that this buff receiver already had has been changed.
	/// </summary>
	void IBuffReceiver.OnBuffUpdated(BuffType buffType, float buffValue)
	{
		_buffs[buffType] = buffValue;
		_events.Get<Action<BuffType, float>>(E_BUFF_UPDATED)?.Invoke(buffType, buffValue);
	}

	/// <summary>
	/// Will be called when a buff that this receiver had has been removed.
	/// </summary>
	void IBuffReceiver.OnBuffRemoved(BuffType buffType)
	{
		float value = _buffs[buffType];
		_buffs.Remove(buffType);
		_events.Get<Action<BuffType, float>>(E_BUFF_REMOVED)?.Invoke(buffType, value);
	}

	/// <summary>
	/// Will be called when a new buff provider is buffing this receiver.
	/// </summary>
	void IBuffReceiver.OnBuffProviderAdded(BuffType buffType, IBuffProvider provider)
	{
		_events.Get<Action<BuffType, IBuffProvider>>(E_BUFF_PROVIDER_ADDED)?.Invoke(buffType, provider);
	}

	/// <summary>
	/// Will be called when a buff provider is no longer buffing this receiver.
	/// </summary>
	void IBuffReceiver.OnBuffProviderRemoved(BuffType buffType, IBuffProvider provider)
	{
		_events.Get<Action<BuffType, IBuffProvider>>(E_BUFF_PROVIDER_REMOVED)?.Invoke(buffType, provider);
	}

	void IStatusReceiver.OnStatusLocationInfoCreated(IStatusLocationInfo info)
	{
		if (_statuses == null)
		{
			_statuses = new Dictionary<StatusType, IStatusLocationInfo>();
		}
		_statuses.Add(info.StatusType, info);
		info.LocationPopulated += _OnStatusLocationPopulated;
		info.LocationEmptied += _OnStatusLocationEmptied;
		info.CombinedValueChanged += _OnStatusLocationCombinedValueChanged;
		void _OnStatusLocationCombinedValueChanged(object? sender, StatusLocationEventArgs e)
		{
			StatusInfoValueChanged?.Invoke(sender, e);
		}
		void _OnStatusLocationEmptied(object? sender, StatusLocationEventArgs e)
		{
			StatusInfoEmptied?.Invoke(sender, e);
		}
		void _OnStatusLocationPopulated(object? sender, StatusLocationEventArgs e)
		{
			StatusInfoPopulated?.Invoke(sender, e);
		}
	}

	private void AddComponentsNoQueue(IList<PartComponent> components)
	{
		if (components == null)
		{
			throw new ArgumentNullException("components");
		}
		if ((Flags & PartFlags.DebugSavingComponents) != 0)
		{
			throw new InvalidOperationException("Can't modify components while they are being saved.");
		}
		Ship?.PartNetworks.BeginBatchOperation();
		for (int i = 0; i < components.Count; i++)
		{
			PartComponent pc = components[i];
			_components.Add(pc);
			_componentsByID.Add(pc.Rules.ID, pc);
			((IPartComponentMethods)pc).SetAttachedPart(this);
		}
		for (int j = 0; j < components.Count; j++)
		{
			IPartComponentMethods pcm = components[j];
			pcm.OnAddedToPart(this);
			if (Ship != null)
			{
				pcm.OnPartAttaching(Ship);
				pcm.OnPartAttached();
			}
			_events.Get<Action<Part, PartComponent>>(E_COMPONENT_ADDED)?.Invoke(this, components[j]);
		}
		Ship?.PartNetworks.EndBatchOperation();
	}

	private void RemoveComponentsNoQueue(IList<PartComponent> components)
	{
		if (components == null)
		{
			throw new ArgumentNullException("components");
		}
		if ((Flags & PartFlags.DebugSavingComponents) != 0)
		{
			throw new InvalidOperationException("Can't modify components while they are being saved.");
		}
		Ship?.PartNetworks.BeginBatchOperation();
		for (int i = 0; i < components.Count; i++)
		{
			PartComponent pc = components[i];
			_components.Remove(pc);
			_componentsByID.Remove(pc.Rules.ID);
		}
		for (int j = 0; j < components.Count; j++)
		{
			PartComponent pc2 = components[j];
			IPartComponentMethods pcm = pc2;
			if (Ship != null)
			{
				pcm.OnPartDetaching();
				pcm.OnPartDetached(Ship);
			}
			pcm.OnRemovedFromPart(this);
			_events.Get<Action<Part, PartComponent>>(E_COMPONENT_REMOVED)?.Invoke(this, pc2);
			pcm.SetAttachedPart(null);
		}
		Ship?.PartNetworks.EndBatchOperation();
	}

	private float ModifyPenetrationResistance(float resistance)
	{
		if (Statuses == null)
		{
			return resistance;
		}
		foreach (IStatusLocationInfo info in Statuses.Values)
		{
			if (info.Count != 0)
			{
				StatusType.SimpleResistanceRules resistanceModifier = info.StatusType.PenetrationResistanceModifier;
				if (resistanceModifier != null)
				{
					resistance = resistanceModifier.ModifyResistance(this, info, resistance);
				}
			}
		}
		return resistance;
	}

	/// <summary>
	/// Called when the health of this part has been changed.
	/// </summary>
	private void OnHealthChanged(int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		Ship ship = Ship;
		if (newHealth == 0 && ship != null)
		{
			_events.Get<EventHandler<EventArgs>>(E_DESTROYING)?.Invoke(this, EventArgs.Empty);
			_events.Get<EventHandler<EventArgs>>(E_DESTROYED)?.Invoke(this, EventArgs.Empty);
			ship.Sim?.Mode.OnPartDestroyed(ship, this);
		}
		_events.Get<Action<Part, int, int, int, int>>(E_HEALTH_CHANGED)?.Invoke(this, oldHealth, newHealth, oldSalvageDamage, newSalvageDamage);
		ship?.Sim?.Mode.OnPartDamaged(ship, this, oldHealth - newHealth);
	}

	/// <summary>
	/// Called when this part is about to be attached to the specified ship.
	/// </summary>
	protected sealed override void OnAttaching(Ship ship, out bool processComponentModifications)
	{
		processComponentModifications = SetupComponentModificationQueue().HasValue;
		foreach (PartComponent pc in _components)
		{
			((IPartComponentMethods)pc).OnPartAttaching(ship);
		}
		if (Rules.ReceivableBuffs == null)
		{
			return;
		}
		foreach (BuffType buffType in Rules.ReceivableBuffs)
		{
			ship.Parts.GetBuffManager(buffType).AddBuffReceiver(this);
		}
	}

	/// <summary>
	/// Called when this part has been attached to a ship.
	/// </summary>
	protected sealed override void OnAttached(bool processComponentModifications)
	{
		foreach (PartComponent pc in _components)
		{
			((IPartComponentMethods)pc).OnPartAttached();
		}
		if (processComponentModifications)
		{
			ProcessComponentModificationQueue();
		}
		if (_significance != null)
		{
			_significance.Toggle.ToggleChanged += OnSignificanceToggleChanged;
			OnSignificanceToggleChanged(null, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when this part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnDetaching(out bool processComponentModifications)
	{
		if (_significance != null)
		{
			_significance.Toggle.ToggleChanged -= OnSignificanceToggleChanged;
		}
		processComponentModifications = SetupComponentModificationQueue().HasValue;
		foreach (PartComponent pc in _components)
		{
			((IPartComponentMethods)pc).OnPartDetaching();
		}
	}

	/// <summary>
	/// Called when this part has been detached from the specified ship.
	/// </summary>
	protected sealed override void OnDetached(Ship ship, bool processComponentModifications)
	{
		foreach (PartComponent pc in _components)
		{
			((IPartComponentMethods)pc).OnPartDetached(ship);
		}
		if (processComponentModifications)
		{
			ProcessComponentModificationQueue();
		}
		if (Rules.ReceivableBuffs != null)
		{
			foreach (BuffType buffType in Rules.ReceivableBuffs)
			{
				ship.Parts.GetBuffManager(buffType).RemoveBuffReceiver(this);
			}
		}
		_statuses?.Clear();
	}

	/// <summary>
	/// Returns whether the ship has a door at the specified cell and travel direction.
	/// </summary>
	protected override bool ShipHasDoorAt(IntVector2 cell, TravelDirection dir)
	{
		return Ship.Doors.HasDoorAt(cell, dir, (Door d) => !d.IsUnderConstruction);
	}

	/// <summary>
	/// Sets up the component modification queue.
	/// </summary>
	private ComponentModQueueProcessor? SetupComponentModificationQueue(GenericSerialReader? reader = null)
	{
		if (_componentModQueue == null)
		{
			_componentModQueue = TempList<(PartComponent, bool)>.Alloc();
			return new ComponentModQueueProcessor(this, reader);
		}
		return null;
	}

	/// <summary>
	/// Processes and then disposes the component modification queue.
	/// </summary>
	private void ProcessComponentModificationQueue(GenericSerialReader? reader = null)
	{
		TempList<(PartComponent, bool)> queue = _componentModQueue;
		_componentModQueue = null;
		if (queue.Count > 0)
		{
			using TempList<PartComponent> toAdd = TempList<PartComponent>.Alloc();
			using TempList<PartComponent> toRemove = TempList<PartComponent>.Alloc();
			for (int i = 0; i < queue.Count; i++)
			{
				(PartComponent, bool) tuple = queue[i];
				var (component, _) = tuple;
				if (tuple.Item2)
				{
					if (!toRemove.Remove(component))
					{
						toAdd.Add(component);
					}
				}
				else if (!toAdd.Remove(component))
				{
					toRemove.Add(component);
				}
			}
			if (toRemove.Count > 0 || toAdd.Count > 0)
			{
				using (SetupComponentModificationQueue())
				{
					if (toRemove.Count > 0)
					{
						RemoveComponentsNoQueue(toRemove);
					}
					if (toAdd.Count > 0)
					{
						AddComponentsNoQueue(toAdd);
					}
				}
			}
			if (reader != null)
			{
				using (SetupComponentModificationQueue(reader))
				{
					foreach (PartComponent pc in toAdd)
					{
						if (pc.HasSaveState)
						{
							string path = "Components/" + pc.Rules.SerialID;
							if (reader.TryGetReaderForPath(path, out GenericSerialReader componentReader))
							{
								pc.ReadFrom(componentReader);
							}
						}
					}
				}
			}
		}
		queue.Dispose();
	}

	/// <summary>
	/// Renews the salvage progress media effects for this part.
	/// </summary>
	private void RenewSalvageProgressEffects()
	{
		SimRoot sim;
		SalvageEffectsState state;
		if (Rules.SalvageProgressMediaEffects != null && IsWithinSightOfLocalPlayer)
		{
			sim = Sim;
			if (s_salvageEffects.TryGetValue(this, out state))
			{
				state.Effects.Parameters.Intensity = (float)SalvageDamage / (float)Rules.MaxHealth;
				state.Effects.Location = WorldPhysicalCenter;
				state.Effects.Rotation = WorldDirection;
				state.Effects.Parameters.FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(state.Effects.Location);
				state.Effects.Parameters.WorldVelocity = state.Effects.Parameters.FrameOfReference;
				state.LastRenewTime = Sim.LogicalTime;
			}
			else
			{
				Vector2 loc = WorldPhysicalCenter;
				MultiMediaEffectNode effects = MultiMediaEffectNode.Alloc(Rules.SalvageProgressMediaEffects, sim, loc, WorldDirection);
				effects.Parameters.FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(loc);
				effects.Parameters.WorldVelocity = effects.Parameters.FrameOfReference;
				effects.Parameters.HitPart = this;
				effects.Parameters.HitShip = Ship;
				effects.Parameters.Intensity = (float)SalvageDamage / (float)Rules.MaxHealth;
				effects.PlayContinuous();
				state = new SalvageEffectsState(effects, sim.LogicalTime);
				s_salvageEffects.Add(this, state);
				sim.BeforeDraw += _CheckEffect;
			}
		}
		void _CheckEffect(object? sender, DrawEventArgs drawEventArgs)
		{
			if (sim.LogicalTime > state.LastRenewTime + Rules.SalvageProgressMediaEffectsTimeout || !ExistsInSim(sim))
			{
				state.Effects.EndContinuous();
				s_salvageEffects.Remove(this);
				sim.BeforeDraw -= _CheckEffect;
			}
		}
	}

	private void OnSignificanceToggleChanged(object? sender, EventArgs e)
	{
		bool oldSignificance = _significance.IsSignificant;
		_significance.Update();
		if (oldSignificance && !_significance.IsSignificant)
		{
			Ship?.Sim?.Mode.OnPartInsignificance(Ship, this);
		}
	}
}

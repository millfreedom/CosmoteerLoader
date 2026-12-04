using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Thrusters;

/// <summary>
/// A part sub-component that exerts a controlled force on the ship as determined by its activation level.
/// </summary>
internal class Thruster : OperationalChainablePartComponent, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Contains methods of ThrusterManager that should only be called by Thruster.
	/// </summary>
	public interface IThrusterManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY A THRUSTER when it becomes operational.
		/// </summary>
		void OnThrusterOperational(Thruster thruster);

		/// <summary>
		/// Should be called ONLY BY A THRUSTER when it becomes non-operational.
		/// </summary>
		void OnThrusterNonOperational(Thruster thruster);

		/// <summary>
		/// Should be called ONLY BY A THRUSTER when it becomes "soft" operational.
		/// </summary>
		void OnThrusterSoftOperational(Thruster thruster);

		/// <summary>
		/// Should be called ONLY BY A THRUSTER when it becomes non-"soft"-operational.
		/// </summary>
		void OnThrusterNonSoftOperational(Thruster thruster);
	}

	private static readonly ConditionalWeakTable<Part, List<Thruster>> s_partThrusters = new ConditionalWeakTable<Part, List<Thruster>>();

	private IResourceStorage[]? _fuelStorages;

	private IPartComponentToggle? _softOperationalToggle;

	[Serialize(Optional = true)]
	private readonly float[] _accumulatedFuelUsages;

	[Serialize(Optional = true)]
	private Time _fuelUsageIntervalRemaining;

	private float? p_force;

	private float? p_minActivation;

	private float? p_maxActivation;

	private Time? p_activationIncreaseTime;

	private Time? p_activationDecreaseTime;

	private Time? p_activationRecoveryTime;

	/// <summary>
	/// Gets the rules for this thruster.
	/// </summary>
	public new ThrusterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ThrusterRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this thruster is operational and not being forced to ramp down to zero.
	/// </summary>
	public bool IsSoftOperational
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					((IThrusterManagerMembers)(Ship?.Thrusters))?.OnThrusterSoftOperational(this);
					return;
				}
				UncomittedActivationLevel = 0f;
				((IThrusterManagerMembers)(Ship?.Thrusters))?.OnThrusterNonSoftOperational(this);
			}
		}
	}

	/// <summary>
	/// Gets or sets the current activation level of this thruster.
	/// </summary>
	[field: Serialize(Alias = "ActivationLevel")]
	public float ActivationLevel
	{
		get;
		set
		{
			value = Mathx.Clamp(value, MinActivation, MaxActivation);
			if (!value.Equals(field))
			{
				field = value;
				ActivationLevelChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets or sets the level to which the activation can immediately recover.
	/// </summary>
	[Serialize(Optional = true)]
	public float ActivationRecoveryLevel
	{
		get;
		set
		{
			if (float.IsNaN(value))
			{
				throw new ArgumentException("Attempting to set ActivationRecoveryLevel to NaN.");
			}
			field = Mathx.Clamp(value, MinActivation, MaxActivation);
		}
	}

	/// <summary>
	/// A temporary variable to store an activation level that has not yet been committed to
	/// the thruster by calling the thruster manager's CommitActivationLevels method.
	/// </summary>
	public float UncomittedActivationLevel
	{
		get;
		set
		{
			if (float.IsNaN(value))
			{
				throw new ArgumentException("Attempting to set UncomittedActivationLevel to NaN.");
			}
			field = Mathx.Clamp(value, MinActivation, MaxActivation);
		}
	}

	/// <summary>
	/// Gets the current force that this thruster can exert.
	/// </summary>
	public float Force
	{
		get
		{
			float valueOrDefault = p_force.GetValueOrDefault();
			if (!p_force.HasValue)
			{
				valueOrDefault = Rules.Force.GetValue(Part, 1f);
				p_force = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets the current minimum activation level that this thruster supports.
	/// </summary>
	public float MinActivation
	{
		get
		{
			float valueOrDefault = p_minActivation.GetValueOrDefault();
			if (!p_minActivation.HasValue)
			{
				valueOrDefault = Rules.MinActivation.GetValue(Part, 1f);
				p_minActivation = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets the current maximum activation level that this thruster supports.
	/// </summary>
	public float MaxActivation
	{
		get
		{
			float valueOrDefault = p_maxActivation.GetValueOrDefault();
			if (!p_maxActivation.HasValue)
			{
				valueOrDefault = Rules.MaxActivation.GetValue(Part, 1f);
				p_maxActivation = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets the current activation increase time of this thruster.
	/// </summary>
	public Time ActivationIncreaseTime
	{
		get
		{
			Time valueOrDefault = p_activationIncreaseTime.GetValueOrDefault();
			if (!p_activationIncreaseTime.HasValue)
			{
				valueOrDefault = Rules.ActivationIncreaseTime.GetValue(Part, 1f);
				p_activationIncreaseTime = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets the current activation decrease time of this thruster.
	/// </summary>
	public Time ActivationDecreaseTime
	{
		get
		{
			Time valueOrDefault = p_activationDecreaseTime.GetValueOrDefault();
			if (!p_activationDecreaseTime.HasValue)
			{
				valueOrDefault = Rules.ActivationDecreaseTime.GetValue(Part, 1f);
				p_activationDecreaseTime = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets the current activation recovery time of this thruster.
	/// </summary>
	public Time ActivationRecoveryTime
	{
		get
		{
			Time valueOrDefault = p_activationRecoveryTime.GetValueOrDefault();
			if (!p_activationRecoveryTime.HasValue)
			{
				valueOrDefault = Rules.ActivationRecoveryTime.GetValue(Part, 1f);
				p_activationRecoveryTime = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Gets the current factor.
	/// </summary>
	float IComponentValueProvider.Value => ActivationLevel * Rules.ValueOutputFactor.GetValue(Part, 1f);

	/// <summary>
	/// Invoked when this thruster's activation level has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ActivationLevelChanged;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
			ActivationLevelChanged += value;
		}
		remove
		{
			ActivationLevelChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new thruster part component.
	/// </summary>
	public Thruster(ThrusterRules rules)
		: base(rules)
	{
		_accumulatedFuelUsages = new float[rules.FuelUsage.Count];
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		Part.Location.GetIntegrityHash(iHash);
		ActivationLevel.GetIntegrityHash(iHash);
		ActivationRecoveryLevel.GetIntegrityHash(iHash);
		IsOperational.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Applies this thruster's force to the ship given its location and current activation level.
	/// </summary>
	public void ApplyForce(out Vector2 wrfAtThruster)
	{
		if (ActivationLevel.Equals(0f))
		{
			wrfAtThruster = default;
			return;
		}
		wrfAtThruster = GetWRFAtThruster() * ActivationLevel;
		Vector2 worldLoc = DetWorldLocation;
		Ship.Physics.Body.ApplyForce(wrfAtThruster, worldLoc);
		if (_fuelStorages == null)
		{
			return;
		}
		Time interval = Sim.FixedUpdater.Interval;
		_fuelUsageIntervalRemaining -= (Time)((float)interval * Mathx.Min(Mathx.Abs(ActivationLevel), 1f));
		float usageFactor = Mathx.Max(1f, Mathx.Abs(ActivationLevel));
		if (!(_fuelUsageIntervalRemaining <= Time.Zero))
		{
			return;
		}
		using TempArray<IResourceStorage> storages = TempArray<IResourceStorage>.AllocExact(_fuelStorages.Length);
		for (int i = 0; i < _fuelStorages.Length; i++)
		{
			storages.Array[i] = _fuelStorages[i];
		}
		for (int j = 0; j < storages.Array.Length; j++)
		{
			ref float accumulated = ref _accumulatedFuelUsages[j];
			accumulated += Rules.FuelUsage[j].FuelUsagePerSecond.GetValue(Part, 1f) * usageFactor;
			int fuelUsed = (int)accumulated;
			storages.Array[j].AddResources(-fuelUsed);
			accumulated -= fuelUsed;
		}
		_fuelUsageIntervalRemaining = 1f;
	}

	/// <summary>
	/// Returns the world-relative force at this thruster's location.
	/// </summary>
	public Vector2 GetWRFAtThruster()
	{
		Direction worldRot = DetWorldDirection;
		return Vector2.FromAngle(worldRot) * (0f - Force);
	}

	/// <summary>
	/// Returns the ship-relative force at this thruster's location.
	/// </summary>
	public Vector2 GetSRFAtThruster()
	{
		Direction shipRot = ShipDirection;
		return Vector2.FromAngle(shipRot) * (0f - Force);
	}

	/// <summary>
	/// Returns the world-relative force exerted on the ship by this thruster.
	/// </summary>
	public Vector3 GetWRF()
	{
		Vector2 worldCenter = Ship.Physics.Body.WorldCenter;
		Vector2 wrfAtThruster = GetWRFAtThruster();
		Vector2 worldLoc = DetWorldLocation;
		return new Vector3(wrfAtThruster.X, wrfAtThruster.Y, wrfAtThruster.Y * (worldLoc.X - worldCenter.X) - wrfAtThruster.X * (worldLoc.Y - worldCenter.Y));
	}

	/// <summary>
	/// Returns the ship-relative force exerted on the ship by this thruster.
	/// </summary>
	public Vector3 GetSRF()
	{
		Vector2 localCenter = Ship.Physics.Body.LocalCenter;
		Vector2 srfAtThruster = GetSRFAtThruster();
		Vector2 localLoc = ShipLocation * Ship.Scale;
		return new Vector3(srfAtThruster.X, srfAtThruster.Y, srfAtThruster.Y * (localLoc.X - localCenter.X) - srfAtThruster.X * (localLoc.Y - localCenter.Y));
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		if (_fuelStorages != null)
		{
			for (int i = 0; i < _fuelStorages.Length; i++)
			{
				PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_fuelStorages[i], $"#{i}");
			}
		}
	}

	/// <summary>
	/// Returns all of the Thruster objects attached to the specified part.
	/// </summary>
	public static IEnumerable<Thruster> GetAllOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partThrusters.TryGetValue(part, out List<Thruster> partThrusters))
		{
			return partThrusters;
		}
		return Enumerable.Empty<Thruster>();
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart3(Part part)
	{
		ID<PartComponentRules>? softOperationalToggle = Rules.SoftOperationalToggle;
		if (softOperationalToggle.HasValue)
		{
			ID<PartComponentRules> softOperationalToggle2 = softOperationalToggle.GetValueOrDefault();
			_softOperationalToggle = part.GetComponent<IPartComponentToggle>(softOperationalToggle2);
			_softOperationalToggle.ToggleChanged += OnSoftOperationalToggleChanged;
		}
		if (Rules.FuelUsage.Count > 0)
		{
			_fuelStorages = new IResourceStorage[Rules.FuelUsage.Count];
			for (int i = 0; i < _fuelStorages.Length; i++)
			{
				_fuelStorages[i] = part.GetComponent<IResourceStorage>(Rules.FuelUsage[i].FuelStorage);
			}
		}
		List<Thruster> partThrusters = s_partThrusters.GetValue(part, (Part _) => new List<Thruster>());
		partThrusters.Add(this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart3(Part part)
	{
		_fuelStorages = null;
		if (_softOperationalToggle != null)
		{
			_softOperationalToggle.ToggleChanged -= OnSoftOperationalToggleChanged;
			_softOperationalToggle = null;
		}
		if (!s_partThrusters.TryGetValue(part, out List<Thruster> partThrusters) || !partThrusters.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with a part.");
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected override void OnOperational()
	{
		((IThrusterManagerMembers)Ship.Thrusters).OnThrusterOperational(this);
		IsSoftOperational = _softOperationalToggle?.IsToggleOn ?? true;
		if (Rules.Force.IsModifiable || Rules.MinActivation.IsModifiable || Rules.MaxActivation.IsModifiable || Rules.ActivationIncreaseTime.IsModifiable || Rules.ActivationDecreaseTime.IsModifiable || Rules.ActivationRecoveryTime.IsModifiable)
		{
			Part.BuffAdded += OnPartBuffsChanged;
			Part.BuffUpdated += OnPartBuffsChanged;
			Part.BuffRemoved += OnPartBuffsChanged;
			p_force = null;
			p_minActivation = null;
			p_maxActivation = null;
			p_activationIncreaseTime = null;
			p_activationDecreaseTime = null;
			p_activationRecoveryTime = null;
		}
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		if (Rules.Force.IsModifiable || Rules.MinActivation.IsModifiable || Rules.MaxActivation.IsModifiable || Rules.ActivationIncreaseTime.IsModifiable || Rules.ActivationDecreaseTime.IsModifiable)
		{
			Part.BuffAdded -= OnPartBuffsChanged;
			Part.BuffUpdated -= OnPartBuffsChanged;
			Part.BuffRemoved -= OnPartBuffsChanged;
		}
		IsSoftOperational = false;
		((IThrusterManagerMembers)Ship.Thrusters).OnThrusterNonOperational(this);
		if (!Ship.StructureContiguity.IsSplitting)
		{
			ActivationLevel = 0f;
			ActivationRecoveryLevel = 0f;
		}
	}

	/// <summary>
	/// Called when the state of the SoftOperationalToggle has changed.
	/// </summary>
	private void OnSoftOperationalToggleChanged(object? sender, EventArgs e)
	{
		IsSoftOperational = IsOperational && _softOperationalToggle.IsToggleOn;
	}

	/// <summary>
	/// Called when the part's buffs have changed.
	/// </summary>
	private void OnPartBuffsChanged(BuffType buffType, float buffValue)
	{
		bool clearCached = false;
		if (Rules.Force.IsModifiedBy(buffType))
		{
			p_force = null;
			clearCached = true;
		}
		if (Rules.MinActivation.IsModifiedBy(buffType))
		{
			p_minActivation = null;
			clearCached = true;
		}
		if (Rules.MaxActivation.IsModifiedBy(buffType))
		{
			p_maxActivation = null;
			clearCached = true;
		}
		if (Rules.ActivationIncreaseTime.IsModifiedBy(buffType))
		{
			p_activationIncreaseTime = null;
			clearCached = true;
		}
		if (Rules.ActivationDecreaseTime.IsModifiedBy(buffType))
		{
			p_activationDecreaseTime = null;
			clearCached = true;
		}
		if (Rules.ActivationRecoveryTime.IsModifiedBy(buffType))
		{
			p_activationRecoveryTime = null;
			clearCached = true;
		}
		if (Rules.ValueOutputFactor.IsModifiedBy(buffType))
		{
			ActivationLevelChanged?.Invoke(this, EventArgs.Empty);
		}
		if (clearCached && IsOperational)
		{
			Ship.Thrusters.ClearCachedAccelerations();
		}
	}
}

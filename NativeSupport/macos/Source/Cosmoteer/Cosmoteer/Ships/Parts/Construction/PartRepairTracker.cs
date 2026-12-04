using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Construction;

/// <summary>
/// Tracks the repair progress of a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartRepairTracker : PartComponent
{
	/// <summary>
	/// Implements PartComponentRules for PartRepairTracker components.
	/// </summary>
	public class RepairTrackerRules : PartComponentRules
	{
		private static readonly ConditionalWeakTable<PartRules, RepairTrackerRules> s_rulesByPart = new ConditionalWeakTable<PartRules, RepairTrackerRules>();

		/// <summary>
		/// Returns the RepairTrackerRules object for the specified PartRules.
		/// </summary>
		public static RepairTrackerRules GetRulesForPart(PartRules part)
		{
			if (part == null)
			{
				throw new ArgumentNullException("part");
			}
			return s_rulesByPart.GetValue(part, (PartRules pr) =>
			{
				using SerialState serialState = SerialState.BeginOperation();
				serialState.SetCustomObject(new ID<PartComponentRules>("RepairTracker"));
				serialState.SetCustomObject(pr);
				RepairTrackerRules repairTrackerRules = new RepairTrackerRules();
				repairTrackerRules.SetSerialID();
				return repairTrackerRules;
			});
		}
	}

	public class SoftRepairChangeEventArgs(Part part, bool needsSoftRepairs) : EventArgs
	{
		public Part Part { get; } = part;

		public bool NeedsSoftRepairs { get; } = needsSoftRepairs;
	}

	private static readonly ConditionalWeakTable<Part, PartRepairTracker> s_trackers = new ConditionalWeakTable<Part, PartRepairTracker>();

	private static readonly ConditionalWeakTable<Ship, EventHandler<SoftRepairChangeEventArgs>?> s_softRepairsChangedEvents = new ConditionalWeakTable<Ship, EventHandler<SoftRepairChangeEventArgs>>();

	[Serialize(Optional = true, ReadContentOnly = true, Alias = "StoredResources")]
	private readonly Dictionary<ID<ResourceRules>, int> _resourcedNeeded = new Dictionary<ID<ResourceRules>, int>();

	private bool _doingRepair;

	private float _workProgressToNextHealth;

	private readonly List<ISoftRepair> _blockingSoftRepairs = new List<ISoftRepair>();

	private readonly List<ISoftRepair> _softRepairs = new List<ISoftRepair>();

	/// <summary>
	/// Returns the maximum health to which the part can be repaired given the current required resources.
	/// </summary>
	public int MaxRepairHealth
	{
		get
		{
			float maxFraction = 1f;
			bool builtByPlayer = (Part.Flags & PartFlags.BuiltByPlayer) != 0;
			(ID<ResourceRules>, int)[] resources = Part.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				(ID<ResourceRules>, int) tuple = resources[i];
				ID<ResourceRules> type = tuple.Item1;
				int buildCost = tuple.Item2;
				ResourceRules rr = type.GetResourceRules();
				int fullRepairCost = Sim.Mode.GetRepairCost(rr, buildCost, 1f, builtByPlayer);
				if (fullRepairCost > 0)
				{
					int needed = _resourcedNeeded.GetCount(type);
					float f = 1f - (float)needed / (float)fullRepairCost;
					maxFraction = Mathx.Min(f, maxFraction);
				}
			}
			return (int)(maxFraction * (float)Part.Rules.MaxHealth);
		}
	}

	public bool NeedsRepairWork
	{
		get
		{
			if (Part.Health >= MaxRepairHealth)
			{
				return NeedsSoftRepairs();
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	public event EventHandler<EventArgs>? TrackerRemoved;

	/// <summary>
	/// Initializes a new PartRepairTracker.
	/// </summary>
	public PartRepairTracker(PartRules partRules)
		: base(RepairTrackerRules.GetRulesForPart(partRules))
	{
	}

	/// <summary>
	/// Increases repair progress of the part by the specified time and work speed.
	/// </summary>
	public void DoRepair(Time dt, float workPerSecond)
	{
		float workPerHealth = Part.Rules.WorkPerRepairedHealth ?? Ship.Rules.DefaultWorkPerRepairedHealth;
		float workBudget = workPerSecond * (float)dt;
		bool neededSoftRepairs = NeedsSoftRepairs();
		workBudget = _DoBlockingSoftRepairs(workBudget);
		if (!(workBudget <= 0f))
		{
			_DoSimultaneousSoftRepairs(workBudget);
			Part targetPart = Part;
			float totalHealthWork = workBudget + _workProgressToNextHealth;
			int healthRepaired = (int)(totalHealthWork / workPerHealth);
			_workProgressToNextHealth = totalHealthWork % workPerHealth;
			int newHealth = Mathx.Min(Part.Health + healthRepaired, MaxRepairHealth);
			if (newHealth > Part.Health)
			{
				_doingRepair = true;
				Part.Health = newHealth;
				_doingRepair = false;
			}
			if (neededSoftRepairs)
			{
				OnSoftRepairsChanged(targetPart, NeedsSoftRepairs());
			}
			if (Part != null && ShouldRemoveFromPart(Part))
			{
				RemoveTracker();
			}
		}
		float _DoBlockingSoftRepairs(float budget)
		{
			if (_blockingSoftRepairs.Count == 0)
			{
				return budget;
			}
			for (int i = _blockingSoftRepairs.Count - 1; i >= 0; i--)
			{
				WorkResult result = _blockingSoftRepairs[i].DoWork(budget);
				budget -= result.ConsumedWork;
				if (result.Completed)
				{
					_blockingSoftRepairs.RemoveAt(i);
				}
				if (budget <= 0f)
				{
					return 0f;
				}
			}
			return budget;
		}
		void _DoSimultaneousSoftRepairs(float budget)
		{
			for (int i = _softRepairs.Count - 1; i >= 0; i--)
			{
				if (_softRepairs[i].DoWork(budget).Completed)
				{
					_softRepairs.RemoveAt(i);
				}
			}
		}
	}

	public void CompleteRepair()
	{
		bool neededSoftRepairs = NeedsSoftRepairs();
		foreach (ISoftRepair blockingRepair in _blockingSoftRepairs)
		{
			blockingRepair.CompleteWork();
		}
		_blockingSoftRepairs.Clear();
		foreach (ISoftRepair softRepair in _softRepairs)
		{
			softRepair.CompleteWork();
		}
		_softRepairs.Clear();
		if (neededSoftRepairs)
		{
			OnSoftRepairsChanged(Part, needsSoftRepairs: false);
		}
		Part.Health = Part.Rules.MaxHealth;
	}

	public int? GetRequestedCrewCountOverride()
	{
		int? total = null;
		foreach (ISoftRepair softRepair in _blockingSoftRepairs)
		{
			int? requestedCrewOverride = softRepair.RequestedCrewOverride;
			if (requestedCrewOverride.HasValue)
			{
				int count = requestedCrewOverride.GetValueOrDefault();
				int valueOrDefault = total.GetValueOrDefault();
				if (!total.HasValue)
				{
					valueOrDefault = 0;
					total = valueOrDefault;
				}
				total += count;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the number of resources of the specified type that still need to be delivered to the part for full repairs.
	/// </summary>
	public int GetRemainingResourcesNeeded(ID<ResourceRules> resourceType)
	{
		return _resourcedNeeded.GetCount(resourceType);
	}

	/// <summary>
	/// Receives the specified amount of resources to be used to construct the part.
	/// </summary>
	/// <returns>The amount of resources received from the crew.</returns>
	public int ReceiveResources(ID<ResourceRules> resourceType, int amount, bool playSound)
	{
		int needed = GetRemainingResourcesNeeded(resourceType);
		amount = Mathx.Min(amount, needed);
		if (amount > 0)
		{
			_resourcedNeeded.AddCount(resourceType, -amount);
			if (playSound)
			{
				PlayOneShotMediaEffects(resourceType.GetResourceRules().StackReceiveMediaEffects);
			}
		}
		return amount;
	}

	public void RegisterSoftRepair(ISoftRepair softRepair)
	{
		bool neededSoftRepairs = NeedsSoftRepairs();
		GetSoftRepairsList(softRepair.Rules).Add(softRepair);
		if (!neededSoftRepairs)
		{
			OnSoftRepairsChanged(Part, needsSoftRepairs: true);
		}
	}

	public bool DeregisterSoftRepair(ISoftRepair softRepair)
	{
		if (Part != null)
		{
			List<ISoftRepair> list = GetSoftRepairsList(softRepair.Rules);
			if (list != null && list.Count > 0)
			{
				bool removed = list.Remove(softRepair);
				if (!NeedsSoftRepairs())
				{
					OnSoftRepairsChanged(Part, needsSoftRepairs: false);
				}
				if (ShouldRemoveFromPart(Part))
				{
					RemoveTracker();
					return true;
				}
				return removed;
			}
		}
		return false;
	}

	public bool NeedsRepairs()
	{
		if (!(Part.DamageFraction > 0f))
		{
			return NeedsSoftRepairs();
		}
		return true;
	}

	public bool NeedsSoftRepairs()
	{
		if (_blockingSoftRepairs.Count <= 0)
		{
			return _softRepairs.Count > 0;
		}
		return true;
	}

	public static void CompleteRepair(Part partToRepair)
	{
		PartRepairTracker tracker = GetRepairTracker(partToRepair);
		if (tracker != null)
		{
			tracker.CompleteRepair();
		}
		else
		{
			partToRepair.Health = partToRepair.Rules.MaxHealth;
		}
	}

	/// <summary>
	/// Returns the PartRepairTracker for the specified part, or null if it doesn't have one.
	/// </summary>
	public static PartRepairTracker? GetRepairTracker(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		s_trackers.TryGetValue(part, out PartRepairTracker tracker);
		return tracker;
	}

	/// <summary>
	/// Returns the PartRepairTracker for the specified part, creating it if necessary.
	/// Will throw an exception if the specified part is under construction.
	/// </summary>
	public static PartRepairTracker GetOrCreateRepairTracker(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (part.IsUnderConstruction)
		{
			throw new InvalidOperationException("Cannot create a PartRepairTracker for a part that is under construction.");
		}
		if (!s_trackers.TryGetValue(part, out PartRepairTracker tracker))
		{
			tracker = new PartRepairTracker(part.Rules);
			part.AddComponent(tracker);
		}
		return tracker;
	}

	public static void AddSoftRepairsChangedListener(Ship ship, EventHandler<SoftRepairChangeEventArgs> listener)
	{
		s_softRepairsChangedEvents.TryGetValue(ship, out EventHandler<SoftRepairChangeEventArgs> handler);
		handler = (EventHandler<SoftRepairChangeEventArgs>)Delegate.Combine(handler, listener);
		s_softRepairsChangedEvents.AddOrUpdate(ship, handler);
	}

	public static void RemoveSoftRepairsChangedListener(Ship ship, EventHandler<SoftRepairChangeEventArgs> listener)
	{
		if (s_softRepairsChangedEvents.TryGetValue(ship, out EventHandler<SoftRepairChangeEventArgs> handler))
		{
			handler = (EventHandler<SoftRepairChangeEventArgs>)Delegate.Remove(handler, listener);
			s_softRepairsChangedEvents.AddOrUpdate(ship, handler);
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart(Part part)
	{
		s_trackers.Add(part, this);
		bool builtByPlayer = (part.Flags & PartFlags.BuiltByPlayer) != 0;
		part.HealthChanged += OnPartHealthChanged;
		SimModeManager simMode = (Sim ?? _GetSerialObjectOrNull<SimRoot>())?.Mode ?? _GetSerialObjectOrNull<SimModeManager>();
		if (simMode != null)
		{
			(ID<ResourceRules>, int)[] resources = part.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				(ID<ResourceRules>, int) tuple = resources[i];
				ID<ResourceRules> type = tuple.Item1;
				int buildCost = tuple.Item2;
				ResourceRules rr = type.GetResourceRules();
				int cost = simMode.GetRepairCost(rr, buildCost, part.NonSalvageDamageFraction, builtByPlayer);
				_resourcedNeeded.SetCount(type, cost);
			}
		}
		static T? _GetSerialObjectOrNull<T>() where T : class
		{
			if (SerialState.CurrentOperation == null)
			{
				return null;
			}
			if (!SerialState.CurrentOperation.TryGetCustomObject<T>(out var obj))
			{
				return null;
			}
			return obj;
		}
	}

	protected override void OnPartAttached()
	{
		if (_resourcedNeeded.Count <= 0 && Part.Damage != 0)
		{
			if (Ship.Sim != null)
			{
				Initialize();
			}
			else
			{
				Ship.Parented += InitializeOnShipParentedToSim;
			}
		}
	}

	private void InitializeOnShipParentedToSim(object? _, EventArgs __)
	{
		Ship.Parented -= InitializeOnShipParentedToSim;
		Initialize();
	}

	private void Initialize()
	{
		(ID<ResourceRules>, int)[] resources = Part.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			(ID<ResourceRules>, int) tuple = resources[i];
			ID<ResourceRules> type = tuple.Item1;
			int buildCost = tuple.Item2;
			ResourceRules rr = type.GetResourceRules();
			int cost = Ship.Sim.Mode.GetRepairCost(rr, buildCost, Part.NonSalvageDamageFraction, Part.Flags.HasFlag(PartFlags.BuiltByPlayer));
			_resourcedNeeded.SetCount(type, cost);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart(Part part)
	{
		s_trackers.Remove(part);
		part.HealthChanged -= OnPartHealthChanged;
	}

	/// <summary>
	/// Called when the attached part's health has changed.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		if (ShouldRemoveFromPart(part))
		{
			RemoveTracker();
		}
		else if (!_doingRepair)
		{
			float oldDamageFraction = 1f - (float)(oldHealth + oldSalvageDamage) / (float)part.Rules.MaxHealth;
			float newDamageFraction = 1f - (float)(newHealth + newSalvageDamage) / (float)part.Rules.MaxHealth;
			bool builtByPlayer = (part.Flags & PartFlags.BuiltByPlayer) != 0;
			(ID<ResourceRules>, int)[] resources = part.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				(ID<ResourceRules>, int) tuple = resources[i];
				ID<ResourceRules> type = tuple.Item1;
				int buildCost = tuple.Item2;
				ResourceRules rr = type.GetResourceRules();
				int oldRepairCost = Sim.Mode.GetRepairCost(rr, buildCost, oldDamageFraction, builtByPlayer);
				int newRepairCost = Sim.Mode.GetRepairCost(rr, buildCost, newDamageFraction, builtByPlayer);
				_resourcedNeeded.AddCount(type, newRepairCost - oldRepairCost);
			}
		}
	}

	private void OnSoftRepairsChanged(Part part, bool needsSoftRepairs)
	{
		if (s_softRepairsChangedEvents.TryGetValue(part.Ship, out EventHandler<SoftRepairChangeEventArgs> handler))
		{
			handler?.Invoke(this, new SoftRepairChangeEventArgs(part, needsSoftRepairs));
		}
	}

	private void RemoveTracker()
	{
		bool hadSoftRepairs = _softRepairs.Count > 0 || _blockingSoftRepairs.Count > 0;
		_softRepairs.Clear();
		_blockingSoftRepairs.Clear();
		if (hadSoftRepairs)
		{
			OnSoftRepairsChanged(Part, needsSoftRepairs: false);
		}
		Part.RemoveComponent(this);
		TrackerRemoved?.Invoke(this, EventArgs.Empty);
		TrackerRemoved = null;
	}

	private bool ShouldRemoveFromPart(Part part)
	{
		if (!part.IsDestroyed)
		{
			return !NeedsRepairs();
		}
		return true;
	}

	private List<ISoftRepair> GetSoftRepairsList(SoftRepairRules rules)
	{
		if (rules.RepairType != SoftRepairType.Blocking)
		{
			return _softRepairs;
		}
		return _blockingSoftRepairs;
	}
}

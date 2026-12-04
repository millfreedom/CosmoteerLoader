using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Construction;

/// <summary>
/// Stores the state of a part queued for deconstruction.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class QueuedPartDeconstruction : SimpleShipComponent, ConstructionManager.IQueuedConstructionMembers, IGenericSerializable
{
	/// <summary>
	/// Indicates whether a part is ready to be deconstructed.
	/// </summary>
	public enum ReadyState
	{
		/// <summary>
		/// The part is not ready to be deconstructed.
		/// </summary>
		No,
		/// <summary>
		/// The part may be deconstructed but not fully to the point of removal.
		/// </summary>
		Partial,
		/// <summary>
		/// The part may be fully deconstructed including removal.
		/// </summary>
		Full
	}

	private static readonly ConditionalWeakTable<Ship, List<QueuedPartDeconstruction>> s_lowPriorityDeconstructions = new ConditionalWeakTable<Ship, List<QueuedPartDeconstruction>>();

	private static readonly ConditionalWeakTable<Ship, Wrapper<int>> s_highPriorityReadyDeconstructions = new ConditionalWeakTable<Ship, Wrapper<int>>();

	private readonly Dictionary<ID<ResourceRules>, int> _anticipatedResourceDeltas = new Dictionary<ID<ResourceRules>, int>();

	/// <summary>
	/// Gets the part to be deconstructed.
	/// </summary>
	public Part Part { get; }

	/// <summary>
	/// Gets the SalvageJob that actually deconstructs the part.
	/// </summary>
	public SalvageJob SalvageJob { get; }

	/// <summary>
	/// Gets the anticipated resource deltas needed to construct the part.
	/// </summary>
	public IReadOnlyDictionary<ID<ResourceRules>, int> AnticipatedResourceDeltas => _anticipatedResourceDeltas;

	/// <summary>
	/// Gets whether the part is ready to be deconstructed.
	/// </summary>
	public ReadyState IsReady { get; private set; }

	/// <summary>
	/// Creates a QueuedPartDeconstruction for the specified part.
	/// </summary>
	public QueuedPartDeconstruction(Part part)
		: base(part.Ship)
	{
		Part = part;
		SimRoot sim = part.Sim ?? SerialState.CurrentOperation.GetCustomObject<SimRoot>();
		(ID<ResourceRules>, int)[] resources = part.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			ID<ResourceRules> type = resources[i].Item1;
			int expected = sim.Nuggets.GetExpectedResourceDrop(type, part, includeUnderlying: true);
			_anticipatedResourceDeltas.AddCount(type, expected);
		}
		SalvageJob = new SalvageJob(part, null, autoCancel: false, isDeconstruction: true, new MPValue<bool>(value: true));
		if (part.Rules.IsLowPriorityDeconstruction)
		{
			List<QueuedPartDeconstruction> list = s_lowPriorityDeconstructions.GetOrCreateValue(Ship);
			list.Add(this);
		}
		part.HealthChanged += OnPartHealthChanged;
	}

	/// <summary>
	/// Reads a new QueuedPartDeconstruction from the specified reader.
	/// </summary>
	/// <param name="reader"></param>
	[GenericConstructor]
	protected QueuedPartDeconstruction(GenericSerialReader reader)
		: this(reader.ReadFromPath<Part>("Part"))
	{
		reader.TryReadContentFromPath("SalvageJob", SalvageJob);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Part", Part);
		writer.WriteToPath("SalvageJob", SalvageJob);
	}

	/// <summary>
	/// Returns all of the low-priority part deconstructions that are queued for the specified ship.
	/// </summary>
	public static IReadOnlyList<QueuedPartDeconstruction> GetLowPriorityDeconstructions(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		return s_lowPriorityDeconstructions.GetOrCreateValue(ship);
	}

	/// <summary>
	/// Re-checks whether the part is ready to be deconstructed and updates the job as appropriate.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.RefreshReady(bool? forceReady)
	{
		ReadyState wasReady = IsReady;
		IsReady = ((!forceReady.HasValue) ? ((ReadyState?)null) : new ReadyState?((forceReady == true) ? ReadyState.Full : ReadyState.No)) ?? GetIsReady();
		if (wasReady == ReadyState.No && IsReady != ReadyState.No)
		{
			Ship.Jobs.AddJob(SalvageJob);
			if (!Part.Rules.IsLowPriorityDeconstruction)
			{
				s_highPriorityReadyDeconstructions.GetValue(Ship, (Ship _) => new Wrapper<int>(0)).Value++;
			}
		}
		else
		{
			if (wasReady == ReadyState.No || IsReady != ReadyState.No)
			{
				return;
			}
			Ship.Jobs.RemoveJob(SalvageJob, unassignCrew: true);
			if (!Part.Rules.IsLowPriorityDeconstruction)
			{
				s_highPriorityReadyDeconstructions.GetValue(Ship, (Ship _) => new Wrapper<int>(0)).Value--;
			}
		}
	}

	/// <summary>
	/// Should be called when part deconstruction is canceled.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.OnRemoved()
	{
		((ConstructionManager.IQueuedConstructionMembers)this).RefreshReady((bool?)false);
		if (Part.Rules.IsLowPriorityDeconstruction)
		{
			List<QueuedPartDeconstruction> list = s_lowPriorityDeconstructions.GetOrCreateValue(Ship);
			bool removed = list.Remove(this);
		}
		Part.HealthChanged -= OnPartHealthChanged;
	}

	/// <summary>
	/// Returns whether the part is ready to be deconstructed.
	/// </summary>
	private ReadyState GetIsReady()
	{
		if (Part.IsDestroyed || Part.Ship != Ship)
		{
			return ReadyState.Full;
		}
		if (!Ship.ConstructionManager.IsActive)
		{
			return ReadyState.No;
		}
		if (Part.Rules.IsLowPriorityDeconstruction && !Ship.ConstructionManager.HasHighPriorityParts)
		{
			ConstructionManager cm = Ship.ConstructionManager;
			if (!cm.HasSinksNeedingResources && (cm.QueuedPartConstructions.Any((QueuedPartConstruction qpc) => qpc.IsReady) || cm.QueuedDoorConstructions.Any((QueuedDoorConstruction qdc) => qdc.IsReady) || cm.QueuedPartRepairs.Any((QueuedPartRepair qpr) => qpr.IsReady)))
			{
				return ReadyState.No;
			}
			Wrapper<int> wrapper = s_highPriorityReadyDeconstructions.GetValue(Ship, (Ship _) => new Wrapper<int>(0));
			if (wrapper.Value > 0)
			{
				return ReadyState.No;
			}
		}
		if (Part.Rules.IsUnderlying && Part.Rules.TempConstructionPartPerTile == default(ID<PartRules>))
		{
			if (Ship.StructureContiguity.WillRemainContiguousIfRemoved(Part))
			{
				return ReadyState.Full;
			}
			if (Part.Health > 1)
			{
				return ReadyState.Partial;
			}
			return ReadyState.No;
		}
		return ReadyState.Full;
	}

	/// <summary>
	/// Called when the part's health has changed.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		if (newHealth > 0)
		{
			(ID<ResourceRules>, int)[] resources = part.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				ID<ResourceRules> type = resources[i].Item1;
				int oldDelta = _anticipatedResourceDeltas.GetCount(type);
				int newDelta = part.Sim.Nuggets.GetExpectedResourceDrop(type, part, includeUnderlying: true);
				_anticipatedResourceDeltas[type] = newDelta;
				Ship.ConstructionManager.AddAnticipatedResourceDelta(type, newDelta - oldDelta);
			}
			if (newHealth == 1 && IsReady == ReadyState.Partial)
			{
				((ConstructionManager.IQueuedConstructionMembers)this).RefreshReady((bool?)null);
				Ship.ConstructionManager.TrySpawnTempConstructionTiles(Part.Location);
			}
		}
	}
}

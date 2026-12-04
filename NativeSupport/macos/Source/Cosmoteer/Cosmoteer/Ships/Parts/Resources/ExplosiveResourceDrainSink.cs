using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Acts as a "lightning rod" for ExplosiveResourceDrain components, absorbing some of the drain.
/// </summary>
internal class ExplosiveResourceDrainSink : OperationalPartComponent
{
	private static readonly ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<Part, List<ExplosiveResourceDrainSink>>> s_partResourceDrainSinks = new ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<Part, List<ExplosiveResourceDrainSink>>>();

	private int _mostRecentDrainRemaining;

	private Time _mostRecentDrainTime;

	/// <summary>
	/// Gets the rules for this ExplosiveResourceDrainSink.
	/// </summary>
	public new ExplosiveResourceDrainSinkRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ExplosiveResourceDrainSinkRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the type of resource stored by this ExplosiveResourceDrainSink.
	/// </summary>
	public ID<ResourceRules> ResourceType => Rules.ResourceType;

	/// <summary>
	/// Gets the amount of drain points this sink can currently absorb.
	/// </summary>
	public int AvailableDrainSink
	{
		get
		{
			double timeSinceLastDrain = Mathx.Max((double)(Sim.LogicalTime - _mostRecentDrainTime), (double)Time.Epsilon);
			double remaining = (double)_mostRecentDrainRemaining + timeSinceLastDrain * (double)Rules.RecoveryRate.GetValue(Part, 1f);
			return (int)Mathx.Min(remaining, Rules.AbsorbsResourceDrain.GetValue(Part, 1f));
		}
	}

	/// <summary>
	/// Creates a new ExplosiveResourceDrainSink component.
	/// </summary>
	public ExplosiveResourceDrainSink(ExplosiveResourceDrainSinkRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Records the specified amount of drain, which will determine how much can be drained in the future.
	/// </summary>
	public void RecordDrain(int amount)
	{
		_mostRecentDrainRemaining = AvailableDrainSink - amount;
		_mostRecentDrainTime = Sim.LogicalTime;
	}

	/// <summary>
	/// Returns all of the operational ExplosiveResourceDrainSink components of the specified resource type that are attached to the specified part.
	/// </summary>
	public static IEnumerable<ExplosiveResourceDrainSink> GetAllOfTypeOnPart(ID<ResourceRules> resourceType, Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partResourceDrainSinks.TryGetValue(resourceType, out ConditionalWeakTable<Part, List<ExplosiveResourceDrainSink>> resourceTypeSinks) && resourceTypeSinks.TryGetValue(part, out var list))
		{
			return list;
		}
		return Enumerable.Empty<ExplosiveResourceDrainSink>();
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		_mostRecentDrainRemaining = Rules.AbsorbsResourceDrain.GetValue(Part, 1f);
		_mostRecentDrainTime = Sim.LogicalTime;
		ConditionalWeakTable<Part, List<ExplosiveResourceDrainSink>> resourceTypeSinks = s_partResourceDrainSinks.GetOrAdd(ResourceType, (ID<ResourceRules> _) => new ConditionalWeakTable<Part, List<ExplosiveResourceDrainSink>>());
		List<ExplosiveResourceDrainSink> list = resourceTypeSinks.GetValue(Part, (Part _) => new List<ExplosiveResourceDrainSink>());
		list.Add(this);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (!s_partResourceDrainSinks.TryGetValue(ResourceType, out ConditionalWeakTable<Part, List<ExplosiveResourceDrainSink>> resourceTypeSinks) || !resourceTypeSinks.TryGetValue(Part, out var list) || !list.Remove(this))
		{
			throw new InvalidOperationException("Was not associated with part.");
		}
	}
}

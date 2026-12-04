using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Graphics;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Construction;

/// <summary>
/// Tracks the construction progress of a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PartConstructionTracker : OperationalPartComponent, IPartComponentValue, IComponentValueProvider, IPartComponentColor
{
	/// <summary>
	/// Implements PartComponentRules for PartConstructionTracker components.
	/// </summary>
	public class ConstructionTrackerRules : OperationalPartComponentRules
	{
		private static readonly ConditionalWeakTable<PartRules, ConstructionTrackerRules> s_rulesByPart = new ConditionalWeakTable<PartRules, ConstructionTrackerRules>();

		/// <summary>
		/// Returns the ConstructionTrackerRules object for the specified PartRules.
		/// </summary>
		public static ConstructionTrackerRules GetRulesForPart(PartRules part)
		{
			if (part == null)
			{
				throw new ArgumentNullException("part");
			}
			return s_rulesByPart.GetValue(part, (PartRules pr) =>
			{
				using SerialState serialState = SerialState.BeginOperation();
				serialState.SetCustomObject(new ID<PartComponentRules>("ConstructionTracker"));
				serialState.SetCustomObject(pr);
				ConstructionTrackerRules constructionTrackerRules = new ConstructionTrackerRules();
				constructionTrackerRules.SetSerialID();
				return constructionTrackerRules;
			});
		}
	}

	/// <summary>
	/// Stores the state of an active construction progress effect.
	/// </summary>
	private class ConstructionEffectsState
	{
		public readonly MultiMediaEffectNode Effects;

		public Time LastRenewTime;

		public ConstructionEffectsState(MultiMediaEffectNode effects, Time time)
		{
			Effects = effects;
			LastRenewTime = time;
		}
	}

	private static readonly ConditionalWeakTable<Part, PartConstructionTracker> s_trackers = new ConditionalWeakTable<Part, PartConstructionTracker>();

	private static readonly ConditionalWeakTable<Part, ConstructionEffectsState> s_constructionEffects = new ConditionalWeakTable<Part, ConstructionEffectsState>();

	[Serialize(Optional = true, ReadContentOnly = true, Alias = "StoredResources")]
	private readonly Dictionary<ID<ResourceRules>, int> _storedResources = new Dictionary<ID<ResourceRules>, int>();

	private bool _isUpdatingColor;

	private float _lastProgress;

	private int _latestProgressTick = -1;

	private bool _isCompleting;

	private EventHandler<EventArgs>? e_valueChanged;

	/// <summary>
	/// Gets or sets the current progress towards completing construction as a value between 0 and 1.
	/// </summary>
	[field: Serialize(Optional = true, Alias = "Progress")]
	public float Progress
	{
		get;
		set
		{
			value = Mathx.Clamp(value, 0f, MaxProgress);
			if (!value.Equals(field))
			{
				field = value;
				e_valueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Returns the maximum construction progress given the currently delivered resources.
	/// </summary>
	public float MaxProgress
	{
		get
		{
			int totalNeeded = 0;
			int totalStored = 0;
			foreach (var (type, needed) in Part.Rules.ResourcesMinusUnderlying)
			{
				totalNeeded += needed;
				totalStored += _storedResources.GetCount(type);
			}
			return (float)totalStored / (float)totalNeeded;
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
	float IComponentValueProvider.Value => Progress;

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Gets or sets the color of this part.
	/// </summary>
	[Serialize(Optional = true)]
	public Color Color
	{
		get;
		private set
		{
			if (!value.Equals(in field))
			{
				field = value;
				ColorChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	} = Color.Black;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs>? IComponentValueProvider.ValueChanged
	{
		add
		{
			e_valueChanged = (EventHandler<EventArgs>)Delegate.Combine(e_valueChanged, value);
		}
		remove
		{
			e_valueChanged = (EventHandler<EventArgs>)Delegate.Remove(e_valueChanged, value);
		}
	}

	/// <summary>
	/// Invoked when the Color property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ColorChanged;

	/// <summary>
	/// Initializes a new PartConstructionTracker.
	/// </summary>
	public PartConstructionTracker(PartRules partRules)
		: base(ConstructionTrackerRules.GetRulesForPart(partRules))
	{
	}

	/// <summary>
	/// Increases construction progress of the part by the specified number of crew-seconds.
	/// </summary>
	public void DoConstruction(Time dt, float workPerSecond, Vector2 crewWorldLoc, ConstructPartJob? job)
	{
		if (Progress <= 0f)
		{
			Direction dir = Ship.TransformPointFromWorld(crewWorldLoc).DirectionTo(Part.LocalCenter) - (float)Part.Direction;
			Vector2 crewAngle = Vector2.FromAngle(dir);
			Color color = Color;
			color.BA = crewAngle;
			Color = color;
		}
		int tick = Sim.Tick;
		if (tick > _latestProgressTick)
		{
			_lastProgress = Progress;
			_latestProgressTick = tick;
			Color color2 = Color;
			color2.G = Sim.Clock.Time;
			Color = color2;
		}
		float totalRequiredWork = Part.Rules.ConstructionWork ?? (Ship.Rules.DefaultConstructionWorkPerHealth * (float)Part.Rules.MaxHealth);
		float workBudget = workPerSecond * (float)dt;
		float nonUnderlyingFraction = (float)Part.Rules.CostMinusUnderlying / (float)Part.Rules.Cost;
		int oldHP = (int)(Progress * nonUnderlyingFraction * (float)Part.Rules.MaxHealth);
		Progress += workBudget / totalRequiredWork;
		int newHP = (int)(Progress * nonUnderlyingFraction * (float)Part.Rules.MaxHealth);
		int gainedHP = newHP - oldHP;
		Part.AddDamageAndSalvage(-gainedHP, gainedHP);
		BeginColorUpdating(crewWorldLoc);
		RenewConstructionProgressEffects();
		CheckCompleted(job);
	}

	/// <summary>
	/// Instantly finished construction regardless of stored resources or progress.
	/// </summary>
	public async void CompleteConstruction(bool instant, ConstructPartJob? checkJob)
	{
		if (_isCompleting)
		{
			return;
		}
		_isCompleting = true;
		using (Game?.BlockGameSaving())
		{
			Part part = Part;
			PlayOneShotMediaEffects(part.Rules.ConstructionFinishedMediaEffects);
			if (!instant && part.Rules.ConstructionSwapDelay > Time.Zero)
			{
				await Sim.UntilLogicalTimeElapsed(part.Rules.ConstructionSwapDelay);
			}
			Ship ship = part.Ship;
			if (ship?.Sim == null)
			{
				return;
			}
			if (checkJob != null && !checkJob.ExistsInSim(Sim))
			{
				_isCompleting = false;
				Progress = Mathx.BitDecrement(MaxProgress);
				return;
			}
			ship.ConstructionManager.BeginBatchUpdate();
			ship.PartNetworks.BeginBatchOperation();
			ship.Parts.RemovePart(part, PartsManager.CrewAction.None, destroyed: false, removeDoors: false, new PartReplacementInfo?(new PartReplacementInfo(part, replacePerTile: false)));
			Part newPart = ship.Parts.CreatePart(part.Rules, part.Location, part.Rotation, part.FlipX, spawnedFromDestroyed: false, (part.Flags & PartFlags.BuiltByPlayer) != 0);
			newPart.Health = part.Health + part.SalvageDamage;
			ship.PartNetworks.EndBatchOperation();
			ship.ConstructionManager.EndBatchUpdate(newPart.Rect, newPart.GetProhibitedCells(), newPart.Rules.ProhibitedBy, newPart.Rules.IsUnderlying);
		}
	}

	/// <summary>
	/// Returns the number of resources of the specified type that are stored by this PartConstructionTracker.
	/// </summary>
	public int GetStoredResources(ID<ResourceRules> resourceType)
	{
		return _storedResources.GetCount(resourceType);
	}

	/// <summary>
	/// Returns the number of resources of the specified type that still need to be delivered to the part.
	/// </summary>
	public int GetRemainingResourcesNeeded(ID<ResourceRules> resourceType)
	{
		if (Part.Rules.ResourcesMinusUnderlying.TryGetValue(resourceType, out var total))
		{
			int current = _storedResources.GetCount(resourceType);
			return total - current;
		}
		return 0;
	}

	/// <summary>
	/// Returns the total credit value of all the resources that still need to be delivered to the part.
	/// </summary>
	public int GetRemainingCreditCost()
	{
		int total = 0;
		foreach (var (resourceType, _) in Part.Rules.ResourcesMinusUnderlying)
		{
			total += GetRemainingResourcesNeeded(resourceType) * resourceType.GetResourceRules().BuyPrice;
		}
		return total;
	}

	/// <summary>
	/// Receives the specified amount of resources to be used to construct the part.
	/// </summary>
	/// <returns>The amount of resources received from the crew.</returns>
	public int ReceiveResources(ID<ResourceRules> resourceType, int amount, bool playSound, ConstructPartJob? job)
	{
		int needed = GetRemainingResourcesNeeded(resourceType);
		amount = Mathx.Min(amount, needed);
		if (amount > 0)
		{
			_storedResources.AddCount(resourceType, amount);
			if (playSound)
			{
				PlayOneShotMediaEffects(resourceType.GetResourceRules().StackReceiveMediaEffects);
			}
			CheckCompleted(job);
		}
		return amount;
	}

	/// <summary>
	/// Returns the PartConstructionTracker for the specified under-construction part.
	/// Will throw an exception if the part doesn't have a construction tracker (because it's not under construction).
	/// </summary>
	public static PartConstructionTracker GetConstructionTracker(Part part)
	{
		if (s_trackers.TryGetValue(part, out PartConstructionTracker tracker))
		{
			return tracker;
		}
		throw new InvalidOperationException("Specified part does not have a PartConstructionTracker.");
	}

	/// <summary>
	/// Checks to see if construction has completed and, if so, creates the fully-constructed part.
	/// </summary>
	private void CheckCompleted(ConstructPartJob? checkJob)
	{
		if (Progress < 1f)
		{
			return;
		}
		foreach (var (resourceType, needed) in Part.Rules.ResourcesMinusUnderlying)
		{
			int current = _storedResources.GetCount(resourceType);
			if (current < needed)
			{
				return;
			}
		}
		CompleteConstruction(instant: false, checkJob);
	}

	/// <summary>
	/// Registers the update callback for color processing to drive the structure construction shader.
	/// </summary>
	private void BeginColorUpdating(Vector2 crewWorldLoc)
	{
		if (!_isUpdatingColor)
		{
			Ship.Parts.RegisterUpdateCallback(14, OnUpdateColor);
			_isUpdatingColor = true;
		}
	}

	/// <summary>
	/// Unregisters the update callback for color processing to drive the structure construction shader.
	/// </summary>
	private void EndColorUpdating()
	{
		if (_isUpdatingColor)
		{
			Ship.Parts.UnregisterUpdateCallback(14, OnUpdateColor);
			_isUpdatingColor = false;
		}
	}

	/// <summary>
	/// Checks construction progress and passes the relevant data to the color to drive the structure construction shader.
	/// </summary>
	private void OnUpdateColor(SceneRoot root)
	{
		Color color = Color;
		int tick = Sim.Tick;
		if (tick > _latestProgressTick)
		{
			color.R = Progress;
			EndColorUpdating();
		}
		else
		{
			color.R = Mathx.Lerp(_lastProgress, Progress, Sim.FixedUpdater.TValue);
		}
		Color = color;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		Color color = Color;
		color.G = ((SerialState.CurrentOperation == null) ? Sim.Clock.Time : ((Time)(-100f)));
		Color = color;
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		EndColorUpdating();
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		s_trackers.Add(part, this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (!s_trackers.Remove(part))
		{
			throw new Exception("PartConstructionTracker was not associated with a part.");
		}
	}

	/// <summary>
	/// Renews the construction progress media effects for this part.
	/// </summary>
	private void RenewConstructionProgressEffects()
	{
		SimRoot sim;
		ConstructionEffectsState state;
		if (Part.Rules.ConstructionProgressMediaEffects != null && Part.IsWithinSightOfLocalPlayer)
		{
			sim = Sim;
			if (s_constructionEffects.TryGetValue(Part, out state))
			{
				state.Effects.Parameters.Intensity = Progress;
				state.Effects.Location = Part.WorldPhysicalCenter;
				state.Effects.Rotation = Part.WorldDirection;
				state.Effects.Parameters.FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(state.Effects.Location);
				state.Effects.Parameters.WorldVelocity = state.Effects.Parameters.FrameOfReference;
				state.Effects.Parameters.Color = Color;
				state.LastRenewTime = Sim.LogicalTime;
			}
			else
			{
				Vector2 loc = Part.WorldPhysicalCenter;
				MultiMediaEffectNode effects = MultiMediaEffectNode.Alloc(Part.Rules.ConstructionProgressMediaEffects, sim, loc, Part.WorldDirection);
				effects.Parameters.FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(loc);
				effects.Parameters.WorldVelocity = effects.Parameters.FrameOfReference;
				effects.Parameters.HitPart = Part;
				effects.Parameters.HitShip = Ship;
				effects.Parameters.Intensity = Progress;
				effects.Parameters.Color = Color;
				effects.PlayContinuous();
				state = new ConstructionEffectsState(effects, sim.LogicalTime);
				s_constructionEffects.Add(Part, state);
				sim.BeforeDraw += _CheckEffect;
			}
		}
		void _CheckEffect(object? sender, DrawEventArgs drawEventArgs)
		{
			if (sim.LogicalTime > state.LastRenewTime + Part.Rules.ConstructionProgressMediaEffectsTimeout || !Part.ExistsInSim(sim))
			{
				state.Effects.EndContinuous();
				s_constructionEffects.Remove(Part);
				sim.BeforeDraw -= _CheckEffect;
			}
		}
	}
}

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// A part sub-component that can be triggered by the player.
/// </summary>
internal class PartUITrigger : OperationalPartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	private static readonly ConditionalWeakTable<Part, Dictionary<ID<PartTriggerGuiRules>, PartUITrigger>> s_partUITriggers = new ConditionalWeakTable<Part, Dictionary<ID<PartTriggerGuiRules>, PartUITrigger>>();

	private static readonly ConditionalWeakTable<Ship, Dictionary<ID<PartTriggerGuiRules>, List<PartUITrigger>>> s_shipUITriggers = new ConditionalWeakTable<Ship, Dictionary<ID<PartTriggerGuiRules>, List<PartUITrigger>>>();

	private IComponentTriggerProvider? _autoTrigger;

	/// <summary>
	/// Gets the rules for this part UI trigger component.
	/// </summary>
	public new PartUITriggerRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartUITriggerRules>(base.Rules);
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new part UI trigger component.
	/// </summary>
	public PartUITrigger(PartUITriggerRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Invoked whe Triggered event.
	/// </summary>
	public void Trigger()
	{
		Triggered?.Invoke(this, TriggerEventArgs.Default);
	}

	/// <summary>
	/// Returns the PartUITrigger on the specified part matching the specified trigger ID, or null if there is no such trigger.
	/// </summary>
	public static PartUITrigger? GetOnPart(Part part, ID<PartTriggerGuiRules> triggerID)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partUITriggers.TryGetValue(part, out Dictionary<ID<PartTriggerGuiRules>, PartUITrigger> partTriggers) && partTriggers.TryGetValue(triggerID, out var ret))
		{
			return ret;
		}
		return null;
	}

	/// <summary>
	/// Fills the specified collection with all of the triggers on the specified ship matching the specified trigger ID.
	/// </summary>
	public static void GetAllOnShip(Ship ship, ID<PartTriggerGuiRules> triggerID, ICollection<PartUITrigger> triggers)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (triggers == null)
		{
			throw new ArgumentNullException("triggers");
		}
		if (s_shipUITriggers.TryGetValue(ship, out Dictionary<ID<PartTriggerGuiRules>, List<PartUITrigger>> shipTriggers) && shipTriggers.TryGetValue(triggerID, out var triggersList))
		{
			for (int i = 0; i < triggersList.Count; i++)
			{
				triggers.Add(triggersList[i]);
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.AutoTrigger != null)
		{
			_autoTrigger = Rules.AutoTrigger.Get(part);
			_autoTrigger.Triggered += OnAutoTriggered;
		}
		Dictionary<ID<PartTriggerGuiRules>, PartUITrigger> partUITriggers = s_partUITriggers.GetValue(part, (Part _) => new Dictionary<ID<PartTriggerGuiRules>, PartUITrigger>());
		partUITriggers.Add(Rules.TriggerID, this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (_autoTrigger != null)
		{
			_autoTrigger.Triggered -= OnAutoTriggered;
			_autoTrigger = null;
		}
		if (!s_partUITriggers.TryGetValue(part, out Dictionary<ID<PartTriggerGuiRules>, PartUITrigger> partUITriggers) || !partUITriggers.Remove(Rules.TriggerID))
		{
			throw new InvalidOperationException("Wasn't associated with the part.");
		}
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected sealed override void OnPartAttaching(Ship ship)
	{
		Dictionary<ID<PartTriggerGuiRules>, List<PartUITrigger>> shipUITriggers = s_shipUITriggers.GetValue(ship, (Ship _) => new Dictionary<ID<PartTriggerGuiRules>, List<PartUITrigger>>());
		if (!shipUITriggers.TryGetValue(Rules.TriggerID, out var triggers))
		{
			shipUITriggers.Add(Rules.TriggerID, triggers = new List<PartUITrigger>());
		}
		triggers.Add(this);
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetached(Ship ship)
	{
		if (!s_shipUITriggers.TryGetValue(ship, out Dictionary<ID<PartTriggerGuiRules>, List<PartUITrigger>> shipUITriggers) || !shipUITriggers.TryGetValue(Rules.TriggerID, out var triggers) || !triggers.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with the ship.");
		}
		if (triggers.Count == 0)
		{
			shipUITriggers.Remove(Rules.TriggerID);
		}
	}

	/// <summary>
	/// Called when this UI trigger has been automatically triggered.
	/// </summary>
	private void OnAutoTriggered(object? sender, EventArgs e)
	{
		Trigger();
	}
}

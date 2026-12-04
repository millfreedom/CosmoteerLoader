using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// A part sub-component that allows a weapon component to be manually targeted by the player.
/// </summary>
internal class PartUITargeter : OperationalPartComponent
{
	private static readonly ConditionalWeakTable<Part, Dictionary<ID<PartTargeterGuiRules>, PartUITargeter>> s_partUITargeters = new ConditionalWeakTable<Part, Dictionary<ID<PartTargeterGuiRules>, PartUITargeter>>();

	private static readonly ConditionalWeakTable<Ship, Dictionary<ID<PartTargeterGuiRules>, List<PartUITargeter>>> s_shipUITargeters = new ConditionalWeakTable<Ship, Dictionary<ID<PartTargeterGuiRules>, List<PartUITargeter>>>();

	/// <summary>
	/// Gets the rules for this part UI targeter component.
	/// </summary>
	public new PartUITargeterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartUITargeterRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new part UI targeter component.
	/// </summary>
	public PartUITargeter(PartUITargeterRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Returns the PartUITargeter on the specified part matching the specified targeter ID, or null if there is no such targeter.
	/// </summary>
	public static PartUITargeter? GetOnPart(Part part, ID<PartTargeterGuiRules> targeterID)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partUITargeters.TryGetValue(part, out Dictionary<ID<PartTargeterGuiRules>, PartUITargeter> partTargeters) && partTargeters.TryGetValue(targeterID, out var ret))
		{
			return ret;
		}
		return null;
	}

	/// <summary>
	/// Fills the specified collection with all of the targeters on the specified ship matching the specified targeter ID.
	/// </summary>
	public static void GetAllOnShip(Ship ship, ID<PartTargeterGuiRules> targeterID, ICollection<PartUITargeter> targeters)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (targeters == null)
		{
			throw new ArgumentNullException("targeters");
		}
		if (s_shipUITargeters.TryGetValue(ship, out Dictionary<ID<PartTargeterGuiRules>, List<PartUITargeter>> shipTargeters) && shipTargeters.TryGetValue(targeterID, out var targetersList))
		{
			for (int i = 0; i < targetersList.Count; i++)
			{
				targeters.Add(targetersList[i]);
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		Dictionary<ID<PartTargeterGuiRules>, PartUITargeter> partUITargeters = s_partUITargeters.GetValue(part, (Part _) => new Dictionary<ID<PartTargeterGuiRules>, PartUITargeter>());
		partUITargeters.Add(Rules.TargeterID, this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (!s_partUITargeters.TryGetValue(part, out Dictionary<ID<PartTargeterGuiRules>, PartUITargeter> partUITargeters) || !partUITargeters.Remove(Rules.TargeterID))
		{
			throw new InvalidOperationException("Wasn't associated with the part.");
		}
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected sealed override void OnPartAttaching(Ship ship)
	{
		Dictionary<ID<PartTargeterGuiRules>, List<PartUITargeter>> shipUITargeters = s_shipUITargeters.GetValue(ship, (Ship _) => new Dictionary<ID<PartTargeterGuiRules>, List<PartUITargeter>>());
		if (!shipUITargeters.TryGetValue(Rules.TargeterID, out var targeters))
		{
			shipUITargeters.Add(Rules.TargeterID, targeters = new List<PartUITargeter>());
		}
		targeters.Add(this);
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetached(Ship ship)
	{
		if (!s_shipUITargeters.TryGetValue(ship, out Dictionary<ID<PartTargeterGuiRules>, List<PartUITargeter>> shipUITargeters) || !shipUITargeters.TryGetValue(Rules.TargeterID, out var targeters) || !targeters.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with the ship.");
		}
		if (targeters.Count == 0)
		{
			shipUITargeters.Remove(Rules.TargeterID);
		}
	}
}

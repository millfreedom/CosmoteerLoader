using System;
using Cosmoteer.Crew;
using Cosmoteer.Ships.Special;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// An AI comms module that permits the ship to trade with other ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AITradeModule : AICommsModule
{
	/// <summary>
	/// Gets the rules for this AITradeModule.
	/// </summary>
	public AITradeModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AITradeModule with the specified rules.
	/// </summary>
	public AITradeModule(AITradeModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will trade with the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public override bool? WillTrade(Ship caller, Ship callee)
	{
		if (callee.Ftl.IsPreparingToJump)
		{
			return false;
		}
		if (caller.IsEnemiesWith(callee))
		{
			return false;
		}
		if (caller.IsHumanPlayerShip)
		{
			if (callee.TryGetSpecialComponent<SpaceStation>(out var station) && !station.IsOperating)
			{
				return false;
			}
			return Rules.AllowHumanTrade;
		}
		return Rules.AllowNpcTrade;
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will help with construction tasks on the specified 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public override bool? WillHelpWithConstruction(Ship caller, Ship callee)
	{
		SpaceStation station;
		return Rules.HelpWithConstruction && !callee.Ftl.IsPreparingToJump && !caller.IsEnemiesWith(callee) && (!callee.TryGetSpecialComponent<SpaceStation>(out station) || station.IsOperating);
	}

	/// <summary>
	/// Returns whether the ship will allow the specified crew to refill its O2 at the ship's airlocks.
	/// </summary>
	public override bool? WillAllowO2Refill(Ship ship, CrewSoul crew)
	{
		return Rules.AllowO2Refill && !ship.IsEnemiesWith(crew.PlayerIndex);
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AICommsModule Clone(AIParameters? parameters)
	{
		return new AITradeModule(Rules);
	}
}

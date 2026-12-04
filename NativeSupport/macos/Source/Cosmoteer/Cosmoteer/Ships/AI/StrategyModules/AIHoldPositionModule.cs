using System;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to hold its original position.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIHoldPositionModule : AIStrategyModule
{
	[Serialize(Alias = "Location", Optional = true)]
	protected Vector2? _location;

	[Serialize(Alias = "Rotation", Optional = true)]
	protected Direction? _rotation;

	/// <summary>
	/// Gets the rules for this AIHoldPositionModule.
	/// </summary>
	public AIHoldPositionModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIHoldPositionModule with the specified rules.
	/// </summary>
	public AIHoldPositionModule(AIHoldPositionModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_location.GetValueOrDefault().GetIntegrityHash(iHash);
		if (Rules.HoldRotation)
		{
			_rotation.GetValueOrDefault().GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		Vector2 valueOrDefault = _location.GetValueOrDefault();
		if (!_location.HasValue)
		{
			valueOrDefault = ship.DetWorldCenter;
			_location = valueOrDefault;
		}
		if (Rules.HoldRotation)
		{
			Direction valueOrDefault2 = _rotation.GetValueOrDefault();
			if (!_rotation.HasValue)
			{
				valueOrDefault2 = ship.DetRotation;
				_rotation = valueOrDefault2;
			}
		}
		else
		{
			_rotation = null;
		}
		if (ship.Commands.CurConfirmedCommand is MoveCommand mc)
		{
			mc.Location = _location;
			mc.Rotation = _rotation;
		}
		else
		{
			ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), _location, _rotation, CollisionAvoidanceFlags.None, isTentative: false), append: false, confirmed: true);
		}
		return true;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIHoldPositionModule(Rules)
		{
			_location = _location,
			_rotation = _rotation
		};
	}
}

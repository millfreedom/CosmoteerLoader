using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.TacticsModules;

/// <summary>
/// A ship AI tactics module that continuously randomizes the angle of attack.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIRandomAttackAngleModule : AITacticsModule
{
	[Serialize(Optional = true)]
	private Time _nextChangeTime;

	/// <summary>
	/// Gets the rules for this AIRandomAttackAngleModule.
	/// </summary>
	public AIRandomAttackAngleModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIRandomAttackAngleModule with the specified rules.
	/// </summary>
	public AIRandomAttackAngleModule(AIRandomAttackAngleModuleRules rules)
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
		_nextChangeTime.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called to update the angle of attack of the specified AttackCommand.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool UpdateAttackAngle(AttackCommand ac, ShipAI ai)
	{
		if (!ac.FollowAngle.HasValue || ac.Sim.LogicalTime >= _nextChangeTime)
		{
			ac.UseWorldRelativeFollowAngle = true;
			ac.FollowAngle = _GetBaseAngle() + ac.Ship.Rand.Angle(Rules.AttackAngleChangeDelta);
			_nextChangeTime = ac.Sim.LogicalTime + ac.Ship.Rand.Time(Rules.AttackAngleChangeInterval);
		}
		return true;
		Direction _GetBaseAngle()
		{
			if (Rules.CoordinateFlanking)
			{
				using TempList<AttackCommand> attackers = TempList<AttackCommand>.Alloc();
				_GetOtherAttackers(attackers);
				if (attackers.Count > 0)
				{
					Vector2 totalAngle = Vector2.Zero;
					foreach (AttackCommand attacker in attackers)
					{
						if (attacker.UseWorldRelativeFollowAngle)
						{
							Direction? followAngle = attacker.FollowAngle;
							if (followAngle.HasValue)
							{
								Direction d = followAngle.GetValueOrDefault();
								totalAngle -= Vector2.FromAngle(d);
							}
						}
					}
					if (totalAngle != Vector2.Zero)
					{
						return totalAngle.Direction;
					}
				}
			}
			return ac.Target.DetWorldCenter.DirectionTo(ac.Ship.DetWorldCenter);
		}
		void _GetOtherAttackers(List<AttackCommand> attackers)
		{
			int ourPlayer = ai.Ship.Metadata.PlayerIndex;
			foreach (Ship otherShip in ai.Sim.Ships)
			{
				if (otherShip != ai.Ship && otherShip.Metadata.PlayerIndex == ourPlayer && otherShip.Commands.CurConfirmedCommand is AttackCommand ac2 && ac2.Target == ac.Target)
				{
					attackers.Add(ac2);
				}
			}
		}
	}

	/// <summary>
	/// Called to update the rotation and radius of attack of the specified AttackCommand.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool UpdateAttackRadiusAndRotation(AttackCommand ac, ShipAI ai)
	{
		return false;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AITacticsModule Clone(AIParameters? parameters)
	{
		return new AIRandomAttackAngleModule(Rules);
	}
}

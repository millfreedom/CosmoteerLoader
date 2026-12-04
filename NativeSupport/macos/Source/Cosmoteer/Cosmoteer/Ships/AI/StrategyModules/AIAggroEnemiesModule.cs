using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to attack nearby enemies.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIAggroEnemiesModule : AIStrategyModule
{
	[Serialize(Alias = "Target", Optional = true)]
	private Ship? _target;

	[Serialize(Alias = "LastKnownTargetLoc", Optional = true)]
	private Circle? _lastKnownTargetLoc;

	[Serialize(Optional = true)]
	private bool _isRetreating;

	private int? _lastSelfValue;

	private readonly Dictionary<Ship, (float Firepower, Time Time)> _cachedFirepowerRatings = new Dictionary<Ship, (float, Time)>();

	/// <summary>
	/// Gets the rules for this AIAggroEnemiesModule.
	/// </summary>
	public AIAggroEnemiesModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIAggroEnemiesModule with the specified rules.
	/// </summary>
	public AIAggroEnemiesModule(AIAggroEnemiesModuleRules rules)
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
		(_target?.UniqueID ?? default(ObjectID)).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called when the AI's ship is entering stasis.
	/// </summary>
	public override void OnEnteringStasis(Ship ship)
	{
		base.OnEnteringStasis(ship);
		_target = null;
	}

	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		Ship prevTarget = _target;
		_target = FindBestTarget(ship, ai);
		int num2;
		if (!Rules.RotateOnly)
		{
			float? num = ai.Parameters?.TargetUnacquireRangeFromOrigin;
			if (num.HasValue)
			{
				float r = num.GetValueOrDefault();
				num2 = ((ship.DetWorldCenter.DistanceSquaredTo(ai.PreferredOrigin) > r.Squared()) ? 1 : 0);
				goto IL_0074;
			}
		}
		num2 = 0;
		goto IL_0074;
		IL_00d6:
		int num3;
		bool aiOutsideClosestRange = (byte)num3 != 0;
		bool aiOutsideFathestRange;
		if (aiOutsideFathestRange)
		{
			_isRetreating = true;
			if (_target == null)
			{
				Retreat(ship, ai);
			}
			else
			{
				TacticalRetreat(ship, ai);
				_lastKnownTargetLoc = _target.DetWorldBoundingCircle;
			}
		}
		else if (!aiOutsideFathestRange & aiOutsideClosestRange)
		{
			if (_target == null)
			{
				if (_isRetreating || !TryChasingToLastTargetLocation(ship, prevTarget))
				{
					_isRetreating = true;
					Retreat(ship, ai);
				}
			}
			else
			{
				if (_isRetreating)
				{
					TacticalRetreat(ship, ai);
				}
				else
				{
					Attack(ship);
				}
				_lastKnownTargetLoc = _target.DetWorldBoundingCircle;
			}
		}
		else
		{
			_isRetreating = false;
			if (_target == null)
			{
				return TryChasingToLastTargetLocation(ship, prevTarget);
			}
			Attack(ship);
			_lastKnownTargetLoc = _target.DetWorldBoundingCircle;
		}
		return true;
		IL_0074:
		aiOutsideFathestRange = (byte)num2 != 0;
		if (!Rules.RotateOnly)
		{
			float? num = ai.Parameters?.TargetAcquireRangeFromOrigin;
			if (num.HasValue)
			{
				float r2 = num.GetValueOrDefault();
				num3 = ((ship.DetWorldCenter.DistanceSquaredTo(ai.PreferredOrigin) > r2.Squared()) ? 1 : 0);
				goto IL_00d6;
			}
		}
		num3 = 0;
		goto IL_00d6;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIAggroEnemiesModule(Rules)
		{
			_target = _target
		};
	}

	/// <summary>
	/// Finds the best target within sight of the ship on AI tick.
	/// </summary>
	private Ship? FindBestTarget(Ship ship, ShipAI ai)
	{
		SimRoot sim = ship.Sim;
		Vector2 curLoc = ship.DetWorldCenter;
		sim.Mode.ClampAIDestination(ship, ref curLoc);
		if (!curLoc.Equals(ship.DetWorldCenter))
		{
			return null;
		}
		bool acquireInRadar = Rules.AcquireAggroWithinRadar;
		if (!acquireInRadar && Rules.ReleaseAggroWithinRadar)
		{
			int selfValue = ship.BasePhysicalValue;
			int? lastSelfValue = _lastSelfValue;
			if (lastSelfValue.HasValue)
			{
				int lastSelfValue2 = lastSelfValue.GetValueOrDefault();
				if (selfValue < lastSelfValue2)
				{
					acquireInRadar = true;
				}
			}
			_lastSelfValue = selfValue;
		}
		Circle searchArea;
		if (sim.Mode.TeamHasUnlimitedSightRange(ship.Metadata.Team))
		{
			searchArea = new Circle(in Vector2.Zero, float.MaxValue);
		}
		else
		{
			searchArea = (acquireInRadar ? ship.Sensors.DetWorldRadarCircle : ship.Sensors.DetWorldSightCircle);
		}
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		sim.Ships.DetFindIntersectingWith(searchArea, ships, approximate: true, false);
		if (Rules.ReleaseAggroWithinRadar && _target?.Sim != null && !ships.Contains(_target) && _target.DetWorldBoundingCircle.IntersectsWith(ship.Sensors.DetWorldRadarCircle))
		{
			ships.Add(_target);
		}
		IReadOnlyList<Ship> allyShips = sim.Ships.GetShipsForPlayer(ship.Metadata.PlayerIndex);
		using TempHashSet<Ship> targetedByAllies = TempHashSet<Ship>.Alloc();
		foreach (Ship allyShip in allyShips)
		{
			if (allyShip != ship && allyShip.Commands.CurConfirmedCommand is AttackCommand { Target: not null } attackCommand)
			{
				targetedByAllies.Add(attackCommand.Target);
			}
		}
		Ship bestTarget = null;
		float bestTargettingValue = 0f;
		float bestMass = 0f;
		Circle worldBoundingCircle = ship.DetWorldBoundingCircle;
		for (int i = 0; i < ships.Count; i++)
		{
			Ship potentialTarget = ships[i];
			if (potentialTarget == ship)
			{
				continue;
			}
			if (ship.IsAlliesWith(potentialTarget))
			{
				if (potentialTarget.Commands.CurConfirmedCommand is AttackCommand cmd && !ships.Contains(cmd.Target) && cmd.IsValid())
				{
					ships.Add(cmd.Target);
				}
			}
			else
			{
				if (!ship.IsEnemiesWith(potentialTarget) || !sim.Mode.AllowAIToAttack(ship, potentialTarget))
				{
					continue;
				}
				if ((acquireInRadar && _target != potentialTarget) || (Rules.ReleaseAggroWithinRadar && _target == potentialTarget))
				{
					if (!potentialTarget.IsWithinRadarOfPlayer(ship.Metadata.PlayerIndex))
					{
						continue;
					}
				}
				else if (!potentialTarget.IsWithinSightOfPlayer(ship.Metadata.PlayerIndex))
				{
					continue;
				}
				if (!sim.ShouldAIAvoidLocation(potentialTarget.DetWorldCenter, Rules.AvoidableDoodadTags, Rules.AvoidableDoodadBuffer))
				{
					float distFactor = Mathx.Pow(1f / Mathx.Max(worldBoundingCircle.DistanceTo(potentialTarget.DetWorldBoundingCircle), 1f), Rules.TargetDistanceFactorExponent);
					float firepower = GetShipFirepowerRating(potentialTarget);
					sim.Mode.ModifyAIAttackValue(ship, potentialTarget, ref firepower);
					float targettingValue = distFactor * firepower;
					float mass = potentialTarget.Parts.Mass * distFactor;
					if (targetedByAllies.Contains(potentialTarget))
					{
						targettingValue *= Rules.AlreadyTargetedByAllyFactor;
						mass *= Rules.AlreadyTargetedByAllyFactor;
					}
					if (potentialTarget == _target)
					{
						targettingValue *= Rules.TargetSwitchThresholdFactor;
						mass *= Rules.TargetSwitchThresholdFactor;
					}
					if (targettingValue > bestTargettingValue || (object.Equals(targettingValue, bestTargettingValue) && mass > bestMass))
					{
						bestTarget = potentialTarget;
						bestTargettingValue = targettingValue;
						bestMass = mass;
					}
				}
			}
		}
		return bestTarget;
	}

	/// <summary>
	/// Returns the current AI firepower rating for the specified ship.
	/// </summary>
	private float GetShipFirepowerRating(Ship ship)
	{
		SimRoot sim = ship.Sim;
		if (_cachedFirepowerRatings.TryGetValue(ship, out (float, Time) value) && value.Item2 > sim.LogicalTime - Rules.TargetFirepowerCacheTime)
		{
			return value.Item1;
		}
		float totalFirepower = ship.Weapons.GetTotalFirePower();
		_cachedFirepowerRatings[ship] = (totalFirepower, sim.LogicalTime);
		return totalFirepower;
	}

	/// <summary>
	/// Commands the ship to attack on AI tick
	/// </summary>
	private void Attack(Ship ship)
	{
		if (!(ship.Commands.CurConfirmedCommand is AttackCommand ac) || ac.Target != _target)
		{
			ship.Commands.EnqueueCommand(new AttackCommand(ship, ship.Commands.AllocGlobalCommandID(), _target, (!Rules.RotateOnly) ? CollisionAvoidanceFlags.All : CollisionAvoidanceFlags.None, isTentative: false, isConfirmed: true, Rules.RotateOnly), append: false, confirmed: true);
		}
	}

	/// <summary>
	/// Commands the ship to retreat facing the origin on AI tick
	/// </summary>
	private void Retreat(Ship ship, ShipAI ai)
	{
		if (ship.Commands.CurConfirmedCommand is MoveCommand { Location: var location } mc)
		{
			Vector2 v = ai.PreferredOrigin;
			if (location.HasValue && !(location.GetValueOrDefault() != v) && !mc.ForceDestinationRotation)
			{
				return;
			}
		}
		ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), ai.PreferredOrigin, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
	}

	/// <summary>
	/// Commands the ship to retreat facing the target on AI tick
	/// </summary>
	private void TacticalRetreat(Ship ship, ShipAI ai)
	{
		if (ship.Commands.CurConfirmedCommand is MoveCommand { Location: var location } mc)
		{
			Vector2 v = ai.PreferredOrigin;
			if (location.HasValue && !(location.GetValueOrDefault() != v) && mc.ForceDestinationRotation)
			{
				mc.RotationTarget = _target;
				mc.SetWorldRotation(ship.DetWorldCenter.DirectionTo(_target.DetWorldCenter) - (Angle)ship.FlightDirection);
				return;
			}
		}
		ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), ai.PreferredOrigin, null, CollisionAvoidanceFlags.All, isTentative: false, forceDestinationRotation: true), append: false, confirmed: true);
	}

	/// <summary>
	/// AI does the optional searching for the enemy on AI tick
	/// </summary>
	/// <returns>True if AI is chasing the lost target</returns>
	private bool TryChasingToLastTargetLocation(Ship ship, Ship? prevTarget)
	{
		if (Rules.GotoLastKnownTargetLocation && !Rules.RotateOnly)
		{
			Circle? lastKnownTargetLoc = _lastKnownTargetLoc;
			if (lastKnownTargetLoc.HasValue)
			{
				Circle lastLoc = lastKnownTargetLoc.GetValueOrDefault();
				if (!ship.DetWorldBoundingCircle.IntersectsWith(in lastLoc) && !ship.Sim.ShouldAIAvoidLocation(lastLoc.Center, Rules.AvoidableDoodadTags, Rules.AvoidableDoodadBuffer))
				{
					if (ship.Commands.CurConfirmedCommand is MoveCommand { Location: var location })
					{
						Vector2 v = _lastKnownTargetLoc.Value.Center;
						if (location.HasValue && !(location.GetValueOrDefault() != v))
						{
							return true;
						}
					}
					if (prevTarget != null && prevTarget.ExistsInSim(ship.Sim, falseIfNoParts: true, allowNullSim: false, allowIfJumping: true) && prevTarget.IsEnemiesWith(ship))
					{
						ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), lastLoc.Center, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
						return true;
					}
					_lastKnownTargetLoc = null;
				}
			}
		}
		return false;
	}
}

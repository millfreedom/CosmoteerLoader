using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.TargetingModules;

/// <summary>
/// A ship AI targeting module that targets enemy parts based on their value.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIValueTargeterModule : AITargetingModule
{
	[Serialize(Alias = "PartTarget", Optional = true)]
	private Part? _partTarget;

	/// <summary>
	/// Gets the rules for this AIValueTargeterModule.
	/// </summary>
	public AIValueTargeterModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIValueTargeterModule with the specified rules.
	/// </summary>
	public AIValueTargeterModule(AIValueTargeterModuleRules rules)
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
		(_partTarget?.Location ?? new IntVector2(int.MinValue, int.MinValue)).GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called when the AI's ship is entering stasis.
	/// </summary>
	public override void OnEnteringStasis(Ship ship)
	{
		base.OnEnteringStasis(ship);
		_partTarget = null;
	}

	/// <summary>
	/// Assigns targets to any or all of the specified weapons.
	/// Any weapons whose targets have been assigned should be removed from the list.
	/// </summary>
	public override void TargetWeapons(Ship ship, ShipAI ai, List<Weapon> weapons)
	{
		Ship targetShip = (ship.Commands.CurConfirmedCommand as AttackCommand)?.Target;
		if (targetShip?.Physics.Body != null)
		{
			if (_partTarget != null && (_partTarget.Ship == null || _partTarget.Ship != targetShip))
			{
				_partTarget = null;
			}
			_partTarget = FindBestPartTarget(ship, targetShip);
		}
		else
		{
			_partTarget = null;
		}
		if (_partTarget == null)
		{
			return;
		}
		for (int i = weapons.Count - 1; i >= 0; i--)
		{
			Weapon w = weapons[i];
			if (!w.Rules.IsShipWideExplicitTargetingSuppressed(w.Ship, _partTarget))
			{
				if (w.ExplicitTargets.CurConfirmedTarget?.Target != _partTarget)
				{
					WeaponTarget wt = new WeaponTarget(w, _partTarget, ship.Weapons.AllocGlobalTargetID());
					wt.PlayerTimeGiven = App.Clock.Time;
					w.ExplicitTargets.EnqueueTarget(wt, append: false, confirmed: true);
				}
				weapons.RemoveAt(i);
			}
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AITargetingModule Clone(AIParameters? parameters)
	{
		return new AIValueTargeterModule(Rules)
		{
			_partTarget = _partTarget
		};
	}

	/// <summary>
	/// Returns the best part to target on the current ship target.
	/// </summary>
	private Part? FindBestPartTarget(Ship ourShip, Ship targetShip)
	{
		using TempList<Part> potentialValuableTargets = TempList<Part>.Alloc();
		using TempList<Part> potentialNonValuableTargets = TempList<Part>.Alloc();
		for (int i = 0; i < targetShip.Parts.Count; i++)
		{
			Part p = targetShip.Parts[i];
			if (p != _partTarget)
			{
				if (p.Rules.AIValueFactor > 0f)
				{
					potentialValuableTargets.Add(p);
				}
				else
				{
					potentialNonValuableTargets.Add(p);
				}
			}
		}
		return FindBestPartTarget(ourShip, targetShip, potentialValuableTargets) ?? ((potentialNonValuableTargets.Count > 0) ? ourShip.Rand.SelectElement(potentialNonValuableTargets) : null);
	}

	/// <summary>
	/// Returns the best part to target among the specified list of targets.
	/// </summary>
	private Part? FindBestPartTarget(Ship ourShip, Ship targetShip, List<Part> potentialTargets)
	{
		using TempWrapper<Part> bestTarget = TempWrapper<Part>.Alloc(_partTarget);
		if (potentialTargets.Count > 0)
		{
			using TempList<Part> targetsToCheck = TempList<Part>.Alloc();
			if (_partTarget != null)
			{
				targetsToCheck.Add(_partTarget);
			}
			for (int i = 0; i < Rules.TargetChecksPerUpdate; i++)
			{
				if (potentialTargets.Count <= 0)
				{
					break;
				}
				targetsToCheck.Add(ourShip.Rand.RemoveElement(potentialTargets));
			}
			using TempWrapper<float> bestValue = TempWrapper<float>.Alloc(0f);
			using TempWrapper<int> bestIndex = TempWrapper<int>.Alloc(int.MaxValue);
			using TempWrapper<(AIValueTargeterModule, TempWrapper<Part>, TempList<Part>, Ship, TempWrapper<float>, TempWrapper<int>)> data = TempWrapper<(AIValueTargeterModule, TempWrapper<Part>, TempList<Part>, Ship, TempWrapper<float>, TempWrapper<int>)>.Alloc((this, bestTarget, targetsToCheck, ourShip, bestValue, bestIndex));
			FastParallel.For(0, targetsToCheck.Count, (int from, int to, object? obj) =>
			{
				(AIValueTargeterModule, TempWrapper<Part>, TempList<Part>, Ship, TempWrapper<float>, TempWrapper<int>) value = ((TempWrapper<(AIValueTargeterModule, TempWrapper<Part>, TempList<Part>, Ship, TempWrapper<float>, TempWrapper<int>)>)obj).Value;
				AIValueTargeterModule item = value.Item1;
				TempWrapper<Part> item2 = value.Item2;
				TempList<Part> item3 = value.Item3;
				Ship item4 = value.Item4;
				TempWrapper<float> item5 = value.Item5;
				TempWrapper<int> item6 = value.Item6;
				for (int j = from; j < to; j++)
				{
					Part part = item3[j];
					float num = item.GetPartTargetValue(item4, part);
					if (part == item._partTarget)
					{
						num *= item.Rules.TargetSwitchThresholdFactor;
					}
					lock (item3)
					{
						if (num > (float)item5 || (num.Equals(item5) && j < (int)item6))
						{
							item2.Value = part;
							item5.Value = num;
							item6.Value = j;
						}
					}
				}
			}, data, copyStackData: false, null, "FindBestPartTarget");
		}
		return bestTarget;
	}

	/// <summary>
	/// Returns the target value for the specified part.
	/// </summary>
	private float GetPartTargetValue(Ship ourShip, Part targetPart)
	{
		Fixture fixture = targetPart.Ship.Physics.Body.RayCastFirst(targetPart.Ship.DetTransformPointFromWorld(ourShip.DetWorldCenter), targetPart.LocalCenter, out var localHitPoint, out var _, Category.Cat1);
		float aiValue = targetPart.Rules.AIValueFactor * (float)targetPart.Rules.Cost;
		if (fixture == null)
		{
			return aiValue;
		}
		Part hitPart = targetPart.Ship.Physics.GetLocalContactPart(fixture, localHitPoint, out BaseCollider _);
		if (targetPart == hitPart)
		{
			return aiValue;
		}
		float penetrationDist = targetPart.LocalCenter.DistanceTo(in localHitPoint);
		float factor = Mathx.Pow(Rules.TargetValueFactorPerPenetrationDist, penetrationDist);
		return aiValue * factor;
	}
}

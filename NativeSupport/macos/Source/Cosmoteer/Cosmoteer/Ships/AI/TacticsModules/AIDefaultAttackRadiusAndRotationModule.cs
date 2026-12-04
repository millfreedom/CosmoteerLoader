using System;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.TacticsModules;

/// <summary>
/// An AI tactics module that simply sets the ship's attack radius and rotation to the default.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIDefaultAttackRadiusAndRotationModule : AITacticsModule
{
	/// <summary>
	/// Gets the rules for this AIDefaultAttackRadiusAndRotationModule.
	/// </summary>
	public AIDefaultAttackRadiusAndRotationModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIDefaultAttackRadiusAndRotationModule with the specified rules.
	/// </summary>
	public AIDefaultAttackRadiusAndRotationModule(AIDefaultAttackRadiusAndRotationModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Called to update the angle of attack of the specified AttackCommand.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool UpdateAttackAngle(AttackCommand ac, ShipAI ai)
	{
		return false;
	}

	/// <summary>
	/// Called to update the rotation and radius of attack of the specified AttackCommand.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool UpdateAttackRadiusAndRotation(AttackCommand ac, ShipAI ai)
	{
		float? cachedHealthRatio = null;
		bool usedSavedRadius = false;
		bool usedSavedRotation = false;
		float? useSavedAboveHealth = Rules.UseSavedAboveHealth;
		if (useSavedAboveHealth.HasValue)
		{
			float healthThreshold = useSavedAboveHealth.GetValueOrDefault();
			if (!Rules.RotateOnly)
			{
				useSavedAboveHealth = ai.Ship.Metadata.DefaultAttackRadius.Confirmed;
				if (useSavedAboveHealth.HasValue)
				{
					float defaultAttackRadius = useSavedAboveHealth.GetValueOrDefault();
					if (_GetHealthRatio() > healthThreshold)
					{
						ac.EdgeToEdgeFollowRadius = Mathx.Min(defaultAttackRadius, ai.Ship.Sensors.SightRadius - ai.Ship.WorldBoundingRadius * 2f - ac.TargetRadius);
						usedSavedRadius = true;
					}
				}
			}
			Direction? confirmed = ai.Ship.Metadata.DefaultAttackRotation.Confirmed;
			if (confirmed.HasValue)
			{
				Direction defaultAttackRotation = confirmed.GetValueOrDefault();
				if (_GetHealthRatio() > healthThreshold)
				{
					ac.Rotation = defaultAttackRotation;
					usedSavedRotation = true;
				}
			}
		}
		if (Rules.RotateOnly && !usedSavedRotation)
		{
			ac.SetBestAttackRotation(useIdealRange: false, onlyWithResources: true, Rules.AttackRotationsToCheck, Rules.AttackRotationSwitchThresholdFactor);
		}
		else if (!usedSavedRadius && !usedSavedRotation)
		{
			ac.SetBestAttackRadiusAndRotation(useIdealRange: false, onlyWithResources: true, Rules.AttackRotationsToCheck, Rules.AttackRotationSwitchThresholdFactor, checkRandomRadius: true);
		}
		return true;
		float _GetHealthRatio()
		{
			return cachedHealthRatio ?? ((float)ai.Ship.BasePhysicalValue / (float)ai.Ship.BaseBlueprintCost);
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AITacticsModule Clone(AIParameters? parameters)
	{
		return new AIDefaultAttackRadiusAndRotationModule(Rules);
	}
}

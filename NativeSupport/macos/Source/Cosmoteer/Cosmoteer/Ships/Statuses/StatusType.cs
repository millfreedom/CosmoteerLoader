using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Cosmoteer.ValueCombination;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Stores data describing a <see cref="T:Cosmoteer.Ships.Statuses.Status`1" /> archetype.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class StatusType
{
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class StatusResourceSinkRules
	{
		/// <summary>
		/// The requested resource type of the sink.
		/// </summary>
		[Serialize]
		[PortableHash]
		public ID<ResourceRules> Resource;

		/// <summary>
		/// The <see cref="T:Cosmoteer.Ships.Parts.PartRules" /> to associate with the sink's delivery jobs, if any.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public ID<PartRules>? AssociateJobWithPart;

		/// <summary>
		/// The key for the delivery job's priority name.
		/// </summary>
		[Serialize(Optional = true)]
		public KeyString JobNameKey = new KeyString("JobNames/UnnamedStatusJob");

		/// <summary>
		/// The sort order for the delivery job's priority.
		/// </summary>
		[Serialize(Optional = true)]
		public int PrioritySortOrder = -1;

		/// <summary>
		/// The default priority for delivery jobs to this sink.
		/// </summary>
		[Serialize]
		[PortableHash]
		public int DefaultPriority;

		/// <summary>
		/// The change in status value per resource delivered.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public float ValueChangePerResource = 1f;

		/// <summary>
		/// The value that resources will be delivered in order to reach.
		/// </summary>
		[Serialize]
		[PortableHash]
		public float TargetValue;

		/// <summary>
		/// Whether the status sinks will request the maximum amount of resources that crew can carry, regardless of remaining capacity.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool AlwaysRequestMaxResources;

		/// <summary>
		/// The continuous media effects to play while delivering resources to the sink.
		/// </summary>
		[Serialize(Optional = true)]
		public MultiMediaEffectRules? DeliveryMediaEffects;

		/// <summary>
		/// The hit effects to perform on delivery of resources. EffectScale is set to the resource quantity.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public MultiHitEffectRules? DeliveryHitEffects;

		/// <summary>
		/// The number of search iterations to perform when reassigning crew from removed sinks.
		/// Behaviour is disabled at 0.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public int ReassignmentSearchIterations;
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class StatusApplicationFilter
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public PartRectType PartRectType;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool NonWalkable = true;

		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<PartCategory>>? OnlyPartCategories;

		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<PartCategory>>? ExcludePartCategories;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool OperationalHealth = true;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool StructuralHealth = true;

		public bool Validate(Ship ship, [NotNullWhen(true)] Part? part)
		{
			if (part == null || part.Ship != ship)
			{
				return false;
			}
			return Validate(ship, part.Rules);
		}

		public bool Validate(Ship ship, PartRules partRules)
		{
			if (!NonWalkable && partRules.CrewSpeedFactor.IsZero)
			{
				return false;
			}
			if (!OperationalHealth && partRules.HealthType == HealthType.Operational)
			{
				return false;
			}
			if (!StructuralHealth && partRules.HealthType == HealthType.Structural)
			{
				return false;
			}
			if (OnlyPartCategories != null && !_CategoriesMatch(partRules, OnlyPartCategories))
			{
				return false;
			}
			if (ExcludePartCategories != null && _CategoriesMatch(partRules, ExcludePartCategories))
			{
				return false;
			}
			return true;
			static bool _CategoriesMatch(PartRules partRules2, HashSet<ID<PartCategory>> categories)
			{
				foreach (ID<PartCategory> category in partRules2.TypeCategories)
				{
					if (categories.Contains(category))
					{
						return true;
					}
				}
				return false;
			}
		}

		public bool Validate(Ship ship, IntVector2 cell, [NotNullWhen(true)] Part? part)
		{
			if (Validate(ship, part))
			{
				if (!NonWalkable)
				{
					return !part.IsTravelBlocked(cell, TravelDirection.None);
				}
				return true;
			}
			return false;
		}

		public bool Validate(Ship ship, IntVector2 cell)
		{
			return Validate(ship, cell, ship.Parts[cell, PartRectType]);
		}

		public bool ValidateCellOnly(PartInfo partInfo, IntVector2 cell)
		{
			if (!NonWalkable)
			{
				return !partInfo.Rules.IsTravelBlocked(cell, TravelDirection.None, partInfo.Location, partInfo.Rotation, partInfo.FlipX);
			}
			return true;
		}
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class StatusSoftRepairRules : SoftRepairRules
	{
		[Serialize]
		[PortableHash]
		public float TargetValue;

		[Serialize]
		[PortableHash]
		public float WorkPerValueChange;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? CrewRequestCountOverride;

		/// <summary>
		/// The range that a status' value must be within in order to be registered for repair.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public Range<float> RegistrationValueRange = new Range<float>(float.NegativeInfinity, float.PositiveInfinity);

		/// <summary>
		/// How far outside the <see cref="F:Cosmoteer.Ships.Statuses.StatusType.StatusSoftRepairRules.RegistrationValueRange" /> a repair-registered status' value can be before it is deregistered. 
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public float DeregistrationValueBuffer;

		public bool IsRegistrableValue(float statusValue)
		{
			return RegistrationValueRange.Contains(statusValue);
		}

		public bool IsDeregistrableValue(float statusValue)
		{
			if (!(statusValue < RegistrationValueRange.Min - DeregistrationValueBuffer))
			{
				return statusValue > RegistrationValueRange.Max + DeregistrationValueBuffer;
			}
			return true;
		}
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class BaseResistanceRules
	{
		/// <summary>
		/// Whether to divide the resistance value by the tile-area of the part.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool DivideByPartArea;

		/// <summary>
		/// Whether to multiply the resistance value by the instance count of this status type on the part.
		/// If this is false, this resistance is applied once, regardless of status count.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool MultiplyByStatusCount = true;

		[Serialize(Optional = true)]
		[PortableHash]
		public SimpleValueModificationMode ModificationMode = SimpleValueModificationMode.Add;

		protected float GetModifiedValue(Part part, float baseValue, float modifierValue)
		{
			return ModificationMode switch
			{
				SimpleValueModificationMode.Replace => modifierValue, 
				SimpleValueModificationMode.Add => baseValue + modifierValue, 
				SimpleValueModificationMode.Subtract => baseValue - modifierValue, 
				SimpleValueModificationMode.Multiply => baseValue * modifierValue, 
				SimpleValueModificationMode.Divide => baseValue / modifierValue, 
				_ => throw new InvalidEnumArgumentException("ModificationMode"), 
			};
		}
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class StatusResistanceRules : BaseResistanceRules
	{
		/// <summary>
		/// The resistance values, sampled by the part's <see cref="P:Cosmoteer.Ships.Parts.Part.DamageFraction" />.
		/// </summary>
		[Serialize]
		[PortableHash]
		public StatusResistance Resistance;

		public (float value, float duration) ModifyResistances(Part part, IStatusLocationInfo info, float baseValueResist, float baseDurationResist)
		{
			if (info.Count == 0)
			{
				return (value: baseValueResist, duration: baseDurationResist);
			}
			var (value, duration) = Resistance.GetResistances(part);
			if (DivideByPartArea)
			{
				int area = part.PhysicalRect.Area;
				value /= (float)area;
				duration /= (float)area;
			}
			if (MultiplyByStatusCount)
			{
				int count = info.Count;
				value *= (float)count;
				duration *= (float)count;
			}
			return (value: GetModifiedValue(part, baseValueResist, value), duration: GetModifiedValue(part, baseDurationResist, duration));
		}
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class SimpleResistanceRules : BaseResistanceRules
	{
		/// <summary>
		/// The resistance value, sampled by the part's <see cref="P:Cosmoteer.Ships.Parts.Part.DamageFraction" />.
		/// </summary>
		[Serialize]
		[PortableHash]
		public Range<ModifiableFloat> Resistance;

		public float ModifyResistance(Part part, IStatusLocationInfo info, float baseResistance)
		{
			if (info.Count == 0)
			{
				return baseResistance;
			}
			float resistance = Mathx.Lerp(Resistance.Min.GetValue(part, 1f), Resistance.Max.GetValue(part, 1f), part.DamageFraction);
			if (DivideByPartArea)
			{
				resistance /= (float)part.PhysicalRect.Area;
			}
			if (MultiplyByStatusCount)
			{
				resistance *= (float)info.Count;
			}
			return GetModifiedValue(part, baseResistance, resistance);
		}
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class DiffusionRules
	{
		[Serialize]
		[PortableHash]
		public float Basis;

		[Serialize(Optional = true)]
		[PortableHash]
		public float SpeedFactor = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public float MinDeltaThreshold;

		[Serialize(Optional = true)]
		[PortableHash]
		public float EmptyCellSpeedFactor = 1f;

		[Serialize(Optional = true, ReadContentOnly = true)]
		[PortableHash]
		public Dictionary<ID<PartRules>, DiffusionSpeedFactors> PartSpeedFactors = new Dictionary<ID<PartRules>, DiffusionSpeedFactors>();

		/// <summary>
		/// Whether diffusion between tiles requires contiguity between the parts on those tiles.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool UseContiguity;
	}

	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public struct DiffusionSpeedFactors(float occupied, float empty)
	{
		[Serialize(Optional = true, DefaultValue = 1f)]
		[PortableHash]
		public float Occupied = occupied;

		[Serialize(Optional = true, DefaultValue = 1f)]
		[PortableHash]
		public float Empty = empty;

		public static DiffusionSpeedFactors Default { get; } = new DiffusionSpeedFactors(1f, 1f);
	}

	[Serialize]
	[PortableHash]
	public ID<StatusType> ID;

	/// <summary>
	/// The sprite displayed over instances of this status.
	/// </summary>
	[Serialize(Optional = true)]
	public AtlasSprite? IndicatorSprite;

	/// <summary>
	/// The layer that instances of this status are applied to.
	/// </summary>
	[Serialize]
	[PortableHash]
	public StatusLayer Layer;

	/// <summary>
	/// How applications of this status are handled when another status of this type exists in the same location. 
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public StatusCombineMode StatusCombineMode;

	/// <summary>
	/// Provides the final value when combining multiple status instances.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ValueCombinerRules ValueCombiner = new SimpleValueCombinerRules
	{
		Mode = ValueCombineMode.Add
	};

	/// <summary>
	/// The range that instances of this StatusType will have their values clamped to.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ValueClampRange = new Range<float>(float.NegativeInfinity, float.PositiveInfinity);

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RemoveAtMinValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TriggerEffectsOnMinValueRemove = true;

	/// <summary>
	/// Whether tile-based statuses will transfer to underlying parts when the part they're on is destroyed.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool TransferToUnderlyingOnPartDestroyed;

	/// <summary>
	/// Whether combinatory status applications with negative values will ignore value resistances.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool NegativeCombineIgnoresResistance;

	/// <summary>
	/// The range value to multiply crew speed by, sampled by interpolated status value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> CrewSpeedFactor = 1f;

	/// <summary>
	/// The severity value used to determine whether certain jobs should be cancelled by this status, if any.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public int? JobInterruptionSeverity;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public StatusApplicationFilter Filter = new StatusApplicationFilter();

	/// <summary>
	/// The rules defining the status' resource sink behaviour, if any.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public StatusResourceSinkRules? ResourceSink;

	/// <summary>
	/// The rules defining the status' soft-repair behaviour, if any.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public StatusSoftRepairRules? SoftRepair;

	[Serialize(Optional = true)]
	[PortableHash]
	public DiffusionRules? Diffusion;

	/// <summary>
	/// The value modulators applied to the values of this status' instances.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiValueModulatorRules? ValueModulators;

	/// <summary>
	/// The range that status resistance values are clamped to for <see cref="F:Cosmoteer.Ships.Statuses.StatusType.ValueModulators" />.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ValueModulationResistanceRange = new Range<float>(0f, 1f);

	/// <summary>
	/// The interval between each call of this status' <see cref="F:Cosmoteer.Ships.Statuses.StatusType.TickingEffects" /> and <see cref="F:Cosmoteer.Ships.Statuses.StatusType.TickingMediaEffects" />.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Time TickInterval = 1f;

	/// <summary>
	/// The status value range that ticking effects will be performed for. Statuses with values outside this range will be ignored.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> RequireValueRangeForTick = new Range<float>(float.NegativeInfinity, float.PositiveInfinity);

	/// <summary>
	/// Whether the instances of this status should have their source player cleared on loss off aggression (e.g. truces).
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ClearPlayerSourcesOnAggressionLoss = true;

	/// <summary>
	/// Whether the instances of this status should be removed (without triggering effects) on the ship being junked.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ClearOnShipJunked = true;

	[Serialize(Optional = true)]
	public StatusValueType MediaIntensityValueType;

	[Serialize(Optional = true)]
	public bool UseDurationForMediaIntensity;

	[Serialize(Optional = true)]
	public Range<float>? MediaIntensityInterpolationRange;

	[Serialize(Optional = true)]
	public bool ClampMediaIntensity = true;

	[Serialize(Optional = true)]
	public bool ParentMediaEffectsToShip;

	/// <summary>
	/// The status resistances provided to underlying parts by instances of this status type.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<StatusType>, StatusResistanceRules>? StatusResistances;

	/// <summary>
	/// The damage resistances provided to underlying parts by instances of this status type.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<DamageType>, SimpleResistanceRules>? DamageResistances;

	/// <summary>
	/// The modifier applied to the penetration resistances of parts underlying instances of this status type.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public SimpleResistanceRules? PenetrationResistanceModifier;

	/// <summary>
	/// The hit effects performed when this status is applied.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? ApplicationEffects;

	/// <summary>
	/// The media effects played when this status is applied.
	/// </summary>
	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ApplicationMediaEffects;

	/// <summary>
	/// The hit effects performed on each tick of this status.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? TickingEffects;

	/// <summary>
	/// The media effects played on each tick of this status.
	/// </summary>
	[Serialize(Optional = true)]
	public MultiMediaEffectRules? TickingMediaEffects;

	/// <summary>
	/// The media effects played continuously on application of this status, and stopped on status removal.
	/// </summary>
	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ContinuousMediaEffects;

	/// <summary>
	/// The media effects played continuously using a single effect node with an <see cref="T:Cosmoteer.Simulation.MediaEffects.ICustomEffectShape" />.
	/// Supports only a subset of media effects.
	/// </summary>
	[Serialize(Optional = true)]
	public StatusCustomShapeEffectRules? CustomShapeEffects;

	/// <summary>
	/// The hit effects performed on removal of this status.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? RemovalEffects;

	/// <summary>
	/// The media effects played on removal of this status.
	/// </summary>
	[Serialize(Optional = true)]
	public MultiMediaEffectRules? RemovalMediaEffects;

	[GenericConstructor]
	public StatusType(GenericSerialReader reader)
	{
		using SerialState s = SerialState.BeginOperation();
		s.SetCustomObject(this);
		reader.ReflectiveRead(this);
	}

	public bool SupportsDiffusion()
	{
		if (Layer == StatusLayer.Tile)
		{
			return StatusCombineMode != StatusCombineMode.ApplyNewInstance;
		}
		return false;
	}

	public bool CanTick(float statusValue)
	{
		if (RequireValueRangeForTick.Min <= statusValue)
		{
			return statusValue <= RequireValueRangeForTick.Max;
		}
		return false;
	}

	public float GetCrewSpeedFactor(float rawStatusValue)
	{
		if (!CrewSpeedFactor.IsRanged)
		{
			return CrewSpeedFactor.Min;
		}
		float interpolatedValue = Mathx.InverseLerp(ValueClampRange, rawStatusValue);
		return Mathx.Lerp(CrewSpeedFactor, interpolatedValue);
	}

	public static float GetCrewSpeedFactor(IStatusLocationInfo statusInfo, IntVector2 cell)
	{
		if (!statusInfo.TryGetValueAt(cell, out var rawValue))
		{
			return 1f;
		}
		if (!statusInfo.StatusType.CrewSpeedFactor.IsRanged)
		{
			return statusInfo.StatusType.CrewSpeedFactor.Min;
		}
		float interpolatedValue = Mathx.InverseLerp(statusInfo.StatusType.ValueClampRange, rawValue);
		return Mathx.Lerp(statusInfo.StatusType.CrewSpeedFactor, interpolatedValue);
	}

	/// <summary>
	/// Converts a <see cref="F:Cosmoteer.Ships.Statuses.StatusValueType.Raw" /> status value to <paramref name="targetValueType" />.
	/// </summary>
	public float ConvertValueFromRaw(float rawValue, StatusValueType targetValueType)
	{
		return targetValueType switch
		{
			StatusValueType.Raw => rawValue, 
			StatusValueType.Interpolated => Mathx.InverseLerp(ValueClampRange, rawValue), 
			_ => throw new InvalidEnumArgumentException("targetValueType"), 
		};
	}

	/// <summary>
	/// Converts a status value from <paramref name="sourceValueType" /> to <see cref="F:Cosmoteer.Ships.Statuses.StatusValueType.Raw" />.
	/// </summary>
	public float ConvertValueToRaw(float sourceValue, StatusValueType sourceValueType)
	{
		return sourceValueType switch
		{
			StatusValueType.Raw => sourceValue, 
			StatusValueType.Interpolated => Mathx.Lerp(ValueClampRange, sourceValue), 
			_ => throw new InvalidEnumArgumentException("sourceValueType"), 
		};
	}

	public float ConvertMediaIntensityValue(float rawValue, StatusValueType targetValueType)
	{
		Range<float> valueRange = MediaIntensityInterpolationRange ?? ValueClampRange;
		bool clamp = !MediaIntensityInterpolationRange.HasValue || ClampMediaIntensity;
		return targetValueType switch
		{
			StatusValueType.Raw => rawValue, 
			StatusValueType.Interpolated => clamp ? Mathx.InverseLerp(valueRange, rawValue) : Mathx.UnclampedInverseLerp(valueRange, rawValue), 
			_ => throw new InvalidEnumArgumentException("targetValueType"), 
		};
	}

	public static float ConvertValue(float value, StatusValueType fromType, StatusValueType toType, Range<float> valueRange)
	{
		if (fromType == toType)
		{
			return value;
		}
		float rawValue = fromType switch
		{
			StatusValueType.Raw => value, 
			StatusValueType.Interpolated => Mathx.Lerp(valueRange, value), 
			_ => throw new ArgumentOutOfRangeException("fromType", fromType, null), 
		};
		if (toType != StatusValueType.Raw)
		{
			return ConvertValue(rawValue, toType, valueRange);
		}
		return rawValue;
	}

	public static float ConvertValue(float rawValue, StatusValueType targetValueType, Range<float> valueRange)
	{
		return targetValueType switch
		{
			StatusValueType.Raw => rawValue, 
			StatusValueType.Interpolated => Mathx.InverseLerp(valueRange, rawValue), 
			_ => throw new InvalidEnumArgumentException("targetValueType"), 
		};
	}

	public static void ResolveStatusType(ID<StatusType> statusTypeID, Action<StatusType> resolutionCallback)
	{
		if (GameApp.Rules.Statuses != null)
		{
			resolutionCallback(GameApp.Rules.Statuses[statusTypeID]);
			return;
		}
		SerialState serialState = SerialState.CurrentOperation;
		if (serialState != null)
		{
			serialState.GetCustomObject<ICollection<Action<StatusTypes>>>().Add((StatusTypes statusTypes) =>
			{
				resolutionCallback(statusTypes[statusTypeID]);
			});
			return;
		}
		throw new DeserializeException($"Failed to resolve status type '{statusTypeID}'");
	}

	public override string ToString()
	{
		return ID.ToString();
	}
}

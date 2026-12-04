using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

internal class StatusValueRegulator : PartComponent, IPartComponentValue, IComponentValueProvider
{
	private IResourceStorage? _sourceStorage;

	private IResourceStorage? _targetStorage;

	private IComponentTriggerProvider? _trigger;

	public new StatusValueRegulatorRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<StatusValueRegulatorRules>(base.Rules);
		}
	}

	[Serialize(Optional = true)]
	public float Value
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	public event EventHandler<EventArgs>? ValueChanged;

	public StatusValueRegulator(PartComponentRules rules)
		: base(rules)
	{
	}

	protected override void OnAddedToPart(Part part)
	{
		ID<PartComponentRules>? valueSourceStorage = Rules.ValueSourceStorage;
		if (valueSourceStorage.HasValue)
		{
			_sourceStorage = part.GetComponent<IResourceStorage>(Rules.ValueSourceStorage.Value);
		}
		valueSourceStorage = Rules.ValueTargetStorage;
		if (valueSourceStorage.HasValue)
		{
			_targetStorage = part.GetComponent<IResourceStorage>(Rules.ValueTargetStorage.Value);
		}
		_trigger = Rules.Trigger.Get(part);
		_trigger.Triggered += OnTriggered;
	}

	protected override void OnRemovedFromPart(Part part)
	{
		_sourceStorage = null;
		_targetStorage = null;
		if (_trigger != null)
		{
			_trigger.Triggered -= OnTriggered;
			_trigger = null;
		}
	}

	private void OnTriggered(object? sender, EventArgs e)
	{
		DoBehaviour();
	}

	private void DoBehaviour()
	{
		switch (Rules.StatusType.Layer)
		{
		case StatusLayer.Tile:
		{
			if (Ship.Statuses.TryGetTileHandler(Rules.StatusType, out TileStatusHandler tileHandler))
			{
				DoCellBehaviour(tileHandler);
			}
			break;
		}
		case StatusLayer.Part:
		{
			if (Ship.Statuses.TryGetPartHandler(Rules.StatusType, out PartStatusHandler partHandler))
			{
				DoPartBehaviour(partHandler);
			}
			break;
		}
		default:
			throw new InvalidEnumArgumentException("Layer");
		}
	}

	private void DoCellBehaviour(TileStatusHandler handler)
	{
		StatusValueModificationInput inputData = GetInputData(out var valuePerSourceResource, out var valuePerTargetResource);
		using TempList<IntVector2> affectedCells = GetAffectedCells();
		float totalConsumed = 0f;
		float baseValueDelta = inputData.ValueDelta;
		foreach (IntVector2 cell in affectedCells)
		{
			inputData.ValueDelta = ApplyFalloff(cell, baseValueDelta);
			StatusValueModificationResult results = handler.ApplyValueModification(cell, in inputData);
			PlayMediaEffects(cell, Ship.Parts[cell], results.ValueChange);
			HandleModificationResult(in results, ref inputData, ref totalConsumed);
			if (inputData.MaxConsumed <= 0f)
			{
				break;
			}
		}
		UpdateStorages(totalConsumed, valuePerSourceResource, valuePerTargetResource);
		Value = totalConsumed;
	}

	private void DoPartBehaviour(PartStatusHandler handler)
	{
		StatusValueModificationInput inputData = GetInputData(out var valuePerSourceResource, out var valuePerTargetResource);
		using TempList<IntVector2> affectedCells = GetAffectedCells();
		float totalConsumed = 0f;
		float baseValueDelta = inputData.ValueDelta;
		foreach (IntVector2 cell in affectedCells)
		{
			Part part = Ship.Parts[cell];
			if (part != null)
			{
				inputData.ValueDelta = ApplyFalloff(cell, baseValueDelta);
				StatusValueModificationResult results = handler.ApplyValueModification(part, in inputData);
				PlayMediaEffects(part, results.ValueChange);
				HandleModificationResult(in results, ref inputData, ref totalConsumed);
				if (inputData.MaxConsumed <= 0f)
				{
					break;
				}
			}
		}
		UpdateStorages(totalConsumed, valuePerSourceResource, valuePerTargetResource);
		Value = totalConsumed;
	}

	private float ApplyFalloff(IntVector2 cell, float baseValueDelta)
	{
		if (Rules.Falloff.Equals(0f))
		{
			return baseValueDelta;
		}
		float factor = 1f - Rules.Region.GetDistanceFactor(Part, cell);
		return baseValueDelta * Mathx.Pow(factor, Rules.Falloff);
	}

	private static void HandleModificationResult(in StatusValueModificationResult result, ref StatusValueModificationInput inputData, ref float totalConsumed)
	{
		float subTotal = result.TotalConsumed;
		inputData.MaxConsumed -= subTotal;
		inputData.ValueDeltaPool -= result.ConsumedDeltaPool;
		totalConsumed += subTotal;
	}

	private void UpdateStorages(float totalValue, float valuePerSourceResource, float valuePerTargetResource)
	{
		if (_sourceStorage != null)
		{
			int consumedResources = (int)Mathx.Ceiling(totalValue / valuePerSourceResource);
			int actualConsumed = Mathx.Min(_sourceStorage.ResourcesReadyToUse, consumedResources);
			_sourceStorage.AddResources(-actualConsumed);
		}
		if (_targetStorage != null)
		{
			int providedResources = (int)Mathx.Floor(totalValue / valuePerTargetResource);
			int actualProvided = Mathx.Min(_targetStorage.RemainingCapacity, providedResources);
			_targetStorage.AddResources(actualProvided);
		}
	}

	private StatusValueModificationInput GetInputData(out float valuePerSourceResource, out float valuePerTargetResource)
	{
		StatusValueModificationInput inputData = new StatusValueModificationInput(GetTargetValue(), GetDelta(), GetDeltaPool(), Rules.PickingMode);
		SetAllowedChangeDirections(ref inputData);
		inputData.MaxConsumed = GetOverallMaxDelta(out valuePerSourceResource, out valuePerTargetResource);
		return inputData;
	}

	private TempList<IntVector2> GetAffectedCells()
	{
		TempList<IntVector2> affectedCells = TempList<IntVector2>.Alloc();
		Rules.Region.GetExactArea(Part, affectedCells);
		Vector2 partCenter = Part.LocalCenter;
		affectedCells.Sort((IntVector2 a, IntVector2 b) => ((Vector2)a).DistanceSquaredTo(in partCenter).CompareTo(((Vector2)b).DistanceSquaredTo(in partCenter)));
		return affectedCells;
	}

	private float GetTargetValue()
	{
		float targetValue = Rules.TargetValue.GetValue(Part, 1f);
		return Rules.StatusType.ConvertValueToRaw(targetValue, Rules.TargetValueType);
	}

	private float GetDelta()
	{
		return Rules.ValueDelta.GetValue(Part, 1f);
	}

	private float GetDeltaPool()
	{
		return Rules.ValueDeltaPool.GetValue(Part, 1f);
	}

	private void SetAllowedChangeDirections(ref StatusValueModificationInput input)
	{
		switch (Rules.AllowedChangeDirections)
		{
		case StatusValueRegulatorRules.ValueChangeDirection.Negative:
			input.AllowPositiveChange = false;
			break;
		case StatusValueRegulatorRules.ValueChangeDirection.Positive:
			input.AllowNegativeChange = false;
			break;
		default:
			throw new InvalidEnumArgumentException("AllowedChangeDirections");
		case StatusValueRegulatorRules.ValueChangeDirection.Any:
			break;
		}
	}

	private float GetOverallMaxDelta(out float valuePerSourceResource, out float valuePerTargetResource)
	{
		return Mathx.Min(GetMaxDeltaFromSource(out valuePerSourceResource), GetMaxDeltaToTarget(out valuePerTargetResource));
	}

	private float GetMaxDeltaFromSource(out float valuePerSourceResource)
	{
		if (_sourceStorage == null || !Rules.LimitBySourceResources)
		{
			valuePerSourceResource = 1f;
			return float.PositiveInfinity;
		}
		valuePerSourceResource = Rules.ValuePerSourceResource.GetValue(Part, 1f);
		return (float)_sourceStorage.ResourcesReadyToUse * valuePerSourceResource;
	}

	private float GetMaxDeltaToTarget(out float valuePerTargetResource)
	{
		if (_targetStorage == null || !Rules.LimitByTargetFreeSpace)
		{
			valuePerTargetResource = 1f;
			return float.PositiveInfinity;
		}
		valuePerTargetResource = Rules.ValuePerTargetResource.GetValue(Part, 1f);
		return (float)_targetStorage.RemainingCapacity * valuePerTargetResource;
	}

	private void PlayMediaEffects(IntVector2 hitCell, Part? hitPart, float valueDelta)
	{
		Ship ship = hitPart?.Ship ?? Ship;
		Vector2 location = ship.TransformPointToWorld((Vector2)hitCell + new Vector2(0.5f, 0.5f));
		PlayMediaEffects(hitPart, location, Direction.Zero, valueDelta);
	}

	private void PlayMediaEffects(Part hitPart, float changeDirection)
	{
		Vector2 location = hitPart.Ship.TransformPointToWorld(((Rect)hitPart.Rect).Center);
		Direction rotation = hitPart.Ship.TransformRotationToWorld(hitPart.Direction);
		PlayMediaEffects(hitPart, location, rotation, changeDirection);
	}

	private void PlayMediaEffects(Part? hitPart, Vector2 location, Direction rotation, float valueDelta)
	{
		MultiMediaEffectRules multiMediaEffectRules;
		if (valueDelta > 0f)
		{
			multiMediaEffectRules = Rules.MediaEffectsOnIncrease;
		}
		else
		{
			multiMediaEffectRules = ((!(valueDelta < 0f)) ? null : Rules.MediaEffectsOnDecrease);
		}
		MultiMediaEffectRules mediaRules = multiMediaEffectRules;
		if (mediaRules != null)
		{
			MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(mediaRules, Sim, location, rotation, Ship.WorldUniformScale);
			fx.Parameters.AddBuffs(Part.Buffs);
			fx.Parameters.FrameOfReference = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(location);
			fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
			fx.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.SourceShip;
			fx.Parameters.SourceLocation = Part.WorldCenter;
			fx.Parameters.SourceShip = Ship;
			fx.Parameters.Intensity = Mathx.Abs(valueDelta);
			fx.Parameters.HitPart = hitPart;
			fx.PlayOneShot();
		}
	}
}

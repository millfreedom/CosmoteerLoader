using System;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Halfling;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Handles application of new statuses into existing status lists, according to the <see cref="P:Cosmoteer.Ships.Statuses.Subhandlers.StatusApplicator`1.StatusType" />'s combination rules.
/// </summary>
internal class StatusApplicator<TLocation> where TLocation : notnull
{
	public class StatusListChangeArgs(StatusList<TLocation> statusList, Status<TLocation> status, bool ignoreEffects) : EventArgs
	{
		public StatusList<TLocation> StatusList = statusList;

		public Status<TLocation> Status = status;

		public bool IgnoreEffects = ignoreEffects;
	}

	private interface IStatusDataProvider
	{
		float Value { get; }

		float MaxValue { get; }

		Time StartTime { get; }

		Status<TLocation> Status { get; }

		TLocation Location { get; }

		Time GetRemainingDuration(Time logicalTime);
	}

	private struct StatusApplicationData : IStatusDataProvider
	{
		public Time Duration = default;

		public Time? InitialDuration = null;

		public Ship? SourceShip = null;

		public Part? SourcePart = null;

		public int? SourcePlayerIndex = null;

		private readonly StatusApplicator<TLocation> _applicator;

		public required TLocation Location { get; init; } = default;

		public float Value { get; init; } = 0f;

		public float MaxValue { get; init; } = 0f;

		public Time StartTime { get; init; } = default;

		public Status<TLocation> Status => field ?? (field = _applicator.CreateStatus(this));

		public StatusApplicationData(StatusApplicator<TLocation> applicator)
		{
			Status = null;
			_applicator = applicator;
		}

		public Time GetRemainingDuration(Time logicalTime)
		{
			return Duration;
		}
	}

	private readonly struct ExistingStatusApplicationData(Status<TLocation> status) : IStatusDataProvider
	{
		public Status<TLocation> Status { get; } = status;

		public float Value => Status.Value;

		public float MaxValue => float.MaxValue;

		public Time StartTime => Status.StartTime;

		public TLocation Location => Status.Location;

		public Time GetRemainingDuration(Time logicalTime)
		{
			return Status.GetRemainingDuration(logicalTime);
		}
	}

	public Ship Ship { get; }

	public StatusType StatusType { get; }

	public IStatusEffectDataProvider<TLocation> DataProvider { get; }

	/// <summary>
	/// Invoked when an application results in a new instance.
	/// </summary>
	public event EventHandler<StatusListChangeArgs>? StatusCreated;

	/// <summary>
	/// Invoked when an application results in removal of an existing instance.
	/// </summary>
	public event EventHandler<StatusListChangeArgs>? StatusRemoved;

	/// <summary>
	/// Invoked when an application results in modification of an existing instance's expiry time.
	/// </summary>
	public event Action<Status<TLocation>>? StatusExpiryModified;

	/// <summary>
	/// Invoked when an application results in modification of an existing instance's value.
	/// </summary>
	public event EventHandler<StatusValueModifiedArgs<TLocation>>? StatusValueModified;

	public StatusApplicator(Ship ship, StatusType statusType, IStatusEffectDataProvider<TLocation> dataProvider)
	{
		Ship = ship;
		StatusType = statusType;
		DataProvider = dataProvider;
	}

	/// <summary>
	/// Applies a status to a <paramref name="statusList" /> according to the <see cref="P:Cosmoteer.Ships.Statuses.Subhandlers.StatusApplicator`1.StatusType" />'s combination rules.
	/// </summary>
	/// <param name="statusList">The list of existing status instances to apply onto.</param>
	/// <param name="initialDuration">The duration provided to the status only if it's a new instance.</param>
	public void ApplyStatus(StatusList<TLocation> statusList, TLocation location, Time duration, float value, Ship? sourceShip, Part? sourcePart, int? sourcePlayerIndex, BaseCollider? resistingCollider = null, bool ignoreResistances = false, Time? initialDuration = null, float maxValue = float.MaxValue)
	{
		(float value, float duration, bool shouldAbort) tuple = TryApplyResistances(statusList, location, value, duration, ignoreResistances, resistingCollider);
		Time time = tuple.duration;
		value = tuple.value;
		duration = time;
		if (!tuple.shouldAbort)
		{
			StatusApplicationData data = new StatusApplicationData(this)
			{
				Location = location,
				StartTime = Ship.Sim.LogicalTime,
				Duration = duration,
				InitialDuration = initialDuration,
				Value = value,
				MaxValue = maxValue,
				SourceShip = sourceShip,
				SourcePart = sourcePart,
				SourcePlayerIndex = sourcePlayerIndex
			};
			if (statusList.Count == 0)
			{
				AddStatus(statusList, data.Status);
			}
			else
			{
				CombineStatus(statusList, ref data, Ship.Sim.LogicalTime, silent: false);
			}
		}
	}

	/// <summary>
	/// Applies an existing status to a <paramref name="statusList" /> according to the <see cref="P:Cosmoteer.Ships.Statuses.Subhandlers.StatusApplicator`1.StatusType" />'s combination rules.
	/// Does not invoke any events.
	/// </summary>
	/// <param name="currentLogicalTime">The logical time to use as the current time.</param>
	public void ApplyDeserializedStatus(StatusList<TLocation> statusList, Status<TLocation> status, Time currentLogicalTime)
	{
		if (statusList.Count == 0)
		{
			AddStatus(statusList, status, silent: true);
			return;
		}
		ExistingStatusApplicationData data = new ExistingStatusApplicationData(status);
		CombineStatus(statusList, ref data, currentLogicalTime, silent: true);
	}

	public void TransferStatus(StatusList<TLocation> statusList, Status<TLocation> status, TLocation targetLocation)
	{
		status.Location = targetLocation;
		AddStatus(statusList, status, silent: false, ignoreEffects: true);
	}

	public StatusValueModificationResult ApplyValueModification(StatusList<TLocation> statusList, StatusValueModificationInput input)
	{
		StatusValueModificationResult result = default;
		if (statusList.Count == 0 || input.MaxConsumed <= 0f || input.ValueDelta + input.ValueDeltaPool <= 0f)
		{
			return result;
		}
		input.TargetValue = Mathx.Clamp(input.TargetValue, StatusType.ValueClampRange);
		TempList<Status<TLocation>> validStatuses = TempList<Status<TLocation>>.Alloc();
		int trackingIndex;
		try
		{
			foreach (Status<TLocation> status in statusList)
			{
				if (!status.Value.Equals(input.TargetValue) && (input.AllowPositiveChange || !(status.Value < input.TargetValue)) && (input.AllowNegativeChange || !(status.Value > input.TargetValue)))
				{
					validStatuses.Add(status);
				}
			}
			if (validStatuses.Count == 0)
			{
				return result;
			}
			trackingIndex = _GetInitialTrackingIndex();
			bool removeAfterModify = trackingIndex < 0;
			Status<TLocation> nextStatus;
			int index;
			while (input.MaxConsumed > 0f && _TryGetNextStatus(out nextStatus, out index))
			{
				_ModifyValue(nextStatus);
				if (input.SingleStatusOnly)
				{
					break;
				}
				if (removeAfterModify)
				{
					validStatuses.RemoveAt(index);
				}
			}
			return result;
		}
		finally
		{
			if (validStatuses != null)
			{
				((IDisposable)validStatuses).Dispose();
			}
		}
		int _GetInitialTrackingIndex()
		{
			return input.PickingMode switch
			{
				StatusPickingMode.First => 0, 
				StatusPickingMode.Last => validStatuses.Count - 1, 
				StatusPickingMode.MinValue => -1, 
				StatusPickingMode.MaxValue => -1, 
				StatusPickingMode.Random => -1, 
				_ => throw new InvalidEnumArgumentException("PickingMode", (int)input.PickingMode, typeof(StatusPickingMode)), 
			};
		}
		void _ModifyValue(Status<TLocation> status2)
		{
			float difference = input.TargetValue - status2.Value;
			float absDifference = Mathx.Abs(difference);
			float consumed = _TryConsumeDelta(absDifference);
			float oldValue = status2.Value;
			float valueChange = consumed * (float)Mathx.Sign(difference);
			status2.Value += valueChange;
			result.ValueChange += valueChange;
			StatusValueModified?.Invoke(this, new StatusValueModifiedArgs<TLocation>(status2, oldValue));
		}
		float _TryConsumeDelta(float amount)
		{
			float consumed = Mathx.Min(Mathx.Min(amount, input.ValueDelta), input.MaxConsumed);
			result.ConsumedDelta += consumed;
			input.MaxConsumed -= consumed;
			if (consumed >= amount || input.MaxConsumed <= 0f)
			{
				return consumed;
			}
			float fromPool = Mathx.Min(Mathx.Min(amount - consumed, input.ValueDeltaPool), input.MaxConsumed);
			consumed += fromPool;
			input.MaxConsumed -= fromPool;
			input.ValueDeltaPool -= fromPool;
			result.ConsumedDeltaPool += fromPool;
			return consumed;
		}
		bool _TryGetNextStatus([NotNullWhen(true)] out Status<TLocation>? reference, out int reference2)
		{
			reference = null;
			reference2 = -1;
			if (validStatuses.Count == 0)
			{
				return false;
			}
			switch (input.PickingMode)
			{
			case StatusPickingMode.First:
				if (trackingIndex >= validStatuses.Count)
				{
					return false;
				}
				reference2 = trackingIndex;
				trackingIndex++;
				reference = validStatuses[reference2];
				break;
			case StatusPickingMode.Last:
				if (trackingIndex <= 0)
				{
					return false;
				}
				reference2 = trackingIndex;
				trackingIndex--;
				reference = validStatuses[reference2];
				break;
			case StatusPickingMode.MinValue:
			{
				for (int j = 0; j < validStatuses.Count; j++)
				{
					Status<TLocation> status3 = validStatuses[j];
					if (reference == null || !(status3.Value >= reference.Value))
					{
						reference = status3;
						reference2 = j;
					}
				}
				break;
			}
			case StatusPickingMode.MaxValue:
			{
				for (int i = 0; i < validStatuses.Count; i++)
				{
					Status<TLocation> status2 = validStatuses[i];
					if (reference == null || !(status2.Value <= reference.Value))
					{
						reference = status2;
						reference2 = i;
					}
				}
				break;
			}
			case StatusPickingMode.Random:
				reference2 = Ship.Sim.Rand.Int32(0, validStatuses.Count - 1);
				reference = validStatuses[reference2];
				break;
			default:
				throw new InvalidEnumArgumentException("PickingMode", (int)input.PickingMode, typeof(StatusPickingMode));
			}
			return reference != null;
		}
	}

	private (float value, float duration, bool shouldAbort) TryApplyResistances(StatusList<TLocation> statusList, TLocation location, float value, float duration, bool ignoreResistances, BaseCollider? resistingCollider)
	{
		bool hasDuration = duration > 0f;
		bool ignoreValueResistance = StatusType.NegativeCombineIgnoresResistance && value < 0f && WillCombine(statusList);
		if (!ignoreResistances && (hasDuration || !ignoreValueResistance))
		{
			Part resistingPart = DataProvider.GetPartAtLocation(location, Ship);
			if (resistingPart != null)
			{
				var (valueResist, durationResist) = resistingPart.GetStatusResistance(StatusType.ID, resistingCollider);
				if (_IsValueFullyResisted(valueResist) || _isDurationFullyResisted(durationResist))
				{
					return (value: 0f, duration: 0f, shouldAbort: true);
				}
				if (!ignoreValueResistance)
				{
					value *= 1f - Mathx.Min(valueResist, 1f);
				}
				if (hasDuration)
				{
					duration *= 1f - Mathx.Min(durationResist, 1f);
				}
			}
		}
		return (value: value, duration: duration, shouldAbort: false);
		bool _IsValueFullyResisted(float valueResistance)
		{
			if (!ignoreValueResistance)
			{
				return valueResistance >= 1f;
			}
			return false;
		}
		bool _isDurationFullyResisted(float durationResistance)
		{
			if (hasDuration)
			{
				return durationResistance >= 1f;
			}
			return false;
		}
	}

	private Status<TLocation> CreateStatus(in StatusApplicationData data)
	{
		return new Status<TLocation>(data.Location, data.StartTime, data.InitialDuration ?? data.Duration, Mathx.Min(data.Value, data.MaxValue))
		{
			SourceShipID = data.SourceShip?.UniqueID,
			SourcePart = data.SourcePart,
			SourcePlayerIndex = (data.SourcePlayerIndex ?? Ship.Sim?.CurrentActionSourcePlayer?.PlayerId ?? data.SourceShip?.Metadata.PlayerIndex ?? Ship.Metadata.PlayerIndex)
		};
	}

	private void AddStatus(StatusList<TLocation> statusList, Status<TLocation> status, bool silent = false, bool ignoreEffects = false)
	{
		status.Value = Mathx.Clamp(status.Value, StatusType.ValueClampRange);
		if (!StatusType.RemoveAtMinValue || !status.Value.Equals(StatusType.ValueClampRange.Min))
		{
			statusList.Add(status);
			if (!silent)
			{
				StatusCreated?.Invoke(this, new StatusListChangeArgs(statusList, status, ignoreEffects));
			}
		}
	}

	private bool WillCombine(StatusList<TLocation> list)
	{
		bool flag = list.Count > 0;
		bool flag2 = flag;
		if (flag2)
		{
			StatusCombineMode statusCombineMode = StatusType.StatusCombineMode;
			bool flag3 = ((statusCombineMode == StatusCombineMode.CombineValue || statusCombineMode == StatusCombineMode.ExtendAndCombineValue || statusCombineMode == StatusCombineMode.RefreshAndCombineValue) ? true : false);
			flag2 = flag3;
		}
		return flag2;
	}

	private void CombineStatus<T>(StatusList<TLocation> statusList, ref T data, Time currentLogicalTime, bool silent) where T : struct, IStatusDataProvider
	{
		switch (StatusType.StatusCombineMode)
		{
		case StatusCombineMode.ApplyNewInstance:
			AddStatus(statusList, data.Status, silent);
			break;
		case StatusCombineMode.AbortApplication:
			break;
		case StatusCombineMode.CombineValue:
			CombineValue(statusList[0], data.Value, data.MaxValue);
			break;
		case StatusCombineMode.Replace:
			ReplaceStatus(statusList, ref data, silent);
			break;
		case StatusCombineMode.Extend:
			statusList[0].Duration += data.GetRemainingDuration(currentLogicalTime);
			if (!silent)
			{
				StatusExpiryModified?.Invoke(statusList[0]);
			}
			break;
		case StatusCombineMode.ExtendAndCombineValue:
		{
			Status<TLocation> targetStatus2 = statusList[0];
			targetStatus2.Duration += data.GetRemainingDuration(currentLogicalTime);
			CombineValue(targetStatus2, data.Value, data.MaxValue);
			if (!silent)
			{
				StatusExpiryModified?.Invoke(targetStatus2);
			}
			break;
		}
		case StatusCombineMode.Refresh:
			statusList[0].StartTime = data.StartTime;
			if (!silent)
			{
				StatusExpiryModified?.Invoke(statusList[0]);
			}
			break;
		case StatusCombineMode.RefreshAndCombineValue:
		{
			Status<TLocation> targetStatus = statusList[0];
			targetStatus.StartTime = data.StartTime;
			CombineValue(targetStatus, data.Value, data.MaxValue);
			if (!silent)
			{
				StatusExpiryModified?.Invoke(targetStatus);
			}
			break;
		}
		default:
			throw new InvalidEnumArgumentException($"Invalid {"StatusCombineMode"} on status type {StatusType.ID}");
		}
	}

	private void ReplaceStatus<T>(StatusList<TLocation> statusList, ref T data, bool silent) where T : struct, IStatusDataProvider
	{
		Status<TLocation> removedStatus = statusList[0];
		statusList.Clear();
		Status<TLocation> status = data.Status;
		AddStatus(statusList, status, silent: true);
		if (!silent)
		{
			StatusRemoved?.Invoke(this, new StatusListChangeArgs(statusList, removedStatus, ignoreEffects: false));
			StatusCreated?.Invoke(this, new StatusListChangeArgs(statusList, status, ignoreEffects: false));
		}
	}

	private void CombineValue(Status<TLocation> status, float value, float maxValue)
	{
		float result = Mathx.Clamp(Mathx.Min(StatusType.ValueCombiner.Combine(status.Value, value), maxValue), StatusType.ValueClampRange);
		if (!status.Value.Equals(result))
		{
			float oldValue = status.Value;
			status.Value = result;
			StatusValueModified?.Invoke(this, new StatusValueModifiedArgs<TLocation>(status, oldValue));
		}
	}
}

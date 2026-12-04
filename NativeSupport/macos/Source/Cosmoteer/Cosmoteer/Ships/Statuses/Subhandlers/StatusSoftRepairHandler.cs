using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Construction;
using Halfling;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

internal class StatusSoftRepairHandler<TLocation> where TLocation : notnull
{
	private class StatusSoftRepair : ISoftRepair
	{
		private readonly StatusSoftRepairHandler<TLocation> _handler;

		public Status<TLocation> Status { get; }

		public bool IsRegistered { get; private set; }

		SoftRepairRules ISoftRepair.Rules => _handler.Rules;

		int? ISoftRepair.RequestedCrewOverride => _handler.Rules.CrewRequestCountOverride;

		public StatusSoftRepair(StatusSoftRepairHandler<TLocation> handler, Status<TLocation> status)
		{
			_handler = handler;
			Status = status;
		}

		public WorkResult DoWork(float workBudget)
		{
			WorkResult result = _handler.DoWork(this, workBudget);
			if (result.Completed)
			{
				IsRegistered = false;
			}
			return result;
		}

		public void CompleteWork()
		{
			_handler.CompleteWork(this);
			IsRegistered = false;
		}

		public void RegisterToTracker()
		{
			Part part = _handler._dataProvider.GetHitPart(Status, _handler.Ship);
			if (part != null)
			{
				RegisterToTracker(part);
			}
		}

		public void DeregisterFromTracker()
		{
			IsRegistered = false;
			Part part = _handler._dataProvider.GetHitPart(Status, _handler.Ship);
			if (part != null)
			{
				PartRepairTracker tracker = PartRepairTracker.GetRepairTracker(part);
				if (tracker != null)
				{
					bool deregistered = tracker.DeregisterSoftRepair(this);
				}
			}
		}

		private void RegisterToTracker(Part part)
		{
			PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(part);
			tracker.RegisterSoftRepair(this);
			IsRegistered = true;
		}

		public static StatusSoftRepair? TryCreateAndRegister(StatusSoftRepairHandler<TLocation> handler, Status<TLocation> status)
		{
			Part part = handler._dataProvider.GetHitPart(status, handler.Ship);
			if (part == null || part.IsUnderConstruction || !handler.Rules.IsRegistrableValue(status.Value))
			{
				return null;
			}
			StatusSoftRepair softRepair = new StatusSoftRepair(handler, status);
			softRepair.RegisterToTracker(part);
			return softRepair;
		}
	}

	private readonly Dictionary<Status<TLocation>, StatusSoftRepair> _softRepairs = new Dictionary<Status<TLocation>, StatusSoftRepair>();

	private readonly IStatusSource<TLocation> _statusSource;

	private readonly IStatusEffectDataProvider<TLocation> _dataProvider;

	public Ship Ship { get; }

	public StatusType.StatusSoftRepairRules Rules { get; }

	public event EventHandler<StatusValueModifiedArgs<TLocation>>? StatusValueModified;

	public StatusSoftRepairHandler(Ship ship, StatusType.StatusSoftRepairRules rules, IStatusSource<TLocation> statusSource, IStatusEffectDataProvider<TLocation> dataProvider)
	{
		Ship = ship;
		Rules = rules;
		_statusSource = statusSource;
		_dataProvider = dataProvider;
		_statusSource.StatusAdded += OnStatusAdded;
		_statusSource.StatusRemoved += OnStatusRemoved;
		_statusSource.StatusValueModified += OnStatusValueModified;
	}

	public void Clear()
	{
		foreach (StatusSoftRepair softRepair in _softRepairs.Values)
		{
			if (softRepair.IsRegistered)
			{
				softRepair.DeregisterFromTracker();
			}
		}
		_softRepairs.Clear();
	}

	private WorkResult DoWork(StatusSoftRepair softRepair, float workBudget)
	{
		float valueDifference = Rules.TargetValue - softRepair.Status.Value;
		float workNeeded = Mathx.Abs(valueDifference * Rules.WorkPerValueChange);
		float workConsumed = Mathx.Min(workBudget, workNeeded);
		float delta = workConsumed / Rules.WorkPerValueChange * (float)Mathx.Sign(valueDifference);
		float oldStatusValue = softRepair.Status.Value;
		softRepair.Status.Value += delta;
		StatusValueModified?.Invoke(this, new StatusValueModifiedArgs<TLocation>(softRepair.Status, oldStatusValue));
		return new WorkResult(workConsumed, softRepair.Status.Value.Equals(Rules.TargetValue));
	}

	private void CompleteWork(StatusSoftRepair toComplete)
	{
		float oldValue = toComplete.Status.Value;
		toComplete.Status.Value = Rules.TargetValue;
		StatusValueModified?.Invoke(this, new StatusValueModifiedArgs<TLocation>(toComplete.Status, oldValue));
	}

	private void OnStatusRemoved(Status<TLocation> status)
	{
		if (_softRepairs.Remove(status, out StatusSoftRepair softRepair) && softRepair.IsRegistered)
		{
			softRepair.DeregisterFromTracker();
		}
	}

	private void OnStatusAdded(Status<TLocation> status)
	{
		StatusSoftRepair softRepair = StatusSoftRepair.TryCreateAndRegister(this, status);
		if (softRepair != null)
		{
			_softRepairs.Add(status, softRepair);
		}
	}

	private void OnStatusValueModified(object? sender, StatusValueModifiedArgs<TLocation> args)
	{
		if (sender == this)
		{
			return;
		}
		if (!_softRepairs.TryGetValue(args.Status, out StatusSoftRepair softRepair))
		{
			softRepair = StatusSoftRepair.TryCreateAndRegister(this, args.Status);
			if (softRepair != null)
			{
				_softRepairs.Add(args.Status, softRepair);
			}
		}
		else if (!softRepair.IsRegistered)
		{
			if (Rules.IsRegistrableValue(args.Status.Value))
			{
				softRepair.RegisterToTracker();
			}
		}
		else if (_ShouldBeUnregistered())
		{
			softRepair.DeregisterFromTracker();
		}
		bool _ShouldBeUnregistered()
		{
			if (!Rules.IsDeregistrableValue(args.Status.Value))
			{
				return args.Status.Value.Equals(Rules.TargetValue);
			}
			return true;
		}
	}
}

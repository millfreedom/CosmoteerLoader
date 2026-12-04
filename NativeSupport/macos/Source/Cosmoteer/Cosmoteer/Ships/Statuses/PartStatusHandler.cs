using System;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses.Subhandlers;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses;

internal class PartStatusHandler : StatusHandler<Part>, IShipSplitHandlerFactory
{
	private class ShipSplitHandler : IShipSplitHandler, IDisposable
	{
		private readonly PartStatusHandler _statusHandler;

		private readonly TempList<Status<Part>> _splitStatuses;

		public ShipSplitHandler(PartStatusHandler statusHandler)
		{
			_statusHandler = statusHandler;
			_splitStatuses = TempList<Status<Part>>.Alloc();
		}

		public void OnPartSplitting(Part part, Ship destinationShip)
		{
			_statusHandler.RemoveStatuses(part, triggerEffects: false, _splitStatuses, dispose: false);
		}

		public void OnPartSplit(Part part, Ship destinationShip)
		{
			if (_splitStatuses.Count != 0)
			{
				PartStatusHandler destinationHandler = GetDestinationHandler(destinationShip);
				destinationHandler.TransferStatuses(_splitStatuses, part);
				_splitStatuses.Clear();
			}
		}

		public void Dispose()
		{
			_splitStatuses.Dispose();
		}

		private PartStatusHandler GetDestinationHandler(Ship destinationShip)
		{
			return destinationShip.Statuses.GetPartHandler(_statusHandler.StatusType);
		}
	}

	public PartStatusHandler(StatusType statusType, Ship ship)
		: base(statusType, ship, (StatusHandler<Part>.StoreFactory)ConstructStatusStore, (IStatusEffectDataProvider<Part>)new PartStatusEffectDataProvider())
	{
		ship.Parts.PartRemoving += OnPartRemoving;
		Ship.StructureContiguity.RegisterShipSplitHandlerFactory(this);
	}

	[GenericConstructor]
	protected PartStatusHandler(GenericSerialReader reader)
		: base(reader, (StatusHandler<Part>.StoreFactory)ConstructStatusStore, (IStatusEffectDataProvider<Part>)new PartStatusEffectDataProvider())
	{
		Ship.Parts.PartRemoving += OnPartRemoving;
		Ship.StructureContiguity.RegisterShipSplitHandlerFactory(this);
	}

	private static IStatusStore<Part> ConstructStatusStore(Ship ship, StatusType statusType)
	{
		return new StatusStore<Part>(statusType);
	}

	public override bool CanApplyStatus(Part location)
	{
		if (base.CanApplyStatus(location))
		{
			return StatusType.Filter.Validate(Ship, location);
		}
		return false;
	}

	protected override void OnStatusListCreated(Part part, StatusList<Part> list)
	{
		((IStatusReceiver)part).OnStatusLocationInfoCreated((IStatusLocationInfo)list);
	}

	private void OnPartRemoving(object? _, PartRemovalArgs<Part> args)
	{
		RemoveStatuses(args.Part);
	}

	IShipSplitHandler IShipSplitHandlerFactory.CreateHandler(Ship sourceShip)
	{
		return new ShipSplitHandler(this);
	}
}

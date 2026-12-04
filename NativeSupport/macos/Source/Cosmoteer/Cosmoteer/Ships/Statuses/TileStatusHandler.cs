using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses.Subhandlers;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses;

internal class TileStatusHandler : StatusHandler<IntVector2>, IShipSplitHandlerFactory
{
	private class ShipSplitHandler : IShipSplitHandler, IDisposable
	{
		private readonly TileStatusHandler _statusHandler;

		private readonly TempList<Status<IntVector2>> _splitStatuses;

		public ShipSplitHandler(TileStatusHandler statusHandler)
		{
			_statusHandler = statusHandler;
			_splitStatuses = TempList<Status<IntVector2>>.Alloc();
		}

		public void OnPartSplitting(Part part, Ship destinationShip)
		{
			foreach (IntVector2 cell in part.GetCells())
			{
				_statusHandler.RemoveStatuses(cell, triggerEffects: false, _splitStatuses, dispose: false);
			}
		}

		public void OnPartSplit(Part part, Ship destinationShip)
		{
			if (_splitStatuses.Count == 0)
			{
				return;
			}
			TileStatusHandler destinationHandler = GetDestinationHandler(destinationShip);
			MultiStatusList<IntVector2> multiList = new MultiStatusList<IntVector2>();
			destinationHandler._partMultiStatusLists.Add(part, multiList);
			foreach (Status<IntVector2> status in _splitStatuses)
			{
				destinationHandler.TransferStatus(status, status.Location);
			}
			_splitStatuses.Clear();
			((IStatusReceiver)part).OnStatusLocationInfoCreated((IStatusLocationInfo)multiList);
		}

		public void Dispose()
		{
			_splitStatuses.Dispose();
		}

		private TileStatusHandler GetDestinationHandler(Ship destinationShip)
		{
			return destinationShip.Statuses.GetTileHandler(_statusHandler.StatusType);
		}
	}

	private readonly Dictionary<Part, MultiStatusList<IntVector2>> _partMultiStatusLists = new Dictionary<Part, MultiStatusList<IntVector2>>();

	private readonly Dictionary<IntVector2, List<Status<IntVector2>>> _statusesToTransfer = new Dictionary<IntVector2, List<Status<IntVector2>>>();

	private readonly StatusDiffuser? _diffuser;

	public TileStatusHandler(StatusType statusType, Ship ship)
		: base(statusType, ship, (StoreFactory)ConstructStatusStore, (IStatusEffectDataProvider<IntVector2>)new TileStatusEffectDataProvider())
	{
		if (StatusType.Diffusion != null && StatusType.SupportsDiffusion())
		{
			_diffuser = new StatusDiffuser(StatusType, Store, BoundsTracker);
			_diffuser.StatusesDiffused += OnStatusesDiffused;
		}
		Ship.StructureContiguity.RegisterShipSplitHandlerFactory(this);
	}

	[GenericConstructor]
	protected TileStatusHandler(GenericSerialReader reader)
		: base(reader, (StoreFactory)ConstructStatusStore, (IStatusEffectDataProvider<IntVector2>)new TileStatusEffectDataProvider())
	{
		if (StatusType.Diffusion != null && StatusType.SupportsDiffusion())
		{
			_diffuser = new StatusDiffuser(StatusType, Store, BoundsTracker);
			_diffuser.StatusesDiffused += OnStatusesDiffused;
		}
		Ship.StructureContiguity.RegisterShipSplitHandlerFactory(this);
	}

	private static IStatusStore<IntVector2> ConstructStatusStore(Ship ship, StatusType statusType)
	{
		return new StatusStore<IntVector2>(statusType);
	}

	public override bool CanApplyStatus(IntVector2 location)
	{
		if (base.CanApplyStatus(location))
		{
			return StatusType.Filter.Validate(Ship, location);
		}
		return false;
	}

	private void OnStatusesDiffused(object? sender, StatusDiffusionArgs args)
	{
		foreach (StatusDiffusionArgs.CreatedStatus created in args.CreatedStatuses)
		{
			if (created.ListCreated)
			{
				OnStatusListCreated(created.Status.Location, created.StatusList);
			}
			OnStatusCreated(created.StatusList, created.Status, triggerEffects: true);
		}
		foreach (StatusDiffusionArgs.ModifiedStatus modified in args.ModifiedValues)
		{
			OnStatusValueModified(modified.Status, modified.OldValue, modified.statusList);
		}
	}

	protected override void OnFixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_diffuser?.PerformDiffusion();
	}

	protected override void OnActivation()
	{
		Ship.Parts.PartRemoving += OnPartRemoving;
		Ship.Parts.PartAdded += OnPartAdded;
		Ship.Sim.AfterFixedUpdate += OnAfterFixedUpdate;
	}

	protected override void OnDeactivation()
	{
		Ship.Parts.PartRemoving -= OnPartRemoving;
		Ship.Parts.PartAdded -= OnPartAdded;
		Ship.Sim.AfterFixedUpdate -= OnAfterFixedUpdate;
	}

	protected override void OnStatusListCreated(IntVector2 cell, StatusList<IntVector2> list)
	{
		Part part = DataProvider.GetPartAtLocation(cell, Ship);
		if (!_partMultiStatusLists.TryGetValue(part, out MultiStatusList<IntVector2> multiList))
		{
			_partMultiStatusLists.Add(part, multiList = new MultiStatusList<IntVector2>(list));
			((IStatusReceiver)part).OnStatusLocationInfoCreated((IStatusLocationInfo)multiList);
		}
		else
		{
			multiList.Add(list);
		}
	}

	private void OnPartRemoving(object? _, PartRemovalArgs<Part> args)
	{
		bool canTransfer = StatusType.TransferToUnderlyingOnPartDestroyed && args.ReplacingWith.HasValue && StatusType.Filter.Validate(Ship, args.ReplacingWith.Value.Info.Rules);
		foreach (IntVector2 tile in args.Part.GetCells())
		{
			bool canTransferToTile = canTransfer && _ReplacementIncludesTile(tile) && StatusType.Filter.ValidateCellOnly(args.ReplacingWith.Value.Info, tile);
			List<Status<IntVector2>> transferList = (canTransferToTile ? GetOrCreateTransferList(tile) : null);
			RemoveStatuses(tile, !canTransferToTile, transferList, !canTransferToTile);
		}
		_partMultiStatusLists.Remove(args.Part);
		bool _ReplacementIncludesTile(IntVector2 p)
		{
			if (!args.ReplacingWith.Value.ReplacePerTile)
			{
				return args.ReplacingWith.Value.Info.PhysicalRect.Contains(in p);
			}
			return true;
		}
	}

	private void OnPartAdded(Part part)
	{
		MultiStatusList<IntVector2> multiList = null;
		foreach (IntVector2 tile in part.GetCells())
		{
			_TryAddExistingStatusList(tile);
			_TryTransferStatuses(tile);
		}
		if (multiList != null)
		{
			((IStatusReceiver)part).OnStatusLocationInfoCreated((IStatusLocationInfo)multiList);
		}
		MultiStatusList<IntVector2> _CreateMultiList()
		{
			MultiStatusList<IntVector2> list = new MultiStatusList<IntVector2>();
			_partMultiStatusLists.Add(part, list);
			return list;
		}
		void _TryAddExistingStatusList(IntVector2 location)
		{
			if (TryGetStatusList(location, out StatusList<IntVector2> statusList))
			{
				if (multiList == null)
				{
					multiList = _CreateMultiList();
				}
				multiList.Add(statusList);
			}
		}
		void _TryTransferStatuses(IntVector2 intVector)
		{
			if (_statusesToTransfer.Remove(intVector, out List<Status<IntVector2>> transferList))
			{
				if (multiList == null)
				{
					multiList = _CreateMultiList();
				}
				TransferStatuses(transferList, intVector);
			}
		}
	}

	private void OnAfterFixedUpdate(object? sender, FixedUpdateEventArgs e)
	{
		_statusesToTransfer.Clear();
	}

	private List<Status<IntVector2>> GetOrCreateTransferList(IntVector2 key)
	{
		if (!_statusesToTransfer.TryGetValue(key, out List<Status<IntVector2>> statusList))
		{
			statusList = new List<Status<IntVector2>>();
			_statusesToTransfer.Add(key, statusList);
		}
		return statusList;
	}

	IShipSplitHandler IShipSplitHandlerFactory.CreateHandler(Ship sourceShip)
	{
		return new ShipSplitHandler(this);
	}
}

using System;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Halfling;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Manually moves resources from a source to a sink.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MoveResources")]
internal class MPMoveResourcesInput : MPInput
{
	private ResourceTransferJob? _localJob;

	/// <summary>
	/// Gets the source from which the resources will be picked up.
	/// </summary>
	[Serialize]
	public IResourceSource? Source { get; private set; }

	/// <summary>
	/// Gets the sink to which the resources will be delivered.
	/// </summary>
	[Serialize]
	public IResourceSink? Sink { get; private set; }

	/// <summary>
	/// Gets the amount of resources to transfer.
	/// </summary>
	[Serialize]
	public int Amount { get; private set; }

	/// <summary>
	/// Gets whether the moved resources should be "sticky" and thus not automatically moved to other preferred-priority tiles.
	/// </summary>
	[Serialize]
	public bool Sticky { get; private set; }

	/// <summary>
	/// Gets whether and what type of trade this transfer is.
	/// </summary>
	[Serialize]
	public TradeType TradeType { get; private set; }

	/// <summary>
	/// Gets the per-resource buy or sell price for the trade.
	/// </summary>
	[Serialize]
	public int PricePerResource { get; private set; }

	/// <summary>
	/// Gets the unique ID of the new transfer job.
	/// </summary>
	[Serialize]
	public CommandID ManualID { get; private set; }

	/// <summary>
	/// Creates a new MPMoveResourcesInput.
	/// </summary>
	public MPMoveResourcesInput(IResourceSource source, IResourceSink sink, int amount, CommandID manualID, bool sticky = false, TradeType tradeType = TradeType.None, int pricePerResource = 0)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		if (amount <= 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		Source = source;
		Sink = sink;
		Amount = amount;
		Sticky = sticky;
		TradeType = tradeType;
		PricePerResource = pricePerResource;
		ManualID = manualID;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		Ship jobOwner = (Sink.Ship.Commands.IsCommandableByLocalPlayer ? Sink.Ship : Source.Ship);
		_localJob = jobOwner.Resources.ManualResourceTransfer(Source, Sink, Amount, Sticky, TradeType, PricePerResource, autoCancel: false, confirmed: false, ManualID);
		_localJob.PlayerTimeIssued = App.Clock.Time;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (_localJob != null)
		{
			_localJob.ResourcesRequested = new MPValue<int>(_localJob.ResourcesRequested.Confirmed);
		}
		if (Source == null || !Source.HasResources || Sink?.Ship == null || !Sink.Ship.ExistsInSim(game.Sim) || (Source.Ship != null && (!Source.Ship.ExistsInSim(game.Sim) || Source.Ship.DetWorldBoundingCircle.DistanceTo(Sink.Ship.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance)))
		{
			return;
		}
		switch (TradeType)
		{
		case TradeType.None:
			if ((!Sink.Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) && !Sink.Ship.IsAlliesWith(playerIndex)) || (Source.Ship != null && !Source.Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex)))
			{
				return;
			}
			break;
		case TradeType.Buy:
			if (!Sink.Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) || Source.Ship == null || !game.Sim.Mode.AllowResourceTrade(Sink.Ship, Source.Ship))
			{
				return;
			}
			break;
		case TradeType.Sell:
			if (Source.Ship == null || !Source.Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) || !game.Sim.Mode.AllowResourceTrade(Source.Ship, Sink.Ship))
			{
				return;
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		ID<ResourceRules>? receivableType = Sink.GetManualReceivableResourceType(MPValueType.Confirmed);
		if ((receivableType != default(ID<ResourceRules>) && receivableType != (ID<ResourceRules>?)Source.ResourceType) || !_Validate(Source, sink: false) || !_Validate(Sink, sink: true))
		{
			return;
		}
		int amount = Amount;
		amount = Mathx.Min(amount, Source.Resources - Sink.Ship.Resources.GetAnticipatedPickUp(Source, MPValueType.Confirmed));
		amount = Mathx.Min(amount, Sink.GetRemainingCapacity(Source.ResourceType, allowPreferredTypeMismatch: true) - Sink.Ship.Resources.GetAnticipatedDelivery(Sink, MPValueType.Confirmed));
		if (amount <= 0)
		{
			return;
		}
		switch (TradeType)
		{
		case TradeType.Buy:
		{
			int price2 = game.Sim.Mode.GetResourceBuyCost(Source.ResourceType, Source.Ship?.Metadata.PlayerIndex);
			if (price2 != PricePerResource)
			{
				return;
			}
			int cost = price2 * Amount;
			if (cost > 0 && cost > game.GetPlayerState(playerIndex, deterministic: true).Money)
			{
				return;
			}
			break;
		}
		case TradeType.Sell:
		{
			int price = game.Sim.Mode.GetResourceSellRefund(Source.ResourceType, Sink.Ship?.Metadata.PlayerIndex);
			if (price != PricePerResource)
			{
				return;
			}
			break;
		}
		}
		if (!Sink.AllowMultipleReceivedTypes)
		{
			foreach (ResourceTransferJob existing in ResourceTransferJob.GetTransferJobsFor(Sink, MPValueType.Displayed))
			{
				if (existing.IsManual)
				{
					if (existing.ResourceType != Source.ResourceType)
					{
						existing.ResourcesRequested = new MPValue<int>(0, existing.ResourcesRequested.Confirmed);
					}
					else
					{
						existing.ResourcesRequested = new MPValue<int>(existing.ResourcesRequested.Confirmed);
					}
				}
			}
		}
		Ship jobOwner = GetJobOwner(Source, Sink, playerIndex);
		jobOwner.Resources.ManualResourceTransfer(Source, Sink, Amount, Sticky, TradeType, PricePerResource, autoCancel: false, confirmed: true, ManualID);
		static bool _Validate(object tile, bool sink)
		{
			if (!(tile is TypedResourceGrid.ResourceTile) && !(tile is FlexResourceGrid.ResourceTile))
			{
				if (!(tile is BaseResourceStorage { UITileRect: var uITileRect }))
				{
					if (!(tile is Airlock))
					{
						if (tile is Nugget && !sink)
						{
							goto IL_0048;
						}
					}
					else if (sink)
					{
						goto IL_0048;
					}
				}
				else if (uITileRect.HasValue)
				{
					goto IL_0048;
				}
				return false;
			}
			goto IL_0048;
			IL_0048:
			return true;
		}
	}

	/// <summary>
	/// Returns the ship that will own a job to transfer resources between the specified source and sink.
	/// </summary>
	public static Ship GetJobOwner(IResourceSource source, IResourceSink sink, int playerIndex)
	{
		if (sink.Ship.Commands.IsCommandableBy(playerIndex))
		{
			return sink.Ship;
		}
		return source.Ship;
	}
}

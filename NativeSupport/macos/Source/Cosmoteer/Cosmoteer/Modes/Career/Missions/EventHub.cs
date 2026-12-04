using System;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling.Events;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Contains various gameplay-related events that can both subscribed to and invoked by anyone.
/// </summary>
internal class EventHub
{
	/// <summary>
	/// Invoked when the player triggers the debug event.
	/// </summary>
	public event EventHandler<EventArgs>? DebugEvent;

	/// <summary>
	/// Invoked when the game simulation is updated.
	/// </summary>
	public event EventHandler<SimRoot>? Tick;

	/// <summary>
	/// Invoked when resources have been picked up as part of a trade.
	/// </summary>
	public event EventHandler<ResourceTradeEventArgs>? ResourceTradePickup;

	/// <summary>
	/// Invoked when resources have been delivered as part of a trade.
	/// </summary>
	public event EventHandler<ResourceTradeEventArgs>? ResourceTradeDelivery;

	/// <summary>
	/// Invoked when a landmark has been discovered by the player.
	/// </summary>
	public event EventHandler<Landmark>? LandmarkDiscovered;

	/// <summary>
	/// Invoked when a point of interest has been discovered by the player.
	/// </summary>
	public event EventHandler<POIDoodad>? POIDiscovered;

	/// <summary>
	/// Invoked when a player's money has changed.
	/// </summary>
	public event EventHandler<PlayerState>? PlayerMoneyChanged;

	/// <summary>
	/// Invoked when the player's fame has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<int>>? PlayerFameChanged;

	/// <summary>
	/// Invoked when the player's reputation with a faction has changed.
	/// </summary>
	public event EventHandler<FactionReputationChangedEventArgs>? FactionReputationChanged;

	/// <summary>
	/// Invoked when a ship splits into multiple pieces.
	/// </summary>
	public event EventHandler<ShipSplitEventArgs>? ShipSplit;

	/// <summary>
	/// Should be called when the player triggers the debug event.
	/// </summary>
	public void OnDebugEvent()
	{
		DebugEvent?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Should be called when the game simulation is ticked.
	/// </summary>
	public void OnTick(SimRoot sim)
	{
		Tick?.Invoke(this, sim);
	}

	/// <summary>
	/// Should be called when resources have been picked up as part of a trade.
	/// </summary>
	public void OnResourceTradePickup(TradeType tradeType, ID<ResourceRules> resourceType, int amount, CrewSoul crew, Ship? sourceShip, Ship? sinkShip)
	{
		if (ResourceTradePickup != null)
		{
			crew.Sim.EnqueueDeterministic(crew.Form.EnqueueDeterministicID, () =>
			{
				ResourceTradePickup?.Invoke(this, new ResourceTradeEventArgs(tradeType, resourceType, amount, crew, sourceShip, sinkShip));
			});
		}
	}

	/// <summary>
	/// Should be called when resources have been delivered as part of a trade.
	/// </summary>
	public void OnResourceTradeDelivery(TradeType tradeType, ID<ResourceRules> resourceType, int amount, CrewSoul crew, Ship? sourceShip, Ship? sinkShip)
	{
		if (ResourceTradeDelivery != null)
		{
			crew.Sim.EnqueueDeterministic(crew.Form.EnqueueDeterministicID, () =>
			{
				ResourceTradeDelivery?.Invoke(this, new ResourceTradeEventArgs(tradeType, resourceType, amount, crew, sourceShip, sinkShip));
			});
		}
	}

	/// <summary>
	/// Should be called when a landmark is discovered.
	/// </summary>
	public void OnLandmarkDiscovered(Landmark landmark)
	{
		LandmarkDiscovered?.Invoke(this, landmark);
	}

	/// <summary>
	/// Should be called when a point of interest has been discovered.
	/// </summary>
	public void OnPOIDiscovered(POIDoodad poi)
	{
		POIDiscovered?.Invoke(this, poi);
	}

	/// <summary>
	/// Should be called when a player's money has changed.
	/// </summary>
	public void OnPlayerMoneyChanged(PlayerState playerState)
	{
		PlayerMoneyChanged?.Invoke(this, playerState);
	}

	/// <summary>
	/// Should be called when the player's fame score has changed.
	/// </summary>
	public void OnPlayerFameChanged(int oldFame, int newFame)
	{
		PlayerFameChanged?.Invoke(this, new ValueChangedEventArgs<int>(oldFame, newFame));
	}

	/// <summary>
	/// Should be called when the player's reputation with a faction has changed.
	/// </summary>
	public void OnFactionReputationChanged(ID<FactionRules> faction, int oldReputation, int newReputation)
	{
		FactionReputationChanged?.Invoke(this, new FactionReputationChangedEventArgs(faction, oldReputation, newReputation));
	}

	/// <summary>
	/// Should be called by a ship when it splits into multiple pieces.
	/// </summary>
	public void OnShipSplit(Ship oldShip, IReadOnlyList<Ship> newShips)
	{
		ShipSplit?.Invoke(this, new ShipSplitEventArgs(oldShip, newShips));
	}
}

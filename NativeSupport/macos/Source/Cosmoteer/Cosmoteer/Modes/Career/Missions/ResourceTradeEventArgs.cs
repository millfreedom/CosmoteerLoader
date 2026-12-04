using System;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Jobs;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Contains information about a trade event.
/// </summary>
internal class ResourceTradeEventArgs : EventArgs
{
	/// <summary>
	/// Gets the type of trade that occurred.
	/// </summary>
	public TradeType TradeType { get; }

	/// <summary>
	/// Gets the type of resources that were traded.
	/// </summary>
	public ID<ResourceRules> ResourceType { get; }

	/// <summary>
	/// Gets the amount of resources that were traded.
	/// </summary>
	public int Amount { get; }

	/// <summary>
	/// Gets the crew that picked up or delivered the resources.
	/// </summary>
	public CrewSoul Crew { get; }

	/// <summary>
	/// Gets the ship from which the resources were picked up.
	/// </summary>
	public Ship? SourceShip { get; }

	/// <summary>
	/// Gets the ship to which the resources were delivered.
	/// </summary>
	public Ship? SinkShip { get; }

	/// <summary>
	/// Creates a new ResourceTradeEventArgs.
	/// </summary>
	public ResourceTradeEventArgs(TradeType tradeType, ID<ResourceRules> resourceType, int amount, CrewSoul crew, Ship? sourceShip, Ship? sinkShip)
	{
		TradeType = tradeType;
		ResourceType = resourceType;
		Amount = amount;
		Crew = crew;
		SourceShip = sourceShip;
		SinkShip = sinkShip;
	}
}

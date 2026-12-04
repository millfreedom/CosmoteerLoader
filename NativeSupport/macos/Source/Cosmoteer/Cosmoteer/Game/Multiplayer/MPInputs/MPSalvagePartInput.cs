using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Instructs a ship to salvage a part.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SalvagePart")]
internal class MPSalvagePartInput : MPInput
{
	/// <summary>
	/// Gets the ship doing the salvaging.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the part being salvaged.
	/// </summary>
	[Serialize]
	public Part? SalvagePart { get; private set; }

	/// <summary>
	/// Gets the types of resource nuggets that should be automatically collected when spawned from the salvaged parts.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public HashSet<ID<ResourceRules>>? AutoCollectResourceTypes { get; private set; }

	/// <summary>
	/// Creates a new MPSalvagePartInput that instructs the specified ship to salvage the specified part.
	/// </summary>
	public MPSalvagePartInput(Ship ship, Part salvagePart, HashSet<ID<ResourceRules>>? autoCollectResourceTypes)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (salvagePart == null)
		{
			throw new ArgumentNullException("salvagePart");
		}
		Ship = ship;
		SalvagePart = salvagePart;
		AutoCollectResourceTypes = autoCollectResourceTypes;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		SalvageJob job = Ship.Resources.SalvagePart(SalvagePart, AutoCollectResourceTypes, autoCancel: false, confirmed: false);
		if (job.PlayerTimeIssued == Time.MinValue)
		{
			job.PlayerTimeIssued = App.Clock.Time;
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && Ship.ExistsInSim(game.Sim) && Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) && SalvagePart?.Ship != null && game.Sim.Mode.CanSalvage(Ship.Metadata.PlayerIndex, SalvagePart.Ship, allowSalvageOwnShip: true))
		{
			Ship.Resources.SalvagePart(SalvagePart, AutoCollectResourceTypes, autoCancel: false, confirmed: true);
		}
	}
}

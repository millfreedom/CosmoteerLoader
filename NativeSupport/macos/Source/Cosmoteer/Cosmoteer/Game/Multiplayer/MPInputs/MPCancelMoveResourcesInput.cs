using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Cancels a request to manually move resources between source and sink.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CancelMoveResources")]
internal class MPCancelMoveResourcesInput : MPInput
{
	/// <summary>
	/// Gets the ship that owns the manual transfer job being canceled.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the ID of the manual transfer job being canceled.
	/// </summary>
	[Serialize]
	public CommandID ManualID { get; private set; }

	/// <summary>
	/// Gets the amount of resources being canceled.
	/// </summary>
	[Serialize]
	public int Amount { get; private set; }

	/// <summary>
	/// Creates a new MPCancelMoveResourcesInput.
	/// </summary>
	public MPCancelMoveResourcesInput(ResourceTransferJob job, int amount = int.MaxValue)
	{
		if (job == null)
		{
			throw new ArgumentNullException("job");
		}
		Ship = job.Ship;
		ManualID = job.ManualID.Value;
		Amount = amount;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		ResourceTransferJob job = Ship.Resources.GetManualTransferJob(ManualID);
		job.ResourcesRequested = new MPValue<int>(job.ResourcesRequested.Displayed - Amount, job.ResourcesRequested.Confirmed);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship == null || !Ship.ExistsInSim(game.Sim) || !Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex))
		{
			return;
		}
		ResourceTransferJob job = Ship.Resources.GetManualTransferJob(ManualID);
		if (job != null)
		{
			job.Cancel(Amount);
			if (job.Sink.IsConstructionSink)
			{
				Ship.OptionalConstructionManager?.CancelAll(cancelPrePurchased: true);
			}
		}
	}
}

using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts.UI;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Triggers multiple PartUITrigger components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UITrigger")]
internal class MPUITriggersInput : MPInput
{
	/// <summary>
	/// A list containing the PartUITrigger components to trigger.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<PartUITrigger?> Triggers { get; } = new List<PartUITrigger>();

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Triggers.Count == 0;

	/// <summary>
	/// Creates a new MPUITriggersInput.
	/// </summary>
	public MPUITriggersInput()
	{
	}

	/// <summary>
	/// Creates a new MPUITriggersInput that triggers the specified PartUITrigger component.
	/// </summary>
	public MPUITriggersInput(PartUITrigger trigger)
	{
		if (trigger == null)
		{
			throw new ArgumentNullException("trigger");
		}
		Triggers.Add(trigger);
	}

	/// <summary>
	/// Creates a new MPUITriggersInput that triggers the specified PartUITrigger components.
	/// </summary>
	public MPUITriggersInput(IEnumerable<PartUITrigger> triggers)
	{
		if (triggers == null)
		{
			throw new ArgumentNullException("triggers");
		}
		Triggers.AddRange(triggers);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		using TempList<PartUITrigger> toTrigger = TempList<PartUITrigger>.Alloc();
		foreach (PartUITrigger trigger in Triggers)
		{
			if (trigger != null && (force || (trigger.Ship != null && trigger.IsOperational && (!trigger.Rules.RequiresCommand || trigger.Ship.Commands.CanExecuteCommandsFrom(playerIndex)) && trigger.Ship.ExistsInSim(game.Sim) && !trigger.Part.IsDestroyed)))
			{
				toTrigger.Add(trigger);
			}
		}
		foreach (PartUITrigger trigger2 in toTrigger)
		{
			trigger2.Trigger();
		}
	}
}

using System.Collections.Generic;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Wraps multiple other MPInput objects into a single MPMultiInput.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Multi")]
internal class MPMultiInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of sub-inputs that will be executed.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<MPInput> SubInputs { get; } = new List<MPInput>();

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty
	{
		get
		{
			if (SubInputs.Count != 0)
			{
				return SubInputs.TrueForAll((MPInput mpi) => mpi.IsEmpty);
			}
			return true;
		}
	}

	/// <summary>
	/// Creates a new MPMultiInput.
	/// </summary>
	public MPMultiInput()
	{
	}

	/// <summary>
	/// Creates a new MPMultiInput that contains the specified single sub-input.
	/// </summary>
	public MPMultiInput(MPInput subInput)
	{
		SubInputs.Add(subInput);
	}

	/// <summary>
	/// Creates a new MPMultiInput that contains the specified sub-inputs.
	/// </summary>
	public MPMultiInput(IEnumerable<MPInput> subInputs)
	{
		SubInputs.AddRange(subInputs);
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		for (int i = 0; i < SubInputs.Count; i++)
		{
			MPInput subInput = SubInputs[i];
			if (!subInput.IsEmpty && game.Mode.AllowMPInput(subInput, game.LocalPlayerIndex, game.NetManager.LocalPlayerID))
			{
				subInput.ExecuteLocalImmediate(game);
			}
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
		for (int i = 0; i < SubInputs.Count; i++)
		{
			MPInput subInput = SubInputs[i];
			if (!subInput.IsEmpty && game.Mode.AllowMPInput(subInput, playerIndex, playerID))
			{
				subInput.Execute(game, playerIndex, playerID, force);
			}
		}
	}
}

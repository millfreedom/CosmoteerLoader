using Halfling;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Sets whether the game is paused.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetPaused")]
internal class MPSetPausedInput : MPInput
{
	/// <summary>
	/// Gets whether the game should be paused or not.
	/// </summary>
	[Serialize]
	public bool Paused { get; private set; }

	/// <summary>
	/// Creates a new MPSetPausedInput.
	/// </summary>
	public MPSetPausedInput(bool paused)
	{
		Paused = paused;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		MPValue<bool> paused = game.Sim.IsPaused;
		paused.Displayed = Paused;
		game.Sim.IsPaused = paused;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (game.Sim.IsPaused.GetValue(MPValueType.Confirmed) != Paused)
		{
			App.Audio.Play(Paused ? game.Rules.GameGui.TimePauseSound : game.Rules.GameGui.TimeContinueSound, AudioGroups.Interface);
		}
		game.Sim.IsPaused = new MPValue<bool>(Paused);
	}
}

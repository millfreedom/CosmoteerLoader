using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Sets the current game clock scale.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetClockScale")]
internal class MPSetClockScaleInput : MPInput
{
	/// <summary>
	/// Gets the speed at which the game should run.
	/// </summary>
	[Serialize]
	public float ClockScale { get; private set; }

	/// <summary>
	/// Creates a new MPSetClockScaleInput.
	/// </summary>
	public MPSetClockScaleInput(float clockScale)
	{
		ClockScale = clockScale;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		MPValue<float> clockScale = game.Sim.ClockScale;
		clockScale.Displayed = ClockScale;
		game.Sim.ClockScale = clockScale;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		GameSpeed gameSpeed = game.Sim.Rules.GameSpeeds.Find((GameSpeed s) => s.Speed.Equals(ClockScale));
		if (game.Sim.ClockScale.Confirmed > ClockScale)
		{
			App.Audio.Play(gameSpeed.DecreaseToSound, AudioGroups.Interface);
		}
		else
		{
			App.Audio.Play(gameSpeed.IncreaseToSound, AudioGroups.Interface);
		}
		game.Sim.ClockScale = new MPValue<float>(ClockScale);
	}
}

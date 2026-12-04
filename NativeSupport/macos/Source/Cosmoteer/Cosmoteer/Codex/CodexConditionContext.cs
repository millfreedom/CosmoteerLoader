using Cosmoteer.Game;
using Cosmoteer.Scripting;
using Cosmoteer.Simulation;

namespace Cosmoteer.Codex;

/// <summary>
/// Defines the variables that are accessible to codex page condition scripts.
/// </summary>
internal readonly struct CodexConditionContext
{
	/// <summary>
	/// Gets script access to the current game.
	/// </summary>
	[ScriptVariable("game")]
	public GameScriptAccess Game { get; }

	/// <summary>
	/// Gets script access to the current simulation.
	/// </summary>
	[ScriptVariable("sim")]
	public SimScriptAccess Sim { get; }

	/// <summary>
	/// Creates a new CodexConditionContext for the specified game.
	/// </summary>
	public CodexConditionContext(GameRoot game)
	{
		Game = game.ScriptAccess;
		Sim = game.Sim.ScriptAccess;
	}
}

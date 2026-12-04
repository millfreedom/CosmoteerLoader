using Cosmoteer.Simulation;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// The base class for career-mode simulation scene components.
/// </summary>
internal abstract class CareerSimComponent : SimComponent
{
	/// <summary>
	/// Gets the CareerSimModeManager for the current SimRoot.
	/// </summary>
	public CareerSimModeManager SimMode => (CareerSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the CareerGameModeManager for the current GameRoot.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the CareerModeRules.
	/// </summary>
	public CareerModeRules Rules => GameApp.Rules.CareerMode;

	/// <summary>
	/// Creates a new CareerSimComponent.
	/// </summary>
	protected CareerSimComponent(SimRoot sim)
		: base(sim)
	{
		sim.Components.Add(this);
	}
}

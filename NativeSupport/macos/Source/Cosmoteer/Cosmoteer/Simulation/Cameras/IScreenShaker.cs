namespace Cosmoteer.Simulation.Cameras;

/// <summary>
/// Can be added to the ScreenShakeController to increase the amount of screen shake.
/// </summary>
internal interface IScreenShaker
{
	/// <summary>
	/// Gets the amount of screen shake that should currently be applied.
	/// </summary>
	float ScreenShakeAmount { get; }
}

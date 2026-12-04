namespace Cosmoteer.Simulation;

/// <summary>
/// Exposes a method that allows a configuration window to be opened.
/// </summary>
internal interface IConfigurableSimObject : ISelectableSimObject
{
	/// <summary>
	/// Shows a window that allows the player to further configure this object.
	/// </summary>
	void ShowConfigWindow();
}

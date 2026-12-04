namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// Exposes a property that gets or sets the active state of the implementing object.
/// </summary>
public interface IActiveStateToggled
{
	/// <summary>
	/// Gets or sets whether this object is active.
	/// </summary>
	bool Active { get; set; }
}

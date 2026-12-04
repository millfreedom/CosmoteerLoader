using System;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A simple implementation of IToggle that allows the toggle's value to be externally manipulated.
/// </summary>
public class SimpleToggle : IToggle
{
	/// <summary>
	/// Gets whether this toggle is currently in the 'on' state.
	/// </summary>
	public bool IsOn
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				IsOnChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Invoked when the IsOn property has changed.
	/// </summary>
	public event EventHandler<EventArgs>? IsOnChanged;

	/// <summary>
	/// Creates a new SimpleToggle with the specified initial toggle state.
	/// </summary>
	public SimpleToggle(bool isOn)
	{
		IsOn = isOn;
	}
}

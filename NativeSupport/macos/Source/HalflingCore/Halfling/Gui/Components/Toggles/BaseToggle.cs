using System;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A common base implementation of the IToggle interface.
/// </summary>
public abstract class BaseToggle : IToggle
{
	/// <summary>
	/// Gets whether this toggle is currently in the 'on' state.
	/// </summary>
	public bool IsOn
	{
		get;
		protected set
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
}

using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle is on when another toggle is *not* on.
/// </summary>
public class NotToggle : BaseToggle
{
	private readonly IToggle _toggle;

	/// <summary>
	/// Creates a new NotToggle that is no when the specified toggle is *not* on.
	/// </summary>
	public NotToggle(IToggle toggle)
	{
		if (toggle == null)
		{
			throw new ArgumentNullException("toggle");
		}
		_toggle = toggle;
		WeakEventHandler.Subscribe<IToggle, EventArgs>(toggle, "IsOnChanged", OnToggleIsOnChanged);
		OnToggleIsOnChanged(null, null);
	}

	/// <summary>
	/// Called when the on state of the toggle has changed.
	/// </summary>
	private void OnToggleIsOnChanged(object? sender, EventArgs? e)
	{
		IsOn = !_toggle.IsOn;
	}
}

using System;
using System.Linq;
using Halfling.Events;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on when all of a specified list of other toggles are on.
/// </summary>
public class AndToggle : BaseToggle
{
	private readonly IToggle[] _toggles;

	/// <summary>
	/// Creates a new AndToggle that is on when all of the specified toggles are on.
	/// </summary>
	public AndToggle(params IToggle[] toggles)
	{
		if (toggles == null)
		{
			throw new ArgumentNullException("toggles");
		}
		_toggles = new IToggle[toggles.Length];
		for (int i = 0; i < toggles.Length; i++)
		{
			IToggle toggle = toggles[i];
			_toggles[i] = toggle ?? throw new ArgumentException($"The specified toggle at index {i} is null.");
			WeakEventHandler.Subscribe<IToggle, EventArgs>(toggle, "IsOnChanged", OnToggleIsOnChanged);
		}
		OnToggleIsOnChanged(null, null);
	}

	/// <summary>
	/// Called when the on state of a toggle has changed.
	/// </summary>
	private void OnToggleIsOnChanged(object? sender, EventArgs? e)
	{
		IsOn = _toggles.All((IToggle t) => t.IsOn);
	}
}

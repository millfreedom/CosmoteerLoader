using System;
using System.Linq;
using Halfling.Events;

namespace Halfling.Gui.Components.Toggles;

/// <summary>
/// A toggle that is on when exactly one of a specified list of other toggles are on.
/// </summary>
public class XorToggle : BaseToggle
{
	private readonly IToggle[] _toggles;

	/// <summary>
	/// Creates a new XorToggle that is on when exactly one of the specified toggles are on.
	/// </summary>
	public XorToggle(params IToggle[] toggles)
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
		IsOn = _toggles.Count((IToggle t) => t.IsOn) == 1;
	}
}

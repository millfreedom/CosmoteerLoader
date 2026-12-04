using System;

namespace Halfling.Gui;

/// <summary>
/// Stores data for a SettingsCopied event.
/// </summary>
public class SettingsCopiedEventArgs : EventArgs
{
	/// <summary>
	/// The Widget from which settings were copied.
	/// </summary>
	public Widget SourceWidget { get; }

	/// <summary>
	/// The Widget to which settings were copied.
	/// </summary>
	public Widget DestWidget { get; }

	/// <summary>
	/// Creates a new SettingsCopiedEventArgs.
	/// </summary>
	public SettingsCopiedEventArgs(Widget sourceWidget, Widget destWidget)
	{
		SourceWidget = sourceWidget;
		DestWidget = destWidget;
	}
}

using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// Exposes a Text string property and an event that is fired when the property changes.
/// </summary>
public interface ITextProvider
{
	/// <summary>
	/// Gets the text.
	/// </summary>
	string Text { get; }

	/// <summary>
	/// Invoked when the value of the Text property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<string>> TextChanged;
}

using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Text;

/// <summary>
/// Implements the IModifiableTextProvider interface given a string.
/// </summary>
public class SimpleTextProvider : IModifiableTextProvider, ITextProvider
{
	private readonly object _sender;

	private string _text;

	/// <summary>
	/// Gets or sets the text.
	/// </summary>
	public string Text
	{
		get
		{
			return _text;
		}
		set
		{
			if (value != _text)
			{
				string oldText = _text;
				_text = value;
				TextChanged?.Invoke(_sender, new ValueChangedEventArgs<string>(oldText, _text));
			}
		}
	}

	/// <summary>
	/// Invoked when the value of the Text property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

	/// <summary>
	/// Creates a new SimpleTextProvider that provides the specified text.
	/// </summary>
	/// <param name="sender">The object to pass as the 'sender' parameter to invoked events, or null to pass this SimpleTextProvider.</param>
	public SimpleTextProvider(string text, object? sender)
	{
		_sender = sender ?? this;
		_text = text;
	}

	/// <summary>
	/// Returns the text provided by this SimpleTextProvider.
	/// </summary>
	public override string ToString()
	{
		return Text;
	}
}

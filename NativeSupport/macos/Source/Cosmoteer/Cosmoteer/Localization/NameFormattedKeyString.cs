using System;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Events;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;

namespace Cosmoteer.Localization;

/// <summary>
/// Provides a text string associated with a localization key and formatted with a map of named arguments.
/// </summary>
internal class NameFormattedKeyString : ITextProvider, IPortableHashable
{
	/// <summary>
	/// Gets the key used to lookup the text in the appropriate language file.
	/// </summary>
	public string Key { get; set; }

	/// <summary>
	/// The arguments used to format the string.
	/// </summary>
	public IDictionary<string, object?> Args { get; }

	/// <summary>
	/// Gets the text associated with this FormattedKeyString.
	/// </summary>
	public string Text { get; private set; }

	/// <summary>
	/// Invoked when the text associated with this FormattedKeyString has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

	/// <summary>
	/// Creates a new NameFormattedKeyString that accesses the text associated with the specified key and formats the text with the specified named args
	/// </summary>
	public NameFormattedKeyString(string key, IDictionary<string, object?> args)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		Key = key;
		Args = new Dictionary<string, object>(args);
		Text = Strings.NamedFormatText(Key, args);
		WeakEventHandler.SubscribeStatic<EventArgs>(typeof(Strings), "LanguageLoaded", OnLanguageLoaded);
	}

	/// <summary>
	/// Returns the texted associated with this NameFormattedKeyString.
	/// </summary>
	public override string ToString()
	{
		return Text;
	}

	/// <summary>
	/// Returns a hash value of this object that is portable across platforms.
	/// </summary>
	int IPortableHashable.GetPortableHash(PortableHasher hasher, MemberInfo? member)
	{
		throw new NotSupportedException("Cannot portable hash NameFormattedKeyString objects.");
	}

	/// <summary>
	/// Called when a language has been loaded.
	/// </summary>
	private void OnLanguageLoaded(object? sender, EventArgs e)
	{
		string oldText = Text;
		Text = Strings.NamedFormatText(Key, Args);
		if (oldText != Text)
		{
			TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldText, Text));
		}
	}
}

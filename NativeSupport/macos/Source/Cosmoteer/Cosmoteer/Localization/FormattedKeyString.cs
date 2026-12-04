using System;
using System.Reflection;
using Halfling.Events;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;

namespace Cosmoteer.Localization;

/// <summary>
/// Provides a text string associated with a localization key and formatted with a variable number of arguments.
/// </summary>
internal class FormattedKeyString : ITextProvider, IPortableHashable
{
	/// <summary>
	/// Gets the key used to lookup the text in the appropriate language file.
	/// </summary>
	public string Key { get; set; }

	/// <summary>
	/// The arguments used to format the string.
	/// </summary>
	public object?[] Args { get; set; }

	/// <summary>
	/// Gets the text associated with this FormattedKeyString.
	/// </summary>
	public string Text { get; private set; }

	/// <summary>
	/// Invoked when the text associated with this FormattedKeyString has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

	/// <summary>
	/// Creates a new FormattedKeyString that accesses the text associated with the specified key and formats the text with the specified args
	/// </summary>
	public FormattedKeyString(string key, params object?[] args)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		Key = key;
		Args = args;
		Text = Strings.FormatText(Key, args);
		WeakEventHandler.SubscribeStatic<EventArgs>(typeof(Strings), "LanguageLoaded", OnLanguageLoaded);
	}

	/// <summary>
	/// Returns the texted associated with this FormattedKeyString.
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
		throw new NotSupportedException("Cannot portable hash FormattedKeyString objects.");
	}

	/// <summary>
	/// Called when a language has been loaded.
	/// </summary>
	private void OnLanguageLoaded(object? sender, EventArgs e)
	{
		string oldText = Text;
		Text = Strings.FormatText(Key, Args);
		if (oldText != Text)
		{
			TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldText, Text));
		}
	}
}

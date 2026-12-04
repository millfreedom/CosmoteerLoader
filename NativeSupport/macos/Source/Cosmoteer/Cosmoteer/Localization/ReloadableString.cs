using System;
using System.Reflection;
using Halfling.Events;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;

namespace Cosmoteer.Localization;

/// <summary>
/// The base class for an ITextProvider that pre-generates its text and re-generates its text whenever the language is reloaded.
/// </summary>
internal abstract class ReloadableString : ITextProvider, IPortableHashable
{
	private string? _text;

	/// <summary>
	/// Gets the text.
	/// </summary>
	public string Text
	{
		get
		{
			if (_text == null)
			{
				_text = GetText();
			}
			return _text;
		}
	}

	/// <summary>
	/// Invoked when the value of the Text property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

	/// <summary>
	/// Initializes a new ReloadableString.
	/// </summary>
	protected ReloadableString()
	{
		WeakEventHandler.SubscribeStatic<EventArgs>(typeof(Strings), "LanguageLoaded", OnLanguageLoaded);
	}

	/// <summary>
	/// Manually reloads this ReloadableString. This does not have to be manually called when the language is reloaded.
	/// </summary>
	public void Reload()
	{
		string oldText = Text;
		_text = GetText();
		if (oldText != Text)
		{
			TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldText, Text));
		}
	}

	/// <summary>
	/// Returns a hash value of this object that is portable across platforms.
	/// </summary>
	int IPortableHashable.GetPortableHash(PortableHasher hasher, MemberInfo? member)
	{
		throw new NotSupportedException("Cannot portable hash ReloadableString objects.");
	}

	/// <summary>
	/// Returns the text associated with this ReloadableString.
	/// </summary>
	public override string ToString()
	{
		return Text;
	}

	/// <summary>
	/// Returns the string to be provided. This will be called once upon first accessing the Text property and every time the language is reloaded.
	/// </summary>
	protected abstract string GetText();

	/// <summary>
	/// Called when a language has been loaded.
	/// </summary>
	private void OnLanguageLoaded(object? sender, EventArgs e)
	{
		Reload();
	}
}

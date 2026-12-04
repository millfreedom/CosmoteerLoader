using System;
using System.Reflection;
using Halfling.Events;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Localization;

/// <summary>
/// Provides a text string associated with a localization key.
/// </summary>
internal class KeyString : ITextProvider, IGenericSerializable, IPortableHashable
{
	/// <summary>
	/// Gets the key used to lookup the text in the appropriate language file.
	/// </summary>
	public string Key { get; }

	/// <summary>
	/// Gets the text associated with this KeyString.
	/// </summary>
	public string Text { get; private set; }

	/// <summary>
	/// Invoked when the text associated with this KeyString has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

	/// <summary>
	/// Creates a new KeyString that accesses the text associated with the specified key.
	/// </summary>
	public KeyString(string key)
	{
		if (key == null)
		{
			throw new ArgumentNullException("key");
		}
		Key = key;
		Text = Strings.GetText(Key);
		WeakEventHandler.SubscribeStatic<EventArgs>(typeof(Strings), "LanguageLoaded", OnLanguageLoaded);
	}

	/// <summary>
	/// Returns whether this KeyString is equal to the specified other KeyString.
	/// </summary>
	protected bool Equals(KeyString other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		return string.Equals(Key, other.Key);
	}

	/// <summary>
	/// Returns whether this KeyString is equal to the specified object.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (this == obj)
		{
			return true;
		}
		if (obj.GetType() != GetType())
		{
			return false;
		}
		return Equals((KeyString)obj);
	}

	/// <summary>
	/// Returns the hash code for this KeyString.
	/// </summary>
	public override int GetHashCode()
	{
		return Key.GetHashCode();
	}

	/// <summary>
	/// Returns the text associated with this KeyString.
	/// </summary>
	public override string ToString()
	{
		return Text;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(Key);
	}

	/// <summary>
	/// Returns a hash value of this object that is portable across platforms.
	/// </summary>
	int IPortableHashable.GetPortableHash(PortableHasher hasher, MemberInfo? member)
	{
		throw new NotSupportedException("Cannot portable hash KeyString objects.");
	}

	/// <summary>
	/// Called when a language has been loaded.
	/// </summary>
	private void OnLanguageLoaded(object? sender, EventArgs e)
	{
		string oldText = Text;
		Text = Strings.GetText(Key);
		if (oldText != Text)
		{
			TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldText, Text));
		}
	}

	/// <summary>
	/// Reads a KeyString from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected static KeyString ReadFrom(GenericSerialReader reader, MemberInfo member)
	{
		string key = reader.Read<string>();
		return Strings.KeyString(key);
	}
}

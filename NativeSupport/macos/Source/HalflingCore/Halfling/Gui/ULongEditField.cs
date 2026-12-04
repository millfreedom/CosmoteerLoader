using System;
using System.Globalization;
using Halfling.Events;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that supports entry of an unsigned 64-bit integer number.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ULongEditField : TextEditField
{
	private ulong _value;

	/// <summary>
	/// If creating a new ULongEditField via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ULongEditField Default
	{
		get
		{
			if (field == null)
			{
				field = new ULongEditField(null);
				field.CopySettingsFrom(TextEditField.DefaultSingleLine);
				field.TextEditController.CharFilter = CharFilters.SignedInteger;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets or sets the integer value entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public ulong Value
	{
		get
		{
			return _value;
		}
		set
		{
			if (value != _value)
			{
				ulong old = _value;
				_value = Mathx.Clamp(value, MinValue, MaxValue);
				Text = value.ToString(CultureInfo.CurrentCulture);
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<ulong>(old, _value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the minimum value that can be entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public ulong MinValue
	{
		get;
		set
		{
			field = value;
			Value = Mathx.Clamp(Value, MinValue, MaxValue);
		}
	}

	/// <summary>
	/// Gets or sets the maximum value that can be entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public ulong MaxValue
	{
		get;
		set
		{
			field = value;
			Value = Mathx.Clamp(Value, MinValue, MaxValue);
		}
	} = ulong.MaxValue;

	/// <summary>
	/// Invoked when the integer value of this field has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<ulong>>? ValueChanged;

	/// <summary>
	/// Creates a new ULongEditField.
	/// </summary>
	public ULongEditField(ULongEditField? copySettingsFrom)
		: base(null)
	{
		TextChanged += OnTextChanged;
		FocusController.Defocused += OnDefocused;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		Text = _value.ToString(CultureInfo.CurrentCulture);
	}

	/// <summary>
	/// Creates a new ULongEditField, copying settings from ULongEditField.Default.
	/// </summary>
	public ULongEditField()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified ULongEditField.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ULongEditField other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			Value = other.Value;
			MinValue = other.MinValue;
			MaxValue = other.MaxValue;
		});
	}

	/// <summary>
	/// Called when the text has been changed.
	/// </summary>
	private void OnTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		if (ulong.TryParse(Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var value))
		{
			ulong newValue = Mathx.Clamp(value, MinValue, MaxValue);
			if (newValue != _value)
			{
				ulong old = _value;
				_value = newValue;
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<ulong>(old, newValue));
			}
		}
	}

	/// <summary>
	/// Called when this field has been defocused.
	/// </summary>
	private void OnDefocused(object? sender, EventArgs e)
	{
		Text = _value.ToString(CultureInfo.CurrentCulture);
	}
}

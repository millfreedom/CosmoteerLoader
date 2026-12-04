using System;
using System.Globalization;
using Halfling.Events;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that supports entry of a signed 32-bit integer number.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class IntEditField : TextEditField
{
	private int _value;

	/// <summary>
	/// If creating a new IntEditField via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static IntEditField Default
	{
		get
		{
			if (field == null)
			{
				field = new IntEditField(null);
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
	public int Value
	{
		get
		{
			return _value;
		}
		set
		{
			if (value != _value)
			{
				int old = _value;
				_value = Mathx.Clamp(value, MinValue, MaxValue);
				Text = value.ToString(CultureInfo.CurrentCulture);
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<int>(old, _value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the minimum value that can be entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public int MinValue
	{
		get;
		set
		{
			field = value;
			Value = Mathx.Clamp(Value, MinValue, MaxValue);
		}
	} = int.MinValue;

	/// <summary>
	/// Gets or sets the maximum value that can be entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public int MaxValue
	{
		get;
		set
		{
			field = value;
			Value = Mathx.Clamp(Value, MinValue, MaxValue);
		}
	} = int.MaxValue;

	/// <summary>
	/// Invoked when the integer value of this field has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<int>>? ValueChanged;

	/// <summary>
	/// Creates a new IntEditField.
	/// </summary>
	public IntEditField(IntEditField? copySettingsFrom)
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
	/// Creates a new IntEditField, copying settings from IntEditField.Default.
	/// </summary>
	public IntEditField()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified IntEditField.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(IntEditField other)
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
		if (int.TryParse(Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
		{
			int newValue = Mathx.Clamp(value, MinValue, MaxValue);
			if (newValue != _value)
			{
				int old = _value;
				_value = newValue;
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<int>(old, newValue));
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

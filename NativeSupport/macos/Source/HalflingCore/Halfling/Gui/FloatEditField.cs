using System;
using System.Globalization;
using Halfling.Events;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that supports entry of a float number.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class FloatEditField : TextEditField
{
	private float _value;

	/// <summary>
	/// If creating a new FloatEditField via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static FloatEditField Default
	{
		get
		{
			if (field == null)
			{
				field = new FloatEditField(null);
				field.CopySettingsFrom(TextEditField.DefaultSingleLine);
				field.TextEditController.CharFilter = CharFilters.SignedDecimal;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets or sets the float value entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public float Value
	{
		get
		{
			return _value;
		}
		set
		{
			if (!value.Equals(_value))
			{
				float old = _value;
				_value = Mathx.Clamp(value, MinValue, MaxValue);
				Text = value.ToString(CultureInfo.CurrentCulture);
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(old, _value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the minimum value that can be entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public float MinValue
	{
		get;
		set
		{
			field = value;
			Value = Mathx.Clamp(Value, MinValue, MaxValue);
		}
	} = float.MinValue;

	/// <summary>
	/// Gets or sets the maximum value that can be entered into this field.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize]
	public float MaxValue
	{
		get;
		set
		{
			field = value;
			Value = Mathx.Clamp(Value, MinValue, MaxValue);
		}
	} = float.MaxValue;

	/// <summary>
	/// Invoked when the float value of this field has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<float>>? ValueChanged;

	/// <summary>
	/// Creates a new FloatEditField.
	/// </summary>
	public FloatEditField(FloatEditField? copySettingsFrom)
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
	/// Creates a new FloatEditField, copying settings from FloatEditField.Default.
	/// </summary>
	public FloatEditField()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified FloatEditField.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(FloatEditField other)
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
		if (float.TryParse(Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value))
		{
			float newValue = Mathx.Clamp(value, MinValue, MaxValue);
			if (!newValue.Equals(_value))
			{
				float old = _value;
				_value = newValue;
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(old, newValue));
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

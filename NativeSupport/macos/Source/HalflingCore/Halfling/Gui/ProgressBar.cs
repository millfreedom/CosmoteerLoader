using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A static Widget with an overylay sprite that is clipped according to a value.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ProgressBar : StaticWidget, IRangedValueProvider<float>, IValueProvider<float>, IModifiableValueProvider<float>
{
	private EventHandler<ValueChangedEventArgs<float>>? e_minValueChanged;

	private EventHandler<ValueChangedEventArgs<float>>? e_maxValueChanged;

	/// <summary>
	/// If creating a new ProgressBar via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ProgressBar Default
	{
		get
		{
			if (field == null)
			{
				field = new ProgressBar(null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.ProgressNineSlice.Flags = NineSliceFlags.Center;
				field.ProgressNineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, Color.White, Vector2.Zero, Rect.Zero));
				field.ProgressSpriteUVs.Enabled = false;
				field.Fill.HorizontalFillMode = HorizontalFillMode.LeftToRight;
				field.Fill.VerticalFillMode = VerticalFillMode.AlwaysFull;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the nine-slice that is rendered according to the value of this ProgressBar.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice ProgressNineSlice { get; }

	/// <summary>
	/// Gets the settings for how the ProgressSprite is filled as the Value property increases.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public FilledRectProvider Fill { get; }

	/// <summary>
	/// Gets the settings for whether and how the ProgressSprite's UVRect will be adjusted depending on the value of this Progressbar.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSpriteUVManager ProgressSpriteUVs { get; }

	/// <summary>
	/// Gets the current value to display on this ProgressBar.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float Value
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				float oldValue = field;
				field = value;
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(oldValue, value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the value at which this ProgressBar will be completely empty.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float EmptyValue
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				float oldEmptyValue = field;
				field = value;
				e_minValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(oldEmptyValue, value));
			}
		}
	}

	/// <summary>
	/// Gets the lower bound for the Value property.
	/// </summary>
	float IRangedValueProvider<float>.MinValue => EmptyValue;

	/// <summary>
	/// Gets or sets the value at which this ProgressBar will be completely full.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public float FullValue
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				float oldFullValue = field;
				field = value;
				e_maxValueChanged?.Invoke(this, new ValueChangedEventArgs<float>(oldFullValue, value));
			}
		}
	} = 1f;

	/// <summary>
	/// Gets the upper bound for the value property.
	/// </summary>
	float IRangedValueProvider<float>.MaxValue => FullValue;

	/// <summary>
	/// Invoked when the Value property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<float>>? ValueChanged;

	/// <summary>
	/// Invoked when the MinValue property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<float>> IRangedValueProvider<float>.MinValueChanged
	{
		add
		{
			e_minValueChanged = (EventHandler<ValueChangedEventArgs<float>>)Delegate.Combine(e_minValueChanged, value);
		}
		remove
		{
			e_minValueChanged = (EventHandler<ValueChangedEventArgs<float>>)Delegate.Remove(e_minValueChanged, value);
		}
	}

	/// <summary>
	/// Invoked when the MaxValue property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<float>> IRangedValueProvider<float>.MaxValueChanged
	{
		add
		{
			e_maxValueChanged = (EventHandler<ValueChangedEventArgs<float>>)Delegate.Combine(e_maxValueChanged, value);
		}
		remove
		{
			e_maxValueChanged = (EventHandler<ValueChangedEventArgs<float>>)Delegate.Remove(e_maxValueChanged, value);
		}
	}

	/// <summary>
	/// Creates a new ProgressBar.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ProgressBar.</param>
	public ProgressBar(ProgressBar? copySettingsFrom)
		: base(null)
	{
		Fill = new FilledRectProvider(NineSlice, this);
		ProgressNineSlice = new WidgetNineSlice(Fill);
		Components.Add(ProgressNineSlice);
		ProgressSpriteUVs = new WidgetSpriteUVManager(ProgressNineSlice.RectProvider, Fill.RectProvider, ProgressNineSlice.CenterSprite, enabled: false);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ProgressBar, copying settings from ProgressBar.Default.
	/// </summary>
	public ProgressBar()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified ProgressBar.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ProgressBar other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ProgressNineSlice.CopySettingsFrom(other.ProgressNineSlice);
			ProgressSpriteUVs.CopySettingsFrom(other.ProgressSpriteUVs);
			Fill.CopySettingsFrom(other.Fill);
			Value = other.Value;
			EmptyValue = other.EmptyValue;
			FullValue = other.FullValue;
		});
	}
}

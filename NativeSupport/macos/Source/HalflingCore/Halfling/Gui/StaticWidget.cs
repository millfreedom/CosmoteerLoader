using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Graphics;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget with a nine-slice that does not visually react to user input.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class StaticWidget : Widget
{
	/// <summary>
	/// If creating a new StaticWidget via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static StaticWidget Default
	{
		get
		{
			if (field == null)
			{
				field = new StaticWidget(null);
				field.CopySettingsFrom(Widget.Default);
				field.NineSlice.CopyBordersFrom(new Sprite((Texture?)null, new Color(0.6f, 0.6f, 0.6f, 0.8f), Vector2.Zero, Rect.Zero));
				field.NineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, new Color(0.4f, 0.4f, 0.4f, 0.8f), Vector2.Zero, Rect.Zero));
				field.NineSlice.Borders = new Borders(1f, 1f, 1f, 1f);
				field.NineSlice.Bleed = new Borders(0f, 0f, 0f, 0f);
				field.NineSlice.Flags = NineSliceFlags.All;
				field.InputBlockMode = InputBlockMode.Always;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how this widget's nine-slice is rendered.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice NineSlice { get; }

	/// <summary>
	/// Creates a new StaticWidget.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified StaticWidget.</param>
	public StaticWidget(StaticWidget? copySettingsFrom)
		: base(null)
	{
		NineSlice = new WidgetNineSlice(this);
		Components.Add(NineSlice);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new StaticWidget, copying settings from StaticWidget.Default.
	/// </summary>
	public StaticWidget()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified StaticWidget.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(StaticWidget other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			NineSlice.CopySettingsFrom(other.NineSlice);
		});
	}
}

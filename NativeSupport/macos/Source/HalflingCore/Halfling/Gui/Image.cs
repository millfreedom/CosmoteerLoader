using System;
using Halfling.Graphics;
using Halfling.Gui.Components.Graphics;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that displays a single, customizable image.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class Image : StaticWidget, IImageWidget
{
	/// <summary>
	/// If creating a new Image via the default constructor
	/// </summary>
	public new static Image Default
	{
		get
		{
			if (field == null)
			{
				field = new Image((Image?)null);
				field.CopySettingsFrom(StaticWidget.Default);
				field.NineSlice.Flags = NineSliceFlags.None;
				field.InputBlockMode = InputBlockMode.Auto;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how this widget's sprite is rendered.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSingleSprite Sprite { get; }

	/// <summary>
	/// Gets the image sprite of this widget.
	/// </summary>
	WidgetSingleSprite IImageWidget.ImageSprite => Sprite;

	/// <summary>
	/// Creates a new Image.
	/// </summary>
	/// <param name="copySettingsFrom">if not null, copies settings from the specified Image.</param>
	public Image(Image? copySettingsFrom)
		: base(null)
	{
		Sprite = new WidgetSingleSprite(this);
		Components.Add(Sprite);
		AutoSize.DesiredSizeProvider = Sprite;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new Image, copying settings from Image.Default.
	/// </summary>
	public Image()
		: this(Default)
	{
	}

	/// <summary>
	/// Creates a new Image initialized with the specified sprite.
	/// </summary>
	/// <param name="copySettingsFrom">if not null, copies settings from the specified Image.</param>
	public Image(ISprite? sprite, Image copySettingsFrom)
		: this(copySettingsFrom)
	{
		Sprite.CopySpriteFrom(sprite);
	}

	/// <summary>
	/// Creates a new Image initialized with the specified sprite, copying settings from Image.Default.
	/// </summary>
	public Image(ISprite? sprite)
		: this(Default)
	{
		Sprite.CopySpriteFrom(sprite);
	}

	/// <summary>
	/// Copies settings from the specified Label.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(Image other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			Sprite.CopySettingsFrom(other.Sprite);
		});
	}
}

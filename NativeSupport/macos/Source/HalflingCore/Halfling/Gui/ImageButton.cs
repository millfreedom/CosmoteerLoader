using System;
using Halfling.Graphics;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A clickable button with an image and text on top.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ImageButton : Button, IImageWidget
{
	/// <summary>
	/// If creating a new ImageButton via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ImageButton Default
	{
		get
		{
			if (field == null)
			{
				field = new ImageButton((ImageButton?)null);
				field.CopySettingsFrom(Button.Default);
				field.ImageRectController.InnerRectMode = InnerRectMode.Fill;
				field.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how and where the image is shown.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public InnerRectProvider ImageRectController { get; }

	/// <summary>
	/// Gets the settings for the image shown on this button.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSingleSprite ImageSprite { get; }

	/// <summary>
	/// Creates a new ImageButton.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ImageButton.</param>
	public ImageButton(ImageButton? copySettingsFrom)
		: base(null)
	{
		ImageRectController = new InnerRectProvider(StateNormalNineSlice);
		ImageRectController.RemainderContentsDesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer);
		ImageSprite = new WidgetSingleSprite(ImageRectController);
		int imageIndex = Mathx.Min(Mathx.Min(Components.IndexOf(StateNormalTextRenderer), Components.IndexOf(StateHighlightedTextRenderer)), Mathx.Min(Components.IndexOf(StatePressedTextRenderer), Components.IndexOf(StateDisabledTextRenderer)));
		Components.Insert(imageIndex, ImageSprite);
		StateNormalTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		StateHighlightedTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		StatePressedTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		StateDisabledTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice), ImageRectController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ImageButton, copying settings from ImageButton.Default.
	/// </summary>
	public ImageButton()
		: this(Default)
	{
	}

	/// <summary>
	/// Creates a new ImageButton initialized with the specified sprite.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ImageButton.</param>
	public ImageButton(ISprite? imageSprite, ImageButton? copySettingsFrom)
		: this(copySettingsFrom)
	{
		ImageSprite.CopySpriteFrom(imageSprite);
	}

	/// <summary>
	/// Creates a new ImageButton initialized with the specified sprite, copying settings from ImageButton.Default.
	/// </summary>
	public ImageButton(ISprite? imageSprite)
		: this(Default)
	{
		ImageSprite.CopySpriteFrom(imageSprite);
	}

	/// <summary>
	/// Copies settings from the specified ImageButton.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ImageButton other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ImageRectController.CopySettingsFrom(other.ImageRectController);
			ImageSprite.CopySettingsFrom(other.ImageSprite);
		});
	}
}

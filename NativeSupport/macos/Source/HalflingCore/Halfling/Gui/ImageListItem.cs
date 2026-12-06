using System;
using Halfling.Graphics;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A selectable ListItem with an image and text on top.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ImageListItem : ListItem, IImageWidget
{
	/// <summary>
	/// If creating a new ImageListItem via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ImageListItem Default
	{
		get
		{
			if (field == null)
			{
				field = new ImageListItem((ImageListItem?)null);
				field.CopySettingsFrom(ListItem.Default);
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
	/// Gets the settings for the image shown on this list item.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetSingleSprite ImageSprite { get; }

	/// <summary>
	/// Creates a new ImageListItem.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ImageListItem.</param>
	public ImageListItem(ImageListItem? copySettingsFrom)
		: base(null)
	{
		ImageRectController = new InnerRectProvider(StateNormalNineSlice);
		ImageRectController.RemainderContentsDesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer, SelectedTextRenderer);
		ImageSprite = new WidgetSingleSprite(ImageRectController);
		int imageIndex = Components.IndexOf(StateNormalTextRenderer);
		imageIndex = Mathx.Min(imageIndex, Components.IndexOf(StateHighlightedTextRenderer));
		imageIndex = Mathx.Min(imageIndex, Components.IndexOf(StateHighlightedTextRenderer));
		imageIndex = Mathx.Min(imageIndex, Components.IndexOf(StatePressedTextRenderer));
		imageIndex = Mathx.Min(imageIndex, Components.IndexOf(StateDisabledTextRenderer));
		imageIndex = Mathx.Min(imageIndex, Components.IndexOf(SelectedTextRenderer));
		Components.Insert(imageIndex, ImageSprite);
		StateNormalTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		StateHighlightedTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		StatePressedTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		StateDisabledTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		SelectedTextRenderer.RectProvider = ImageRectController.RemainderRectProvider;
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice, SelectedNineSlice), ImageRectController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ImageListItem, copying settings from ImageListItem.Default.
	/// </summary>
	public ImageListItem()
		: this(Default)
	{
	}

	/// <summary>
	/// Creates a new ImageListItem initialized with the specified sprite.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ImageListItem.</param>
	public ImageListItem(ISprite? imageSprite, ImageListItem? copySettingsFrom)
		: this(copySettingsFrom)
	{
		ImageSprite.CopySpriteFrom(imageSprite);
	}

	/// <summary>
	/// Creates a new ImageListItem initialized with the specified sprite, copying settings from ImageListItem.Default.
	/// </summary>
	public ImageListItem(ISprite? imageSprite)
		: this(Default)
	{
		ImageSprite.CopySpriteFrom(imageSprite);
	}

	/// <summary>
	/// Copies settings from the specified ImageListItem.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ImageListItem other)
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

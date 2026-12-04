using System;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A SelectableButton that has two complete sets of state nine-slices depending on whether it is selected and can also display a sprite.
/// </summary>
public class ToggledImageButton : SelectableButton
{
	/// <summary>
	/// If creating a new ToggledImageButton via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static ToggledImageButton Default
	{
		get
		{
			if (field == null)
			{
				field = new ToggledImageButton((ToggledImageButton?)null);
				field.CopySettingsFrom(SelectableButton.Default);
				field.StateNormalSelectedNineSlice.CopySettingsFrom(field.StateNormalNineSlice);
				field.StateHighlightedSelectedNineSlice.CopySettingsFrom(field.StateHighlightedNineSlice);
				field.StatePressedSelectedNineSlice.CopySettingsFrom(field.StatePressedNineSlice);
				field.StateDisabledSelectedNineSlice.CopySettingsFrom(field.StateDisabledSelectedNineSlice);
				field.ImageRectController.InnerRectMode = InnerRectMode.Fill;
				field.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Normal" state and is selected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StateNormalSelectedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Highlighted" state and is selected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StateHighlightedSelectedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Pressed" or "HotkeyPressed" states and is selected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StatePressedSelectedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Disabled" state and is selected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StateDisabledSelectedNineSlice { get; }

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
	/// Creates a new ToggledImageButton.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ToggledImageButton.</param>
	public ToggledImageButton(ToggledImageButton? copySettingsFrom)
		: base(null)
	{
		int insertIndex = Components.IndexOf(StateNormalTextRenderer);
		StateNormalSelectedNineSlice = new WidgetNineSlice(this);
		Components.Insert(insertIndex, StateNormalSelectedNineSlice);
		StateHighlightedSelectedNineSlice = new WidgetNineSlice(this);
		Components.Insert(insertIndex + 1, StateHighlightedSelectedNineSlice);
		StatePressedSelectedNineSlice = new WidgetNineSlice(this);
		Components.Insert(insertIndex + 2, StatePressedSelectedNineSlice);
		StateDisabledSelectedNineSlice = new WidgetNineSlice(this);
		Components.Insert(insertIndex + 3, StateDisabledSelectedNineSlice);
		ImageRectController = new InnerRectProvider(StateNormalNineSlice);
		ImageRectController.RemainderContentsDesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer);
		ImageSprite = new WidgetSingleSprite(ImageRectController);
		Components.Insert(insertIndex + 3, ImageSprite);
		ComponentToggles[StateNormalSelectedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: true), ComponentToggles[StateNormalNineSlice]);
		ComponentToggles[StateHighlightedSelectedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: true), ComponentToggles[StateHighlightedNineSlice]);
		ComponentToggles[StatePressedSelectedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: true), ComponentToggles[StatePressedNineSlice]);
		ComponentToggles[StateDisabledSelectedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: true), ComponentToggles[StateDisabledNineSlice]);
		ComponentToggles[StateNormalNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StateNormalNineSlice]);
		ComponentToggles[StateHighlightedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StateHighlightedNineSlice]);
		ComponentToggles[StatePressedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StatePressedNineSlice]);
		ComponentToggles[StateDisabledNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), ComponentToggles[StateDisabledNineSlice]);
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, ImageRectController, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice, StateNormalSelectedNineSlice, StateHighlightedSelectedNineSlice, StatePressedSelectedNineSlice, StateDisabledSelectedNineSlice), new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer, StateNormalSelectedNineSlice, StateHighlightedSelectedNineSlice, StatePressedSelectedNineSlice, StateDisabledSelectedNineSlice));
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ToggledImageButton, copying settings from ToggledImageButton.Default.
	/// </summary>
	public ToggledImageButton()
		: this(Default)
	{
	}

	/// <summary>
	/// Creates a new ToggledImageButton initialized with the specified sprite.
	/// </summary>
	public ToggledImageButton(ISprite? imageSprite, ToggledImageButton? copySettingsFrom)
		: this(copySettingsFrom)
	{
		ImageSprite.CopySpriteFrom(imageSprite);
	}

	/// <summary>
	/// Creates a new ToggledImageButton initialized with the specified sprite, copying settings from ToggledImageButton.Default.
	/// </summary>
	public ToggledImageButton(ISprite? imageSprite)
		: this(Default)
	{
		ImageSprite.CopySpriteFrom(imageSprite);
	}

	/// <summary>
	/// Copies settings from the specified ToggledImageButton.
	/// </summary>
	public void CopySettingsFrom(ToggledImageButton other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			StateNormalSelectedNineSlice.CopySettingsFrom(other.StateNormalSelectedNineSlice);
			StateHighlightedSelectedNineSlice.CopySettingsFrom(other.StateHighlightedSelectedNineSlice);
			StatePressedSelectedNineSlice.CopySettingsFrom(other.StatePressedSelectedNineSlice);
			StateDisabledSelectedNineSlice.CopySettingsFrom(other.StateDisabledSelectedNineSlice);
			ImageRectController.CopySettingsFrom(other.ImageRectController);
			ImageSprite.CopySettingsFrom(other.ImageSprite);
		});
	}
}

using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Droppers;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A button that causes another widget to be displayed near it when clicked.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class DropButton : Button
{
	/// <summary>
	/// If creating a DropButton via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static DropButton Default
	{
		get
		{
			if (field == null)
			{
				field = new DropButton(null);
				field.CopySettingsFrom(Button.Default);
				field.Height = 32f;
				field.ArrowRectController.BorderPadding = new Borders(2f);
				field.ArrowRectController.InnerRectSize = new Vector2(24f, 24f);
				field.ArrowRectController.InnerRectMode = InnerRectMode.Right;
				field.ArrowRectController.ClipInnerRect = true;
				field.TargetShownNineSlice.CenterSprite.CopyFrom(DefaultResources.ArrowUp);
				field.TargetShownNineSlice.Flags = NineSliceFlags.Center;
				field.TargetHiddenNineSlice.CenterSprite.CopyFrom(DefaultResources.ArrowDown);
				field.TargetHiddenNineSlice.Flags = NineSliceFlags.Center;
				field.TargetHiddenDisabledNineSlice.CopySettingsFrom(field.TargetHiddenNineSlice);
				field.TargetHiddenDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.FocusController.EnableClickInsideToFocus = false;
				field.FocusController.EnableClickOutsideToDefocus = true;
				field.FocusController.EnableClickInsideToDefocus = false;
				field.FocusController.EnableChainedWidgetChecking = true;
				field.TargetRectController.RestrictAutoSizeBounds = true;
				field.TargetRectController.SourceCorner = Corner.BottomLeft;
				field.TargetRectController.TargetCorner = Corner.TopLeft;
				field.TargetRectController.PreferredVerticalSpace = 150f;
				field.TargetRectController.MatchWidth = true;
				field.TargetRectController.MatchHeight = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how and when the user can click to focus this widget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetMouseFocusController FocusController { get; }

	/// <summary>
	/// Gets the audio sound effects to play when the focus state of this widget changes.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetFocusStateAudio FocusStateAudio { get; }

	/// <summary>
	/// Gets the settings for how and where the arrow sprite is shown.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public InnerRectProvider ArrowRectController { get; }

	/// <summary>
	/// Gets the settings for the nine-slice sprite shown when the drop target is shown.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice TargetShownNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice sprite shown when the drop target is hidden.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice TargetHiddenNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice sprite shown when the this DropList is disabled.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice TargetHiddenDisabledNineSlice { get; }

	/// <summary>
	/// Gets the settings for the component that controls the visibility and position of the DropTarget.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetDropTargetController DropTargetController { get; }

	/// <summary>
	/// Gets the settings for the component that controls the position of the drop target.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetRelativeRectController TargetRectController { get; }

	/// <summary>
	/// Creates a new DropButton.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified DropButton.</param>
	public DropButton(DropButton? copySettingsFrom)
		: base(null)
	{
		FocusController = new WidgetMouseFocusController(new FocusedWidgetManager());
		FocusController.ToggleTrigger = this;
		Components.Add(FocusController);
		FocusStateAudio = new WidgetFocusStateAudio(FocusController);
		Components.Add(FocusStateAudio);
		ArrowRectController = new InnerRectProvider(StateNormalNineSlice);
		ArrowRectController.RemainderContentsDesiredSizeProvider = StateNormalTextRenderer;
		TargetShownNineSlice = new WidgetNineSlice(ArrowRectController);
		Components.Add(TargetShownNineSlice);
		TargetHiddenNineSlice = new WidgetNineSlice(ArrowRectController);
		Components.Add(TargetHiddenNineSlice);
		TargetHiddenDisabledNineSlice = new WidgetNineSlice(ArrowRectController);
		Components.Add(TargetHiddenDisabledNineSlice);
		ComponentToggles[TargetShownNineSlice] = new FocusStateToggle(FocusController, onWhenFocused: true);
		ComponentToggles[TargetHiddenNineSlice] = new AndToggle(new FocusStateToggle(FocusController, onWhenFocused: false), new InputStateToggle(InputStateController, ~(InputState.Disabled | InputState.InactiveDisabled)));
		ComponentToggles[TargetHiddenDisabledNineSlice] = new AndToggle(new FocusStateToggle(FocusController, onWhenFocused: false), new InputStateToggle(InputStateController, InputState.Disabled | InputState.InactiveDisabled));
		DropTargetController = new WidgetDropTargetController(FocusController);
		DropTargetController.DropTargetChanged += OnDropTargetChanged;
		Components.Add(DropTargetController);
		TargetRectController = new WidgetRelativeRectController(this);
		StateNormalTextRenderer.RectProvider = ArrowRectController.RemainderRectProvider;
		StateHighlightedTextRenderer.RectProvider = ArrowRectController.RemainderRectProvider;
		StatePressedTextRenderer.RectProvider = ArrowRectController.RemainderRectProvider;
		StateDisabledTextRenderer.RectProvider = ArrowRectController.RemainderRectProvider;
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice), ArrowRectController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new DropButton, copying settings from DropButton.Default.
	/// </summary>
	public DropButton()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified DropButton.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(DropButton other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			FocusController.CopySettingsFrom(other.FocusController);
			FocusStateAudio.CopySettingsFrom(other.FocusStateAudio);
			ArrowRectController.CopySettingsFrom(other.ArrowRectController);
			TargetShownNineSlice.CopySettingsFrom(other.TargetShownNineSlice);
			TargetHiddenNineSlice.CopySettingsFrom(other.TargetHiddenNineSlice);
			TargetHiddenDisabledNineSlice.CopySettingsFrom(other.TargetHiddenDisabledNineSlice);
			DropTargetController.CopySettingsFrom(other.DropTargetController);
			TargetRectController.CopySettingsFrom(other.TargetRectController);
		});
	}

	/// <summary>
	/// Called when the drop target has changed.
	/// </summary>
	private void OnDropTargetChanged(object? sender, ValueChangedEventArgs<Widget?> e)
	{
		e.OldValue?.Components.Remove(TargetRectController);
		e.NewValue?.Components.Add(TargetRectController);
	}
}

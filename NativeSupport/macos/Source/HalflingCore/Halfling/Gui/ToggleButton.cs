using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A SelectableButton that display a check sprite depending on whether it is selected.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ToggleButton : SelectableButton
{
	/// <summary>
	/// Specifies which default ToggleButton settings should be used.
	/// </summary>
	public enum Style
	{
		/// <summary>
		/// A ToggleButton that displays a check box.
		/// </summary>
		Check,
		/// <summary>
		/// A ToggleButton that displays a circular multiple-choice indicator.
		/// </summary>
		Radio,
		/// <summary>
		/// A ToggleButton that displays a right-arrow when not selected and a down-arrow when selected.
		/// </summary>
		Expander
	}

	/// <summary>
	/// If creating a new ToggleButton via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static ToggleButton DefaultCheck
	{
		get
		{
			if (field == null)
			{
				field = new ToggleButton(null);
				field.CopySettingsFrom(Button.Default);
				field.Height = 32f;
				field.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				field.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.ToggleRectController.BorderPadding = new Borders(2f);
				field.ToggleRectController.InnerRectSize = new Vector2(24f, 24f);
				field.ToggleRectController.InnerRectMode = InnerRectMode.Left;
				field.ToggleRectController.ClipInnerRect = true;
				field.SelectedNineSlice.CenterSprite.CopyFrom(DefaultResources.CheckFull);
				field.SelectedNineSlice.Flags = NineSliceFlags.Center;
				field.DeselectedNineSlice.CenterSprite.CopyFrom(DefaultResources.CheckEmpty);
				field.DeselectedNineSlice.Flags = NineSliceFlags.Center;
				field.SelectedDisabledNineSlice.CenterSprite.CopySettingsFrom(field.SelectedNineSlice.CenterSprite);
				field.SelectedDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.SelectedDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.DeselectedDisabledNineSlice.CenterSprite.CopySettingsFrom(field.DeselectedNineSlice.CenterSprite);
				field.DeselectedDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.DeselectedDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.SelectionController.EnableDeselect = true;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// If creating a new ToggleButton via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static ToggleButton DefaultRadio
	{
		get
		{
			if (field == null)
			{
				field = new ToggleButton(null);
				field.CopySettingsFrom(Button.Default);
				field.Height = 32f;
				field.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				field.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.ToggleRectController.BorderPadding = new Borders(2f);
				field.ToggleRectController.InnerRectSize = new Vector2(24f, 24f);
				field.ToggleRectController.InnerRectMode = InnerRectMode.Left;
				field.ToggleRectController.ClipInnerRect = true;
				field.SelectedNineSlice.CenterSprite.CopyFrom(DefaultResources.RadioFull);
				field.SelectedNineSlice.Flags = NineSliceFlags.Center;
				field.DeselectedNineSlice.CenterSprite.CopyFrom(DefaultResources.RadioEmpty);
				field.DeselectedNineSlice.Flags = NineSliceFlags.Center;
				field.SelectedDisabledNineSlice.CenterSprite.CopySettingsFrom(field.SelectedNineSlice.CenterSprite);
				field.SelectedDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.SelectedDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.DeselectedDisabledNineSlice.CenterSprite.CopySettingsFrom(field.DeselectedNineSlice.CenterSprite);
				field.DeselectedDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.DeselectedDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.SelectionController.EnableDeselect = false;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// If creating a new ToggleButton via the default constructor, then its settings will be copied from here.
	/// </summary>
	public static ToggleButton DefaultExpander
	{
		get
		{
			if (field == null)
			{
				field = new ToggleButton(null);
				field.CopySettingsFrom(Button.Default);
				field.Height = 32f;
				field.StateNormalNineSlice.Flags = NineSliceFlags.Center;
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				field.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				field.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.ToggleRectController.BorderPadding = new Borders(2f);
				field.ToggleRectController.InnerRectSize = new Vector2(24f, 24f);
				field.ToggleRectController.InnerRectMode = InnerRectMode.Left;
				field.ToggleRectController.ClipInnerRect = true;
				field.SelectedNineSlice.CenterSprite.CopyFrom(DefaultResources.ArrowDown);
				field.SelectedNineSlice.Flags = NineSliceFlags.Center;
				field.DeselectedNineSlice.CenterSprite.CopyFrom(DefaultResources.ArrowRight);
				field.DeselectedNineSlice.Flags = NineSliceFlags.Center;
				field.SelectedDisabledNineSlice.CenterSprite.CopySettingsFrom(field.SelectedNineSlice.CenterSprite);
				field.SelectedDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.SelectedDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.DeselectedDisabledNineSlice.CenterSprite.CopySettingsFrom(field.DeselectedNineSlice.CenterSprite);
				field.DeselectedDisabledNineSlice.CenterSprite.VertexColor = Color.Gray;
				field.DeselectedDisabledNineSlice.Flags = NineSliceFlags.Center;
				field.SelectionController.EnableDeselect = true;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for how and where the toggle sprite is shown.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public InnerRectProvider ToggleRectController { get; }

	/// <summary>
	/// Gets the settings for the nine-slice sprite shown when this widget is selected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice SelectedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice sprite shown when this widget is deselected.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice DeselectedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice sprite shown when this widget is selected and its input is disabled.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice SelectedDisabledNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice sprite shown when this widget is deselected and its input is disabled.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice DeselectedDisabledNineSlice { get; }

	/// <summary>
	/// Creates a new ToggleButton.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ToggleButton.</param>
	public ToggleButton(ToggleButton? copySettingsFrom)
		: base(null)
	{
		ToggleRectController = new InnerRectProvider(StateNormalNineSlice);
		ToggleRectController.RemainderContentsDesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer);
		SelectedNineSlice = new WidgetNineSlice(ToggleRectController);
		Components.Add(SelectedNineSlice);
		DeselectedNineSlice = new WidgetNineSlice(ToggleRectController);
		Components.Add(DeselectedNineSlice);
		SelectedDisabledNineSlice = new WidgetNineSlice(ToggleRectController);
		Components.Add(SelectedDisabledNineSlice);
		DeselectedDisabledNineSlice = new WidgetNineSlice(ToggleRectController);
		Components.Add(DeselectedDisabledNineSlice);
		ComponentToggles[SelectedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: true), new InputStateToggle(InputStateController, ~(InputState.Disabled | InputState.InactiveDisabled)));
		ComponentToggles[DeselectedNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), new InputStateToggle(InputStateController, ~(InputState.Disabled | InputState.InactiveDisabled)));
		ComponentToggles[SelectedDisabledNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: true), new InputStateToggle(InputStateController, InputState.Disabled | InputState.InactiveDisabled));
		ComponentToggles[DeselectedDisabledNineSlice] = new AndToggle(new SelectionStateToggle(SelectionController, onWhenSelected: false), new InputStateToggle(InputStateController, InputState.Disabled | InputState.InactiveDisabled));
		StateNormalTextRenderer.RectProvider = ToggleRectController.RemainderRectProvider;
		StateHighlightedTextRenderer.RectProvider = ToggleRectController.RemainderRectProvider;
		StatePressedTextRenderer.RectProvider = ToggleRectController.RemainderRectProvider;
		StateDisabledTextRenderer.RectProvider = ToggleRectController.RemainderRectProvider;
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice), ToggleRectController);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new ToggleButton, copying settings from the default ToggleButton for the specified style.
	/// </summary>
	public ToggleButton(Style style)
		: this(GetDefaultFor(style))
	{
	}

	/// <summary>
	/// Copies settings from the specified ToggleButton.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ToggleButton other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			SelectedNineSlice.CopySettingsFrom(other.SelectedNineSlice);
			DeselectedNineSlice.CopySettingsFrom(other.DeselectedNineSlice);
			SelectedDisabledNineSlice.CopySettingsFrom(other.SelectedDisabledNineSlice);
			DeselectedDisabledNineSlice.CopySettingsFrom(other.DeselectedDisabledNineSlice);
			ToggleRectController.CopySettingsFrom(other.ToggleRectController);
		});
	}

	/// <summary>
	/// Returns the default ToggleButton for the specified style.
	/// </summary>
	private static ToggleButton GetDefaultFor(Style style)
	{
		return style switch
		{
			Style.Check => DefaultCheck, 
			Style.Radio => DefaultRadio, 
			Style.Expander => DefaultExpander, 
			_ => throw new NotSupportedException($"Unknown style '{style}'."), 
		};
	}
}

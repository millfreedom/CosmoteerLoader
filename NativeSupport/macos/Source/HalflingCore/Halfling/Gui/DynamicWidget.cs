using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Toggles;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A widget that displays a nine-slice according to how the user is interacting with it.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class DynamicWidget : Widget
{
	/// <summary>
	/// If creating a new DynamicWidget via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static DynamicWidget Default
	{
		get
		{
			if (field == null)
			{
				field = new DynamicWidget(null);
				field.CopySettingsFrom(Widget.Default);
				field.StateNormalNineSlice.CopyBordersFrom(new Sprite((Texture?)null, new Color(0.6f, 0.6f, 0.6f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StateNormalNineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, new Color(0.4f, 0.4f, 0.4f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StateNormalNineSlice.Borders = new Borders(1f, 1f, 1f, 1f);
				field.StateNormalNineSlice.Bleed = new Borders(0f, 0f, 0f, 0f);
				field.StateNormalNineSlice.Flags = NineSliceFlags.All;
				field.StateHighlightedNineSlice.CopyBordersFrom(new Sprite((Texture?)null, new Color(0.8f, 0.8f, 0.8f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StateHighlightedNineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, new Color(0.6f, 0.6f, 0.6f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StateHighlightedNineSlice.Borders = new Borders(1f, 1f, 1f, 1f);
				field.StateHighlightedNineSlice.Bleed = new Borders(0f, 0f, 0f, 0f);
				field.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
				field.StatePressedNineSlice.CopyBordersFrom(new Sprite((Texture?)null, new Color(1f, 1f, 1f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StatePressedNineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, new Color(0.8f, 0.8f, 0.8f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StatePressedNineSlice.Borders = new Borders(1f, 1f, 1f, 1f);
				field.StatePressedNineSlice.Bleed = new Borders(0f, 0f, 0f, 0f);
				field.StatePressedNineSlice.Flags = NineSliceFlags.All;
				field.StateDisabledNineSlice.CopyBordersFrom(new Sprite((Texture?)null, new Color(0.3f, 0.3f, 0.3f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StateDisabledNineSlice.CenterSprite.CopyFrom(new Sprite((Texture?)null, new Color(0.4f, 0.4f, 0.4f, 0.8f), Vector2.Zero, Rect.Zero));
				field.StateDisabledNineSlice.Borders = new Borders(1f, 1f, 1f, 1f);
				field.StateDisabledNineSlice.Bleed = new Borders(0f, 0f, 0f, 0f);
				field.StateDisabledNineSlice.Flags = NineSliceFlags.All;
				field.InputBlockMode = InputBlockMode.Always;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Normal" state.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StateNormalNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Highlighted" state.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StateHighlightedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Pressed" or "HotkeyPressed" states.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StatePressedNineSlice { get; }

	/// <summary>
	/// Gets the settings for the nine-slice shown when this widget is in its "Disabled" state.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetNineSlice StateDisabledNineSlice { get; }

	/// <summary>
	/// Gets the settings that control how this widget's input state is determined.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetInputStateController InputStateController { get; }

	/// <summary>
	/// Gets the audio sound effects to play when the input state of this widget changes.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetInputStateAudio InputStateAudio { get; }

	/// <summary>
	/// Creates a new DynamicWidget.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified DynamicWidget.</param>
	public DynamicWidget(DynamicWidget? copySettingsFrom)
		: base(null)
	{
		StateNormalNineSlice = new WidgetNineSlice(this);
		Components.Add(StateNormalNineSlice);
		StateHighlightedNineSlice = new WidgetNineSlice(this);
		Components.Add(StateHighlightedNineSlice);
		StatePressedNineSlice = new WidgetNineSlice(this);
		Components.Add(StatePressedNineSlice);
		StateDisabledNineSlice = new WidgetNineSlice(this);
		Components.Add(StateDisabledNineSlice);
		InputStateController = new WidgetInputStateController();
		Components.Add(InputStateController);
		InputStateAudio = new WidgetInputStateAudio(InputStateController);
		Components.Add(InputStateAudio);
		ComponentToggles[StateNormalNineSlice] = new InputStateToggle(InputStateController, InputState.Normal | InputState.Inactive);
		ComponentToggles[StateHighlightedNineSlice] = new InputStateToggle(InputStateController, InputState.Highlighted);
		ComponentToggles[StatePressedNineSlice] = new InputStateToggle(InputStateController, InputState.Pressed | InputState.HotkeyPressed);
		ComponentToggles[StateDisabledNineSlice] = new InputStateToggle(InputStateController, InputState.Disabled | InputState.InactiveDisabled);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new DynamicWidget, copying settings from DynamicWidget.Default.
	/// </summary>
	public DynamicWidget()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified DynamicWidget.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(DynamicWidget other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			StateNormalNineSlice.CopySettingsFrom(other.StateNormalNineSlice);
			StateHighlightedNineSlice.CopySettingsFrom(other.StateHighlightedNineSlice);
			StatePressedNineSlice.CopySettingsFrom(other.StatePressedNineSlice);
			StateDisabledNineSlice.CopySettingsFrom(other.StateDisabledNineSlice);
			InputStateController.CopySettingsFrom(other.InputStateController);
			InputStateAudio.CopySettingsFrom(other.InputStateAudio);
		});
	}

	/// <summary>
	/// Will be called immediately after settings have been copied to this Widget and the SettingsCopied event has been invoked.
	/// </summary>
	protected override void OnAfterSettingsCopied()
	{
		ComponentToggles.RefreshAll();
	}
}

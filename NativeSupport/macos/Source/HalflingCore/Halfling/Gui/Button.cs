using System;
using Halfling.Events;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Audio;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui;

/// <summary>
/// A clickable button with text.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class Button : DynamicWidget, ITrigger, IModifiableTextProvider, ITextProvider
{
	private ITextProvider? p_textProvider;

	/// <summary>
	/// If creating a new Button via the default constructor, then its settings will be copied from here.
	/// </summary>
	public new static Button Default
	{
		get
		{
			if (field == null)
			{
				field = new Button(null);
				field.CopySettingsFrom(DynamicWidget.Default);
				field.StateNormalTextRenderer.Font = Font.Default;
				field.StateNormalTextRenderer.Color = Color.White;
				field.StateNormalTextRenderer.BackgroundColor = Color.Zero;
				field.StateNormalTextRenderer.FontSize = 16;
				field.StateNormalTextRenderer.FontStyle = FontStyle.Regular;
				field.StateNormalTextRenderer.HAlignment = HAlignment.Center;
				field.StateNormalTextRenderer.VAlignment = VAlignment.Center;
				field.StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.StateNormalTextRenderer.XmlFormatting = false;
				field.StateHighlightedTextRenderer.Font = Font.Default;
				field.StateHighlightedTextRenderer.Color = Color.White;
				field.StateHighlightedTextRenderer.BackgroundColor = Color.Zero;
				field.StateHighlightedTextRenderer.FontSize = 16;
				field.StateHighlightedTextRenderer.FontStyle = FontStyle.Regular;
				field.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
				field.StateHighlightedTextRenderer.VAlignment = VAlignment.Center;
				field.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.StateHighlightedTextRenderer.XmlFormatting = false;
				field.StatePressedTextRenderer.Font = Font.Default;
				field.StatePressedTextRenderer.Color = Color.White;
				field.StatePressedTextRenderer.BackgroundColor = Color.Zero;
				field.StatePressedTextRenderer.FontSize = 16;
				field.StatePressedTextRenderer.FontStyle = FontStyle.Regular;
				field.StatePressedTextRenderer.HAlignment = HAlignment.Center;
				field.StatePressedTextRenderer.VAlignment = VAlignment.Center;
				field.StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.StatePressedTextRenderer.XmlFormatting = false;
				field.StateDisabledTextRenderer.Font = Font.Default;
				field.StateDisabledTextRenderer.Color = new Color(0.5f, 0.5f, 0.5f);
				field.StateDisabledTextRenderer.BackgroundColor = Color.Zero;
				field.StateDisabledTextRenderer.FontSize = 16;
				field.StateDisabledTextRenderer.FontStyle = FontStyle.Regular;
				field.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
				field.StateDisabledTextRenderer.VAlignment = VAlignment.Center;
				field.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
				field.StateDisabledTextRenderer.XmlFormatting = false;
				field.ClickController.Holdable = false;
				field.ClickController.HoldInitialRepeatInterval = 0.3f;
				field.ClickController.HoldRepeatInterval = 0.05f;
				field.ClickController.DoubleClickMaxInterval = 0.5f;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the settings for the text shown when this button is in its "Normal" state.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTextRenderer StateNormalTextRenderer { get; }

	/// <summary>
	/// Gets the settings for the text shown when this button is in its "Highlighted" state.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTextRenderer StateHighlightedTextRenderer { get; }

	/// <summary>
	/// Gets the settings for the text shown when this button is in its "Pressed" or "HotkeyPressed" states.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTextRenderer StatePressedTextRenderer { get; }

	/// <summary>
	/// Gets the settings for the text shown when this button is in its "Disabled" state.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTextRenderer StateDisabledTextRenderer { get; }

	/// <summary>
	/// Gets the settings for the component that controls the firing of Clicked events.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetClickController ClickController { get; }

	/// <summary>
	/// Gets the audio sound effect played when this button is clicked.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public WidgetTriggeredAudio ClickAudio { get; }

	/// <summary>
	/// Gets or sets the text displayed on this button.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string Text
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != field)
			{
				string oldValue = field;
				StateNormalTextRenderer.Text = value;
				StateHighlightedTextRenderer.Text = value;
				StatePressedTextRenderer.Text = value;
				StateDisabledTextRenderer.Text = value;
				field = value;
				TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldValue, Text));
			}
		}
	} = "";

	/// <summary>
	/// Gets or sets an ITextProvider object that, if not null, will keep this Button's Text property updated to match the ITextProvider.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ITextProvider? TextProvider
	{
		get
		{
			return p_textProvider;
		}
		set
		{
			if (value != p_textProvider)
			{
				if (p_textProvider != null)
				{
					WeakEventHandler.Unsubscribe<ITextProvider, ValueChangedEventArgs<string>>(p_textProvider, "TextChanged", OnProvidedTextChanged);
				}
				p_textProvider = value;
				if (p_textProvider != null)
				{
					WeakEventHandler.Subscribe<ITextProvider, ValueChangedEventArgs<string>>(p_textProvider, "TextChanged", OnProvidedTextChanged);
					Text = p_textProvider.Text;
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the IInputButton (or combination of buttons) which will put the widget into a "HotkeyPressed" state.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? Hotkey
	{
		get
		{
			return InputStateController.Hotkey;
		}
		set
		{
			InputStateController.Hotkey = value;
		}
	}

	/// <summary>
	/// Gets whether this Button was clicked since the last GUI input operation.
	/// Will automatically be set to false before the next GUI input operation, but can also be manually set to false before that.
	/// This is a simple shortcut property for ClickController.WasClicked.
	/// </summary>
	public bool WasClicked
	{
		get
		{
			return ClickController.WasClicked;
		}
		set
		{
			ClickController.WasClicked = value;
		}
	}

	/// <summary>
	/// Gets whether this Button was double-clicked since the last GUI input operation.
	/// This is a simple shortcut property for ClickController.WasDoubleClicked.
	/// </summary>
	public bool WasDoubleClicked => ClickController.WasDoubleClicked;

	/// <summary>
	/// Invoked when this button is clicked or its hotkey combination is pressed.
	/// This is a simple shortcut event for ClickController.Clicked.
	/// </summary>
	public event EventHandler<EventArgs> Clicked
	{
		add
		{
			ClickController.Clicked += value;
		}
		remove
		{
			ClickController.Clicked -= value;
		}
	}

	/// <summary>
	/// Invoked when this button is double-clicked.
	/// This is a simple shortcut event for ClickController.DoubleClicked.
	/// </summary>
	public event EventHandler<EventArgs> DoubleClicked
	{
		add
		{
			ClickController.DoubleClicked += value;
		}
		remove
		{
			ClickController.DoubleClicked -= value;
		}
	}

	/// <summary>
	/// Invoked when this button is clicked or its hotkey combination is pressed.
	/// This is a simple shortcut event for ClickController.Clicked.
	/// </summary>
	event EventHandler<EventArgs>? ITrigger.Triggered
	{
		add
		{
			Clicked += value;
		}
		remove
		{
			Clicked -= value;
		}
	}

	/// <summary>
	/// Invoked when the Text property has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

	/// <summary>
	/// Creates a new Button.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified Button.</param>
	public Button(Button? copySettingsFrom)
		: base(null)
	{
		StateNormalTextRenderer = new WidgetTextRenderer(StateNormalNineSlice);
		Components.Add(StateNormalTextRenderer);
		StateHighlightedTextRenderer = new WidgetTextRenderer(StateNormalNineSlice);
		Components.Add(StateHighlightedTextRenderer);
		StatePressedTextRenderer = new WidgetTextRenderer(StateNormalNineSlice);
		Components.Add(StatePressedTextRenderer);
		StateDisabledTextRenderer = new WidgetTextRenderer(StateNormalNineSlice);
		Components.Add(StateDisabledTextRenderer);
		ComponentToggles[StateNormalTextRenderer] = new InputStateToggle(InputStateController, InputState.Normal | InputState.Inactive);
		ComponentToggles[StateHighlightedTextRenderer] = new InputStateToggle(InputStateController, InputState.Highlighted);
		ComponentToggles[StatePressedTextRenderer] = new InputStateToggle(InputStateController, InputState.Pressed | InputState.HotkeyPressed);
		ComponentToggles[StateDisabledTextRenderer] = new InputStateToggle(InputStateController, InputState.Disabled | InputState.InactiveDisabled);
		ClickController = new WidgetClickController(InputStateController);
		Components.Add(ClickController);
		ClickAudio = new WidgetTriggeredAudio(this);
		Components.Add(ClickAudio);
		AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalNineSlice, StateHighlightedNineSlice, StatePressedNineSlice, StateDisabledNineSlice), new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, StateNormalTextRenderer, StateHighlightedTextRenderer, StatePressedTextRenderer, StateDisabledTextRenderer));
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
	}

	/// <summary>
	/// Creates a new Button, copying settings from Button.Default.
	/// </summary>
	public Button()
		: this(Default)
	{
	}

	/// <summary>
	/// Copies settings from the specified Button.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(Button other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			StateNormalTextRenderer.CopySettingsFrom(other.StateNormalTextRenderer);
			StateHighlightedTextRenderer.CopySettingsFrom(other.StateHighlightedTextRenderer);
			StatePressedTextRenderer.CopySettingsFrom(other.StatePressedTextRenderer);
			StateDisabledTextRenderer.CopySettingsFrom(other.StateDisabledTextRenderer);
			ClickController.CopySettingsFrom(other.ClickController);
			ClickAudio.CopySettingsFrom(other.ClickAudio);
			Text = other.Text;
			TextProvider = other.TextProvider;
		});
	}

	/// <summary>
	/// Called when the text of the TextProvider property has changed.
	/// </summary>
	private void OnProvidedTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		Text = e.NewValue;
	}
}

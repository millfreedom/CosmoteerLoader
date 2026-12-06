using System;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Components.Values;
using Halfling.Serialization;

namespace Halfling.Gui.Components.ScrollBars;

/// <summary>
/// A draggable Button that functions as the paddle of a ScrollBar.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class ScrollBarPaddle : Button
{
	/// <summary>
	/// Gets the settings for the object that controls this ScrollBarPaddle's ScreenRect.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public PaddleRectController RectController { get; }

	/// <summary>
	/// Gets the settings for the object that controls how this ScrollBarPaddle is dragged.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public PaddleDragController DragController { get; }

	/// <summary>
	/// Gets or sets whether text displaying the ScrollBar's current value will be rendered on this paddle.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ShowValueText
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					ComponentToggles[StateNormalTextRenderer] = new InputStateToggle(DragController, InputState.Normal | InputState.Inactive);
					ComponentToggles[StateHighlightedTextRenderer] = new InputStateToggle(DragController, InputState.Highlighted);
					ComponentToggles[StatePressedTextRenderer] = new InputStateToggle(DragController, InputState.Pressed | InputState.HotkeyPressed);
					ComponentToggles[StateDisabledTextRenderer] = new InputStateToggle(DragController, InputState.Disabled | InputState.InactiveDisabled);
				}
				else
				{
					ComponentToggles[StateNormalTextRenderer] = new InputStateToggle(DragController, (InputState)0);
					ComponentToggles[StateHighlightedTextRenderer] = new InputStateToggle(DragController, (InputState)0);
					ComponentToggles[StatePressedTextRenderer] = new InputStateToggle(DragController, (InputState)0);
					ComponentToggles[StateDisabledTextRenderer] = new InputStateToggle(DragController, (InputState)0);
				}
			}
		}
	} = true;

	/// <summary>
	/// Gets or sets the format string to use when ShowValueText is true. If null, the text will not be formatted.
	/// This property will be copied by the CopySettingsFrom() method by calling its own CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string? ValueTextFormat
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshTextValue();
			}
		}
	}

	/// <summary>
	/// Creates a new ScrollBarPaddle.
	/// </summary>
	/// <param name="copySettingsFrom">If not null, copies settings from the specified ScrollBarPaddle.</param>
	/// <param name="rectProvider">The IRectProvider that provides the rect in which this ScrollBarPaddle will be located.</param>
	/// <param name="valueProvider">The IRangedValueProvider&lt;float&gt; that provides a value that indicates where this ScrollBarPaddle will be located inside the IRectProvider.</param>
	/// <param name="modifiableValueProvider">The IModifiableValueProvider that is used to set the value when dragging the paddle.</param>
	public ScrollBarPaddle(ScrollBarPaddle? copySettingsFrom, IRectProvider rectProvider, IRangedValueProvider<float> valueProvider, IModifiableValueProvider<float> modifiableValueProvider)
		: base(null)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		RectController = new PaddleRectController(rectProvider, valueProvider);
		Components.Add(RectController);
		DragController = new PaddleDragController(modifiableValueProvider, RectController);
		Components.Add(DragController);
		ComponentToggles[StateNormalNineSlice] = new InputStateToggle(DragController, InputState.Normal | InputState.Inactive);
		ComponentToggles[StateHighlightedNineSlice] = new InputStateToggle(DragController, InputState.Highlighted);
		ComponentToggles[StatePressedNineSlice] = new InputStateToggle(DragController, InputState.Pressed | InputState.HotkeyPressed);
		ComponentToggles[StateDisabledNineSlice] = new InputStateToggle(DragController, InputState.Disabled | InputState.InactiveDisabled);
		ComponentToggles[StateNormalTextRenderer] = new InputStateToggle(DragController, InputState.Normal | InputState.Inactive);
		ComponentToggles[StateHighlightedTextRenderer] = new InputStateToggle(DragController, InputState.Highlighted);
		ComponentToggles[StatePressedTextRenderer] = new InputStateToggle(DragController, InputState.Pressed | InputState.HotkeyPressed);
		ComponentToggles[StateDisabledTextRenderer] = new InputStateToggle(DragController, InputState.Disabled | InputState.InactiveDisabled);
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
		}
		WeakEventHandler.Subscribe<IValueProvider<float>, ValueChangedEventArgs<float>>(valueProvider, "ValueChanged", OnValueChanged);
		RefreshTextValue();
	}

	/// <summary>
	/// Copies settings from the specified ScrollBarPaddle.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(ScrollBarPaddle other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			RectController.CopySettingsFrom(other.RectController);
			DragController.CopySettingsFrom(other.DragController);
			ShowValueText = other.ShowValueText;
			ValueTextFormat = other.ValueTextFormat;
			RefreshTextValue();
		});
	}

	/// <summary>
	/// Called when the value of this ScrollBar has changed.
	/// </summary>
	private void OnValueChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		RefreshTextValue();
	}

	/// <summary>
	/// Refreshes the text on the paddle to match the current value.
	/// </summary>
	private void RefreshTextValue()
	{
		if (ValueTextFormat != null)
		{
			Text = RectController.ValueProvider.Value.ToString(ValueTextFormat);
		}
		else
		{
			Text = RectController.ValueProvider.Value.ToString();
		}
	}
}

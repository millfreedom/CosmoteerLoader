using System;
using Halfling.Graphics;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;
using Halfling.Input;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains basic widget declaration extension methods for the IQuickGui interface.
/// </summary>
public static class BasicWidgetExtensions
{
	/// <summary>
	/// Declares an empty widget that does nothing but occupy an amount of space.
	/// This is most useful for when in a layout area with a stretched layout mode.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="size">The size in pixels of the width or height of the widget.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void EmptySpace(this IQuickGui gui, float size, params IQuickWidgetModifier<Widget>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			Widget w = gui.DeclareWidget(EmptyWidgetType.Instance, modifiers);
			w.Width = size;
			w.Height = size;
			break;
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(EmptyWidgetType.Instance, out var _, modifiers);
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a horizontal divider to visually separate widgets.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void HorizontalDivider(this IQuickGui gui, params IQuickWidgetModifier<StaticWidget>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
			gui.DeclareWidget(HorizontalDividerType.Instance, modifiers);
			return;
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(HorizontalDividerType.Instance, out var _, modifiers);
			return;
		}
		}
		throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
	}

	/// <summary>
	/// Declares a vertical divider to visually separate widgets.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void VerticalDivider(this IQuickGui gui, params IQuickWidgetModifier<StaticWidget>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
			gui.DeclareWidget(VerticalDividerType.Instance, modifiers);
			return;
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(VerticalDividerType.Instance, out var _, modifiers);
			return;
		}
		}
		throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
	}

	/// <summary>
	/// Declares a Label widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="text">The text to display on the label.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void Label(this IQuickGui gui, string text, params IQuickWidgetModifier<Label>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			Label lbl = gui.DeclareWidget(LabelType.Instance, modifiers);
			lbl.Text = text;
			break;
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(LabelType.Instance, out var _, modifiers);
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares an Image widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="sprite">The sprite to display on the Image.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void Image(this IQuickGui gui, ISprite sprite, params IQuickWidgetModifier<Image>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			Image img = gui.DeclareWidget(ImageType.Instance, modifiers);
			img.Sprite.CopySpriteFrom(sprite);
			break;
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(ImageType.Instance, out var _, modifiers);
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a Button widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="text">The text to display on the button.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>Whether or not the button was just clicked.</returns>
	public static bool Button(this IQuickGui gui, string text, params IQuickWidgetModifier<Button>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			Button btn2 = gui.DeclareWidget(ButtonType.Instance, modifiers);
			btn2.Text = text;
			return false;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(ButtonType.Instance, out var btn, modifiers))
			{
				if (btn.WasClicked)
				{
					gui.InvalidateFutureRetrievals();
					btn.WasClicked = false;
					return true;
				}
				return false;
			}
			return false;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares an ImageButton widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="text">The text to display on the button.</param>
	/// <param name="sprite">The sprite to display on the button.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>Whether or not the button was just clicked.</returns>
	public static bool ImageButton(this IQuickGui gui, string text, ISprite sprite, params IQuickWidgetModifier<ImageButton>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ImageButton imgBtn2 = gui.DeclareWidget(ImageButtonType.Instance, modifiers);
			imgBtn2.Text = text;
			imgBtn2.ImageSprite.CopySpriteFrom(sprite);
			return false;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(ImageButtonType.Instance, out var imgBtn, modifiers))
			{
				if (imgBtn.WasClicked)
				{
					gui.InvalidateFutureRetrievals();
					imgBtn.WasClicked = false;
					return true;
				}
				return false;
			}
			return false;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a ToggleButton widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="style">The style of toggle button to create.</param>
	/// <param name="text">The text to display on the toggle button.</param>
	/// <param name="selected">Whether or not the toggle button is selected.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void ToggleButton(this IQuickGui gui, ToggleButton.Style style, string text, ref bool selected, params IQuickWidgetModifier<ToggleButton>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ToggleButton toggle2 = gui.DeclareWidget(ToggleButtonType.GetTypeInstanceForStyle(style), modifiers);
			toggle2.Text = text;
			toggle2.IsSelected = selected;
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(ToggleButtonType.GetTypeInstanceForStyle(style), out var toggle, modifiers) && toggle.IsSelected != selected)
			{
				selected = toggle.IsSelected;
				gui.InvalidateFutureRetrievals();
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a ToggleButton widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="style">The style of toggle button to create.</param>
	/// <param name="text">The text to display on the toggle button.</param>
	/// <param name="selected">Whether or not the toggle button is selected.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The selected state of the toggle button after being modified by the user.</returns>
	public static bool ToggleButton(this IQuickGui gui, ToggleButton.Style style, string text, bool selected, params IQuickWidgetModifier<ToggleButton>?[]? modifiers)
	{
		gui.ToggleButton(style, text, ref selected, modifiers);
		return selected;
	}

	/// <summary>
	/// Declares a TextEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="style">The style of text edit field to create.</param>
	/// <param name="text">The current editable text displayed in the text edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void TextEditField(this IQuickGui gui, TextEditField.Style style, ref string text, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			TextEditField tef2 = gui.DeclareWidget(TextEditFieldType.GetTypeInstanceForStyle(style), modifiers);
			if (!tef2.FocusController.IsFocused)
			{
				tef2.Text = text;
			}
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(TextEditFieldType.GetTypeInstanceForStyle(style), out var tef, modifiers))
			{
				if (tef.FocusController.IsFocused && (style == Halfling.Gui.TextEditField.Style.SingleLine || style == Halfling.Gui.TextEditField.Style.SingleLinePassword) && App.Keyboard.HotkeyPressed(Key.ViEnter))
				{
					tef.FocusController.RelinquishFocus();
				}
				if (!tef.FocusController.IsFocused && tef.Text != text)
				{
					text = tef.Text;
					gui.InvalidateFutureRetrievals();
				}
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a TextEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="style">The style of text edit field to create.</param>
	/// <param name="text">The current editable text displayed in the text edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The text displayed in the text edit field after being modified by the user.</returns>
	public static string TextEditField(this IQuickGui gui, TextEditField.Style style, string text, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		gui.TextEditField(style, ref text, modifiers);
		return text;
	}

	/// <summary>
	/// Declares a ProgressBar widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current value of the progress bar. By default the range of values is [0,1], but the range may be modified by using the QuickWidgetModifiers.ProgressBar modifiers.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void ProgressBar(this IQuickGui gui, float value, params IQuickWidgetModifier<ProgressBar>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ProgressBar pb = gui.DeclareWidget(ProgressBarType.Instance, modifiers);
			pb.Value = value;
			break;
		}
		case QuickGuiPhase.Output:
		{
			gui.TryRetrieveWidget(ProgressBarType.Instance, out var _, modifiers);
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a horizontal ScrollBar widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current value of the scroll bar. By default the range of values is [0,1], but the range may be modified by using the QuickWidgetModifiers.ScrollBar modifiers.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void HorizontalScrollBar(this IQuickGui gui, ref float value, params IQuickWidgetModifier<ScrollBar>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ScrollBar sb2 = gui.DeclareWidget(HorizontalScrollBarType.Instance, modifiers);
			sb2.Value = value;
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(HorizontalScrollBarType.Instance, out var sb, modifiers) && !sb.Value.Equals(value))
			{
				value = sb.Value;
				gui.InvalidateFutureRetrievals();
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a horizontal ScrollBar widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current value of the scroll bar. By default the range of values is [0,1], but the range may be modified by using the QuickWidgetModifiers.ScrollBar modifiers.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value of the scroll bar after being modified by the user.</returns>
	public static float HorizontalScrollBar(this IQuickGui gui, float value, params IQuickWidgetModifier<ScrollBar>?[]? modifiers)
	{
		gui.HorizontalScrollBar(ref value, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a horizontal slider (ScrollBar) widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current value of the slider. By default the range of values is [0,1], but the range may be modified by using the QuickWidgetModifiers.ScrollBar modifiers.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void HorizontalSlider(this IQuickGui gui, ref float value, params IQuickWidgetModifier<ScrollBar>[] modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ScrollBar sb2 = gui.DeclareWidget(HorizontalSliderType.Instance, modifiers);
			sb2.Value = value;
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(HorizontalSliderType.Instance, out var sb, modifiers) && !sb.Value.Equals(value))
			{
				value = sb.Value;
				gui.InvalidateFutureRetrievals();
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a horizontal slider (ScrollBar) widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current value of the slider. By default the range of values is [0,1], but the range may be modified by using the QuickWidgetModifiers.ScrollBar modifiers.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value of the scroll bar after being modified by the user.</returns>
	public static float HorizontalSlider(this IQuickGui gui, float value, params IQuickWidgetModifier<ScrollBar>[] modifiers)
	{
		gui.HorizontalSlider(ref value, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a vertical ScrollBar widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current value of the scroll bar. By default the range of values is [0,1], but the range may be modified by using the QuickWidgetModifiers.ScrollBar modifiers.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void VerticalScrollBar(this IQuickGui gui, ref float value, params IQuickWidgetModifier<ScrollBar>?[]? modifiers)
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			ScrollBar sb2 = gui.DeclareWidget(VerticalScrollBarType.Instance, modifiers);
			sb2.Value = value;
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (gui.TryRetrieveWidget(VerticalScrollBarType.Instance, out var sb, modifiers) && !sb.Value.Equals(value))
			{
				value = sb.Value;
				gui.InvalidateFutureRetrievals();
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}

	/// <summary>
	/// Declares a vertical ScrollBar widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current value of the scroll bar. By default the range of values is [0,1], but the range may be modified by using the QuickWidgetModifiers.ScrollBar modifiers.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value of the scroll bar after being modified by the user.</returns>
	public static float VerticalScrollBar(this IQuickGui gui, float value, params IQuickWidgetModifier<ScrollBar>[] modifiers)
	{
		gui.VerticalScrollBar(ref value, modifiers);
		return value;
	}
}

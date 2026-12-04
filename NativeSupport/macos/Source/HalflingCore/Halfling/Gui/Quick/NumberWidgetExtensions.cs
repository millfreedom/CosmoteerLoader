using System;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Gui.Quick.WidgetTypes;
using Halfling.Input;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains number-type widget declaration extension methods for the IQuickGui interface.
/// </summary>
public static class NumberWidgetExtensions
{
	private delegate bool TryParseFunc<TNum>(string text, out TNum value);

	/// <summary>
	/// Declares a ByteEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void ByteEditField(this IQuickGui gui, ref byte value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (byte v) => v.ToString(), byte.TryParse, CharFilters.UnsignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a ByteEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static byte ByteEditField(this IQuickGui gui, byte value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (byte v) => v.ToString(), byte.TryParse, CharFilters.UnsignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a SByteEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void SByteEditField(this IQuickGui gui, ref sbyte value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (sbyte v) => v.ToString(), sbyte.TryParse, CharFilters.SignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a SByteEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static sbyte SByteEditField(this IQuickGui gui, sbyte value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (sbyte v) => v.ToString(), sbyte.TryParse, CharFilters.SignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a Int16EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void Int16EditField(this IQuickGui gui, ref short value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (short v) => v.ToString(), short.TryParse, CharFilters.SignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a Int16EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static short Int16EditField(this IQuickGui gui, short value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (short v) => v.ToString(), short.TryParse, CharFilters.SignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a UInt16EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void UInt16EditField(this IQuickGui gui, ref ushort value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (ushort v) => v.ToString(), ushort.TryParse, CharFilters.UnsignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a UInt16EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static ushort UInt16EditField(this IQuickGui gui, ushort value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (ushort v) => v.ToString(), ushort.TryParse, CharFilters.UnsignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a Int32EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void Int32EditField(this IQuickGui gui, ref int value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (int v) => v.ToString(), int.TryParse, CharFilters.SignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a Int32EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static int Int32EditField(this IQuickGui gui, int value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (int v) => v.ToString(), int.TryParse, CharFilters.SignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a UInt32EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void UInt32EditField(this IQuickGui gui, ref uint value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (uint v) => v.ToString(), uint.TryParse, CharFilters.UnsignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a UInt32EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static uint UInt32EditField(this IQuickGui gui, uint value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (uint v) => v.ToString(), uint.TryParse, CharFilters.UnsignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a Int64EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void Int64EditField(this IQuickGui gui, ref long value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (long v) => v.ToString(), long.TryParse, CharFilters.SignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a Int64EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static long Int64EditField(this IQuickGui gui, long value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (long v) => v.ToString(), long.TryParse, CharFilters.SignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a UInt64EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void UInt64EditField(this IQuickGui gui, ref ulong value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (ulong v) => v.ToString(), ulong.TryParse, CharFilters.UnsignedInteger, modifiers);
	}

	/// <summary>
	/// Declares a UInt64EditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static ulong UInt64EditField(this IQuickGui gui, ulong value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (ulong v) => v.ToString(), ulong.TryParse, CharFilters.UnsignedInteger, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a SingleEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void SingleEditField(this IQuickGui gui, ref float value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (float v) => v.ToString("R"), float.TryParse, CharFilters.SignedDecimal, modifiers);
	}

	/// <summary>
	/// Declares a SingleEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static float SingleEditField(this IQuickGui gui, float value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (float v) => v.ToString("R"), float.TryParse, CharFilters.SignedDecimal, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a DoubleEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void DoubleEditField(this IQuickGui gui, ref double value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (double v) => v.ToString("R"), double.TryParse, CharFilters.SignedDecimal, modifiers);
	}

	/// <summary>
	/// Declares a DoubleEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static double DoubleEditField(this IQuickGui gui, double value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (double v) => v.ToString("R"), double.TryParse, CharFilters.SignedDecimal, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a DecimalEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	public static void DecimalEditField(this IQuickGui gui, ref decimal value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (decimal v) => v.ToString("R"), decimal.TryParse, CharFilters.SignedDecimal, modifiers);
	}

	/// <summary>
	/// Declares a DecimalEditField widget.
	/// </summary>
	/// <param name="gui">The IQuickGui interface used to declare widgets.</param>
	/// <param name="value">The current editable value displayed on the edit field.</param>
	/// <param name="modifiers">An optional list of modifications to make to the widget. Use the QuickWidgetModifiers class to access a quick list of modifiers.</param>
	/// <returns>The value after being edited by the user.</returns>
	public static decimal DecimalEditField(this IQuickGui gui, decimal value, params IQuickWidgetModifier<TextEditField>?[]? modifiers)
	{
		NumberEditField(gui, ref value, (decimal v) => v.ToString("R"), decimal.TryParse, CharFilters.SignedDecimal, modifiers);
		return value;
	}

	/// <summary>
	/// Declares a NumberEditField widget.
	/// </summary>
	private static void NumberEditField<TNum>(IQuickGui gui, ref TNum value, Func<TNum, string> formatFunc, TryParseFunc<TNum> tryParse, CharFilter charFilter, IQuickWidgetModifier<TextEditField>?[]? modifiers) where TNum : IEquatable<TNum>
	{
		switch (gui.Phase)
		{
		case QuickGuiPhase.Declaration:
		{
			TextEditField tef2 = gui.DeclareWidget(NumberEditFieldType.Instance, modifiers);
			tef2.TextEditController.CharFilter = charFilter;
			if (!tef2.FocusController.IsFocused)
			{
				tef2.Text = formatFunc(value);
			}
			break;
		}
		case QuickGuiPhase.Output:
		{
			if (!gui.TryRetrieveWidget(NumberEditFieldType.Instance, out var tef, modifiers))
			{
				break;
			}
			if (tef.FocusController.IsFocused)
			{
				IInputFilter oldFilter = App.Input.InputFilter;
				App.Input.InputFilter = null;
				bool enterPressed = App.Keyboard.HotkeyPressed(Key.ViEnter);
				App.Input.InputFilter = oldFilter;
				if (enterPressed)
				{
					tef.FocusController.RelinquishFocus();
				}
			}
			if (!tef.FocusController.IsFocused && tryParse(tef.Text, out var newVal))
			{
				TNum other = value;
				if (!newVal.Equals(other))
				{
					value = newVal;
					gui.InvalidateFutureRetrievals();
				}
			}
			break;
		}
		default:
			throw new NotSupportedException($"Unknown QuickGuiPhase '{gui.Phase}'.");
		}
	}
}

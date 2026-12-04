using System;
using System.Collections.Concurrent;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Quick.WidgetModifiers;
using Halfling.Input;

namespace Halfling.Gui.Quick;

/// <summary>
/// Contains static methods for quickly declaring quick widget modifiers.
/// </summary>
public static class QuickWidgetModifiers
{
	/// <summary>
	/// A particular hotkey combination.
	/// </summary>
	private readonly struct HotkeyKey(Key[] keys, bool exclusiveModifiers) : IEquatable<HotkeyKey>
	{
		public readonly Key[] Keys = keys;

		public readonly bool ExclusiveModifiers = exclusiveModifiers;

		public bool Equals(HotkeyKey other)
		{
			if (Keys.SequenceEqual(other.Keys))
			{
				return ExclusiveModifiers == other.ExclusiveModifiers;
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is HotkeyKey hk)
			{
				return Equals(hk);
			}
			return false;
		}

		public override int GetHashCode()
		{
			int hash = 397 * ExclusiveModifiers.GetHashCode();
			Key[] keys = Keys;
			foreach (Key k in keys)
			{
				int num = hash * 31;
				int num2 = (int)k;
				hash = num + num2.GetHashCode();
			}
			return hash;
		}
	}

	private static readonly ConcurrentDictionary<HotkeyKey, InputButton> s_hotkeys = new ConcurrentDictionary<HotkeyKey, InputButton>();

	/// <summary>
	/// The Widget will not respond to user input.
	/// </summary>
	public static IQuickWidgetModifier<Widget> InputDisabled { get; } = new WidgetInputEnabledModifier(value: false);

	/// <summary>
	/// The width of the Widget is automatically sized to match its contents.
	/// </summary>
	public static IQuickWidgetModifier<Widget> AutoWidth { get; } = new WidgetAutoWidthModeModifier(AutoSizeMode.Enable);

	/// <summary>
	/// The height of the WIdget is automatically sized to match its contents.
	/// </summary>
	public static IQuickWidgetModifier<Widget> AutoHeight { get; } = new WidgetAutoHeightModeModifier(AutoSizeMode.Enable);

	/// <summary>
	/// The width of the Widget will not be automatically sized to match its contents.
	/// </summary>
	public static IQuickWidgetModifier<Widget> DisableAutoWidth { get; } = new WidgetAutoWidthModeModifier(AutoSizeMode.Disable);

	/// <summary>
	/// The height of the WIdget will not be automatically sized to match its contents.
	/// </summary>
	public static IQuickWidgetModifier<Widget> DisableAutoHeight { get; } = new WidgetAutoHeightModeModifier(AutoSizeMode.Disable);

	/// <summary>
	/// The background of the widget will not be rendered.
	/// </summary>
	public static IQuickWidgetModifier<StaticWidget> HideBackground { get; } = new StaticWidgetNineSliceFlagsModifier(NineSliceFlags.None);

	/// <summary>
	/// The Label's text will be bold.
	/// </summary>
	public static IQuickWidgetModifier<Label> Bold { get; } = new LabelBoldModifier(value: true);

	/// <summary>
	/// The Label's text will be italic.
	/// </summary>
	public static IQuickWidgetModifier<Label> Italic { get; } = new LabelItalicModifier(value: true);

	/// <summary>
	/// The Label's text will be underlined.
	/// </summary>
	public static IQuickWidgetModifier<Label> Underline { get; } = new LabelUnderlineModifier(value: true);

	/// <summary>
	/// The Label's text will be struck out.
	/// </summary>
	public static IQuickWidgetModifier<Label> Strikeout { get; } = new LabelStrikeoutModifier(value: true);

	/// <summary>
	/// The text will be aligned against the left edge of the Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextAlignLeft { get; } = new LabelHAlignmentModifier(HAlignment.Left);

	/// <summary>
	/// The text will be centered horizontally in the Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextCenterHorizontal { get; } = new LabelHAlignmentModifier(HAlignment.Center);

	/// <summary>
	/// The text will be aligned against the right edge of the Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextAlignRight { get; } = new LabelHAlignmentModifier(HAlignment.Right);

	/// <summary>
	/// The text will be aligned against the top edge of the Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextAlignTop { get; } = new LabelVAlignmentModifier(VAlignment.Top);

	/// <summary>
	/// The text will be centered vertically in the Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextCenterVertical { get; } = new LabelVAlignmentModifier(VAlignment.Center);

	/// <summary>
	/// The text will be aligned against the bottom edge of the Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextAlignBotton { get; } = new LabelVAlignmentModifier(VAlignment.Bottom);

	/// <summary>
	/// The text will be automatically wrapped to multiple lines if it cannot fit in a single line.
	/// </summary>
	public static IQuickWidgetModifier<Label> WrapText { get; } = new LabelOversizeModeModifier(OversizeMode.Wrap);

	/// <summary>
	/// The text will be automatically shrunk if it cannot fit within its rect.
	/// </summary>
	public static IQuickWidgetModifier<Label> ShrinkText { get; } = new LabelOversizeModeModifier(OversizeMode.Shrink);

	/// <summary>
	/// The text on the Label will be rendered with XML formatting.
	/// </summary>
	public static IQuickWidgetModifier<Label> XmlFormatting { get; } = new LabelXmlFormattingModifier(value: true);

	/// <summary>
	/// The text on the Label will be clipped so that it is not rendered outside its rect.
	/// </summary>
	public static IQuickWidgetModifier<Label> ClipText { get; } = new LabelClipModifier(value: true);

	/// <summary>
	/// Any portions of the sprite outside its container rect will be clipped.
	/// </summary>
	public static IQuickWidgetModifier<IImageWidget> ClipImage { get; } = new ImageClippedModifier(value: true);

	/// <summary>
	/// Causes the widget to block input to the rest of the app while it is focused.
	/// </summary>
	public static IQuickWidgetModifier<TextEditField> BlockOtherInputWhileFocused { get; } = new TextEditBlockOtherInputWhileFocusedModifier(value: true);

	/// <summary>
	/// The ScrollBar will show the value number on its paddle.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> ShowValueText { get; } = new ScrollBarShowValueTextModifier(value: true);

	/// <summary>
	/// Sets the name of the Widget for debugging purposes.
	/// </summary>
	public static IQuickWidgetModifier<Widget> DebugName(string name)
	{
		return new WidgetNameModifier(name);
	}

	/// <summary>
	/// Modifies the anchor-relative rect of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Rect(Rect rect)
	{
		return new WidgetRectModifier(rect);
	}

	/// <summary>
	/// Modifies the anchor-relative rect of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Rect(float x, float y, float width, float height)
	{
		return new WidgetRectModifier(new Rect(x, y, width, height));
	}

	/// <summary>
	/// Modifies the anchor-relative location of the upper-left corner of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Location(Vector2 loc)
	{
		return new WidgetLocationModifier(loc);
	}

	/// <summary>
	/// Modifies the anchor-relative location of the upper-left corner of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Location(float x, float y)
	{
		return new WidgetLocationModifier(new Vector2(x, y));
	}

	/// <summary>
	/// Modifies the anchor-relative size of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Size(Vector2 size)
	{
		return new WidgetSizeModifier(size);
	}

	/// <summary>
	/// Modifies the anchor-relative size of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Size(float width, float height)
	{
		return new WidgetSizeModifier(new Vector2(width, height));
	}

	/// <summary>
	/// Modifies the anchor-relative x-coordinate of the left edge of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> X(float x)
	{
		return new WidgetXModifier(x);
	}

	/// <summary>
	/// Modifies the anchor-relative y-coordinate of the top edge of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Y(float y)
	{
		return new WidgetYModifier(y);
	}

	/// <summary>
	/// Modifies the anchor-relative width of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Width(float width)
	{
		return new WidgetWidthModifier(width);
	}

	/// <summary>
	/// Modifies the anchor-relative height of the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Height(float height)
	{
		return new WidgetHeightModifier(height);
	}

	/// <summary>
	/// Modifies the anchor-relative left edge of the Widget without modifying its right edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Left(float left)
	{
		return new WidgetLeftModifier(left);
	}

	/// <summary>
	/// Modifies the anchor-relative right edge of the Widget without modifying its left edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Right(float right)
	{
		return new WidgetRightModifier(right);
	}

	/// <summary>
	/// Modifies the anchor-relative top edge of the Widget without modifying its bottom edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Top(float top)
	{
		return new WidgetTopModifier(top);
	}

	/// <summary>
	/// Modifies the anchor-relative bottom edge of the Widget without modifying its top edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Bottom(float bottom)
	{
		return new WidgetBottomModifier(bottom);
	}

	/// <summary>
	/// Modifies the AnchorRect property of a Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> AnchorRect(Rect anchorRect)
	{
		return new WidgetAnchorRectModifier(anchorRect);
	}

	/// <summary>
	/// Modifies the rectangular position of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileRect(Rect percentileRect)
	{
		return new WidgetPercentileRectModifier(percentileRect);
	}

	/// <summary>
	/// Modifies the rectangular position of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileRect(float percentileX, float percentileY, float percentileWidth, float percentileHeight)
	{
		return new WidgetPercentileRectModifier(new Rect(percentileX, percentileY, percentileWidth, percentileHeight));
	}

	/// <summary>
	/// Modifies the upper-left corner of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileLocation(Vector2 percentileLoc)
	{
		return new WidgetPercentileLocationModifier(percentileLoc);
	}

	/// <summary>
	/// Modifies the upper-left corner of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileLocation(float percentileX, float percentileY)
	{
		return new WidgetPercentileLocationModifier(new Vector2(percentileX, percentileY));
	}

	/// <summary>
	/// Modifies the size of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileSize(Vector2 percentileSize)
	{
		return new WidgetPercentileSizeModifier(percentileSize);
	}

	/// <summary>
	/// Modifies the size of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileSize(float percentileWidth, float percentileHeight)
	{
		return new WidgetPercentileSizeModifier(new Vector2(percentileWidth, percentileHeight));
	}

	/// <summary>
	/// Modifies the x-coordinate of the left edge of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileX(float percentileX)
	{
		return new WidgetPercentileXModifier(percentileX);
	}

	/// <summary>
	/// Modifies the y-coordinate of the top edge of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileY(float percentileY)
	{
		return new WidgetPercentileYModifier(percentileY);
	}

	/// <summary>
	/// Modifies the width of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileWidth(float percentileWidth)
	{
		return new WidgetPercentileWidthModifier(percentileWidth);
	}

	/// <summary>
	/// Modifies the height of the Widget as a 0-100 percentage of its parent.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileHeight(float percentileHeight)
	{
		return new WidgetPercentileHeightModifier(percentileHeight);
	}

	/// <summary>
	/// Modifies the left edge of the Widget as a 0-100 percentage of its parent without modifying its right edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileLeft(float percentileLeft)
	{
		return new WidgetPercentileLeftModifier(percentileLeft);
	}

	/// <summary>
	/// Modifies the right edge of the Widget as a 0-100 percentage of its parent without modifying its left edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileRight(float percentileRight)
	{
		return new WidgetPercentileRightModifier(percentileRight);
	}

	/// <summary>
	/// Modifies the top edge of the Widget as a 0-100 percentage of its parent without modifying its bottom edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileTop(float percentileTop)
	{
		return new WidgetPercentileTopModifier(percentileTop);
	}

	/// <summary>
	/// Modifies the bottom edge of the Widget as a 0-100 percentage of its parent without modifying its top edge.
	/// </summary>
	public static IQuickWidgetModifier<Widget> PercentileBottom(float percentileBottom)
	{
		return new WidgetPercentileBottomModifier(percentileBottom);
	}

	/// <summary>
	/// Modifies whether the Widget will respond to user input.
	/// </summary>
	public static IQuickWidgetModifier<Widget> InputEnabled(bool inputEnabled)
	{
		return new WidgetInputEnabledModifier(inputEnabled);
	}

	/// <summary>
	/// When specified on a declared Widget, causes it to be docked in its parent according to the specified DockMode.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Dock(DockMode dockMode)
	{
		return new WidgetDockModeModifier(dockMode);
	}

	/// <summary>
	/// Modifies the minimum width to which the Widget will be automatically set.
	/// </summary>
	public static IQuickWidgetModifier<Widget> MinAutoWidth(float minAutoWidth)
	{
		return new WidgetMinAutoWidthModifier(minAutoWidth);
	}

	/// <summary>
	/// Modifies the maximum width to which the Widget will be automatically set.
	/// </summary>
	public static IQuickWidgetModifier<Widget> MaxAutoWidth(float maxAutoWidth)
	{
		return new WidgetMaxAutoWidthModifier(maxAutoWidth);
	}

	/// <summary>
	/// Modifies the minimum height to which the Widget will be automatically set.
	/// </summary>
	public static IQuickWidgetModifier<Widget> MinAutoHeight(float minAutoHeight)
	{
		return new WidgetMinAutoHeightModifier(minAutoHeight);
	}

	/// <summary>
	/// Modifies the maximum height to which the Widget will be automatically set.
	/// </summary>
	public static IQuickWidgetModifier<Widget> MaxAutoHeight(float maxAutoHeight)
	{
		return new WidgetMaxAutoHeightModifier(maxAutoHeight);
	}

	/// <summary>
	/// Modifies the padding applied to a widget that auto-sizes its width.
	/// </summary>
	public static IQuickWidgetModifier<Widget> AutoWidthPadding(float widthPadding)
	{
		return new WidgetAutoWidthPaddingModifier(widthPadding);
	}

	/// <summary>
	/// Modifies the padding applied to a widget that auto-sizes its height.
	/// </summary>
	public static IQuickWidgetModifier<Widget> AutoheightPadding(float heightPadding)
	{
		return new WidgetAutoHeightPaddingModifier(heightPadding);
	}

	/// <summary>
	/// Modifies the anchor point around which the Widget will be scaled when automatically sizing.
	/// The anchor point is a normalized, Widget-relative location with each dimension in the range of [0,1].
	/// </summary>
	public static IQuickWidgetModifier<Widget> AutoSizeAnchor(Vector2 autoSizeAnchor)
	{
		return new WidgetAutoSizeAnchorModifier(autoSizeAnchor);
	}

	/// <summary>
	/// Modifies the anchor point around which the Widget will be scaled when automatically sizing.
	/// The anchor point is a normalized, Widget-relative location with each dimension in the range of [0,1].
	/// </summary>
	public static IQuickWidgetModifier<Widget> AutoSizeAnchor(float x, float y)
	{
		return new WidgetAutoSizeAnchorModifier(new Vector2(x, y));
	}

	/// <summary>
	/// Modifies the rotation at which the Widget will be rendered.
	/// </summary>
	public static IQuickWidgetModifier<Widget> Rotation(Angle rot)
	{
		return new WidgetRenderRotationModifier(rot);
	}

	/// <summary>
	/// Component-wise multiplies the colors of the Widget by the specified color.
	/// </summary>
	public static IQuickWidgetModifier<Widget> ColorScale(Color color)
	{
		return new WidgetRenderColorScaleModifier(color);
	}

	/// <summary>
	/// Component-wise multiplies the colors of the Widget by the specified color.
	/// </summary>
	public static IQuickWidgetModifier<Widget> ColorScale(float r, float g, float b, float a)
	{
		return new WidgetRenderColorScaleModifier(new Color(r, g, b, a));
	}

	/// <summary>
	/// Component-wise multiplies the colors of the Widget by the specified color.
	/// </summary>
	public static IQuickWidgetModifier<Widget> ColorScale(float r, float g, float b)
	{
		return new WidgetRenderColorScaleModifier(new Color(r, g, b, 1f));
	}

	/// <summary>
	/// Modifies the tool-tip text shown on the Widget.
	/// </summary>
	public static IQuickWidgetModifier<Widget> ToolTip(string toolTip)
	{
		return new WidgetToolTipTextModifier(toolTip);
	}

	/// <summary>
	/// Modifies the font of the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextFont(Font font)
	{
		return new LabelFontModifier(font);
	}

	/// <summary>
	/// Modifies the color of the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextColor(Color color)
	{
		return new LabelColorModifier(color);
	}

	/// <summary>
	/// Modifies the color of the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextColor(float r, float g, float b, float a)
	{
		return new LabelColorModifier(new Color(r, g, b, a));
	}

	/// <summary>
	/// Modifies the color of the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextColor(float r, float g, float b)
	{
		return new LabelColorModifier(new Color(r, g, b, 1f));
	}

	/// <summary>
	/// Modifies the background color behind the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextBackgroundColor(Color backgroundColor)
	{
		return new LabelBackgroundColorModifier(backgroundColor);
	}

	/// <summary>
	/// Modifies the background color behind the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextBackgroundColor(float r, float g, float b, float a)
	{
		return new LabelBackgroundColorModifier(new Color(r, g, b, a));
	}

	/// <summary>
	/// Modifies the background color behind the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextBackgroundColor(float r, float g, float b)
	{
		return new LabelBackgroundColorModifier(new Color(r, g, b, 1f));
	}

	/// <summary>
	/// Modifies the font size of the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> FontSize(int fontSize)
	{
		return new LabelFontSizeModifier(fontSize);
	}

	/// <summary>
	/// Modifies the font style of the Label's text.
	/// </summary>
	public static IQuickWidgetModifier<Label> FontStyle(FontStyle fontStyle)
	{
		return new LabelFontStyleModifier(fontStyle);
	}

	/// <summary>
	/// Modifies how the Label's text will be horizontally aligned.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextHAlignment(HAlignment hAlignment)
	{
		return new LabelHAlignmentModifier(hAlignment);
	}

	/// <summary>
	/// Modifies how the Label's text will be vertically aligned.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextVAlignment(VAlignment vAlignment)
	{
		return new LabelVAlignmentModifier(vAlignment);
	}

	/// <summary>
	/// Modifies the padding around the text in a Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextPadding(Borders textPadding)
	{
		return new LabelPaddingModifier(textPadding);
	}

	/// <summary>
	/// Modifies the padding around the text in a Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextPadding(float left, float top, float right, float bottom)
	{
		return new LabelPaddingModifier(new Borders(left, top, right, bottom));
	}

	/// <summary>
	/// Modifies the padding around the text in a Label.
	/// </summary>
	public static IQuickWidgetModifier<Label> TextPadding(float textPadding)
	{
		return new LabelPaddingModifier(new Borders(textPadding));
	}

	/// <summary>
	/// Modifies desired size of the sprite, which may then be scaled depending on its ImageScaleMode modifier.
	/// This modifier will do nothing without specifying a ImageScaleMode modifier since the default ImageScaleMode is StretchNoAspect.
	/// </summary>
	public static IQuickWidgetModifier<IImageWidget> DesiredImageSize(Vector2 desiredSize)
	{
		return new ImageDesiredSizeModifier(desiredSize);
	}

	/// <summary>
	/// Modifies whether and how the sprite will be stretched or scaled to match the size of its containing rect.
	/// </summary>
	public static IQuickWidgetModifier<IImageWidget> ImageScaleMode(SpriteScaleMode scaleMode)
	{
		return new ImageScaleModeModifier(scaleMode);
	}

	/// <summary>
	/// Modifies the hotkey that can be used to "press" the Button.
	/// </summary>
	public static IQuickWidgetModifier<Button> Hotkey(IInputButton hotkey)
	{
		return new ButtonHotkeyModifier(hotkey);
	}

	/// <summary>
	/// Modifies the hotkey that can be used to "press" the Button.
	/// </summary>
	public static IQuickWidgetModifier<Button> Hotkey(Key key, bool exclusiveModifiers = true)
	{
		return Hotkey(new Key[1] { key }, exclusiveModifiers);
	}

	/// <summary>
	/// Modifies the hotkey that can be used to "press" the Button.
	/// </summary>
	public static IQuickWidgetModifier<Button> Hotkey(Key key1, Key key2, bool exclusiveModifiers = true)
	{
		return Hotkey(new Key[2] { key1, key2 }, exclusiveModifiers);
	}

	/// <summary>
	/// Modifies the hotkey that can be used to "press" the Button.
	/// </summary>
	public static IQuickWidgetModifier<Button> Hotkey(Key key1, Key key2, Key key3, bool exclusiveModifiers = true)
	{
		return Hotkey(new Key[3] { key1, key2, key3 }, exclusiveModifiers);
	}

	/// <summary>
	/// Modifies the hotkey that can be used to "press" the Button.
	/// </summary>
	public static IQuickWidgetModifier<Button> Hotkey(params Key[] keys)
	{
		return Hotkey(keys, true);
	}

	/// <summary>
	/// Modifies the hotkey that can be used to "press" the Button.
	/// </summary>
	public static IQuickWidgetModifier<Button> Hotkey(Key[] keys, bool exclusiveModifiers = true)
	{
		HotkeyKey hk = new HotkeyKey(keys, exclusiveModifiers);
		InputButton btn = s_hotkeys.GetOrAdd(hk, (HotkeyKey hotkeyKey) => App.Keyboard.CreateHotkey(hotkeyKey.Keys, hotkeyKey.ExclusiveModifiers));
		return new ButtonHotkeyModifier(btn);
	}

	/// <summary>
	/// Modifies the maximum number of text characters that can be typed by the user.
	/// </summary>
	public static IQuickWidgetModifier<ITextEditProperties> MaxTextLength(int maxTextLength)
	{
		return new TextEditMaxLengthModifier(maxTextLength);
	}

	/// <summary>
	/// Filters the text that can be typed into the text-edit widget using the specified CharFilter.
	/// </summary>
	public static IQuickWidgetModifier<ITextEditProperties> CharFilter(CharFilter charFilter)
	{
		return new TextEditCharFilterModifier(charFilter);
	}

	/// <summary>
	/// Modifies the value at which the ProgresBar will be completely empty.
	/// </summary>
	public static IQuickWidgetModifier<ProgressBar> EmptyValue(float emptyValue)
	{
		return new ProgressBarEmptyValueModifier(emptyValue);
	}

	/// <summary>
	/// Modifies the value at which the ProgressBar will be completely full.
	/// </summary>
	public static IQuickWidgetModifier<ProgressBar> FullValue(float fullValue)
	{
		return new ProgressBarFullvalueModifier(fullValue);
	}

	/// <summary>
	/// Modifies the minimum value of the ScrollBar.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> MinValue(float minValue)
	{
		return new ScrollBarMinValueModifier(minValue);
	}

	/// <summary>
	/// Modifies the interval of the ScrollBar.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> ScrollInterval(float interval)
	{
		return new ScrollBarIntervalModifier(interval);
	}

	/// <summary>
	/// Modifies the maximum value of the ScrollBar.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> MaxValue(float maxValue)
	{
		return new ScrollBarMaxValueModifier(maxValue);
	}

	/// <summary>
	/// Modifies the amount by which the ScrollBar will be incremented or decremented when one of its buttons is pressed.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> IncrementAmount(float incrementAmount)
	{
		return new ScrollBarIncrementAmountModifier(incrementAmount);
	}

	/// <summary>
	/// Modifies the amount by which the ScrollBar will be increased or decreased when it is scrolled a page at a time.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> PageSize(float pageSize)
	{
		return new ScrollBarPageSizeModifier(pageSize);
	}

	/// <summary>
	/// Modifies the format string to use when ShowValueText is specified.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> ValueTextFormat(string format)
	{
		return new ScrollBarValueTextFormatModifier(format);
	}

	/// <summary>
	/// Modifies the direction in which the ScrollBar's paddle will move as its value increases.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> PaddleDirection(PaddleDirection paddleDirection)
	{
		return new ScrollBarPaddleDirectionModifier(paddleDirection);
	}

	/// <summary>
	/// Modifies the method that will be used to determine the size of the ScrollBar's paddle.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> PaddleSizeMode(PaddleSizeMode paddleSizeMode)
	{
		return new ScrollBarPaddleSizeModeModifier(paddleSizeMode);
	}

	/// <summary>
	/// Modifies the size (width or height) in pixels of the ScrollBar's paddle when its PaddleSizeMode is FixedPixel.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> PaddlePixelSize(float paddlePixelSize)
	{
		return new ScrollBarPaddlePixelSize(paddlePixelSize);
	}

	/// <summary>
	/// Modifies the size (width or height) in value-relative units of the ScrollBar's paddle when its PaddleSizeMode is DynamicValue.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> PaddleValueSize(float paddleValueSize)
	{
		return new ScrollBarPaddleValueSize(paddleValueSize);
	}

	/// <summary>
	/// Modifies the minimum size (width or height) in pixels of the ScrollBar's paddle when its PaddleSizeMode is DynamicValue.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBar> MinPaddlePixelSize(float minPaddlePixelSize)
	{
		return new ScrollBarMinPaddlePixelSize(minPaddlePixelSize);
	}

	/// <summary>
	/// Modifies the border padding of the regular children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> BorderPadding(Borders borderPadding)
	{
		return new LayoutBoxBorderPadding(borderPadding);
	}

	/// <summary>
	/// Modifies the border padding of the regular children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> BorderPadding(float left, float top, float right, float bottom)
	{
		return new LayoutBoxBorderPadding(new Borders(left, top, right, bottom));
	}

	/// <summary>
	/// Modifies the border padding of the regular children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> BorderPadding(float value)
	{
		return new LayoutBoxBorderPadding(new Borders(value));
	}

	/// <summary>
	/// Modifies the padding between the regular children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> WidgetPadding(Vector2 widgetPadding)
	{
		return new LayoutBoxWidgetPadding(widgetPadding);
	}

	/// <summary>
	/// Modifies the padding between the regular children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> WidgetPadding(float x, float y)
	{
		return new LayoutBoxWidgetPadding(new Vector2(x, y));
	}

	/// <summary>
	/// Modifies the border padding of the docked children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> DockedBorderPadding(Borders dockedBorderPadding)
	{
		return new LayoutBoxDockedBorderPadding(dockedBorderPadding);
	}

	/// <summary>
	/// Modifies the border padding of the docked children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> DockedBorderPadding(float left, float top, float right, float bottom)
	{
		return new LayoutBoxDockedBorderPadding(new Borders(left, top, right, bottom));
	}

	/// <summary>
	/// Modifies the border padding of the docked children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> DockedBorderPadding(float value)
	{
		return new LayoutBoxDockedBorderPadding(new Borders(value));
	}

	/// <summary>
	/// Modifies the padding between the docked children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> DockedWidgetPadding(Vector2 dockedWidgetPadding)
	{
		return new LayoutBoxDockedWidgetPadding(dockedWidgetPadding);
	}

	/// <summary>
	/// Modifies the padding between the docked children in the layout box.
	/// </summary>
	public static IQuickWidgetModifier<LayoutBox<Widget, Widget>> DockedWidgetPadding(float x, float y)
	{
		return new LayoutBoxDockedWidgetPadding(new Vector2(x, y));
	}

	/// <summary>
	/// Modifies when the horizontal scroll bar of the scroll box is shown.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBox<Widget>> HorizontalScrollBar(ScrollBarShowMode showHorizontal)
	{
		return new ScrollBoxShowHorizontalModifier(showHorizontal);
	}

	/// <summary>
	/// Modifies when the vertical scroll bar of the scroll box is shown.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBox<Widget>> VerticalScrollBar(ScrollBarShowMode showVertical)
	{
		return new ScrollBoxShowVerticalModifier(showVertical);
	}

	/// <summary>
	/// Modifies when both the horizontal and vertical scroll bars of the scroll box are shown.
	/// </summary>
	public static IQuickWidgetModifier<ScrollBox<Widget>> ScrollBars(ScrollBarShowMode showBoth)
	{
		return new ScrollBoxShowBothModifier(showBoth);
	}

	/// <summary>
	/// Modifies the minimum number of items in a MultiListBox that can be selected at a time.
	/// </summary>
	public static IQuickWidgetModifier<ListBox<SelectableButton>.IHasListBox> MinSelected(int minSelected)
	{
		return new ListBoxMinSelectedModifier(minSelected);
	}

	/// <summary>
	/// Modifies the maximum number of items in a MultiListBox that can be selected at a time.
	/// </summary>
	public static IQuickWidgetModifier<ListBox<SelectableButton>.IHasListBox> MaxSelected(int maxSelected)
	{
		return new ListBoxMaxSelectedModifier(maxSelected);
	}

	/// <summary>
	/// Modifies the action to take when the maximum number of items in a MultiListBox are already selected.
	/// </summary>
	public static IQuickWidgetModifier<ListBox<SelectableButton>.IHasListBox> MaxSelectedMode(MaxSelectedMode maxSelectedMode)
	{
		return new ListBoxMaxSelectedModeModifier(maxSelectedMode);
	}

	/// <summary>
	/// Modifies the icon shown on the menu item or category.
	/// </summary>
	public static IQuickWidgetModifier<IMenuWithIcon> MenuIcon(ISprite icon)
	{
		return new MenuIconModifier(icon);
	}
}

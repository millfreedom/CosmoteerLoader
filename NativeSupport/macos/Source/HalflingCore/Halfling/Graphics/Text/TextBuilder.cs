using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Halfling.Geometry;

namespace Halfling.Graphics.Text;

/// <summary>
/// Constructs text geometry that may be rendered to the screen.
/// </summary>
public class TextBuilder
{
	/// <summary>
	/// Tracks the current text format state as the format is adjusted by XML flags.
	/// </summary>
	private class TextFormatState
	{
		public Font Font;

		public float ZDepth;

		public Color Color;

		public Color BackgroundColor;

		public int FontSize;

		/// <summary>
		/// The font size to use instead of <see cref="F:Halfling.Graphics.Text.TextBuilder.TextFormatState.FontSize" /> when calculating the character's line height for layout purposes.
		/// </summary>
		public int? LayoutFontSize;

		/// <summary>
		/// The character to use for determining kerning, in place of the actual character.
		/// </summary>
		public char? ForceWidthChar;

		public FontStyle Style;

		public HAlignment HAlignment;

		public VAlignment VAlignment;

		public VAlignment IAlignment;

		public TextFormatState(TextBuilder builder)
		{
			Font = builder.Font;
			ZDepth = builder.ZDepth;
			Color = builder.Color;
			BackgroundColor = builder.BackgroundColor;
			FontSize = Mathx.Max((int)((float)builder.FontSize * builder.FontScale), 1);
			Style = builder.FontStyle;
			HAlignment = builder.HAlignment;
			VAlignment = builder.VAlignment;
			IAlignment = builder.InternalLineAlignment;
		}

		public TextFormatState(TextFormatState formatState)
		{
			Font = formatState.Font;
			ZDepth = formatState.ZDepth;
			Color = formatState.Color;
			BackgroundColor = formatState.BackgroundColor;
			FontSize = formatState.FontSize;
			LayoutFontSize = formatState.LayoutFontSize;
			ForceWidthChar = formatState.ForceWidthChar;
			Style = formatState.Style;
			HAlignment = formatState.HAlignment;
			VAlignment = formatState.VAlignment;
			IAlignment = formatState.IAlignment;
		}
	}

	/// <summary>
	/// A single line of text composed of characters.
	/// </summary>
	private class TextLine
	{
		private readonly List<TextChar> _characters = new List<TextChar>();

		public ReadOnlyCollection<TextChar> Characters { get; }

		public HAlignment HAlignment { get; private set; }

		public VAlignment VAlignment { get; private set; }

		public VAlignment IAlignment { get; private set; }

		public int LineWidth { get; private set; }

		public int LineHeight { get; private set; }

		public bool HasEllipses { get; private set; }

		/// <summary>
		/// Creates a new line of text with the specified horizontal alignment.
		/// </summary>
		public TextLine()
		{
			Characters = _characters.AsReadOnly();
		}

		/// <summary>
		/// Adds a character to this line, increasing the LineWidth and LineHeight properties as appropriate.
		/// </summary>
		public void AddCharacter(TextChar character, HAlignment? hAlignment, VAlignment? vAlignment, VAlignment? iAlignment)
		{
			_characters.Add(character);
			LineWidth += character.BaseSize.X + character.Kerning;
			LineHeight = Mathx.Max(LineHeight, character.FullFontHeight);
			if (hAlignment.HasValue)
			{
				HAlignment = hAlignment.Value;
			}
			if (vAlignment.HasValue)
			{
				VAlignment = vAlignment.Value;
			}
			if (iAlignment.HasValue)
			{
				IAlignment = iAlignment.Value;
			}
		}

		/// <summary>
		/// Splits this line into a new line, such that this line is no longer than the specified width.
		/// Returns the new line, or null if no new line was created. (Can happen even if the current line exceeds width if it has only 1 character.)
		/// </summary>
		public TextLine? SplitLineAtWidth(int width)
		{
			int index = FindLastWhitespaceBeforeWidth(width);
			if (index >= 0)
			{
				TextChar whitespace = _characters[index];
				TextLine newLine = new TextLine();
				for (int i = index + 1; i < _characters.Count; i++)
				{
					TextChar tc = _characters[i];
					LineWidth -= tc.BaseSize.X + tc.Kerning;
					if (i == index + 1)
					{
						tc.Kerning = 0;
					}
					newLine.AddCharacter(tc, HAlignment, VAlignment, IAlignment);
				}
				_characters.RemoveRange(index + 1, _characters.Count - index - 1);
				LineWidth -= whitespace.BaseSize.X + whitespace.Kerning;
				whitespace.BaseSize.X = 0;
				whitespace.Kerning = 0;
				_characters[index] = whitespace;
				RecalculateHeight();
				return newLine;
			}
			index = FindFirstCharacterExceedingWidth(width);
			if (index >= 0)
			{
				TextLine newLine2 = new TextLine();
				for (int j = index; j < _characters.Count; j++)
				{
					TextChar tc2 = _characters[j];
					LineWidth -= tc2.BaseSize.X + tc2.Kerning;
					if (j == index)
					{
						tc2.Kerning = 0;
					}
					newLine2.AddCharacter(tc2, HAlignment, VAlignment, IAlignment);
				}
				_characters.RemoveRange(index, _characters.Count - index);
				RecalculateHeight();
				return newLine2;
			}
			return null;
		}

		/// <summary>
		/// Truncates this line to the specified maximum width and adds ellipses to it.
		/// The width *including* the ellipses will be less than or equal to the maximum width, unless the ellipses by themselves are too wide.
		/// </summary>
		public void TruncateWithEllipses(int maxWidth, string ellipses, TextFormatState formatState)
		{
			foreach (char c in ellipses)
			{
				char? c2;
				if (_characters.Count <= 0)
				{
					c2 = null;
				}
				else
				{
					List<TextChar> characters = _characters;
					c2 = characters[characters.Count - 1].Char;
				}
				char? prev = c2;
				TextChar tc = GetTextChar(c, prev, formatState);
				AddCharacter(tc, null, null, null);
			}
			while (LineWidth > maxWidth && _characters.Count > ellipses.Length)
			{
				int i2 = _characters.Count - ellipses.Length - 1;
				LineWidth -= _characters[i2].BaseSize.X + _characters[i2].Kerning;
				_characters.RemoveAt(i2);
			}
			HasEllipses = true;
		}

		/// <summary>
		/// Recalculates the height of this line.
		/// </summary>
		private void RecalculateHeight()
		{
			LineHeight = _characters.Max((TextChar tc) => tc.FullFontHeight);
		}

		/// <summary>
		/// Finds the index of the last whitespace character whose left edge doesn't exceed width.
		/// That's the whitespace character we want to split at.
		/// If no such character was found, returns -1.
		/// </summary>
		private int FindLastWhitespaceBeforeWidth(int width)
		{
			int leftEdge = LineWidth;
			for (int i = _characters.Count - 1; i >= 0; i--)
			{
				TextChar tc = _characters[i];
				leftEdge -= tc.BaseSize.X + tc.Kerning;
				if (tc.IsWhitespace && leftEdge <= width)
				{
					return i;
				}
			}
			return -1;
		}

		/// <summary>
		/// Finds the index of the first character of any type whose right edge exceeds width.
		/// That's the first character we want to move to a new line.
		/// If no character was found, returns -1.
		/// </summary>
		private int FindFirstCharacterExceedingWidth(int width)
		{
			int rightEdge = 0;
			for (int i = 0; i < _characters.Count; i++)
			{
				TextChar tc = _characters[i];
				rightEdge += tc.BaseSize.X + tc.Kerning;
				if (i > 0 && rightEdge > width)
				{
					return i;
				}
			}
			return -1;
		}
	}

	/// <summary>
	/// A single character in a line of text.
	/// </summary>
	private struct TextChar(char? chr, Rect uvRect, IntVector2 baseSize, GlyphPadding padding, IntVector2 offset, int kerning, int fullFontHeight, float zDepth, IMaterial material, Color color, Color backColor, bool isWhitespace, int fontSize, FontStyle fontStyle, int layoutWidthPadding = 0)
	{
		public readonly char? Char = chr;

		public readonly Rect UVRect = uvRect;

		public IntVector2 BaseSize = baseSize;

		public readonly GlyphPadding Padding = padding;

		public readonly int LayoutWidthPadding = layoutWidthPadding;

		public readonly IntVector2 Offset = offset;

		public int Kerning = kerning;

		public readonly int FullFontHeight = fullFontHeight;

		public readonly float ZDepth = zDepth;

		public readonly IMaterial Material = material;

		public readonly Color Color = color;

		public readonly Color BackColor = backColor;

		public readonly bool IsWhitespace = isWhitespace;

		public readonly int FontSize = fontSize;

		public readonly FontStyle FontStyle = fontStyle;
	}

	/// <summary>
	/// Stores geometry and material information for a single character of text.
	/// </summary>
	public struct TextGeometry
	{
		public IntRect Position;

		public Quad? Quad;

		public IMaterial? Material;

		public int Pass;
	}

	private static readonly Regex SIZE_RE = new Regex("^s([0-9]+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.CultureInvariant);

	private static readonly XmlReaderSettings XML_READER_SETTINGS = new XmlReaderSettings
	{
		ConformanceLevel = ConformanceLevel.Fragment,
		IgnoreComments = true,
		CloseInput = true
	};

	private const float DOWNSIZE_FACTOR = 0.7f;

	private string p_text;

	/// <summary>
	/// Gets a collection contain methods that will handle custom-named XML nodes when rendering text.
	/// </summary>
	public static Dictionary<string, TextXmlHandler> CustomXmlHandlers { get; } = new Dictionary<string, TextXmlHandler>();

	/// <summary>
	/// Gets or sets the text to be rendered. If the XmlFormatting property
	/// is true, then the text will be parsed for XML format tags.
	/// </summary>
	public string Text
	{
		get
		{
			return p_text;
		}
		[MemberNotNull("p_text")]
		set
		{
			p_text = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets whether the Text property will be parsed for XML format tags.
	/// The default is false.
	/// </summary>
	public bool XmlFormatting { get; set; }

	/// <summary>
	/// Gets or sets the rect into which the text will be rendered.
	/// </summary>
	public IntRect Rect { get; set; }

	/// <summary>
	/// Gets or sets the font used to render the text.
	/// </summary>
	public Font Font
	{
		get;
		set
		{
			field = value ?? throw new ArgumentNullException("value");
		}
	} = Halfling.Graphics.Text.Font.Default;

	/// <summary>
	/// Gets or sets the depth in the Z buffer of the text.
	/// </summary>
	public float ZDepth { get; set; }

	/// <summary>
	/// Gets or sets the color of the text.
	/// </summary>
	public Color Color { get; set; } = Color.White;

	/// <summary>
	/// Gets or sets the color of the background behind the text.
	/// </summary>
	public Color BackgroundColor { get; set; } = Color.TransparentWhite;

	/// <summary>
	/// Gets or sets the pixel size of the text font.
	/// </summary>
	public int FontSize { get; set; } = 16;

	/// <summary>
	/// Gets or sets the scale factor applied to the font size. Applies to both the FontSize property
	/// and any XML-specified font sizes.
	/// </summary>
	public float FontScale { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the font style of the text.
	/// </summary>
	public FontStyle FontStyle { get; set; }

	/// <summary>
	/// Gets or sets how the text is aligned horizontally within its Rect.
	/// </summary>
	public HAlignment HAlignment { get; set; }

	/// <summary>
	/// Gets or sets how the text is aligned vertically within its Rect.
	/// </summary>
	public VAlignment VAlignment { get; set; }

	/// <summary>
	/// Gets or sets how text of different sizes within the same line are aligned within that line.
	/// </summary>
	public VAlignment InternalLineAlignment { get; set; } = VAlignment.Bottom;

	/// <summary>
	/// Gets or sets whether and how text that is too big to fit in its rect will be modified to fit.
	/// </summary>
	public OversizeMode OversizeMode { get; set; }

	/// <summary>
	/// Gets or sets the text to append when OversizeMode is set to Ellipses and the main text exceeds the maximum width.
	/// </summary>
	public string EllipsesText { get; set; } = "...";

	/// <summary>
	/// Gets or sets the maximum number of characters to render.
	/// The text will still be positioned and formatted as if all characters were rendered,
	/// and text geometry will still be outputted for the rendered characters.
	/// </summary>
	public int MaxRenderedChars { get; set; } = int.MaxValue;

	/// <summary>
	/// Gets or sets the optional CharacterMask used to change one character into another during rendering.
	/// This can be useful for implementing password fields. If null, then the character will be rendered as-is.
	/// </summary>
	public CharacterMask? CharacterMask { get; set; }

	/// <summary>
	/// Creates a new TextBuilder that generates text geometry to render the specified text into the specified rect.
	/// </summary>
	public TextBuilder(string text, IntRect rect)
	{
		Text = text;
		Rect = rect;
	}

	/// <summary>
	/// Creates a new TextBuilder that generates text geometry to render the specified text starting at the specified location.
	/// </summary>
	public TextBuilder(string text, IntVector2 loc)
		: this(text, new IntRect(in loc, in IntVector2.Zero))
	{
	}

	/// <summary>
	/// Builds and returns a sequence of TextGeometry objects from the current properties of this TextBuilder.
	/// </summary>
	public IEnumerable<TextGeometry> BuildTextGeometry()
	{
		List<TextLine> lines = null;
		bool xmlFormatting = XmlFormatting;
		if (xmlFormatting)
		{
			try
			{
				lines = BuildLines(xmlFormatting: true);
			}
			catch
			{
				xmlFormatting = false;
			}
		}
		if (lines == null)
		{
			try
			{
				lines = BuildLines(xmlFormatting: false);
			}
			catch (Exception innerException)
			{
				throw new Exception("Error building text geometry for string: " + StringTools.FormatString(Text, forceFormat: true), innerException);
			}
		}
		if (OversizeMode == OversizeMode.Shrink)
		{
			Vector2 size = MeasureTextSize(lines);
			if (size.X > (float)Rect.Width || size.Y > (float)Rect.Height)
			{
				float oldScale = FontScale;
				FontScale *= Mathx.Min((float)Rect.Width / size.X, (float)Rect.Height / size.Y);
				lines = BuildLines(xmlFormatting);
				FontScale = oldScale;
			}
		}
		int startPass = ((BackgroundColor.A > 0f) ? (-1) : 0);
		for (int pass = startPass; pass < Font.PassCount; pass++)
		{
			int topTextHeight = lines.Where((TextLine l) => l.VAlignment == VAlignment.Top).Sum((TextLine l) => l.LineHeight);
			int centerTextHeight = lines.Where((TextLine l) => l.VAlignment == VAlignment.Center).Sum((TextLine l) => l.LineHeight);
			int bottomTextHeight = lines.Where((TextLine l) => l.VAlignment == VAlignment.Bottom).Sum((TextLine l) => l.LineHeight);
			int topY = Rect.Top;
			int centerY = (Rect.Top + topTextHeight + Rect.Bottom - bottomTextHeight - centerTextHeight) / 2;
			int bottomY = Rect.Bottom - bottomTextHeight;
			int charsRendered = 0;
			for (int i = 0; i < lines.Count; i++)
			{
				TextLine line = lines[i];
				int y = line.VAlignment switch
				{
					VAlignment.Top => topY, 
					VAlignment.Center => centerY, 
					VAlignment.Bottom => bottomY, 
					_ => throw new NotSupportedException($"Unknown VAlignment '{line.VAlignment}'."), 
				};
				int x = line.HAlignment switch
				{
					HAlignment.Left => Rect.Left, 
					HAlignment.Center => Rect.IntCenter.X - line.LineWidth / 2, 
					HAlignment.Right => Rect.Right - line.LineWidth, 
					_ => throw new NotSupportedException($"Unknown HAlignment '{line.HAlignment}'."), 
				};
				for (int j = 0; j < line.Characters.Count; j++)
				{
					TextChar tc = line.Characters[j];
					TextGeometry geo = new TextGeometry
					{
						Position = new IntRect(x + tc.Kerning, y, tc.BaseSize.X + tc.LayoutWidthPadding, tc.FullFontHeight)
					};
					Rect r = new Rect((float)(x + tc.Kerning) + (float)tc.LayoutWidthPadding / 2f, y, tc.BaseSize.X, tc.BaseSize.Y);
					switch (line.IAlignment)
					{
					case VAlignment.Bottom:
						r.Y += line.LineHeight - tc.FullFontHeight;
						break;
					case VAlignment.Center:
						r.Y += (line.LineHeight - tc.FullFontHeight) / 2;
						break;
					}
					if (tc.BaseSize.X > 0 && tc.BaseSize.Y > 0)
					{
						if (pass == -1 && tc.BackColor.A > 0f)
						{
							r.Left -= tc.Kerning;
							r.Height = tc.FullFontHeight;
							if (charsRendered < MaxRenderedChars)
							{
								Quad q = new Quad(r, tc.BackColor);
								q.SetZ(tc.ZDepth);
								geo.Quad = q;
								geo.Material = null;
							}
							geo.Pass = -1;
							yield return geo;
						}
						else if (pass == Font.PassCount - 1 || (pass >= 0 && tc.Char.HasValue))
						{
							if (tc.Color.A > 0f)
							{
								Rect uvRect;
								GlyphPadding effectPadding;
								IntVector2 offset;
								if (pass > 0 && tc.Char.HasValue)
								{
									Font.GetCharacterInfo(pass, tc.Char.Value, out uvRect, out var _, out effectPadding, out offset, tc.FontSize, tc.FontStyle);
								}
								else
								{
									uvRect = tc.UVRect;
									effectPadding = tc.Padding;
									offset = tc.Offset;
								}
								r.Location += (Vector2)offset;
								if (charsRendered < MaxRenderedChars)
								{
									Quad q2 = new Quad(effectPadding.ExtendRect(r), tc.Color, uvRect);
									q2.SetZ(tc.ZDepth);
									geo.Quad = q2;
									geo.Material = tc.Material;
								}
								geo.Pass = pass;
								yield return geo;
							}
							else if (pass == 0)
							{
								yield return geo;
							}
						}
					}
					else if (pass == 0)
					{
						yield return geo;
					}
					x = geo.Position.Right;
					charsRendered++;
				}
				switch (line.VAlignment)
				{
				case VAlignment.Top:
					topY += line.LineHeight;
					continue;
				case VAlignment.Center:
					centerY += line.LineHeight;
					continue;
				case VAlignment.Bottom:
					bottomY += line.LineHeight;
					continue;
				}
				throw new NotSupportedException($"Unknown VAlignment '{line.VAlignment}'.");
			}
		}
	}

	/// <summary>
	/// Builds the lines of text given the current properties of this TextBuilder.
	/// </summary>
	private List<TextLine> BuildLines(bool xmlFormatting)
	{
		List<TextLine> lines = new List<TextLine>();
		TextFormatState formatState = new TextFormatState(this);
		OversizeMode oversizeMode = OversizeMode;
		bool flag = ((oversizeMode == OversizeMode.Wrap || oversizeMode == OversizeMode.Ellipses) ? true : false);
		int maxWidth = (flag ? Rect.Width : int.MaxValue);
		if (!xmlFormatting)
		{
			char? prevChar = null;
			AddTextToLines(lines, Text, formatState, maxWidth, ref prevChar);
		}
		else
		{
			using XmlReader reader = XmlReader.Create(new StringReader(Text), XML_READER_SETTINGS);
			Stack<TextFormatState> stateStack = new Stack<TextFormatState>();
			stateStack.Push(formatState);
			ParseXmlToLines(lines, reader, stateStack, maxWidth);
		}
		TextLine lastLine = GetCurrentLine(lines);
		if (lastLine.Characters.Count == 0)
		{
			AddNewlineCharacter(lastLine, formatState);
		}
		return lines;
	}

	/// <summary>
	/// Parses xml into the specified list of lines.
	/// </summary>
	private void ParseXmlToLines(List<TextLine> lines, XmlReader reader, Stack<TextFormatState> stateStack, int maxWidth)
	{
		char? prevChar = null;
		bool needRead = true;
		while ((needRead && reader.Read()) || (!needRead && reader.NodeType != XmlNodeType.None))
		{
			needRead = true;
			if (reader.NodeType == XmlNodeType.Text || reader.NodeType == XmlNodeType.Whitespace)
			{
				AddTextToLines(lines, reader.Value, stateStack.Peek(), maxWidth, ref prevChar);
			}
			else if (reader.NodeType == XmlNodeType.Element)
			{
				TextFormatState newFormatState = new TextFormatState(stateStack.Peek());
				bool pushNewFormatState = !reader.IsEmptyElement;
				switch (reader.Name.ToLowerInvariant())
				{
				case "font":
				{
					string name2 = reader.GetAttribute("name") ?? throw new InvalidOperationException("Text formatting XML element 'font' requires a 'name' attribute.");
					if (!TextAssetLibrary.TryGetFont(name2, out Font font))
					{
						throw new InvalidOperationException("No font in TextAssetLibrary named '" + name2 + "'.");
					}
					newFormatState.Font = font;
					break;
				}
				case "z":
				case "zdepth":
				{
					string value5 = reader.GetAttribute("value") ?? throw new InvalidOperationException("Text formatting XML element 'zdepth' requires a 'value' attribute.");
					newFormatState.ZDepth = float.Parse(value5, CultureInfo.InvariantCulture);
					break;
				}
				case "size":
				{
					string value4 = reader.GetAttribute("value") ?? throw new InvalidOperationException("Text formatting XML element 'size' requires a 'value' attribute.");
					newFormatState.FontSize = Mathx.Max((int)((float)int.Parse(value4, CultureInfo.InvariantCulture) * FontScale), 1);
					break;
				}
				case "monospace":
				{
					char widthChar = '0';
					string charString = reader.GetAttribute("char");
					if (charString != null)
					{
						if (charString.Length != 1)
						{
							throw new InvalidOperationException("Text formatting XML element 'monospace' 'char' attribute (" + charString + ") requires exactly one character.");
						}
						widthChar = charString[0];
					}
					newFormatState.ForceWidthChar = widthChar;
					break;
				}
				case "sup":
					newFormatState.LayoutFontSize = newFormatState.FontSize;
					newFormatState.FontSize = (int)((float)newFormatState.FontSize * 0.7f);
					newFormatState.IAlignment = VAlignment.Top;
					break;
				case "sub":
					newFormatState.LayoutFontSize = newFormatState.FontSize;
					newFormatState.FontSize = (int)((float)newFormatState.FontSize * 0.7f);
					newFormatState.IAlignment = VAlignment.Bottom;
					break;
				case "color":
					newFormatState.Color = ParseColor(reader);
					break;
				case "background":
					newFormatState.BackgroundColor = ParseColor(reader);
					break;
				case "bold":
				case "b":
					ToggleFontStyle(ref newFormatState.Style, FontStyle.Bold, reader);
					break;
				case "i":
				case "italic":
					ToggleFontStyle(ref newFormatState.Style, FontStyle.Italic, reader);
					break;
				case "u":
				case "underline":
					ToggleFontStyle(ref newFormatState.Style, FontStyle.Underline, reader);
					break;
				case "s":
				case "strike":
					ToggleFontStyle(ref newFormatState.Style, FontStyle.Strikeout, reader);
					break;
				case "nostyle":
					newFormatState.Style = FontStyle.Regular;
					break;
				case "halign":
				{
					string value3 = reader.GetAttribute("value") ?? throw new InvalidOperationException("Text formatting XML element 'halign' requires a 'value' attribute.");
					newFormatState.HAlignment = (HAlignment)Enum.Parse(typeof(HAlignment), value3, ignoreCase: true);
					break;
				}
				case "valign":
				{
					string value2 = reader.GetAttribute("value") ?? throw new InvalidOperationException("Text formatting XML element 'valign' requires a 'value' attribute.");
					newFormatState.VAlignment = (VAlignment)Enum.Parse(typeof(VAlignment), value2, ignoreCase: true);
					break;
				}
				case "ialign":
				{
					string value = reader.GetAttribute("value") ?? throw new InvalidOperationException("Text formatting XML element 'ialign' requires a 'value' attribute.");
					newFormatState.IAlignment = (VAlignment)Enum.Parse(typeof(VAlignment), value, ignoreCase: true);
					break;
				}
				case "img":
				case "image":
				{
					string name = reader.GetAttribute("name") ?? throw new InvalidOperationException("Text formatting XML element 'image' requires a 'name' attribute.");
					if (!TextAssetLibrary.TryGetImage(name, out ISprite sprite, out bool proportionalSize))
					{
						throw new InvalidOperationException("No image in TextAssetLibrary named '" + name + "'.");
					}
					Vector2 spriteSize = sprite.Size;
					if (proportionalSize)
					{
						spriteSize *= newFormatState.Font.GetLineHeight(newFormatState.FontSize, newFormatState.Style);
					}
					string wAttr = reader.GetAttribute("w") ?? reader.GetAttribute("width");
					string hAttr = reader.GetAttribute("h") ?? reader.GetAttribute("height");
					Vector2 baseSize = new Vector2((wAttr != null) ? ((float)int.Parse(wAttr)) : spriteSize.X, (hAttr != null) ? ((float)int.Parse(hAttr)) : spriteSize.Y);
					if (!proportionalSize)
					{
						baseSize *= FontScale;
					}
					string coloredAttr = reader.GetAttribute("colored");
					bool colored = coloredAttr != null && bool.Parse(coloredAttr);
					TextChar c2 = new TextChar(null, sprite.Texture?.SourceUVRect ?? default(Rect), (IntVector2)baseSize, GlyphPadding.Zero, IntVector2.Zero, 0, (int)baseSize.Y, newFormatState.ZDepth, sprite, colored ? (sprite.VertexColor * stateStack.Peek().Color) : sprite.VertexColor, BackgroundColor, isWhitespace: false, 0, FontStyle.Regular);
					AddCharToLines(lines, c2, newFormatState, maxWidth);
					prevChar = null;
					break;
				}
				default:
				{
					if (Color.NamedColors.TryGetValue(reader.Name, out var c))
					{
						newFormatState.Color = c;
						break;
					}
					Match match = SIZE_RE.Match(reader.Name);
					if (match.Success)
					{
						newFormatState.FontSize = Mathx.Max((int)((float)int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) * FontScale), 1);
						break;
					}
					if (CustomXmlHandlers.TryGetValue(reader.Name, out TextXmlHandler handler))
					{
						string newText;
						using (XmlReader handlerReader = XmlReader.Create(new StringReader(reader.ReadOuterXml()), XML_READER_SETTINGS))
						{
							handlerReader.Read();
							newText = handler(handlerReader);
						}
						using (XmlReader newTextReader = XmlReader.Create(new StringReader(newText), XML_READER_SETTINGS))
						{
							ParseXmlToLines(lines, newTextReader, stateStack, maxWidth);
						}
						needRead = false;
						pushNewFormatState = false;
						break;
					}
					throw new InvalidOperationException("Unknown text formatting <" + reader.Name + ">.");
				}
				}
				if (pushNewFormatState)
				{
					stateStack.Push(newFormatState);
				}
			}
			else if (reader.NodeType == XmlNodeType.EndElement)
			{
				stateStack.Pop();
			}
		}
	}

	/// <summary>
	/// Adds the specified text to the specified list of in-progress lines of text using the specified TextFormatState.
	/// </summary>
	private void AddTextToLines(List<TextLine> curLines, string text, TextFormatState formatState, int maxWidth, ref char? prevChar)
	{
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			if (CharacterMask != null)
			{
				c = CharacterMask(c);
			}
			if (c == '\n')
			{
				AddNewLine(curLines, formatState);
				prevChar = null;
			}
			else
			{
				TextChar tc = GetTextChar(c, prevChar, formatState);
				AddCharToLines(curLines, tc, formatState, maxWidth);
				prevChar = c;
			}
		}
	}

	/// <summary>
	/// Adds the specified TextChar to the specified list of in-progress lines.
	/// </summary>
	private void AddCharToLines(List<TextLine> curLines, TextChar c, TextFormatState formatState, int maxWidth)
	{
		TextLine curLine = GetCurrentLine(curLines);
		if (curLine.HasEllipses)
		{
			return;
		}
		curLine.AddCharacter(c, formatState.HAlignment, formatState.VAlignment, formatState.IAlignment);
		if (curLine.LineWidth <= maxWidth)
		{
			return;
		}
		if (OversizeMode == OversizeMode.Ellipses)
		{
			curLine.TruncateWithEllipses(maxWidth, EllipsesText, formatState);
			return;
		}
		TextLine split = curLine.SplitLineAtWidth(maxWidth);
		if (split != null)
		{
			curLines.Add(split);
		}
	}

	/// <summary>
	/// Adds a new line to the list of in-progress lines.
	/// </summary>
	private static void AddNewLine(List<TextLine> curLines, TextFormatState formatState)
	{
		TextLine curLine = GetCurrentLine(curLines);
		AddNewlineCharacter(curLine, formatState);
		curLines.Add(new TextLine());
	}

	/// <summary>
	/// Adds a newline character to hold vertical space for the specified line.
	/// </summary>
	private static void AddNewlineCharacter(TextLine line, TextFormatState formatState)
	{
		formatState.Font.GetCharacterInfo(0, ' ', out var uvRect, out var size, out var padding, out var offset, formatState.FontSize, formatState.Style);
		size.X = 0;
		padding.Left = 0;
		padding.Right = 0;
		TextChar tc = new TextChar('\n', uvRect, size, padding, offset, 0, formatState.Font.GetLineHeight(formatState.FontSize, formatState.Style), formatState.ZDepth, formatState.Font.Texture, formatState.Color, formatState.BackgroundColor, isWhitespace: true, formatState.FontSize, formatState.Style);
		line.AddCharacter(tc, formatState.HAlignment, formatState.VAlignment, formatState.IAlignment);
	}

	/// <summary>
	/// Gets the current line from the specified list of in-progress lines, adding the first line if necessary.
	/// </summary>
	private static TextLine GetCurrentLine(List<TextLine> curLines)
	{
		if (curLines.Count == 0)
		{
			TextLine line = new TextLine();
			curLines.Add(line);
			return line;
		}
		return curLines[curLines.Count - 1];
	}

	/// <summary>
	/// Returns the TextChar for the specified char and TextFormatState.
	/// </summary>
	private static TextChar GetTextChar(char c, char? prevChar, TextFormatState formatState)
	{
		bool zeroWidthSpace = c == '\u200b';
		if (zeroWidthSpace)
		{
			c = ' ';
		}
		formatState.Font.GetCharacterInfo(0, c, out var uvRect, out var size, out var padding, out var offset, formatState.FontSize, formatState.Style);
		if (zeroWidthSpace)
		{
			size.X = 0;
		}
		int kerning = formatState.Font.GetKerningValue(0, prevChar, c, formatState.FontSize, formatState.Style);
		int widthPadding = 0;
		char? forceWidthChar = formatState.ForceWidthChar;
		if (forceWidthChar.HasValue)
		{
			char forceWidthChar2 = forceWidthChar.GetValueOrDefault();
			formatState.Font.GetCharacterInfo(0, forceWidthChar2, out var _, out var forcedSize, out var _, out var _, formatState.FontSize, formatState.Style);
			widthPadding = Mathx.Max(0, forcedSize.X - size.X);
		}
		int? layoutFontSize = formatState.LayoutFontSize;
		if (layoutFontSize.HasValue)
		{
			int layoutSize = layoutFontSize.GetValueOrDefault();
			if (formatState.IAlignment == VAlignment.Bottom)
			{
				offset += new IntVector2(0, (int)(0.5f * (float)layoutSize));
			}
		}
		return new TextChar(c, uvRect, size, padding, offset, kerning, formatState.Font.GetLineHeight(formatState.LayoutFontSize ?? formatState.FontSize, formatState.Style), formatState.ZDepth, formatState.Font.Texture, formatState.Color, formatState.BackgroundColor, char.IsWhiteSpace(c) && c != '\u00a0', formatState.FontSize, formatState.Style, widthPadding);
	}

	/// <summary>
	/// Returns whether the specified string evaluates to true.
	/// </summary>
	private static bool ParseBool(string str)
	{
		if (str.Equals("true", StringComparison.OrdinalIgnoreCase) || str.Equals("yes", StringComparison.OrdinalIgnoreCase) || str.Equals("1", StringComparison.Ordinal) || str.Equals("y", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (str.Equals("false", StringComparison.OrdinalIgnoreCase) || str.Equals("no", StringComparison.OrdinalIgnoreCase) || str.Equals("0", StringComparison.Ordinal) || str.Equals("n", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		throw new InvalidOperationException("Unable to parse boolean from string \"" + str + "\".");
	}

	/// <summary>
	/// Parses a color from the attributes of the current node from the specified XmlReader.
	/// </summary>
	private static Color ParseColor(XmlReader reader)
	{
		string hex = reader.GetAttribute("hex");
		if (hex != null)
		{
			return Color.FromHex(hex);
		}
		string name = reader.GetAttribute("name");
		if (name != null)
		{
			return Color.NamedColors[name];
		}
		string rStr = reader.GetAttribute("r");
		string gStr = reader.GetAttribute("g");
		string bStr = reader.GetAttribute("b");
		string aStr = reader.GetAttribute("a");
		float r = ((rStr != null) ? (float.Parse(rStr, CultureInfo.InvariantCulture) / 255f) : 0f);
		float g = ((gStr != null) ? (float.Parse(gStr, CultureInfo.InvariantCulture) / 255f) : 0f);
		float b = ((bStr != null) ? (float.Parse(bStr, CultureInfo.InvariantCulture) / 255f) : 0f);
		float a = ((aStr != null) ? (float.Parse(aStr, CultureInfo.InvariantCulture) / 255f) : 1f);
		return new Color(r, g, b, a);
	}

	/// <summary>
	/// Toggles a FontStyle flag given the current attributes from the specified XmlReader.
	/// </summary>
	private static void ToggleFontStyle(ref FontStyle curStyle, FontStyle parameter, XmlReader reader)
	{
		string enableStr = reader.GetAttribute("enable");
		if (enableStr == null || ParseBool(enableStr))
		{
			curStyle |= parameter;
		}
		else
		{
			curStyle &= ~parameter;
		}
	}

	/// <summary>
	/// Returns the size of the specified lines of text.
	/// </summary>
	private static Vector2 MeasureTextSize(List<TextLine> lines)
	{
		int width = 0;
		int height = 0;
		foreach (TextLine line in lines)
		{
			width = Mathx.Max(width, line.LineWidth);
			height += line.LineHeight;
		}
		return new Vector2(width, height);
	}
}

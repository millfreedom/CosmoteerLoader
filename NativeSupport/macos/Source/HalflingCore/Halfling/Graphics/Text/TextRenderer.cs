using System;
using System.Collections.Generic;
using System.ComponentModel;
using Halfling.Geometry;

namespace Halfling.Graphics.Text;

/// <summary>
/// Renders formatted text to the screen.
/// </summary>
public class TextRenderer : IDisposable
{
	/// <summary>
	/// Stores information for a single draw call.
	/// </summary>
	private readonly struct DrawCall(IMaterial? mat, PerformanceMode perfMode)
	{
		public readonly IMaterial? Material = mat;

		public readonly GraphicsList<Quad> Quads = new GraphicsList<Quad>(App.Graphics, perfMode);
	}

	private readonly TextBuilder _builder;

	private readonly PerformanceMode _perfMode;

	private Rect _boundingRect;

	private Rect[]? _charPos;

	private bool _needCalc = true;

	private readonly List<DrawCall> _drawCalls = new List<DrawCall>();

	private bool _disposed;

	/// <summary>
	/// Gets or sets the text string to render.
	/// </summary>
	public string Text
	{
		get
		{
			return _builder.Text;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != Text)
			{
				_builder.Text = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the Text property will be parsed for XML format tags.
	/// The default is true.
	/// </summary>
	public bool XmlFormatting
	{
		get
		{
			return _builder.XmlFormatting;
		}
		set
		{
			if (value != XmlFormatting)
			{
				_builder.XmlFormatting = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the rect into which the text will be rendered.
	/// </summary>
	public IntRect Rect
	{
		get
		{
			return _builder.Rect;
		}
		set
		{
			if (value != Rect)
			{
				_builder.Rect = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the font that stores the font data.
	/// </summary>
	public Font Font
	{
		get
		{
			return _builder.Font;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != Font)
			{
				_builder.Font = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the depth of the text in the depth buffer.
	/// </summary>
	public float ZDepth
	{
		get
		{
			return _builder.ZDepth;
		}
		set
		{
			if (!value.Equals(ZDepth))
			{
				_builder.ZDepth = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the color of the text.
	/// </summary>
	public Color Color
	{
		get
		{
			return _builder.Color;
		}
		set
		{
			if (!value.Equals(_builder.Color))
			{
				_builder.Color = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the background color behind the text.
	/// </summary>
	public Color BackgroundColor
	{
		get
		{
			return _builder.BackgroundColor;
		}
		set
		{
			if (!value.Equals(_builder.BackgroundColor))
			{
				_builder.BackgroundColor = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the pixel size of the text font.
	/// </summary>
	public int FontSize
	{
		get
		{
			return _builder.FontSize;
		}
		set
		{
			if (value != FontSize)
			{
				_builder.FontSize = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the scale factor applied to the font size. Applies to both the FontSize property
	/// and any XML-specified font sizes.
	/// </summary>
	public float FontScale
	{
		get
		{
			return _builder.FontScale;
		}
		set
		{
			if (!value.Equals(FontScale))
			{
				_builder.FontScale = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the font style of the text.
	/// </summary>
	public FontStyle FontStyle
	{
		get
		{
			return _builder.FontStyle;
		}
		set
		{
			if (value != FontStyle)
			{
				_builder.FontStyle = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets how the text is aligned horizontally within Rect.
	/// </summary>
	public HAlignment HAlignment
	{
		get
		{
			return _builder.HAlignment;
		}
		set
		{
			if (value != HAlignment)
			{
				_builder.HAlignment = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets how the text is aligned vertically within Rect.
	/// </summary>
	public VAlignment VAlignment
	{
		get
		{
			return _builder.VAlignment;
		}
		set
		{
			if (value != VAlignment)
			{
				_builder.VAlignment = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets how text of different sizes within the same line are aligned within that line.
	/// </summary>
	public VAlignment InternalLineAlignment
	{
		get
		{
			return _builder.InternalLineAlignment;
		}
		set
		{
			if (value != InternalLineAlignment)
			{
				_builder.InternalLineAlignment = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets whether and how text that is too big to fit in its rect will be modified to fit.
	/// </summary>
	public OversizeMode OversizeMode
	{
		get
		{
			return _builder.OversizeMode;
		}
		set
		{
			if (value != OversizeMode)
			{
				_builder.OversizeMode = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the text to append when OversizeMode is set to Ellipses and the main text exceeds the maximum width.
	/// </summary>
	public string EllipsesText
	{
		get
		{
			return _builder.EllipsesText;
		}
		set
		{
			if (value != EllipsesText)
			{
				_builder.EllipsesText = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the maximum number of characters to render.
	/// The text will still be positioned and formatted as if all characters were rendered.
	/// </summary>
	public int MaxRenderedChars
	{
		get
		{
			return _builder.MaxRenderedChars;
		}
		set
		{
			if (value != MaxRenderedChars)
			{
				_builder.MaxRenderedChars = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets the optional CharacterMask used to change one character into another during rendering.
	/// This can be useful for implementing password fields. If null, then the character will be rendered as-is.
	/// </summary>
	public CharacterMask? CharacterMask
	{
		get
		{
			return _builder.CharacterMask;
		}
		set
		{
			if (value != _builder.CharacterMask)
			{
				_builder.CharacterMask = value;
				_needCalc = true;
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the text is clipped to the Rect rectangle.
	/// This property assumes that orthographic transforms are being used, either
	/// because the UseOrthographicTransforms property is true, or orthographic transforms
	/// are already the current state when Draw() is called.
	/// </summary>
	public bool Clip { get; set; }

	/// <summary>
	/// Gets or sets whether orthographic transforms are automatically set when rendering the text.
	/// </summary>
	public bool UseOrthographicTransforms { get; set; }

	/// <summary>
	/// Gets the actual rectangle bounding the drawn text.
	/// This may be smaller or larger than the specified Rect.
	/// </summary>
	public Rect BoundingRect
	{
		get
		{
			if (_needCalc)
			{
				CreateBuffers();
			}
			return _boundingRect;
		}
	}

	/// <summary>
	/// Gets the number of rendered characters, without considering MaxRenderedChars.
	/// </summary>
	public int RenderedCharCount
	{
		get
		{
			if (_needCalc)
			{
				CreateBuffers();
			}
			return _charPos.Length;
		}
	}

	/// <summary>
	/// Creates a new TextRenderer initialized with the specified text at the specified rect.
	/// </summary>
	/// <param name="perfMode">Specifies how modifications to this TextRenderer should be optimized. This cannot be Immutable or DynamicStreaming.</param>
	public TextRenderer(string text, IntRect rect, PerformanceMode perfMode)
	{
		if (!Enum.IsDefined(perfMode))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode, typeof(PerformanceMode));
		}
		if (perfMode == PerformanceMode.Immutable || perfMode == PerformanceMode.DynamicStreaming)
		{
			throw new ArgumentException("Performance mode cannot be Immutable or DynamicStreaming.", "perfMode");
		}
		_perfMode = perfMode;
		_builder = new TextBuilder(text, rect);
	}

	/// <summary>
	/// Creates a new TextRenderer initialized with the specified text at the specified location.
	/// </summary>
	/// <param name="perfMode">Specifies how modifications to this TextRenderer should be optimized. This cannot be Immutable or DynamicStreaming.</param>
	public TextRenderer(string text, IntVector2 loc, PerformanceMode perfMode)
	{
		if (!Enum.IsDefined(perfMode))
		{
			throw new InvalidEnumArgumentException("perfMode", (int)perfMode, typeof(PerformanceMode));
		}
		if (perfMode == PerformanceMode.Immutable || perfMode == PerformanceMode.DynamicStreaming)
		{
			throw new ArgumentException("Performance mode cannot be Immutable or DynamicStreaming.", "perfMode");
		}
		_perfMode = perfMode;
		_builder = new TextBuilder(text, loc);
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this TextRenderer.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this TextRenderer.
	/// </summary>
	protected void Dispose(bool disposing)
	{
		if (_disposed)
		{
			return;
		}
		if (disposing)
		{
			for (int i = 0; i < _drawCalls.Count; i++)
			{
				_drawCalls[i].Quads.Dispose();
			}
		}
		_disposed = true;
	}

	/// <summary>
	/// Draws the text to the screen.
	/// </summary>
	public void Draw(Color? colorFactor = null)
	{
		if (_needCalc)
		{
			CreateBuffers();
		}
		if (UseOrthographicTransforms)
		{
			App.Graphics.PushTransform();
			App.Graphics.Transform = Matrix.ProjectionOrthographic(App.Graphics);
		}
		if (Clip)
		{
			App.Graphics.PushClipperIntersect(Rect);
		}
		for (int i = 0; i < _drawCalls.Count; i++)
		{
			DrawCall dc = _drawCalls[i];
			App.Graphics.SetToMaterial(dc.Material);
			if (colorFactor.HasValue)
			{
				Color c = colorFactor.GetValueOrDefault();
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= c;
			}
			App.Graphics.Draw(dc.Quads);
		}
		if (UseOrthographicTransforms)
		{
			App.Graphics.PopTransform();
		}
		if (Clip)
		{
			App.Graphics.PopClipper();
		}
	}

	/// <summary>
	/// Returns the position of the character at the specified index.
	/// </summary>
	public Rect GetCharPosition(int index)
	{
		if (_needCalc)
		{
			CreateBuffers();
		}
		return _charPos[index];
	}

	/// <summary>
	/// Creates the buffers and fills them with quads.
	/// </summary>
	private void CreateBuffers()
	{
		for (int i = 0; i < _drawCalls.Count; i++)
		{
			_drawCalls[i].Quads.Dispose();
		}
		_drawCalls.Clear();
		_boundingRect = IntRect.Zero;
		List<TextBuilder.TextGeometry> geometry = new List<TextBuilder.TextGeometry>(_builder.BuildTextGeometry());
		List<Rect> charPositions = new List<Rect>();
		for (int j = 0; j < geometry.Count; j++)
		{
			TextBuilder.TextGeometry geo = geometry[j];
			if (geo.Pass == 0)
			{
				charPositions.Add(geo.Position);
			}
			_boundingRect = ((_boundingRect != Halfling.Geometry.Rect.Zero) ? Halfling.Geometry.Rect.BoundRects(in _boundingRect, (Rect)geo.Position) : ((Rect)geo.Position));
			if (!geo.Quad.HasValue)
			{
				continue;
			}
			DrawCall dc;
			if (_drawCalls.Count != 0)
			{
				List<DrawCall> drawCalls = _drawCalls;
				DrawCall drawCall = (dc = drawCalls[drawCalls.Count - 1]);
				if (drawCall.Material == geo.Material)
				{
					goto IL_012a;
				}
			}
			List<DrawCall> drawCalls2 = _drawCalls;
			dc = new DrawCall(geo.Material, _perfMode);
			drawCalls2.Add(dc);
			goto IL_012a;
			IL_012a:
			dc.Quads.Add(geo.Quad.Value);
		}
		_charPos = charPositions.ToArray();
		_needCalc = false;
	}
}

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Graphics.Text;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Values;
using Halfling.ObjectText;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// A widget component that renders formatted text to the screen.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTextRenderer : WidgetComponent, IDesiredSizeProvider, IModifiableTextProvider, ITextProvider, IContentsBoundsProvider, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// Stores information for a single draw call.
	/// </summary>
	private readonly struct DrawCall(IMaterial? mat, QuadListNode node)
	{
		public readonly IMaterial? Material = mat;

		public readonly QuadListNode Node = node;
	}

	private readonly TextBuilder _textBuilder = new TextBuilder("", IntRect.Zero);

	private bool _needsRefresh;

	private bool _widgetRenderingActive;

	private readonly List<Rect> _charRects = new List<Rect>();

	private Rect _bounds;

	private int _renderedCharCount;

	private bool _needsRefreshDesiredSize = true;

	private bool _needsRefreshContentsBounds = true;

	private Vector2 _desiredSize;

	private Rect _contentsBounds;

	private IRectProvider p_rectProvider;

	private ITextProvider? p_textProvider;

	private EventHandler<EventArgs>? e_desiredScreenWidthPotentiallyChanged;

	private EventHandler<EventArgs>? e_desiredScreenHeightPotentiallyChanged;

	private EventHandler<EventArgs>? e_contentsBoundsPotentiallyChanged;

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rectangle on which the text will be rendered.
	/// </summary>
	public IRectProvider RectProvider
	{
		get
		{
			return p_rectProvider;
		}
		[MemberNotNull("p_rectProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value == p_rectProvider)
			{
				return;
			}
			Rect? oldRect = null;
			if (p_rectProvider != null && IsRenderingActive())
			{
				WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrOffsetOrUIScaleChanged);
				oldRect = p_rectProvider.ScreenRect;
			}
			p_rectProvider = value;
			if (IsRenderingActive())
			{
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrOffsetOrUIScaleChanged);
				Rect newRect = p_rectProvider.ScreenRect;
				if (!Extensions.Equals(oldRect, newRect))
				{
					OnScreenRectOrOffsetOrUIScaleChanged(null, null);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the object that provides a pixel amount by which to offset the text.
	/// The clipping/visibility region will not be moved. If no offset provider is specified, then the offset is assumed to be Vector2.Zero.
	/// </summary>
	public IValueProvider<Vector2>? OffsetProvider
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			Vector2? oldOffset = null;
			if (field != null && IsRenderingActive())
			{
				WeakEventHandler.Unsubscribe<IValueProvider<Vector2>, ValueChangedEventArgs<Vector2>>(field, "ValueChanged", OnScreenRectOrOffsetOrUIScaleChanged);
				oldOffset = field.Value;
			}
			field = value;
			if (field != null && IsRenderingActive())
			{
				WeakEventHandler.Subscribe<IValueProvider<Vector2>, ValueChangedEventArgs<Vector2>>(field, "ValueChanged", OnScreenRectOrOffsetOrUIScaleChanged);
				Vector2 newOffset = field.Value;
				if (!Extensions.Equals(oldOffset, newOffset))
				{
					OnScreenRectOrOffsetOrUIScaleChanged(null, null);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the text to be rendered. If the XmlFormatting property
	/// is true, then the text will be parsed for XML format tags.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string Text
	{
		get
		{
			return _textBuilder.Text;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != _textBuilder.Text)
			{
				string oldValue = _textBuilder.Text;
				_textBuilder.Text = value;
				SetNeedsRefresh();
				InvalidateDesiredSizesAndContentsBounds();
				TextChanged?.Invoke(this, new ValueChangedEventArgs<string>(oldValue, Text));
			}
		}
	}

	/// <summary>
	/// Gets or sets an ITextProvider object that, if not null, will keep this WidgetTextRenderer's Text property updated to match the ITextProvider.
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
	/// Gets or sets whether the Text property will be parsed for XML format tags.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool XmlFormatting
	{
		get
		{
			return _textBuilder.XmlFormatting;
		}
		set
		{
			if (value != _textBuilder.XmlFormatting)
			{
				_textBuilder.XmlFormatting = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets the font used to render the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Font Font
	{
		get
		{
			return _textBuilder.Font;
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != _textBuilder.Font)
			{
				_textBuilder.Font = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets the color of the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color Color
	{
		get
		{
			return _textBuilder.Color;
		}
		set
		{
			if (!value.Equals(_textBuilder.Color))
			{
				_textBuilder.Color = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the color of the background behind the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Color BackgroundColor
	{
		get
		{
			return _textBuilder.BackgroundColor;
		}
		set
		{
			if (!value.Equals(_textBuilder.BackgroundColor))
			{
				_textBuilder.BackgroundColor = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the shader used to render the text, or null to use the default shader.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Shader? Shader
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ExcludeSerializers = new Type[] { typeof(ObjectTextSerializer) })]
	public ShaderConstantCollection? ShaderConstants
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the pixel size of the text font.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public int FontSize
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_textBuilder.FontSize = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	} = 16;

	/// <summary>
	/// Gets or sets the font style of the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public FontStyle FontStyle
	{
		get
		{
			return _textBuilder.FontStyle;
		}
		set
		{
			if (value != _textBuilder.FontStyle)
			{
				_textBuilder.FontStyle = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets how the text is aligned horizontally within its Rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public HAlignment HAlignment
	{
		get
		{
			return _textBuilder.HAlignment;
		}
		set
		{
			if (value != _textBuilder.HAlignment)
			{
				_textBuilder.HAlignment = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets how the text is aligned vertically within its Rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public VAlignment VAlignment
	{
		get
		{
			return _textBuilder.VAlignment;
		}
		set
		{
			if (value != _textBuilder.VAlignment)
			{
				_textBuilder.VAlignment = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets how text of different sizes within the same line are aligned within that line.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public VAlignment InternalLineAlignment
	{
		get
		{
			return _textBuilder.InternalLineAlignment;
		}
		set
		{
			if (value != _textBuilder.InternalLineAlignment)
			{
				_textBuilder.InternalLineAlignment = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether and how text that is too big to fit in its rect will be modified to fit.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public OversizeMode OversizeMode
	{
		get
		{
			return _textBuilder.OversizeMode;
		}
		set
		{
			if (value != _textBuilder.OversizeMode)
			{
				_textBuilder.OversizeMode = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets the text to append when OversizeMode is set to Ellipses and the main text exceeds the maximum width.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public string EllipsesText
	{
		get
		{
			return _textBuilder.EllipsesText;
		}
		set
		{
			if (!(value != _textBuilder.EllipsesText))
			{
				return;
			}
			_textBuilder.EllipsesText = value;
			if (OversizeMode == OversizeMode.Ellipses)
			{
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets the maximum number of characters to render.
	/// The text will still be positioned and formatted as if all characters were rendered.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public int MaxRenderedChars
	{
		get
		{
			return _textBuilder.MaxRenderedChars;
		}
		set
		{
			if (value != _textBuilder.MaxRenderedChars)
			{
				_textBuilder.MaxRenderedChars = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the optional CharacterMask used to change one character into another during rendering.
	/// This can be useful for implementing password fields. If null, then the character will be rendered as-is.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public CharacterMask? CharacterMask
	{
		get
		{
			return _textBuilder.CharacterMask;
		}
		set
		{
			if (value != _textBuilder.CharacterMask)
			{
				_textBuilder.CharacterMask = value;
				if (_textBuilder.Text.Length > 0)
				{
					SetNeedsRefresh();
				}
				InvalidateDesiredSizesAndContentsBounds();
			}
		}
	}

	/// <summary>
	/// Gets or sets the empty space padding around the text.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders Padding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				if (IsRenderingActive())
				{
					OnScreenRectOrOffsetOrUIScaleChanged(null, null);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the text is clipped to the rect provided by RectProvider.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool Clip
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field)
				{
					_renderNode.Clipper = RectProvider.ScreenRect;
				}
				else
				{
					_renderNode.Clipper = null;
				}
			}
		}
	}

	/// <summary>
	/// Gets the screen-relative bounds around the text.
	/// </summary>
	public Rect Bounds
	{
		get
		{
			if (!IsRenderingActive())
			{
				throw new InvalidOperationException("Cannot retrieve the bounds of a WidgetTextRenderer that is not active.");
			}
			OnRefresh(_charRects.Count == 0);
			return _bounds;
		}
	}

	/// <summary>
	/// Gets the number of rendered characters, without considering MaxRenderedChars.
	/// </summary>
	public int RenderedCharCount
	{
		get
		{
			if (!IsRenderingActive())
			{
				throw new InvalidOperationException("Cannot retrieve the bounds of a WidgetTextRenderer that is not active.");
			}
			OnRefresh(_charRects.Count == 0);
			return _renderedCharCount;
		}
	}

	/// <summary>
	/// Gets the desired screen-relative width of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenWidth
	{
		get
		{
			RefreshDesiredSizes();
			return _desiredSize.X;
		}
	}

	/// <summary>
	/// Gets the desired screen-relative height of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenHeight
	{
		get
		{
			RefreshDesiredSizes();
			return _desiredSize.Y;
		}
	}

	/// <summary>
	/// Gets the container-relative bounds around the contents of the widget.
	/// </summary>
	Rect IContentsBoundsProvider.ContentsBounds
	{
		get
		{
			RefreshContentsBounds();
			return _contentsBounds;
		}
	}

	/// <summary>
	/// Invoked when the text has been changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<string>>? TextChanged;

	/// <summary>
	/// Invoked when the text's rendering geometry has changed.
	/// </summary>
	public event EventHandler<EventArgs>? TextGeometryChanged;

	/// <summary>
	/// Invoked when the bounds around the text have changed.
	/// </summary>
	public event EventHandler<RectEventArgs>? BoundsChanged;

	/// <summary>
	/// Invoked when the DesiredScreenWidth property is changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenWidthPotentiallyChanged
	{
		add
		{
			e_desiredScreenWidthPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_desiredScreenWidthPotentiallyChanged, value);
		}
		remove
		{
			e_desiredScreenWidthPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_desiredScreenWidthPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenHeight property is changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenHeightPotentiallyChanged
	{
		add
		{
			e_desiredScreenHeightPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_desiredScreenHeightPotentiallyChanged, value);
		}
		remove
		{
			e_desiredScreenHeightPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_desiredScreenHeightPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Invoked when the ContentsBounds property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs> IContentsBoundsProvider.ContentsBoundsPotentiallyChanged
	{
		add
		{
			e_contentsBoundsPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Combine(e_contentsBoundsPotentiallyChanged, value);
		}
		remove
		{
			e_contentsBoundsPotentiallyChanged = (EventHandler<EventArgs>)Delegate.Remove(e_contentsBoundsPotentiallyChanged, value);
		}
	}

	/// <summary>
	/// Creates a new WidgetTextRenderer that renders text into the rect provided by the specified IRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle on which the text will be rendered.</param>
	public WidgetTextRenderer(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		RectProvider = rectProvider;
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
	}

	/// <summary>
	/// Copies settings from the specified WidgetTextRenderer.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetTextRenderer other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		Text = other.Text;
		TextProvider = other.TextProvider;
		XmlFormatting = other.XmlFormatting;
		Font = other.Font;
		Color = other.Color;
		BackgroundColor = other.BackgroundColor;
		Shader = other.Shader;
		FontSize = other.FontSize;
		FontStyle = other.FontStyle;
		HAlignment = other.HAlignment;
		VAlignment = other.VAlignment;
		InternalLineAlignment = other.InternalLineAlignment;
		OversizeMode = other.OversizeMode;
		EllipsesText = other.EllipsesText;
		MaxRenderedChars = other.MaxRenderedChars;
		CharacterMask = other.CharacterMask;
		Padding = other.Padding;
		Clip = other.Clip;
	}

	/// <summary>
	/// Returns the rectangle of the character in the Text property at the specified index.
	/// </summary>
	public Rect GetCharRect(int index)
	{
		if (XmlFormatting)
		{
			throw new InvalidOperationException("Cannot get a character rect when XmlFormatting is true.");
		}
		if (!IsRenderingActive())
		{
			throw new InvalidOperationException("Cannot retrieve a character rect when the WidgetTextRenderer that is not active.");
		}
		if (OversizeMode == OversizeMode.Ellipses)
		{
			throw new InvalidOperationException("Cannot retrieve a character rect when the WidgetTextRenderer's OversizeMode is Ellipses.");
		}
		OnRefresh(_charRects.Count == 0);
		return _charRects[index];
	}

	/// <summary>
	/// Returns the location of the text entry/selection caret given the specified cursor location,
	/// or null if the string is empty.
	/// </summary>
	public CaretLocation? GetBestCaretLocation(Vector2 cursorLoc)
	{
		if (XmlFormatting)
		{
			throw new InvalidOperationException("Cannot get a caret location when XmlFormatting is true.");
		}
		if (!IsRenderingActive())
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer that is not active.");
		}
		if (OversizeMode == OversizeMode.Ellipses)
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer's OversizeMode is Ellipses.");
		}
		OnRefresh(_charRects.Count == 0);
		float bestYDist = float.MaxValue;
		float bestXDist = float.MaxValue;
		CaretLocation? bestCaret = null;
		for (int i = 0; i < _charRects.Count; i++)
		{
			Rect rect = _charRects[i];
			float yDist = GetYDist(rect, cursorLoc);
			float xDist = Mathx.Abs(rect.Left - cursorLoc.X);
			if (yDist < bestYDist || (yDist.Equals(bestYDist) && xDist < bestXDist))
			{
				bestYDist = yDist;
				bestXDist = xDist;
				bestCaret = new CaretLocation(i, CaretLocation.CharSide.Left);
			}
			float xDist2 = Mathx.Abs(rect.Right - cursorLoc.X);
			if (yDist < bestYDist || (yDist.Equals(bestYDist) && xDist2 < bestXDist))
			{
				bestYDist = yDist;
				bestXDist = xDist2;
				bestCaret = new CaretLocation(i, CaretLocation.CharSide.Right);
			}
		}
		return bestCaret;
	}

	/// <summary>
	/// Returns the closest-possible text entry/selection caret that lies above the specified caret location.
	/// </summary>
	public CaretLocation? GetBestCaretLocationAbove(CaretLocation caretLoc)
	{
		if (XmlFormatting)
		{
			throw new InvalidOperationException("Cannot get a caret location when XmlFormatting is true.");
		}
		if (!IsRenderingActive())
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer that is not active.");
		}
		if (OversizeMode == OversizeMode.Ellipses)
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer's OversizeMode is Ellipses.");
		}
		OnRefresh(_charRects.Count == 0);
		Rect curRect = GetCaretRect(caretLoc);
		float bestYDist = float.MaxValue;
		float bestXDist = float.MaxValue;
		CaretLocation? bestCaret = null;
		for (int i = 0; i < _charRects.Count; i++)
		{
			Rect rect = _charRects[i];
			float yDist = curRect.Top - rect.Bottom;
			if (!(yDist < 0f))
			{
				float xDist = Mathx.Abs(rect.Left - curRect.X);
				if (yDist < bestYDist || (yDist.Equals(bestYDist) && xDist < bestXDist))
				{
					bestYDist = yDist;
					bestXDist = xDist;
					bestCaret = new CaretLocation(i, CaretLocation.CharSide.Left);
				}
				float xDist2 = Mathx.Abs(rect.Right - curRect.X);
				if (yDist < bestYDist || (yDist.Equals(bestYDist) && xDist2 < bestXDist))
				{
					bestYDist = yDist;
					bestXDist = xDist2;
					bestCaret = new CaretLocation(i, CaretLocation.CharSide.Right);
				}
			}
		}
		return bestCaret;
	}

	/// <summary>
	/// Returns the closest-possible text entry/selection caret that lies below the specified caret location.
	/// </summary>
	public CaretLocation? GetBestCaretLocationBelow(CaretLocation caretLoc)
	{
		if (XmlFormatting)
		{
			throw new InvalidOperationException("Cannot get a caret location when XmlFormatting is true.");
		}
		if (!IsRenderingActive())
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer that is not active.");
		}
		if (OversizeMode == OversizeMode.Ellipses)
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer's OversizeMode is Ellipses.");
		}
		OnRefresh(_charRects.Count == 0);
		Rect curRect = GetCaretRect(caretLoc);
		float bestYDist = float.MaxValue;
		float bestXDist = float.MaxValue;
		CaretLocation? bestCaret = null;
		for (int i = 0; i < _charRects.Count; i++)
		{
			Rect rect = _charRects[i];
			float yDist = rect.Top - curRect.Bottom;
			if (!(yDist < 0f))
			{
				float xDist = Mathx.Abs(rect.Left - curRect.X);
				if (yDist < bestYDist || (yDist.Equals(bestYDist) && xDist < bestXDist))
				{
					bestYDist = yDist;
					bestXDist = xDist;
					bestCaret = new CaretLocation(i, CaretLocation.CharSide.Left);
				}
				float xDist2 = Mathx.Abs(rect.Right - curRect.X);
				if (yDist < bestYDist || (yDist.Equals(bestYDist) && xDist2 < bestXDist))
				{
					bestYDist = yDist;
					bestXDist = xDist2;
					bestCaret = new CaretLocation(i, CaretLocation.CharSide.Right);
				}
			}
		}
		return bestCaret;
	}

	/// <summary>
	/// Returns a rect with 0 width indicating where to draw a caret that is at the specified index.
	/// </summary>
	public Rect GetCaretRect(CaretLocation caretLoc)
	{
		if (XmlFormatting)
		{
			throw new InvalidOperationException("Cannot get a caret rect when XmlFormatting is true.");
		}
		if (!IsRenderingActive())
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer that is not active.");
		}
		if (OversizeMode == OversizeMode.Ellipses)
		{
			throw new InvalidOperationException("Cannot retrieve a caret location when the WidgetTextRenderer's OversizeMode is Ellipses.");
		}
		Rect r = GetCharRect(caretLoc.Index);
		switch (caretLoc.Side)
		{
		case CaretLocation.CharSide.Left:
			r.Width = 0f;
			break;
		case CaretLocation.CharSide.Right:
			r.Left = r.Right;
			break;
		default:
			throw new NotSupportedException($"Unknown CharSide '{caretLoc.Side}'.");
		}
		return r;
	}

	/// <summary>
	/// Writes this object to the specified destination object.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode dest, ProgressTracker? progressTracker, MemberInfo? member)
	{
		s.ReflectiveWrite(dest, this, progressTracker, member);
		if (Shader == null || ShaderConstants == null)
		{
			return;
		}
		foreach (var (tuple2, obj2) in ShaderConstants)
		{
			ShaderConstantID id = tuple2.Item1;
			ShaderConstantType type = tuple2.Item2;
			object value = obj2;
			if (Shader.DefinesConstant(id, type))
			{
				s.WriteToPath(dest, id.GetConstantName(type), value);
			}
		}
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		s.ReflectiveRead(source, this, forceNoOption: false, progressTracker);
		if (Shader == null)
		{
			return;
		}
		foreach (ShaderConstant sc in Shader.Constants)
		{
			if (s.TryReadFromPath(source, sc.Name, sc.SystemType, out object value))
			{
				if (ShaderConstants == null)
				{
					ShaderConstantCollection shaderConstantCollection = (ShaderConstants = new ShaderConstantCollection());
				}
				ShaderConstants.Add(sc.ID, sc.Type, value);
			}
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		widget.RenderingActivated += OnWidgetRenderingActivated;
		widget.RenderingDeactivated += OnWidgetRenderingDeactivated;
		if (widget.IsRenderingActive)
		{
			OnWidgetRenderingActivated(null, null);
		}
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(Widget widget)
	{
		widget.RenderingActivated -= OnWidgetRenderingActivated;
		widget.RenderingDeactivated -= OnWidgetRenderingDeactivated;
		if (widget.IsRenderingActive)
		{
			OnWidgetRenderingDeactivated(null, null);
		}
	}

	/// <summary>
	/// Called when the attached widget's rendering is activated.
	/// </summary>
	private void OnWidgetRenderingActivated(object? sender, EventArgs? e)
	{
		if (!_widgetRenderingActive)
		{
			_widgetRenderingActive = true;
			if (SelfActive)
			{
				OnRenderingActivated();
			}
		}
	}

	/// <summary>
	/// Called when the attached widget's rendering is deactivated.
	/// </summary>
	private void OnWidgetRenderingDeactivated(object? sender, EventArgs? e)
	{
		if (_widgetRenderingActive)
		{
			_widgetRenderingActive = false;
			if (SelfActive)
			{
				OnRenderingDeactivated();
			}
		}
	}

	/// <summary>
	/// Called when this component becomes self-active.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		if (_widgetRenderingActive)
		{
			OnRenderingActivated();
		}
	}

	/// <summary>
	/// Called when this component becomes self-inactive.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		if (_widgetRenderingActive)
		{
			OnRenderingDeactivated();
		}
	}

	/// <summary>
	/// Called when this text renderer's rendering becomes active.
	/// </summary>
	private void OnRenderingActivated()
	{
		WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrOffsetOrUIScaleChanged);
		if (OffsetProvider != null)
		{
			WeakEventHandler.Subscribe<IValueProvider<Vector2>, ValueChangedEventArgs<Vector2>>(OffsetProvider, "ValueChanged", OnScreenRectOrOffsetOrUIScaleChanged);
		}
		OnScreenRectOrOffsetOrUIScaleChanged(null, null);
	}

	/// <summary>
	/// Called when this text renderer's rendering becomes inactive.
	/// </summary>
	private void OnRenderingDeactivated()
	{
		if (OffsetProvider != null)
		{
			WeakEventHandler.Unsubscribe<IValueProvider<Vector2>, ValueChangedEventArgs<Vector2>>(OffsetProvider, "ValueChanged", OnScreenRectOrOffsetOrUIScaleChanged);
		}
		WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrOffsetOrUIScaleChanged);
	}

	/// <summary>
	/// Called when the UI scale of the gui has changed.
	/// </summary>
	protected internal override void OnUIScaleChanged(float newScale)
	{
		if (IsRenderingActive())
		{
			OnScreenRectOrOffsetOrUIScaleChanged(null, null);
		}
	}

	/// <summary>
	/// Returns the Y distance between the specified rect and location.
	/// </summary>
	private static float GetYDist(Rect rect, Vector2 loc)
	{
		if (loc.Y < rect.Top)
		{
			return rect.Top - loc.Y;
		}
		if (loc.Y > rect.Bottom)
		{
			return loc.Y - rect.Bottom;
		}
		return 0f;
	}

	/// <summary>
	/// Called when the parent's screen rect is changed.
	/// </summary>
	private void OnScreenRectOrOffsetOrUIScaleChanged(object? sender, EventArgs? e)
	{
		Rect r = RectProvider.ScreenRect;
		if (Clip)
		{
			_renderNode.Clipper = (IntRect)r;
		}
		r = Padding.ShrinkRect(r);
		if (OffsetProvider != null)
		{
			r.Location += OffsetProvider.Value;
		}
		Rect floatPixelRect = Root.TransformToPixels(r);
		IntRect pixelRect = new IntRect((int)Mathx.Round(floatPixelRect.X), (int)Mathx.Round(floatPixelRect.Y), (int)Mathx.Round(floatPixelRect.Width), (int)Mathx.Round(floatPixelRect.Height));
		if (pixelRect != _textBuilder.Rect || !Root.UIScale.Equals(_textBuilder.FontScale))
		{
			bool sizeChanged = pixelRect.Size != _textBuilder.Rect.Size;
			_textBuilder.Rect = pixelRect;
			_textBuilder.FontScale = Root.UIScale;
			SetNeedsRefresh();
			InvalidateDesiredSizesAndContentsBounds(sizeChanged);
		}
	}

	/// <summary>
	/// Causes the render list to be refreshed before the next gui draw.
	/// </summary>
	private void SetNeedsRefresh()
	{
		if (!_needsRefresh)
		{
			_needsRefresh = true;
			AddOneTimePreGuiDrawCallback(() =>
			{
				OnRefresh(force: false);
			}, onlyWhenActive: true, 600);
		}
	}

	/// <summary>
	/// Invalidates the last-computed desired sizes and contents bounds, and fires the appropriate events.
	/// </summary>
	private void InvalidateDesiredSizesAndContentsBounds(bool sizeChanged = true)
	{
		_needsRefreshContentsBounds = true;
		if (sizeChanged)
		{
			_needsRefreshDesiredSize = true;
			e_desiredScreenWidthPotentiallyChanged?.Invoke(this, EventArgs.Empty);
			e_desiredScreenHeightPotentiallyChanged?.Invoke(this, EventArgs.Empty);
		}
		e_contentsBoundsPotentiallyChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Should be called before retrieving the desired width or height in order to make sure that the values are up to date.
	/// </summary>
	private void RefreshDesiredSizes()
	{
		if (!_needsRefreshDesiredSize)
		{
			return;
		}
		if (!IsActive)
		{
			_desiredSize = Vector2.Zero;
			return;
		}
		IntRect oldPixelRect = _textBuilder.Rect;
		if (Widget.AutoSize.AutoWidthMode != AutoSizeMode.Disable)
		{
			IntRect r = oldPixelRect;
			r.Width = (int)Mathx.Round(Root.TransformToPixels(Widget.AutoSize.MaxScreenWidth - Padding.Left - Padding.Right));
			_textBuilder.Rect = r;
		}
		Rect bounds = Rect.Zero;
		foreach (TextBuilder.TextGeometry item in _textBuilder.BuildTextGeometry())
		{
			TextBuilder.TextGeometry geo = item;
			bounds = ((!(bounds == Rect.Zero)) ? Rect.BoundRects(in bounds, (Rect)geo.Position) : ((Rect)geo.Position));
		}
		bounds = Root.TransformToUI(bounds);
		_textBuilder.Rect = oldPixelRect;
		_desiredSize.X = bounds.Width + Padding.Left + Padding.Right;
		_desiredSize.Y = bounds.Height + Padding.Top + Padding.Bottom;
		_needsRefreshDesiredSize = false;
	}

	/// <summary>
	/// Should be called before retrieving the contents bounds in order to make sure that the values are up to date.
	/// </summary>
	private void RefreshContentsBounds()
	{
		if (!_needsRefreshContentsBounds)
		{
			return;
		}
		if (!IsRenderingActive())
		{
			_contentsBounds = Rect.Zero;
			return;
		}
		IntRect oldPixelRect = _textBuilder.Rect;
		IntRect tempPixelRect = oldPixelRect;
		tempPixelRect.X = 0;
		tempPixelRect.Y = 0;
		_textBuilder.Rect = tempPixelRect;
		Rect bounds = Rect.Zero;
		foreach (TextBuilder.TextGeometry item in _textBuilder.BuildTextGeometry())
		{
			TextBuilder.TextGeometry geo = item;
			bounds = ((!(bounds == Rect.Zero)) ? Rect.BoundRects(in bounds, (Rect)geo.Position) : ((Rect)geo.Position));
		}
		bounds = Root.TransformToUI(bounds);
		_textBuilder.Rect = oldPixelRect;
		if (bounds != Rect.Zero)
		{
			bounds.Width += Padding.Left + Padding.Right;
			bounds.Height += Padding.Top + Padding.Bottom;
		}
		_contentsBounds = bounds;
		_needsRefreshContentsBounds = false;
	}

	/// <summary>
	/// Regenerates the render list based on the current text and settings.
	/// </summary>
	private void OnRefresh(bool force)
	{
		if (!force && !_needsRefresh)
		{
			return;
		}
		_renderNode.Clear();
		_charRects.Clear();
		_renderedCharCount = 0;
		Rect oldBounds = _bounds;
		_bounds = Rect.Zero;
		using TempList<DrawCall> drawCalls = TempList<DrawCall>.Alloc();
		foreach (TextBuilder.TextGeometry item in _textBuilder.BuildTextGeometry())
		{
			TextBuilder.TextGeometry geo = item;
			if (geo.Quad.HasValue)
			{
				Quad quad = Root.TransformToUI(geo.Quad.Value);
				AddQuadWithMaterial(quad, geo.Material, drawCalls, _renderNode);
			}
			if (geo.Pass == 0)
			{
				Rect pos = Root.TransformToUI(geo.Position);
				if (!XmlFormatting)
				{
					_charRects.Add(pos);
				}
				if (_bounds == Rect.Zero)
				{
					_bounds = pos;
				}
				else
				{
					_bounds = Rect.BoundRects(in _bounds, in pos);
				}
				_renderedCharCount++;
			}
		}
		_ = XmlFormatting;
		_needsRefresh = false;
		TextGeometryChanged?.Invoke(this, EventArgs.Empty);
		if (!oldBounds.Equals(in _bounds))
		{
			BoundsChanged?.Invoke(this, new RectEventArgs(_bounds, oldBounds));
		}
	}

	/// <summary>
	/// Adds a specified quad with the specified material to an existing or new QuadListNode.
	/// </summary>
	private void AddQuadWithMaterial(Quad quad, IMaterial? material, List<DrawCall> drawCalls, InternalNode renderNode)
	{
		DrawCall dc;
		if (drawCalls.Count != 0)
		{
			DrawCall drawCall = (dc = drawCalls[drawCalls.Count - 1]);
			if (drawCall.Material == material)
			{
				goto IL_0057;
			}
		}
		QuadListNode qln = new QuadListNode(material);
		qln.Shader = Shader;
		qln.ShaderConstants = ShaderConstants;
		renderNode.Add(qln);
		dc = new DrawCall(material, qln);
		drawCalls.Add(dc);
		goto IL_0057;
		IL_0057:
		dc.Node.Add(quad);
	}

	/// <summary>
	/// Called when the text of the TextProvider property has changed.
	/// </summary>
	private void OnProvidedTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		Text = e.NewValue;
	}

	/// <summary>
	/// Returns whether this text renderer is currently rendering.
	/// </summary>
	private bool IsRenderingActive()
	{
		if (SelfActive)
		{
			return _widgetRenderingActive;
		}
		return false;
	}
}

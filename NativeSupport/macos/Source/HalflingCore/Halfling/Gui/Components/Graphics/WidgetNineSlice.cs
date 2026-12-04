using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// A widget component that renders a nine-sliced sprite to the screen.
/// </summary>
/// <remarks>
/// Provides an "inner" rect which indicates the center area not occupied by the nine-slice borders.
/// Provides a desired size which is the sum of the thickness of its borders.
/// </remarks>
[ReflectiveSerialization(Explicit = true)]
public class WidgetNineSlice : WidgetComponent, IRectProvider, IDesiredSizeProvider
{
	private readonly SimpleRectProvider _tlRect;

	private readonly SimpleRectProvider _topRect;

	private readonly SimpleRectProvider _trRect;

	private readonly SimpleRectProvider _leftRect;

	private readonly SimpleRectProvider _centerRect;

	private readonly SimpleRectProvider _rightRect;

	private readonly SimpleRectProvider _blRect;

	private readonly SimpleRectProvider _bottomRect;

	private readonly SimpleRectProvider _brRect;

	private NineSliceFlags _inRenderList;

	private bool _needsRefresh;

	private Rect _outerRect;

	private readonly SimpleMaxRectProvider _innerRectProvider;

	private readonly SimpleDesiredSizeProvider _desiredSizeProvider;

	private readonly SimpleMaxRectProvider _providedRectProvider;

	private IRectProvider p_rectProvider;

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rectangle on which the nine-sliced sprite will be rendered.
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
			if (value != p_rectProvider)
			{
				Rect? oldRect = null;
				if (p_rectProvider != null)
				{
					WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnScreenRectChanged);
					WeakEventHandler.Unsubscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnMaxScreenSizeChanged);
					oldRect = p_rectProvider.ScreenRect;
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnScreenRectChanged);
				WeakEventHandler.Subscribe<IRectProvider, EventArgs>(p_rectProvider, "MaxScreenSizeChanged", OnMaxScreenSizeChanged);
				Rect newRect = p_rectProvider.ScreenRect;
				if (!Extensions.Equals(oldRect, newRect))
				{
					OnScreenRectChanged(p_rectProvider, new RectEventArgs(newRect, oldRect));
				}
			}
		}
	}

	/// <summary>
	/// Gets the top-left corner sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite TopLeftSprite { get; }

	/// <summary>
	/// Gets the top edge sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite TopSprite { get; }

	/// <summary>
	/// Gets the top-right corner sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite TopRightSprite { get; }

	/// <summary>
	/// Gets the left edge sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite LeftSprite { get; }

	/// <summary>
	/// Gets the center sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite CenterSprite { get; }

	/// <summary>
	/// Gets the right edge sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite RightSprite { get; }

	/// <summary>
	/// Gets the bottom-left corner sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite BottomLeftSprite { get; }

	/// <summary>
	/// Gets the bottom edge sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite BottomSprite { get; }

	/// <summary>
	/// Gets the bottom-right corner sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	public GuiSprite BottomRightSprite { get; }

	/// <summary>
	/// Gets or sets the sizes of each of the border tiles of this nine-slice.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders Borders
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				RefreshDesiredSize();
				RefreshInnerAndOuterRects();
				SetNeedsRefresh();
			}
		}
	} = new Borders(1f, 1f, 1f, 1f);

	/// <summary>
	/// Gets or sets the amount which this nine-slice "bleeds" past the edges of the provided rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders Bleed
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				RefreshDesiredSize();
				RefreshInnerAndOuterRects();
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the amount of padding to add to the rectangle provided by this WidgetNineSlice.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Borders ProvidedRectPadding
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				RefreshDesiredSize();
				RefreshProvidedRect();
			}
		}
	}

	/// <summary>
	/// Gets or sets bitwise-combinable flags that specify which sprites of this nine-slice are rendered.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public NineSliceFlags Flags
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				RefreshDesiredSize();
				RefreshInnerAndOuterRects();
				SetNeedsRefresh();
			}
		}
	} = NineSliceFlags.All;

	/// <summary>
	/// Gets the screen-relative rectangle that indicates the area not occupied by the borders of this nine-slice.
	/// </summary>
	public Rect InnerScreenRect => _innerRectProvider.ScreenRect;

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	Rect IRectProvider.ScreenRect => _providedRectProvider.ScreenRect;

	Vector2 IRectProvider.MaxScreenSize => _providedRectProvider.MaxScreenSize;

	/// <summary>
	/// Gets the desired screen-relative width of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenWidth => _desiredSizeProvider.DesiredScreenWidth;

	/// <summary>
	/// Gets the desired screen-relative height of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenHeight => _desiredSizeProvider.DesiredScreenHeight;

	/// <summary>
	/// Invoked when the InnerScreenRect property has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> InnerScreenRectChanged
	{
		add
		{
			_innerRectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_innerRectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the InnerScreenRect property's location has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> InnerScreenLocationChanged
	{
		add
		{
			_innerRectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_innerRectProvider.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the InnerScreenRect property's size has changed.
	/// </summary>
	public event EventHandler<RectEventArgs> InnerScreenRectSizeChanged
	{
		add
		{
			_innerRectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_innerRectProvider.ScreenRectSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the maximum allowed size of the <see cref="P:Halfling.Gui.Components.Graphics.WidgetNineSlice.InnerScreenRect" /> has changed.
	/// </summary>
	public event EventHandler<EventArgs> InnerMaxScreenSizeChanged
	{
		add
		{
			_innerRectProvider.MaxScreenSizeChanged += value;
		}
		remove
		{
			_innerRectProvider.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectChanged
	{
		add
		{
			_providedRectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_providedRectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectLocationChanged
	{
		add
		{
			_providedRectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_providedRectProvider.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectSizeChanged
	{
		add
		{
			_providedRectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_providedRectProvider.ScreenRectSizeChanged -= value;
		}
	}

	event EventHandler<EventArgs> IRectProvider.MaxScreenSizeChanged
	{
		add
		{
			_providedRectProvider.MaxScreenSizeChanged += value;
		}
		remove
		{
			_providedRectProvider.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenWidthPotentiallyChanged
	{
		add
		{
			_desiredSizeProvider.DesiredScreenWidthPotentiallyChanged += value;
		}
		remove
		{
			_desiredSizeProvider.DesiredScreenWidthPotentiallyChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenHeightPotentiallyChanged
	{
		add
		{
			_desiredSizeProvider.DesiredScreenHeightPotentiallyChanged += value;
		}
		remove
		{
			_desiredSizeProvider.DesiredScreenHeightPotentiallyChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new WidgetNineSlice that renders nine sprites into the rect provided by the specified IRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle on which the nine-sliced sprite will be rendered.</param>
	public WidgetNineSlice(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_tlRect = new SimpleRectProvider(Rect.Zero, this);
		_topRect = new SimpleRectProvider(Rect.Zero, this);
		_trRect = new SimpleRectProvider(Rect.Zero, this);
		_leftRect = new SimpleRectProvider(Rect.Zero, this);
		_centerRect = new SimpleRectProvider(Rect.Zero, this);
		_rightRect = new SimpleRectProvider(Rect.Zero, this);
		_blRect = new SimpleRectProvider(Rect.Zero, this);
		_bottomRect = new SimpleRectProvider(Rect.Zero, this);
		_brRect = new SimpleRectProvider(Rect.Zero, this);
		_innerRectProvider = new SimpleMaxRectProvider(Rect.Zero, this, Vector2.Zero);
		_desiredSizeProvider = new SimpleDesiredSizeProvider(0f, 0f, this);
		_providedRectProvider = new SimpleMaxRectProvider(Rect.Zero, this, Vector2.Zero);
		RectProvider = rectProvider;
		TopLeftSprite = new GuiSprite(_tlRect);
		TopSprite = new GuiSprite(_topRect);
		TopRightSprite = new GuiSprite(_trRect);
		LeftSprite = new GuiSprite(_leftRect);
		CenterSprite = new GuiSprite(_centerRect);
		RightSprite = new GuiSprite(_rightRect);
		BottomLeftSprite = new GuiSprite(_blRect);
		BottomSprite = new GuiSprite(_bottomRect);
		BottomRightSprite = new GuiSprite(_brRect);
		RefreshDesiredSize();
		RefreshInnerAndOuterRects();
		SetNeedsRefresh();
	}

	/// <summary>
	/// Copies settings from the specified WidgetNineSlice.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetNineSlice other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		TopLeftSprite.CopySettingsFrom(other.TopLeftSprite);
		TopSprite.CopySettingsFrom(other.TopSprite);
		TopRightSprite.CopySettingsFrom(other.TopRightSprite);
		LeftSprite.CopySettingsFrom(other.LeftSprite);
		CenterSprite.CopySettingsFrom(other.CenterSprite);
		RightSprite.CopySettingsFrom(other.RightSprite);
		BottomLeftSprite.CopySettingsFrom(other.BottomLeftSprite);
		BottomSprite.CopySettingsFrom(other.BottomSprite);
		BottomRightSprite.CopySettingsFrom(other.BottomRightSprite);
		Borders = other.Borders;
		Bleed = other.Bleed;
		ProvidedRectPadding = other.ProvidedRectPadding;
		Flags = other.Flags;
	}

	/// <summary>
	/// Sets the properties of all border GuiSprites to match those of the specified material.
	/// </summary>
	public void CopyBordersFrom(IMaterial material)
	{
		TopLeftSprite.CopyFrom(material);
		TopSprite.CopyFrom(material);
		TopRightSprite.CopyFrom(material);
		LeftSprite.CopyFrom(material);
		RightSprite.CopyFrom(material);
		BottomLeftSprite.CopyFrom(material);
		BottomSprite.CopyFrom(material);
		BottomRightSprite.CopyFrom(material);
	}

	/// <summary>
	/// Sets the properties of all border GuiSprites to match those of the specified material.
	/// The size of the specified sprite will be ignored.
	/// </summary>
	public void CopyBordersFrom(ISprite sprite)
	{
		TopLeftSprite.CopyFrom(sprite);
		TopSprite.CopyFrom(sprite);
		TopRightSprite.CopyFrom(sprite);
		LeftSprite.CopyFrom(sprite);
		RightSprite.CopyFrom(sprite);
		BottomLeftSprite.CopyFrom(sprite);
		BottomSprite.CopyFrom(sprite);
		BottomRightSprite.CopyFrom(sprite);
	}

	/// <summary>
	/// Refreshes the desired size of this WidgetNineSlice.
	/// </summary>
	private void RefreshDesiredSize()
	{
		float desiredWidth = 0f;
		if ((Flags & NineSliceFlags.Left) != 0)
		{
			desiredWidth += Borders.Left - Bleed.Left + ProvidedRectPadding.Left;
		}
		if ((Flags & NineSliceFlags.Right) != 0)
		{
			desiredWidth += Borders.Right - Bleed.Right + ProvidedRectPadding.Right;
		}
		_desiredSizeProvider.DesiredScreenWidth = desiredWidth;
		float desiredHeight = 0f;
		if ((Flags & NineSliceFlags.Top) != 0)
		{
			desiredHeight += Borders.Top - Bleed.Top + ProvidedRectPadding.Top;
		}
		if ((Flags & NineSliceFlags.Bottom) != 0)
		{
			desiredHeight += Borders.Bottom - Bleed.Bottom + ProvidedRectPadding.Bottom;
		}
		_desiredSizeProvider.DesiredScreenHeight = desiredHeight;
	}

	/// <summary>
	/// Called when the parent's rect is changed.
	/// </summary>
	private void OnScreenRectChanged(object? sender, RectEventArgs e)
	{
		RefreshInnerAndOuterRects();
		if (WidgetComponent.IsSignificantChange(e.OldRect, e.NewRect))
		{
			SetNeedsRefresh();
		}
	}

	private void OnMaxScreenSizeChanged(object? sender, EventArgs e)
	{
		Vector2 maxSize = RectProvider.MaxScreenSize;
		ExpandByBorders(ref maxSize, Bleed);
		ShrinkByBorders(ref maxSize, Borders);
		ShrinkByBorders(ref maxSize, ProvidedRectPadding);
		_providedRectProvider.MaxScreenSize = maxSize;
	}

	/// <summary>
	/// Refreshes the _innerRect rect provider depending on the current screen rect and borders.
	/// </summary>
	private void RefreshInnerAndOuterRects()
	{
		_outerRect = RectProvider.ScreenRect;
		Vector2 maxSize = RectProvider.MaxScreenSize;
		ExpandByBorders(ref _outerRect, ref maxSize, Bleed);
		Rect innerRect = _outerRect;
		ShrinkByBorders(ref innerRect, ref maxSize, Borders);
		_innerRectProvider.SetData(innerRect, maxSize);
		OnRectsChanged(_outerRect, innerRect);
		RefreshProvidedRect();
	}

	/// <summary>
	/// Called when the inner our outer rects have changed.
	/// </summary>
	protected virtual void OnRectsChanged(Rect outerRect, Rect innerRect)
	{
	}

	/// <summary>
	/// Refreshes the provided rectangle.
	/// </summary>
	private void RefreshProvidedRect()
	{
		Rect r = _innerRectProvider.ScreenRect;
		Vector2 maxSize = _innerRectProvider.MaxScreenSize;
		ShrinkByBorders(ref r, ref maxSize, ProvidedRectPadding);
		_providedRectProvider.SetData(r, maxSize);
	}

	private void ShrinkByBorders(ref Vector2 maxSize, in Borders borders)
	{
		if (Flags.HasFlag(NineSliceFlags.Left))
		{
			maxSize.X -= borders.Left;
		}
		if (Flags.HasFlag(NineSliceFlags.Right))
		{
			maxSize.X -= borders.Right;
		}
		if (Flags.HasFlag(NineSliceFlags.Top))
		{
			maxSize.Y -= borders.Top;
		}
		if (Flags.HasFlag(NineSliceFlags.Bottom))
		{
			maxSize.Y -= borders.Bottom;
		}
	}

	private void ExpandByBorders(ref Vector2 maxSize, in Borders borders)
	{
		if (Flags.HasFlag(NineSliceFlags.Left))
		{
			maxSize.X += borders.Left;
		}
		if (Flags.HasFlag(NineSliceFlags.Right))
		{
			maxSize.X += borders.Right;
		}
		if (Flags.HasFlag(NineSliceFlags.Top))
		{
			maxSize.Y += borders.Top;
		}
		if (Flags.HasFlag(NineSliceFlags.Bottom))
		{
			maxSize.Y += borders.Bottom;
		}
	}

	private void ShrinkByBorders(ref Rect r, ref Vector2 maxSize, in Borders borders)
	{
		if (Flags.HasFlag(NineSliceFlags.Left))
		{
			r.Left += borders.Left;
			maxSize.X -= borders.Left;
		}
		if (Flags.HasFlag(NineSliceFlags.Right))
		{
			r.Right -= borders.Right;
			maxSize.X -= borders.Right;
		}
		if (Flags.HasFlag(NineSliceFlags.Top))
		{
			r.Top += borders.Top;
			maxSize.Y -= borders.Top;
		}
		if (Flags.HasFlag(NineSliceFlags.Bottom))
		{
			r.Bottom -= borders.Bottom;
			maxSize.Y -= borders.Bottom;
		}
	}

	private void ExpandByBorders(ref Rect r, ref Vector2 maxSize, in Borders borders)
	{
		if (Flags.HasFlag(NineSliceFlags.Left))
		{
			r.Left -= borders.Left;
			maxSize.X += borders.Left;
		}
		if (Flags.HasFlag(NineSliceFlags.Right))
		{
			r.Right += borders.Right;
			maxSize.X += borders.Right;
		}
		if (Flags.HasFlag(NineSliceFlags.Top))
		{
			r.Top -= borders.Top;
			maxSize.Y += borders.Top;
		}
		if (Flags.HasFlag(NineSliceFlags.Bottom))
		{
			r.Bottom += borders.Bottom;
			maxSize.Y += borders.Bottom;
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
			AddOneTimePreGuiDrawCallback(OnRefresh, onlyWhenActive: true, 600);
		}
	}

	/// <summary>
	/// Updates the coordinates of each of the nine slice rects and adds/removes the visible/invisible elements from the render list.
	/// </summary>
	private void OnRefresh()
	{
		Rect innerRect = _innerRectProvider.ScreenRect;
		NineSliceFlags flags = Flags & GetFlagsFromRects(_outerRect, innerRect);
		UpdateRenderList(flags);
		_tlRect.ScreenRect = Rect.FromEdges(_outerRect.Left, _outerRect.Top, innerRect.Left, innerRect.Top);
		_topRect.ScreenRect = Rect.FromEdges(innerRect.Left, _outerRect.Top, innerRect.Right, innerRect.Top);
		_trRect.ScreenRect = Rect.FromEdges(innerRect.Right, _outerRect.Top, _outerRect.Right, innerRect.Top);
		_leftRect.ScreenRect = Rect.FromEdges(_outerRect.Left, innerRect.Top, innerRect.Left, innerRect.Bottom);
		_centerRect.ScreenRect = innerRect;
		_rightRect.ScreenRect = Rect.FromEdges(innerRect.Right, innerRect.Top, _outerRect.Right, innerRect.Bottom);
		_blRect.ScreenRect = Rect.FromEdges(_outerRect.Left, innerRect.Bottom, innerRect.Left, _outerRect.Bottom);
		_bottomRect.ScreenRect = Rect.FromEdges(innerRect.Left, innerRect.Bottom, innerRect.Right, _outerRect.Bottom);
		_brRect.ScreenRect = Rect.FromEdges(innerRect.Right, innerRect.Bottom, _outerRect.Right, _outerRect.Bottom);
		_needsRefresh = false;
	}

	/// <summary>
	/// Updates the render list to contain only those slices specified by flags.
	/// </summary>
	private void UpdateRenderList(NineSliceFlags flags)
	{
		if (flags != _inRenderList)
		{
			UpdateRenderList(flags, NineSliceFlags.Left | NineSliceFlags.Top, TopLeftSprite);
			UpdateRenderList(flags, NineSliceFlags.Top, TopSprite);
			UpdateRenderList(flags, NineSliceFlags.Top | NineSliceFlags.Right, TopRightSprite);
			UpdateRenderList(flags, NineSliceFlags.Left, LeftSprite);
			UpdateRenderList(flags, NineSliceFlags.Center, CenterSprite);
			UpdateRenderList(flags, NineSliceFlags.Right, RightSprite);
			UpdateRenderList(flags, NineSliceFlags.Left | NineSliceFlags.Bottom, BottomLeftSprite);
			UpdateRenderList(flags, NineSliceFlags.Bottom, BottomSprite);
			UpdateRenderList(flags, NineSliceFlags.Right | NineSliceFlags.Bottom, BottomRightSprite);
			_inRenderList = flags;
		}
	}

	/// <summary>
	/// Updates the render list to contain or not contain the specified sprite according to what flags it requires.
	/// </summary>
	private void UpdateRenderList(NineSliceFlags flags, NineSliceFlags requiredFlags, GuiSprite sprite)
	{
		if ((flags & requiredFlags) != requiredFlags)
		{
			_renderNode.Remove(sprite.LeafNode);
		}
		else if (!_renderNode.Contains(sprite.LeafNode))
		{
			_renderNode.Insert(GetSpriteInsertIndex(sprite), sprite.LeafNode);
		}
	}

	/// <summary>
	/// Returns the index into the _renderNode list into which the specified sprite should be inserted.
	/// </summary>
	protected virtual int GetSpriteInsertIndex(GuiSprite sprite)
	{
		return _renderNode.Count;
	}

	/// <summary>
	/// Returns a NineSliceFlags that indicates which slices have above-zero areas according to the specified rects.
	/// </summary>
	private static NineSliceFlags GetFlagsFromRects(Rect outerRect, Rect innerRect)
	{
		NineSliceFlags ret = NineSliceFlags.None;
		if (outerRect.Left < innerRect.Left)
		{
			ret |= NineSliceFlags.Left;
		}
		if (outerRect.Right > innerRect.Right)
		{
			ret |= NineSliceFlags.Right;
		}
		if (outerRect.Top < innerRect.Top)
		{
			ret |= NineSliceFlags.Top;
		}
		if (outerRect.Bottom > innerRect.Bottom)
		{
			ret |= NineSliceFlags.Bottom;
		}
		if (innerRect.Width > 0f && innerRect.Height > 0f)
		{
			ret |= NineSliceFlags.Center;
		}
		return ret;
	}
}

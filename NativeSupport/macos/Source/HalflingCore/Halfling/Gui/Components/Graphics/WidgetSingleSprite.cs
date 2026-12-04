using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// A widget component that renders a single sprite to the screen.
/// </summary>
/// <remarks>
/// Provides a rectangle which indicates the area on which the sprite is rendered.
/// </remarks>
[ReflectiveSerialization(Explicit = true)]
public class WidgetSingleSprite : WidgetComponent, ISprite, IMaterial, IWidgetSprite, IRectProvider, IDesiredSizeProvider, IGenericContentDeserializable
{
	private readonly SimpleMaxRectProvider _spriteRectProvider;

	private readonly SimpleDesiredSizeProvider _desiredSize;

	[Serialize(Alias = "", Optional = true, ReadContentOnly = true)]
	private readonly GuiSprite _sprite;

	private bool _needsRefreshRect;

	private IRectProvider p_rectProvider;

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rectangle on which the sprite will be rendered.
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
					oldRect = p_rectProvider.ScreenRect;
				}
				p_rectProvider = value;
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(p_rectProvider, "ScreenRectChanged", OnScreenRectChanged);
				Rect newRect = p_rectProvider.ScreenRect;
				if (!Extensions.Equals(oldRect, newRect))
				{
					OnScreenRectChanged(p_rectProvider, new RectEventArgs(newRect, oldRect));
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the Shader property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public Shader? Shader
	{
		get
		{
			return _sprite.Shader;
		}
		set
		{
			_sprite.Shader = value;
		}
	}

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public ShaderConstantCollection? ShaderConstants
	{
		get
		{
			return _sprite.ShaderConstants;
		}
		set
		{
			_sprite.ShaderConstants = value;
		}
	}

	/// <summary>
	/// Gets or sets the Texture property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public Texture? Texture
	{
		get
		{
			return _sprite.Texture;
		}
		set
		{
			_sprite.Texture = value;
		}
	}

	/// <summary>
	/// Gets or sets the Color property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public Color Color
	{
		get
		{
			return _sprite.Color;
		}
		set
		{
			_sprite.Color = value;
		}
	}

	/// <summary>
	/// Gets or sets the TargetBlendMode property value.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public TargetBlendMode TargetBlendMode
	{
		get
		{
			return _sprite.TargetBlendMode;
		}
		set
		{
			_sprite.TargetBlendMode = value;
		}
	}

	/// <summary>
	/// Gets or sets the vertex color of the sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public Color VertexColor
	{
		get
		{
			return _sprite.VertexColor;
		}
		set
		{
			_sprite.VertexColor = value;
		}
	}

	/// <summary>
	/// Gets or sets the UV coordinates on Texture of the sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public Rect UVRect
	{
		get
		{
			return _sprite.UVRect;
		}
		set
		{
			_sprite.UVRect = value;
		}
	}

	/// <summary>
	/// Gets or sets the rotation of the sprite.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	public Direction Rotation
	{
		get
		{
			return _sprite.Rotation;
		}
		set
		{
			_sprite.Rotation = value;
		}
	}

	/// <summary>
	/// Gets the size of the sprite.
	/// </summary>
	Vector2 ISprite.Size => DesiredSize;

	/// <summary>
	/// Gets or sets the desired size of the sprite, which may then be scaled depending on the ScaleMode property.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Vector2 DesiredSize
	{
		get
		{
			return new Vector2(_desiredSize.DesiredScreenWidth, _desiredSize.DesiredScreenHeight);
		}
		set
		{
			if (!value.X.Equals(_desiredSize.DesiredScreenWidth) || !value.Y.Equals(_desiredSize.DesiredScreenHeight))
			{
				_desiredSize.DesiredScreenWidth = value.X;
				_desiredSize.DesiredScreenHeight = value.Y;
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets whether and how the sprite will be stretched or scaled to match the size of its containing rect.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public SpriteScaleMode ScaleMode
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				SetNeedsRefresh();
			}
		}
	} = SpriteScaleMode.StretchNoAspect;

	/// <summary>
	/// Gets or sets whether any portions of the sprite outside the container rect will be clipped.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool Clipped
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets or sets the empty space padding around the sprite.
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
				SetNeedsRefresh();
			}
		}
	}

	/// <summary>
	/// Gets the rect of the actual rendered sprite.
	/// </summary>
	public Rect RenderedRect
	{
		get
		{
			OnRefresh();
			return _spriteRectProvider.ScreenRect;
		}
	}

	/// <summary>
	/// Gets the screen-relative rectangle in pixel coordinates.
	/// </summary>
	Rect IRectProvider.ScreenRect => _spriteRectProvider.ScreenRect;

	Vector2 IRectProvider.MaxScreenSize => _spriteRectProvider.MaxScreenSize;

	/// <summary>
	/// Gets the desired screen-relative width of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenWidth => _desiredSize.DesiredScreenWidth;

	/// <summary>
	/// Gets the desired screen-relative height of the widget.
	/// </summary>
	float IDesiredSizeProvider.DesiredScreenHeight => _desiredSize.DesiredScreenHeight;

	/// <summary>
	/// Invoked when the value of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectChanged
	{
		add
		{
			_spriteRectProvider.ScreenRectChanged += value;
		}
		remove
		{
			_spriteRectProvider.ScreenRectChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the location of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectLocationChanged
	{
		add
		{
			_spriteRectProvider.ScreenRectLocationChanged += value;
		}
		remove
		{
			_spriteRectProvider.ScreenRectLocationChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the size of the ScreenRect property has changed.
	/// </summary>
	event EventHandler<RectEventArgs> IRectProvider.ScreenRectSizeChanged
	{
		add
		{
			_spriteRectProvider.ScreenRectSizeChanged += value;
		}
		remove
		{
			_spriteRectProvider.ScreenRectSizeChanged -= value;
		}
	}

	event EventHandler<EventArgs> IRectProvider.MaxScreenSizeChanged
	{
		add
		{
			_spriteRectProvider.MaxScreenSizeChanged += value;
		}
		remove
		{
			_spriteRectProvider.MaxScreenSizeChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenWidth property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenWidthPotentiallyChanged
	{
		add
		{
			_desiredSize.DesiredScreenWidthPotentiallyChanged += value;
		}
		remove
		{
			_desiredSize.DesiredScreenWidthPotentiallyChanged -= value;
		}
	}

	/// <summary>
	/// Invoked when the DesiredScreenHeight property has *potentially* been changed.
	/// </summary>
	event EventHandler<EventArgs>? IDesiredSizeProvider.DesiredScreenHeightPotentiallyChanged
	{
		add
		{
			_desiredSize.DesiredScreenHeightPotentiallyChanged += value;
		}
		remove
		{
			_desiredSize.DesiredScreenHeightPotentiallyChanged -= value;
		}
	}

	/// <summary>
	/// Creates a new WidgetSingleSprite that renders a sprite into the rect provided by the specified IRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle on which the sprite will be rendered.</param>
	public WidgetSingleSprite(IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_spriteRectProvider = new SimpleMaxRectProvider(Rect.Zero, this, Vector2.Zero);
		_desiredSize = new SimpleDesiredSizeProvider(0f, 0f, this);
		_sprite = new GuiSprite(_spriteRectProvider);
		_renderNode.Add(_sprite.LeafNode);
		RectProvider = rectProvider;
		SetNeedsRefresh();
	}

	/// <summary>
	/// Creates a new WidgetSingleSprite that renders a sprite into the rect provided by the specified IRectProvider.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle on which the sprite will be rendered.</param>
	public WidgetSingleSprite(IRectProvider rectProvider, ISprite? sprite)
		: this(rectProvider)
	{
		CopySpriteFrom(sprite);
	}

	/// <summary>
	/// Copies settings from the specified WidgetSingleSprite.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetSingleSprite other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		CopySpriteFrom(other);
		ScaleMode = other.ScaleMode;
		Clipped = other.Clipped;
		Padding = other.Padding;
	}

	/// <summary>
	/// Sets the properties of this GuiSprite to match those of the specified material.
	/// </summary>
	public void CopySpriteFrom(IMaterial? material)
	{
		_sprite.CopyFrom(material);
	}

	/// <summary>
	/// Sets the properties of this GuiSprite to match those of the specified material.
	/// The size of the specified sprite will be ignored.
	/// </summary>
	public void CopySpriteFrom(ISprite? sprite)
	{
		_sprite.CopyFrom(sprite);
		DesiredSize = sprite?.Size ?? Vector2.Zero;
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		reader.ReflectiveRead(this);
		if (Texture != null && !reader.HasPath("DesiredSize"))
		{
			DesiredSize = (Vector2)Texture.ActualSize * UVRect.Size;
		}
	}

	/// <summary>
	/// Creates and attaches a new WidgetSingleSprite to the specified Widget.
	/// </summary>
	/// <param name="attachTo">The Widget to which the new WidgetSingleSprite will be attached.</param>
	/// <param name="copySpriteFrom">ISprite object from which sprite settings will be copied.</param>
	/// <param name="scaleMode">Whether and how the sprite will be stretched or scaled to match the size of its containing rect.</param>
	/// <param name="clipped">Whether any portions of the sprite outside the container rect will be clipped.</param>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle on which the sprite will be rendered, or null to use the specified widget as the rect provider.</param>
	/// <returns>The newly-created WidgetSingleSprite object.</returns>
	public static WidgetSingleSprite AttachNew(Widget attachTo, ISprite copySpriteFrom, SpriteScaleMode scaleMode = SpriteScaleMode.None, bool clipped = false, IRectProvider? rectProvider = null)
	{
		WidgetSingleSprite ret = new WidgetSingleSprite(rectProvider ?? attachTo)
		{
			ScaleMode = scaleMode,
			Clipped = clipped
		};
		ret.CopySpriteFrom(copySpriteFrom);
		attachTo.Components.Add(ret);
		return ret;
	}

	/// <summary>
	/// Called when the parent's rect is changed.
	/// </summary>
	private void OnScreenRectChanged(object? sender, RectEventArgs e)
	{
		SetNeedsRefresh();
	}

	/// <summary>
	/// Causes the render list to be refreshed before the next gui draw.
	/// </summary>
	private void SetNeedsRefresh()
	{
		if (!_needsRefreshRect)
		{
			_needsRefreshRect = true;
			AddOneTimePreGuiDrawCallback(OnRefresh, onlyWhenActive: true, 600);
		}
	}

	/// <summary>
	/// Refreshes the rectangle and clipping area of the sprite.
	/// </summary>
	private void OnRefresh()
	{
		if (_needsRefreshRect)
		{
			Rect rect = RectProvider.ScreenRect;
			Vector2 maxSize = RectProvider.MaxScreenSize;
			rect = Padding.ShrinkRect(rect);
			maxSize = Padding.ShrinkVector(maxSize);
			Vector2 actualSize = GetActualSize(DesiredSize, rect.Size, ScaleMode);
			Vector2 actualMaxSize = GetActualSize(DesiredSize, maxSize, ScaleMode);
			_spriteRectProvider.SetData(Rect.CenteredOn(rect.Center, in actualSize), actualMaxSize);
			_renderNode.Clipper = (Clipped ? new Rect?(rect) : ((Rect?)null));
			_needsRefreshRect = false;
		}
	}

	/// <summary>
	/// Returns the actual size for a sprite depending on the desired size and scale mode.
	/// </summary>
	private static Vector2 GetActualSize(Vector2 desiredSize, Vector2 containerSize, SpriteScaleMode scaleMode)
	{
		switch (scaleMode)
		{
		case SpriteScaleMode.None:
			return desiredSize;
		case SpriteScaleMode.StretchNoAspect:
			return containerSize;
		case SpriteScaleMode.ShrinkFitMaintainAspect:
			if (!(desiredSize.X > containerSize.X) && !(desiredSize.Y > containerSize.Y))
			{
				return desiredSize;
			}
			goto case SpriteScaleMode.FitMaintainAspect;
		case SpriteScaleMode.FitMaintainAspect:
		{
			float desiredAspect2 = desiredSize.X / desiredSize.Y;
			float containerAspect2 = containerSize.X / containerSize.Y;
			if (desiredAspect2 > containerAspect2)
			{
				return new Vector2(containerSize.X, containerSize.X / desiredAspect2);
			}
			return new Vector2(containerSize.Y * desiredAspect2, containerSize.Y);
		}
		case SpriteScaleMode.FillMaintainAspect:
		{
			float desiredAspect = desiredSize.X / desiredSize.Y;
			float containerAspect = containerSize.X / containerSize.Y;
			if (desiredAspect > containerAspect)
			{
				return new Vector2(containerSize.Y * desiredAspect, containerSize.Y);
			}
			return new Vector2(containerSize.X, containerSize.X / desiredAspect);
		}
		default:
			throw new InvalidOperationException($"SpriteScaleMode '{scaleMode}' is not supported.");
		}
	}
}

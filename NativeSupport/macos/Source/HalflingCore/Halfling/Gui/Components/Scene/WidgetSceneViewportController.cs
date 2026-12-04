using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Rects;
using Halfling.Scene2D;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Scene;

/// <summary>
/// A widget component that wraps a Halfling.Scene2D.SceneViewport such that it will be displayed within the attached widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetSceneViewportController : WidgetComponent
{
	private readonly DelegatedRenderNode _viewportRenderNode;

	private IRectProvider p_rectProvider;

	/// <summary>
	/// Gets or sets the Halfling.Scene2D.SceneViewport which will be used to render the scene and handle user input.
	/// The Region of the specified viewport will be set and managed by this component.
	/// If null, then no scene will be displayed.
	/// </summary>
	public SceneViewport? Viewport
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (field != null)
			{
				_viewportRenderNode.Callback = OnRenderViewport;
				if (RectProvider != null && IsActive)
				{
					field.Region = (IntRect)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(RectProvider.ScreenRect));
				}
			}
			else
			{
				_viewportRenderNode.Callback = null;
			}
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
		}
	}

	/// <summary>
	/// Gets or sets the IRectProvider object that provides the rectangle into which the viewport will be rendered.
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
			Rect? oldScreenRect = null;
			if (p_rectProvider != null && IsActive)
			{
				WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrUIScaleChanged);
				oldScreenRect = p_rectProvider.ScreenRect;
			}
			p_rectProvider = value;
			if (IsActive)
			{
				WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrUIScaleChanged);
				Rect newScreenRect = p_rectProvider.ScreenRect;
				if (!Extensions.Equals(oldScreenRect, newScreenRect))
				{
					OnScreenRectOrUIScaleChanged(p_rectProvider, new RectEventArgs(p_rectProvider.ScreenRect, oldScreenRect));
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the viewport will be rendered every frame.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableViewportDraw
	{
		get
		{
			return _viewportRenderNode.IsEnabled;
		}
		set
		{
			_viewportRenderNode.IsEnabled = value;
		}
	}

	/// <summary>
	/// Gets or sets whether the viewport will handle input every frame.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool EnableViewportInput
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (IsActive)
			{
				if (field)
				{
					Widget.AfterFrameInput += OnInputViewport;
				}
				else
				{
					Widget.AfterFrameInput -= OnInputViewport;
				}
			}
		}
	} = true;

	/// <summary>
	/// Gets or sets whether the viewport should first be rendered to an off-screen render target
	/// and then rendered as a single sprite to the widget, which may be necessary when working with various UI effects.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool UseRenderTarget
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (IsActive)
				{
					OnScreenRectOrUIScaleChanged(null, null);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets whether, when UseRenderTarget is enabled, the render target used will include a depth+stencil buffer.
	/// This property will be copied by the CopySettingsFrom() method.
	/// This propery has no effect when UseRenderTarget is false.
	/// </summary>
	[Serialize(Optional = true)]
	public bool RenderTargetDepthStencil { get; set; }

	/// <summary>
	/// Creates a new WidgetSceneViewportController that it will display a Halfling.Scene2D.SceneViewport.
	/// </summary>
	/// <param name="viewport">The Halfling.Scene2D.SceneViewport which will be used to render the scene and handle user input. If null, then no scene will be displayed.</param>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle into which the viewport will be rendered.</param>
	public WidgetSceneViewportController(SceneViewport? viewport, IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_viewportRenderNode = new DelegatedRenderNode(null);
		_renderNode.Add(_viewportRenderNode);
		Viewport = viewport;
		RectProvider = rectProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetSceneViewportController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetSceneViewportController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		EnableViewportDraw = other.EnableViewportDraw;
		EnableViewportInput = other.EnableViewportInput;
		UseRenderTarget = other.UseRenderTarget;
		RenderTargetDepthStencil = other.RenderTargetDepthStencil;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrUIScaleChanged);
		if (EnableViewportInput)
		{
			Widget.AfterFrameInput += OnInputViewport;
		}
		OnScreenRectOrUIScaleChanged(null, null);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		if (EnableViewportInput)
		{
			Widget.AfterFrameInput -= OnInputViewport;
		}
		WeakEventHandler.Unsubscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrUIScaleChanged);
	}

	/// <summary>
	/// Called when the UI scale of the gui has changed.
	/// </summary>
	protected internal override void OnUIScaleChanged(float newScale)
	{
		OnScreenRectOrUIScaleChanged(null, null);
	}

	/// <summary>
	/// Called when the provided screen rect has changed.
	/// </summary>
	private void OnScreenRectOrUIScaleChanged(object? sender, RectEventArgs? rectEventArgs)
	{
		Rect r = RectProvider.ScreenRect;
		if (Viewport != null)
		{
			if (UseRenderTarget)
			{
				Viewport.Region = new IntRect(in IntVector2.Zero, (IntVector2)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(r).Size));
			}
			else
			{
				Viewport.Region = IntRect.FromRounded(Root.TransformToPixels(r));
			}
		}
		_viewportRenderNode.Bounds = r;
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Called when the SceneViewport should be rendered.
	/// </summary>
	private void OnRenderViewport(GraphicsManager gfx, Color vertexColorScale)
	{
		if (UseRenderTarget)
		{
			RenderTarget rt = RenderTargetCache.Alloc(Viewport.Region.Value.Size, RenderTargetDepthStencil);
			RenderTarget oldRT = App.Graphics.RenderTarget;
			App.Graphics.RenderTarget = rt;
			StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
			App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
			ChannelMask oldChannelMask = App.Graphics.ChannelWriteMask;
			App.Graphics.ChannelWriteMask = ChannelMask.All;
			IntRect? oldClipper = App.Graphics.Clipper;
			App.Graphics.Clipper = null;
			Viewport.Draw();
			App.Graphics.Clipper = oldClipper;
			App.Graphics.ChannelWriteMask = oldChannelMask;
			App.Graphics.StencilBufferMode = oldStencil;
			App.Graphics.RenderTarget = oldRT;
			App.Graphics.SetToMaterial(rt);
			App.Graphics.Draw<Quad>(new Quad(RectProvider.ScreenRect));
			App.Graphics.Texture = null;
			RenderTargetCache.Release(rt);
		}
		else
		{
			Viewport.Draw();
		}
	}

	/// <summary>
	/// Called when the SceneViewport should handle input.
	/// </summary>
	private void OnInputViewport(object? sender, EventArgs e)
	{
		Viewport.Input();
	}
}

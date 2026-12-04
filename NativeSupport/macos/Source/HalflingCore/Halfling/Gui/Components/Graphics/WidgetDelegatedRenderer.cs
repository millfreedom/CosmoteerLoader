using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// A widget component that delegates rendering to a callback method.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetDelegatedRenderer : WidgetComponent
{
	private readonly DelegatedRenderNode _delegatedRenderNode;

	private IRectProvider p_rectProvider;

	/// <summary>
	/// Gets or sets the RenderCallback used to render the component.
	/// If null, then nothing will be displayed.
	/// </summary>
	[Serialize(Optional = true)]
	public RenderCallback? RenderCallback
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (field != null)
				{
					_delegatedRenderNode.Callback = OnRenderCallback;
				}
				else
				{
					_delegatedRenderNode.Callback = null;
				}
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
					OnScreenRectOrUIScaleChanged(p_rectProvider, new RectEventArgs(newScreenRect, oldScreenRect));
				}
			}
		}
	}

	/// <summary>
	/// Creates a new WidgetDelegatedRenderer.
	/// </summary>
	/// <param name="renderCallback">The RenderCallback used to render the component. If null, then nothing will be displayed.</param>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle into which the viewport will be rendered.</param>
	public WidgetDelegatedRenderer(RenderCallback renderCallback, IRectProvider rectProvider)
	{
		if (rectProvider == null)
		{
			throw new ArgumentNullException("rectProvider");
		}
		_delegatedRenderNode = new DelegatedRenderNode(null);
		_renderNode.Add(_delegatedRenderNode);
		RenderCallback = renderCallback;
		RectProvider = rectProvider;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<IRectProvider, RectEventArgs>(RectProvider, "ScreenRectChanged", OnScreenRectOrUIScaleChanged);
		OnScreenRectOrUIScaleChanged(null, null);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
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
		_delegatedRenderNode.Bounds = r;
	}

	/// <summary>
	/// Called when the render callback should be called.
	/// </summary>
	private void OnRenderCallback(GraphicsManager gfx, Color vertexColorScale)
	{
		if (RenderCallback != null)
		{
			Rect uiScreenRect = RectProvider.ScreenRect;
			IntRect pixelRect = (IntRect)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(uiScreenRect));
			RenderCallback(gfx, pixelRect, uiScreenRect, vertexColorScale);
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}
}

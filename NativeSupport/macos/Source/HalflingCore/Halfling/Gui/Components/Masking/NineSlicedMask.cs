using System;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Masking;

/// <summary>
/// The base class for masks that are based on nine-sliced sprites.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class NineSlicedMask : WidgetNineSlice, IMaskProvider
{
	/// <summary>
	/// The component that ends the masked region.
	/// </summary>
	private class MaskEnder : WidgetComponent
	{
		/// <summary>
		/// Gets the render node that ends the mask region.
		/// </summary>
		public DelegatedRenderNode DelegatedRenderNode { get; }

		/// <summary>
		/// Creates the MaskEnder for the specified NineSlicedMask.
		/// </summary>
		public MaskEnder(NineSlicedMask mask)
		{
			_renderNode.Add(DelegatedRenderNode = new DelegatedRenderNode(mask.EndMaskRegion));
		}
	}

	private readonly DelegatedRenderNode _prepareMaskRenderNode;

	private readonly DelegatedRenderNode _finishMaskRenderNode;

	private StencilBufferMode _oldStencilBufferMode;

	private ChannelMask _oldChannelWriteMask;

	private RenderTarget? _captureRT;

	/// <summary>
	/// Gets the widget component that, when rendered, begins the masked region.
	/// </summary>
	public WidgetComponent BeginMaskComponent => this;

	/// <summary>
	/// Gets the widget component that, when rendered, ends the masked region.
	/// </summary>
	public WidgetComponent EndMaskComponent { get; }

	/// <summary>
	/// Gets or sets the type of masking technique to use.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public MaskType MaskType { get; set; }

	/// <summary>
	/// Creates a new NineSlicedMask.
	/// </summary>
	/// <param name="rectProvider">The IRectProvider object that provides the rectangle on which the nine-sliced sprite will be rendered.</param>
	public NineSlicedMask(IRectProvider rectProvider)
		: base(rectProvider)
	{
		EndMaskComponent = new MaskEnder(this);
		EndMaskComponent.SelfActive = SelfActive;
		SelfActivated += delegate
		{
			EndMaskComponent.SelfActive = true;
		};
		SelfDeactivated += delegate
		{
			EndMaskComponent.SelfActive = false;
		};
		_renderNode.Add(_prepareMaskRenderNode = new DelegatedRenderNode(PrepareMaskRender));
		_renderNode.Add(_finishMaskRenderNode = new DelegatedRenderNode(FinishMaskRender));
	}

	/// <summary>
	/// Copies settings from the specified WidgetNineSlice.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(NineSlicedMask other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetNineSlice)other);
		MaskType = other.MaskType;
	}

	/// <summary>
	/// Returns the index into the _renderNode list into which the specified sprite should be inserted.
	/// </summary>
	protected sealed override int GetSpriteInsertIndex(GuiSprite sprite)
	{
		return _renderNode.Count - 1;
	}

	/// <summary>
	/// Called before the nine-sliced mask is rendered.
	/// </summary>
	private void PrepareMaskRender(GraphicsManager gfx, Color vertexColorScale)
	{
		switch (MaskType)
		{
		case MaskType.Stencil:
			_oldStencilBufferMode = App.Graphics.StencilBufferMode;
			App.Graphics.StencilBufferMode = new StencilBufferMode(byte.MaxValue, byte.MaxValue, _oldStencilBufferMode.Reference, StencilComparison.LessEqual, StencilModification.Increment);
			_oldChannelWriteMask = App.Graphics.ChannelWriteMask;
			App.Graphics.ChannelWriteMask = ChannelMask.None;
			break;
		case MaskType.Alpha:
		{
			IntRect? maskPixelRect = GetMaskPixelRect();
			if (!maskPixelRect.HasValue)
			{
				break;
			}
			IntRect ir = maskPixelRect.GetValueOrDefault();
			if (ir.Width != 0 && ir.Height != 0)
			{
				_captureRT = RenderTargetCache.Alloc(ir.Size);
				App.Graphics.CopyBackBufferTo(_captureRT, ir, IntVector2.Zero);
				_oldChannelWriteMask = App.Graphics.ChannelWriteMask;
				App.Graphics.ChannelWriteMask = ChannelMask.Alpha;
				using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
				{
					App.Graphics.SetToMaterial(null);
					App.Graphics.TargetBlendMode = TargetBlendMode.SubtractSourceFromDest;
					App.Graphics.Draw<Quad>(new Quad(ir, new Color(0f, 0f, 0f, 1f)));
					break;
				}
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Called after the nine-sliced mask is rendered.
	/// </summary>
	private void FinishMaskRender(GraphicsManager gfx, Color vertexColorScale)
	{
		switch (MaskType)
		{
		case MaskType.Stencil:
			App.Graphics.StencilBufferMode = new StencilBufferMode(byte.MaxValue, byte.MaxValue, (byte)(_oldStencilBufferMode.Reference + 1), StencilComparison.LessEqual, StencilModification.None);
			App.Graphics.ChannelWriteMask = _oldChannelWriteMask;
			break;
		case MaskType.Alpha:
			if (_captureRT != null)
			{
				App.Graphics.ChannelWriteMask = ChannelMask.Colors;
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Called after all masked rendering has finished and the mask region should be ended.
	/// </summary>
	private void EndMaskRegion(GraphicsManager gfx, Color vertexColorScale)
	{
		switch (MaskType)
		{
		case MaskType.Stencil:
		{
			ChannelMask oldChannelMask = App.Graphics.ChannelWriteMask;
			App.Graphics.ChannelWriteMask = ChannelMask.None;
			App.Graphics.StencilBufferMode = new StencilBufferMode(byte.MaxValue, byte.MaxValue, (byte)(_oldStencilBufferMode.Reference + 1), StencilComparison.LessEqual, StencilModification.Decrement);
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Quad>(new Quad(_finishMaskRenderNode.Bounds.Value));
			App.Graphics.ChannelWriteMask = oldChannelMask;
			App.Graphics.StencilBufferMode = _oldStencilBufferMode;
			break;
		}
		case MaskType.Alpha:
		{
			IntRect? maskPixelRect = GetMaskPixelRect();
			if (!maskPixelRect.HasValue)
			{
				break;
			}
			IntRect ir = maskPixelRect.GetValueOrDefault();
			if (ir.Width != 0 && ir.Height != 0)
			{
				App.Graphics.ChannelWriteMask = ChannelMask.All;
				using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
				{
					App.Graphics.SetToMaterial(_captureRT);
					App.Graphics.TargetBlendMode = new TargetBlendMode(BlendFactor.InverseDestAlpha, BlendFactor.DestAlpha, BlendOperator.Add, BlendFactor.One, BlendFactor.Zero, BlendOperator.Add);
					App.Graphics.Draw<Quad>(new Quad(ir, Color.White));
				}
				App.Graphics.Texture = null;
				RenderTargetCache.Release(_captureRT);
				_captureRT = null;
				App.Graphics.ChannelWriteMask = _oldChannelWriteMask;
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Called when the inner our outer rects have changed.
	/// </summary>
	protected override void OnRectsChanged(Rect outerRect, Rect innerRect)
	{
		if (_prepareMaskRenderNode != null)
		{
			_prepareMaskRenderNode.Bounds = outerRect;
		}
		if (_finishMaskRenderNode != null)
		{
			_finishMaskRenderNode.Bounds = outerRect;
		}
		if (EndMaskComponent != null)
		{
			((MaskEnder)EndMaskComponent).DelegatedRenderNode.Bounds = outerRect;
		}
	}

	/// <summary>
	/// Returns the pixel rect bounds of the masked area.
	/// </summary>
	private IntRect? GetMaskPixelRect()
	{
		Rect r = Root.UIToPixelMatrix.TransformRect(_prepareMaskRenderNode.Bounds.Value);
		return IntRect.FromEdges((int)Mathx.Floor(r.Left), (int)Mathx.Floor(r.Top), (int)Mathx.Ceiling(r.Right), (int)Mathx.Ceiling(r.Bottom)).FindIntersection(new IntRect(in IntVector2.Zero, App.Window.Size));
	}
}

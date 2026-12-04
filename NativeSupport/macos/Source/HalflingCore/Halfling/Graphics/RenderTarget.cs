using System;
using Halfling.Geometry;

namespace Halfling.Graphics;

/// <summary>
/// A texture that may be directly rendered to.
/// </summary>
public abstract class RenderTarget : Texture
{
	/// <summary>
	/// Writing to RenderTargets is not supported.
	/// Reading to RenderTargets one pixel at a time is not supported (use the To*() and CopyTo() methods instead).
	/// This property will throw an exception.
	/// </summary>
	public sealed override IntColor this[int x, int y, int mipLevel = 0]
	{
		get
		{
			throw new NotSupportedException();
		}
		set
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets whether this RenderTarget has a depth+stencil buffer.
	/// </summary>
	public abstract bool HasDepthStencil { get; }

	/// <summary>
	/// Initializes a new RenderTarget.
	/// </summary>
	protected RenderTarget(IntVector2 size)
		: base(new CreationParameters(null, IntColor.Zero, fixTransparentColors: false, multiplyByAlpha: false, CompressionFormat.None), PerformanceMode.Immutable, size)
	{
	}

	/// <summary>
	/// Cloning RenderTargets is not supported.
	/// This method will throw an exception.
	/// </summary>
	public override Texture Clone(PerformanceMode perfMode)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Reloading a RenderTarget is not supported.
	/// This method will throw an exception.
	/// </summary>
	public override void Reload(TextureData data)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Writing data to a RenderTarget is not supported.
	/// This method will throw an exception.
	/// </summary>
	public sealed override void UploadHint()
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Generates all mipmap levels based on level 0.
	/// </summary>
	public abstract void GenerateMipLevels();

	/// <summary>
	/// Configures this RenderTarget to use the depth+stencil buffer of the specified RenderTarget.
	/// </summary>
	public abstract void LinkDepthStencilTo(RenderTarget target);

	/// <summary>
	/// Configures this RenderTarget to use the depth+stencil buffer of the back buffer.
	/// </summary>
	public abstract void LinkDepthStencilToBackBuffer();

	/// <summary>
	/// Copies the entire contents of this RenderTarget to the specified RenderTarget.
	/// The copy is done entirely on the GPU and is thus very fast.
	/// </summary>
	/// <param name="target">The RenderTarget to which this RenderTarget should be copied. The size of the RenderTarget must be at least the size of this RenderTarget.</param>
	public void CopyTo(RenderTarget target, bool copyRgba = true, bool copyDepthStencil = false)
	{
		CopyTo(target, new IntRect(in IntVector2.Zero, ActualSize), IntVector2.Zero, copyRgba, copyDepthStencil);
	}

	/// <summary>
	/// Copies a rectangular portion of this RenderTarget to the specified RenderTarget.
	/// The copy is done entirely on the GPU and is thus very fast.
	/// </summary>
	/// <param name="target">The RenderTarget to which this RenderTarget should be copied. The size of the RenderTarget must be at least 'sourceRect.Size + destLoc'.</param>
	/// <param name="sourceRect">The rectangular portion of this RenderTarget to copy.</param>
	/// <param name="destLoc">The location on the RenderTaret to which the upper-left location of the source rectangle of this RenderTarget will be copied.</param>
	/// <param name="copyRgba">If true, the contents of this RenderTarget's RGBA buffer will be copied to the RenderTarget's RGBA buffer.</param>
	/// <param name="copyDepthStencil">If true, the contents of this RenderTarget's depth/stencil buffer will be copied to the RenderTarget's depth/stencil buffer.</param>
	public abstract void CopyTo(RenderTarget target, IntRect sourceRect, IntVector2 destLoc, bool copyRgba = true, bool copyDepthStencil = false);
}

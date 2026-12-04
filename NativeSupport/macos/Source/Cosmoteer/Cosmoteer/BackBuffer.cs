using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer;

/// <summary>
/// Contains methods for capturing the back buffer into a texture.
/// </summary>
internal static class BackBuffer
{
	private class CaptureInfo
	{
		public RenderTarget? RenderTarget;

		public long LastFrame = long.MinValue;

		public int? LastBucket;
	}

	private static readonly CaptureInfo s_info = new CaptureInfo();

	private static readonly CaptureInfo s_miniviewInfo = new CaptureInfo();

	/// <summary>
	/// Captures the back buffer into a texture and returns it.
	/// The returned texture will be valid until the next time this method is called.
	/// </summary>
	/// <param name="onlyIfNewBucket">If not null, will return a previously-captured texture if the frame and bucket hasn't changed since then.</param>
	/// <param name="isMiniview">Should be set to true if we are capturing the miniview back buffer.</param>
	public static Texture Capture(int? onlyIfNewBucket = null, bool isMiniview = false)
	{
		CaptureInfo info = (isMiniview ? s_miniviewInfo : s_info);
		if (onlyIfNewBucket.HasValue && info.LastBucket == onlyIfNewBucket && info.LastFrame == App.Director.FrameCount)
		{
			return info.RenderTarget;
		}
		App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref info.RenderTarget);
		if (App.Graphics.RenderTarget != null)
		{
			App.Graphics.RenderTarget.CopyTo(info.RenderTarget);
		}
		else
		{
			IntRect sourceRect = App.Graphics.Viewport ?? new IntRect(in IntVector2.Zero, App.Graphics.CurrentRenderSize);
			App.Graphics.CopyBackBufferTo(info.RenderTarget, sourceRect, IntVector2.Zero);
		}
		info.LastFrame = App.Director.FrameCount;
		info.LastBucket = onlyIfNewBucket;
		return info.RenderTarget;
	}
}

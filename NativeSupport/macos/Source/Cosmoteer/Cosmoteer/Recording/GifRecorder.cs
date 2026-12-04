using System.Collections.Generic;
using Cosmoteer.Gui;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Recording;

/// <summary>
/// Records gameplay video for use in exporting animated GIFs.
/// </summary>
internal static class GifRecorder
{
	public const int MIN_SECONDS = 5;

	public const int MAX_SECONDS = 30;

	public const int MIN_FRAMERATE = 10;

	public const int MAX_FRAMERATE = 60;

	public const int MIN_RESOLUTION = 160;

	public const int MAX_RESOLUTION = 640;

	private static RenderTarget? s_captureTarget;

	private static readonly Queue<RenderTarget> s_capturedFrames = new Queue<RenderTarget>();

	private static Time s_nextCaptureTime;

	/// <summary>
	/// Gets the amount of time between each frame captured.
	/// </summary>
	public static Time CaptureInterval => 1.0 / (double)Mathx.Clamp(Settings.GifRecorderFramerate, 10, 60);

	/// <summary>
	/// Gets the size of the captured video in pixels.
	/// </summary>
	public static IntVector2 CaptureSize
	{
		get
		{
			IntVector2 ret = default;
			ret.X = Mathx.Clamp(Settings.GifRecorderResolution, 160, 640);
			ret.Y = (int)Mathx.Ceiling((float)ret.X * ((float)App.Window.Size.Y / (float)App.Window.Size.X));
			return ret;
		}
	}

	/// <summary>
	/// If necessary, records the most recent frame of video.
	/// </summary>
	public static void Record()
	{
		if (!Settings.EnableGifRecorder || SaveMediaDialog.IsDisplayed)
		{
			s_captureTarget?.Dispose();
			s_captureTarget = null;
			while (s_capturedFrames.Count > 0)
			{
				s_capturedFrames.Dequeue().Dispose();
			}
		}
		else
		{
			if (App.Clock.Time < s_nextCaptureTime)
			{
				return;
			}
			s_nextCaptureTime = Mathx.Max(s_nextCaptureTime + CaptureInterval, App.Clock.Time);
			App.Graphics.UpdateOrCreateFullViewportRenderTarget(ref s_captureTarget);
			App.Graphics.CopyBackBufferTo(s_captureTarget);
			RenderTarget frame = AllocFrame();
			using (App.Graphics.PushRenderTarget(frame))
			{
				using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
				{
					s_captureTarget.SampleMode = TextureSampleMode.Linear;
					App.Graphics.SetToMaterial(s_captureTarget);
					App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
					App.Graphics.SetToMaterial(null);
				}
			}
			s_capturedFrames.Enqueue(frame);
		}
	}

	/// <summary>
	/// Returns the current buffer of recorded video frames.
	/// </summary>
	/// <param name="reset">If true, the current buffer will be reset to no longer include the returned frames.</param>
	public static Texture[] GetRecordedFrames(bool reset)
	{
		List<Texture> ret = new List<Texture>(s_capturedFrames);
		if (reset)
		{
			s_capturedFrames.Clear();
		}
		return ret.ToArray();
	}

	/// <summary>
	/// Allocates a frame, reusing an old frame if necessary.
	/// </summary>
	private static RenderTarget AllocFrame()
	{
		IntVector2 size = CaptureSize;
		if (s_capturedFrames.Count > 0 && s_capturedFrames.Peek().ActualSize != size)
		{
			while (s_capturedFrames.Count > 0)
			{
				s_capturedFrames.Dequeue().Dispose();
			}
		}
		int maxFrames = Mathx.Clamp(Settings.GifRecorderSeconds, 5, 30) * Mathx.Clamp(Settings.GifRecorderFramerate, 10, 60);
		if (s_capturedFrames.Count + 1 > maxFrames)
		{
			RenderTarget ret = s_capturedFrames.Dequeue();
			while (s_capturedFrames.Count + 1 > maxFrames)
			{
				s_capturedFrames.Dequeue().Dispose();
			}
			return ret;
		}
		return App.Graphics.CreateRenderTarget(size);
	}
}

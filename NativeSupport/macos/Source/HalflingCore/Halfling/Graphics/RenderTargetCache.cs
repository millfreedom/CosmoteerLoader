using System;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Graphics;

/// <summary>
/// Stores and manages a cache of reusable render targets.
/// </summary>
public static class RenderTargetCache
{
	private static readonly Dictionary<(IntVector2 Size, bool DepthStencil, int MipLevels), List<(RenderTarget Target, long LastFrame)>> s_cache;

	/// <summary>
	/// Static initializer.
	/// </summary>
	static RenderTargetCache()
	{
		s_cache = new Dictionary<(IntVector2, bool, int), List<(RenderTarget, long)>>();
		App.Director.DrawStarting += OnExpireCache;
	}

	/// <summary>
	/// Returns a RenderTarget of the specified size, allocating it from the cache if possible
	/// or creating it if necessary. It will NOT be cleared.
	/// </summary>
	public static RenderTarget Alloc(IntVector2 size, bool depthStencil = false, int mipLevels = 1, TextureSampleMode sampleMode = TextureSampleMode.Point, TextureUVMode uvMode = TextureUVMode.Clamp)
	{
		RenderTarget ret = _Get();
		ret.SampleMode = sampleMode;
		ret.UVMode = uvMode;
		return ret;
		RenderTarget _Get()
		{
			lock (s_cache)
			{
				(IntVector2, bool, int) key = (size, depthStencil, mipLevels);
				if (s_cache.TryGetValue(key, out List<(RenderTarget, long)> list) && list.Count > 0)
				{
					RenderTarget rt = list[0].Item1;
					list.RemoveAt(0);
					return rt;
				}
			}
			return App.Graphics.CreateRenderTarget(size, depthStencil, mipLevels);
		}
	}

	/// <summary>
	/// Returns a RenderTarget matching the current viewport size, allocating it from the cache if possible
	/// or creating it if necessary. It will NOT be cleared.
	/// </summary>
	public static RenderTarget AllocFullViewport(float scale = 1f, bool depthStencil = false, int mipLevels = 1, TextureSampleMode sampleMode = TextureSampleMode.Point, TextureUVMode uvMode = TextureUVMode.Clamp)
	{
		IntVector2 size = (IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)App.Graphics.CurrentViewportSize * scale);
		size.X = Mathx.Max(size.X, 1);
		size.Y = Mathx.Max(size.Y, 1);
		return Alloc(size, depthStencil, mipLevels, sampleMode, uvMode);
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Puts the specified RenderTarget back into the cache, allowing it to be reused later.
	/// </summary>
	public static void Release(RenderTarget target)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		(IntVector2, bool, int) key = (target.ActualSize, target.HasDepthStencil, target.MipLevels);
		lock (s_cache)
		{
			if (!s_cache.TryGetValue(key, out List<(RenderTarget, long)> list))
			{
				s_cache.Add(key, list = new List<(RenderTarget, long)>());
			}
			list.Add((target, App.Director.FrameCount));
		}
	}

	/// <summary>
	/// Called every frame to expire old render targets in the cache.
	/// </summary>
	private static void OnExpireCache(object? sender, EventArgs e)
	{
		lock (s_cache)
		{
			long curFrame = App.Director.FrameCount;
			foreach (List<(RenderTarget, long)> list in s_cache.Values)
			{
				for (int i = list.Count - 1; i >= 0; i--)
				{
					var (target, lastFrame) = list[i];
					if (curFrame >= lastFrame + 2)
					{
						target.Dispose();
						list.RemoveAt(i);
					}
				}
			}
		}
	}
}

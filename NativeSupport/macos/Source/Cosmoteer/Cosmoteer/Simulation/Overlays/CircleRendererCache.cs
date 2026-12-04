using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Simulation.Overlays;

/// <summary>
/// Stores and manages a cache of reusable CircleRenderer objects.
/// </summary>
internal static class CircleRendererCache
{
	private record struct CircleKey(CircleRenderer Prototype, float Radius, float ThicknessScale, Arc? Arc, Rect? UVRect);

	private static readonly Dictionary<CircleKey, (CircleRenderer Renderer, long LastFrame)> s_cache;

	private static readonly Queue<CircleRenderer> s_unused;

	/// <summary>
	/// Static initializer.
	/// </summary>
	static CircleRendererCache()
	{
		s_cache = new Dictionary<CircleKey, (CircleRenderer, long)>();
		s_unused = new Queue<CircleRenderer>();
		App.Director.DrawStarting += OnExpireCache;
	}

	/// <summary>
	/// Renders a circle of this type at the specified location and with the specified radius, thickness, and color.
	/// </summary>
	public static void Draw(this CircleRenderer cr, Vector2 loc, float radius, float thicknessScale = 1f, Color? colorFactor = null, Arc? arc = null, Rect? uvRect = null)
	{
		if (cr == null)
		{
			throw new ArgumentNullException("cr");
		}
		if (cr.DashCount > 0 || arc.HasValue || uvRect.HasValue)
		{
			CircleKey key = new CircleKey(cr, radius, thicknessScale, arc, uvRect);
			if (!s_cache.TryGetValue(key, out (CircleRenderer, long) cached))
			{
				if (s_unused.TryDequeue(out cached.Item1))
				{
					cached.Item1.CopyFrom(cr);
				}
				else
				{
					cached.Item1 = new CircleRenderer(cr);
				}
				cached.Item1.Thickness = cr.Thickness * thicknessScale;
				cached.Item1.InnerRadius = radius - cached.Item1.Thickness / 2f;
				if (arc.HasValue)
				{
					Arc a = arc.GetValueOrDefault();
					cached.Item1.Arc = a;
				}
				if (uvRect.HasValue)
				{
					Rect r = uvRect.GetValueOrDefault();
					cached.Item1.UVRect = r;
				}
			}
			cached.Item1.Draw(App.Graphics, loc, colorFactor ?? Color.White);
			s_cache[key] = (cached.Item1, App.Director.FrameCount);
		}
		else
		{
			float oldInnerRadius = cr.InnerRadius;
			float oldThickness = cr.Thickness;
			cr.Thickness *= thicknessScale;
			cr.InnerRadius = radius - cr.Thickness / 2f;
			cr.Draw(App.Graphics, loc, colorFactor ?? Color.White);
			cr.Thickness = oldThickness;
			cr.InnerRadius = oldInnerRadius;
		}
	}

	/// <summary>
	/// Renders a circle of this type at the specified location and with the specified radius, thickness, and color.
	/// </summary>
	public static void Draw(this CircleRenderer cr, Circle circle, float thicknessScale = 1f, Color? colorFactor = null, Arc? arc = null, Rect? uvRect = null)
	{
		cr.Draw(circle.Center, circle.Radius, thicknessScale, colorFactor, arc, uvRect);
	}

	/// <summary>
	/// Called every frame to expire old render targets in the cache.
	/// </summary>
	private static void OnExpireCache(object? sender, EventArgs e)
	{
		while (s_unused.Count > 0)
		{
			s_unused.Dequeue().Dispose();
		}
		long curFrame = App.Director.FrameCount;
		using TempList<CircleKey> toRemove = TempList<CircleKey>.Alloc();
		foreach (var (key, value) in s_cache)
		{
			if (curFrame >= value.Item2 + 2)
			{
				s_unused.Enqueue(value.Item1);
				toRemove.Add(key);
			}
		}
		foreach (CircleKey key2 in toRemove)
		{
			s_cache.Remove(key2);
		}
	}
}

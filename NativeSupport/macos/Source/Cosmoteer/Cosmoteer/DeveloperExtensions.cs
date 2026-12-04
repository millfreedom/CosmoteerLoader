using System;
using Cosmoteer.Simulation;
using Halfling.Developer;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer;

/// <summary>
/// Contains extension methods for DeveloperTools.
/// </summary>
internal static class DeveloperExtensions
{
	/// <summary>
	/// Queues a hollow rectangle to be drawn as an overlay over the simulation in world space.
	/// </summary>
	public static void DrawRect(this DeveloperTools dev, RotRect rect, Color color, SimRoot sim, Time duration = default(Time))
	{
		if (dev == null)
		{
			throw new ArgumentNullException("dev");
		}
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		dev.DrawRect(rect, color, () => sim.Viewport.WorldToViewportTransform, duration);
	}

	/// <summary>
	/// Queues a filled rectangle to be drawn as an overlay over the simulation in world space.
	/// </summary>
	public static void DrawFilledRect(this DeveloperTools dev, RotRect rect, Color color, SimRoot sim, Time duration = default(Time))
	{
		if (dev == null)
		{
			throw new ArgumentNullException("dev");
		}
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		dev.DrawFilledRect(rect, color, () => sim.Viewport.WorldToViewportTransform, duration);
	}

	/// <summary>
	/// Queues a line segment to be drawn as an overlay over the simulation in world space.
	/// </summary>
	public static void DrawLine(this DeveloperTools dev, Segment segment, Color color, SimRoot sim, Time duration = default(Time))
	{
		if (dev == null)
		{
			throw new ArgumentNullException("dev");
		}
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		dev.DrawLine(segment, color, () => sim.Viewport.WorldToViewportTransform, duration);
	}

	/// <summary>
	/// Queues a filled circle to be drawn as an overlay over the simulation in world space.
	/// </summary>
	public static void DrawCircle(this DeveloperTools dev, Circle circle, Color color, SimRoot sim, Time duration = default(Time), int sides = 32)
	{
		if (dev == null)
		{
			throw new ArgumentNullException("dev");
		}
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		dev.DrawCircle(circle, color, () => sim.Viewport.WorldToViewportTransform, duration, sides);
	}

	/// <summary>
	/// Queues a filled circle to be drawn as an overlay over the simulation in world space.
	/// </summary>
	public static void DrawFilledCircle(this DeveloperTools dev, Circle circle, Color color, SimRoot sim, Time duration = default(Time), int sides = 32)
	{
		if (dev == null)
		{
			throw new ArgumentNullException("dev");
		}
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		dev.DrawFilledCircle(circle, color, () => sim.Viewport.WorldToViewportTransform, duration, sides);
	}

	/// <summary>
	/// Queues text to be drawn as an overlay over the game, using the specified matrix to transform the specified location into viewport space.
	/// The rendered text will be rendered orthographically.
	/// </summary>
	public static void DrawText(this DeveloperTools dev, string text, Vector2 loc, Color color, SimRoot sim, Time duration = default(Time))
	{
		if (dev == null)
		{
			throw new ArgumentNullException("dev");
		}
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		dev.DrawText(text, loc, color, () => sim.Viewport.WorldToScreenTransform, duration);
	}
}

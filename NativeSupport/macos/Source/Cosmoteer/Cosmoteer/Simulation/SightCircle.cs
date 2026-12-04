using System;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// Stores information about a circle of visibility.
/// </summary>
internal class SightCircle : IComparable<SightCircle>
{
	/// <summary>
	/// The area of visibility.
	/// </summary>
	public Circle Circle { get; set; }

	/// <summary>
	/// The area of visibility on the previous tick.
	/// </summary>
	public Vector2 PrevCenter { get; set; }

	/// <summary>
	/// The visual radius of the circle as seen by the local player. (Non-deterministic.)
	/// </summary>
	public float TweenedRadius { get; set; }

	/// <summary>
	/// Gets whether this sight circle can see hidden objects within the specified contiguity index.
	/// </summary>
	public int? SeesHiddenIndex { get; set; }

	/// <summary>
	/// The object providing the visibility.
	/// </summary>
	public object Source { get; }

	/// <summary>
	/// Gets the source ship, or null if the source isn't a ship.
	/// </summary>
	public Ship? Ship => Source as Ship;

	/// <summary>
	/// The time at which the sight circle appeared.
	/// </summary>
	public Time AppearTime { get; }

	/// <summary>
	/// Gets the time at which the sight circle disappeared.
	/// </summary>
	public Time DisappearTime { get; set; } = Time.MaxValue;

	/// <summary>
	/// Gets the current alpha value for this sight circle.
	/// </summary>
	public float Alpha => Mathx.Min(Mathx.InverseLerp(AppearTime, AppearTime + GameApp.Rules.Simulation.SightCircleFadeDuration, App.Clock.Time), 1f - Mathx.InverseLerp(DisappearTime, DisappearTime + GameApp.Rules.Simulation.SightCircleFadeDuration, App.Clock.Time));

	/// <summary>
	/// Creates a SightCircle with the specified visibility circle and source object.
	/// </summary>
	public SightCircle(Circle circle, int? seesHiddenIndex, object source, Time appearTime)
	{
		Circle = circle;
		PrevCenter = circle.Center;
		TweenedRadius = circle.Radius;
		SeesHiddenIndex = seesHiddenIndex;
		Source = source;
		AppearTime = appearTime;
	}

	/// <summary>
	/// Compares this SightCircle to the specified other SightCircle.
	/// </summary>
	public int CompareTo(SightCircle? other)
	{
		if (other == null)
		{
			return 1;
		}
		return Circle.CompareTo(other.Circle);
	}
}

using System;
using Halfling.Graphics;

namespace Halfling.Developer.Profiling;

/// <summary>
/// Stores data for a single sample.
/// </summary>
public class Sample
{
	public readonly Sample? ParentSample;

	public readonly TimeSpan StartTime;

	public TimeSpan EndTime;

	public readonly string Name;

	public readonly Color Color;

	/// <summary>
	/// Creates a new Sample.
	/// </summary>
	public Sample(Sample? parentSample, TimeSpan startTime, string name, Color color)
	{
		ParentSample = parentSample;
		StartTime = startTime;
		Name = name;
		Color = color;
	}
}

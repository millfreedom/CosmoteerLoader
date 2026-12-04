using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Simulation.Overlays;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores information about a target line and its overlay info.
/// </summary>
internal readonly record struct TargetLineOverlayInfo
{
	public readonly Segment Segment;

	public readonly CappedLine CappedLine;

	/// <summary>
	/// Stores information about a target line and its overlay info.
	/// </summary>
	public TargetLineOverlayInfo(Segment Segment, CappedLine CappedLine)
	{
		this.Segment = Segment;
		this.CappedLine = CappedLine ?? throw new ArgumentNullException("CappedLine");
	}

	[CompilerGenerated]
	public void Deconstruct(out Segment Segment, out CappedLine CappedLine)
	{
		Segment = this.Segment;
		CappedLine = this.CappedLine;
	}
}

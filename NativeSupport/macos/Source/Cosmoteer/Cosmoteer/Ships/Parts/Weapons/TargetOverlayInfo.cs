using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling.Graphics;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores information about a target and its overlay info.
/// </summary>
internal readonly record struct TargetOverlayInfo
{
	public readonly ITarget Target;

	public readonly NineSlice NineSlice;

	public readonly CircleRenderer Circle;

	public readonly ISprite ReticleSprite;

	/// <summary>
	/// Stores information about a target and its overlay info.
	/// </summary>
	public TargetOverlayInfo(ITarget Target, NineSlice NineSlice, CircleRenderer Circle, ISprite ReticleSprite)
	{
		this.Target = Target ?? throw new ArgumentNullException("Target");
		this.NineSlice = NineSlice ?? throw new ArgumentNullException("NineSlice");
		this.Circle = Circle ?? throw new ArgumentNullException("Circle");
		this.ReticleSprite = ReticleSprite ?? throw new ArgumentNullException("ReticleSprite");
	}

	[CompilerGenerated]
	public void Deconstruct(out ITarget Target, out NineSlice NineSlice, out CircleRenderer Circle, out ISprite ReticleSprite)
	{
		Target = this.Target;
		NineSlice = this.NineSlice;
		Circle = this.Circle;
		ReticleSprite = this.ReticleSprite;
	}
}

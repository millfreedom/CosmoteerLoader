using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;

namespace Cosmoteer.Ships.Parts.Graphics;

/// <summary>
/// A part sub-component that provides the roof opacity as a value.
/// </summary>
internal class PartRoofOpacityValue : PartComponent, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Gets the rules for this component.
	/// </summary>
	public new PartRoofOpacityValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartRoofOpacityValueRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the current value.
	/// </summary>
	public float Value
	{
		get
		{
			float opacity = Ship?.Renderer.RoofOpacity ?? 0f;
			float t = Mathx.InverseLerp(Rules.InputRange, opacity);
			return Mathx.Lerp(Rules.OutputRange, t);
		}
	}

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ValueChanged
	{
		add
		{
			throw new NotSupportedException("RoofOpacity components cannot be used by component types that require value change notifications.");
		}
		remove
		{
			throw new NotSupportedException("RoofOpacity components cannot be used by component types that require value change notifications.");
		}
	}

	/// <summary>
	/// Creates a new PartRoofOpacityValue component.
	/// </summary>
	public PartRoofOpacityValue(PartRoofOpacityValueRules rules)
		: base(rules)
	{
	}
}

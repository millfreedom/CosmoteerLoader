using System;

namespace Halfling.Developer.Editing;

/// <summary>
/// When applied to a numeric type, the editor gui created for it will be constrained to a particular range.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public class RangedAttribute : Attribute
{
	/// <summary>
	/// Gets the lowest possible value.
	/// </summary>
	public double MinValue { get; }

	/// <summary>
	/// Gets the highest possible value.
	/// </summary>
	public double MaxValue { get; }

	/// <summary>
	/// Gets or sets whether the editor gui will show a slider instead of a text box.
	/// </summary>
	public bool HasSlider { get; set; }

	/// <summary>
	///             If a slider is shown then it will use intervals of this amount.
	/// </summary>
	public double SliderInterval { get; set; }

	/// <summary>
	/// Initializes a RangedAttribute with the specified values.
	/// No slider will be created.
	/// </summary>
	/// <param name="minValue">The lowest possible value.</param>
	/// <param name="maxValue">The highest possible value.</param>
	public RangedAttribute(double minValue, double maxValue)
	{
		MinValue = minValue;
		MaxValue = maxValue;
	}
}

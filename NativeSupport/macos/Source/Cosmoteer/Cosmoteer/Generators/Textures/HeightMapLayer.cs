using System;
using System.Threading;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// The base class for heightmap generator layers.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[ReflectiveEditing(Explicit = true)]
[EditorInstantiateSubclasses]
internal abstract class HeightMapLayer
{
	/// <summary>
	/// A range of values of the existing heightmap data in which this layer's opacity will ramp from 0 to 1.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Range<float> OpacityInRange = float.MinValue;

	/// <summary>
	/// A range of values of the existing heightmap data in which this layer's opacity will ramp from 1 to 0.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Range<float> OpacityOutRange = float.MaxValue;

	/// <summary>
	/// The name of this layer. Only used in the generator editor interface.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string Name { get; set; } = "";

	/// <summary>
	/// Whether this layer is enabled.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Enabled { get; set; } = true;

	/// <summary>
	/// The opacity of this layer.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	[Ranged(0.0, 1.0, HasSlider = true)]
	public float Opacity { get; set; } = 1f;

	/// <summary>
	/// Specifies how this layer will be applied to the previous layer's results.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public HeightMapLayerBlendMode BlendMode { get; set; }

	/// <summary>
	/// The factor applied to the values of this layer.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float HeightScale { get; set; } = 1f;

	/// <summary>
	/// Applies this layer onto the existing contents of the specified heightmap.
	/// </summary>
	public abstract void ApplyTo(Fast2DArray<float> heightmap, uint seed, CancellationToken cancellationToken, bool multithreaded);

	/// <summary>
	/// Returns the name of this object.
	/// </summary>
	public override string ToString()
	{
		if (string.IsNullOrEmpty(Name))
		{
			return GetType().Name;
		}
		return Name;
	}

	/// <summary>
	/// Applies the specified height value onto the specified heightmap, handling blending, opacity, and height scaling.
	/// </summary>
	protected void ApplyValue(float h, Fast2DArray<float> heightmap, int x, int y)
	{
		h *= HeightScale;
		float originalValue = heightmap[x, y];
		float newValue = BlendMode switch
		{
			HeightMapLayerBlendMode.Add => originalValue + h, 
			HeightMapLayerBlendMode.Subtract => originalValue - h, 
			HeightMapLayerBlendMode.Multiply => originalValue * h, 
			HeightMapLayerBlendMode.Replace => h, 
			HeightMapLayerBlendMode.Min => Mathx.Min(originalValue, h), 
			HeightMapLayerBlendMode.Max => Mathx.Max(originalValue, h), 
			_ => throw new NotSupportedException($"Unknown heightmap BlendMode '{BlendMode}'."), 
		};
		float mask = Opacity;
		mask *= Mathx.InverseLerp(OpacityInRange, originalValue);
		mask *= 1f - Mathx.InverseLerp(OpacityOutRange, originalValue);
		newValue = Mathx.Lerp(originalValue, newValue, mask);
		heightmap[x, y] = newValue;
	}
}

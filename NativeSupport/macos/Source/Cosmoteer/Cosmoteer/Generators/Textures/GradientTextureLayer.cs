using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that creates a simple color gradient across any axis.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Gradient")]
[ReflectiveEditing(Explicit = true)]
internal class GradientTextureLayer : BaseValueMapTextureLayer<object>
{
	[Serialize(Optional = true)]
	[Editable]
	public Direction GradientDirection = Direction.Right;

	[Serialize(Optional = true)]
	[Editable]
	public float GradientScale = 1f;

	/// <summary>
	/// Creates a new default-initialized GradientTextureLayer.
	/// </summary>
	public GradientTextureLayer()
	{
	}

	/// <summary>
	/// Reads a GradientTextureLayer from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public GradientTextureLayer(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Gets the value for the specified pixel.
	/// </summary>
	protected override float GetValue(int x, int y, IntVector2 textureSize, uint seed, object customData)
	{
		Vector2 nrml = Vector2.FromAngle(GradientDirection);
		float tl = _GetDist(0, 0);
		float tr = _GetDist(textureSize.X, 0);
		float bl = _GetDist(0, textureSize.Y);
		float br = _GetDist(textureSize.X, textureSize.Y);
		float min = Mathx.Min(Mathx.Min(tl, tr), Mathx.Min(bl, br));
		float max = Mathx.Max(Mathx.Max(tl, tr), Mathx.Max(bl, br));
		float d = _GetDist(x, y) / GradientScale;
		return Mathx.Lerp(-1f, 1f, Mathx.InverseLerp(min, max, d));
		float _GetDist(int xx, int yy)
		{
			return new Vector2(xx, yy).Dot(in nrml);
		}
	}
}

using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Colliders;

/// <summary>
/// Stores rules for a polygonal part collider.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PolygonCollider")]
[ReflectivePortableHashing(Explicit = true)]
internal class PolygonColliderRules : BaseColliderRules
{
	[Serialize]
	[PortableHash]
	public Vector2[] Vertices;

	/// <summary>
	/// Returns the weight of this collider.
	/// </summary>
	public override float GetWeight()
	{
		float xTimesY = 0f;
		float yTimesX = 0f;
		for (int i = 0; i < Vertices.Length; i++)
		{
			Vector2 v1 = Vertices[i];
			Vector2 v2 = Vertices[(i + 1) % Vertices.Length];
			xTimesY += v1.X * v2.Y;
			yTimesX += v1.Y * v2.X;
		}
		float area = (xTimesY - yTimesX) / 2f;
		float density = Density ?? PartRules.Density;
		return area * density;
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PolygonCollider(this);
	}
}

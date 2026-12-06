using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Common;

namespace Cosmoteer.Ships.Parts.Colliders;

/// <summary>
/// A part sub-component that creates a polygonal physics collider for the part.
/// </summary>
internal class PolygonCollider : BaseCollider
{
	private Vertices? _vertices;

	private float _shipScale;

	/// <summary>
	/// Gets the rules for this PolygonCollider.
	/// </summary>
	public new PolygonColliderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PolygonColliderRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new polygon collider part component.
	/// </summary>
	public PolygonCollider(PolygonColliderRules rules)
		: base(rules, rotationSensitive: true)
	{
	}

	/// <summary>
	/// Returns whether this collider contains the specified ship-relative point.
	/// </summary>
	public override bool ContainsPoint(Vector2 point)
	{
		point *= _shipScale;
		int pos = 0;
		int neg = 0;
		for (int i = 0; i < _vertices.Count; i++)
		{
			if (_vertices[i].X == point.X && _vertices[i].Y == point.Y)
			{
				return true;
			}
			float x1 = _vertices[i].X;
			float y1 = _vertices[i].Y;
			int i2 = ((i < _vertices.Count - 1) ? (i + 1) : 0);
			float x2 = _vertices[i2].X;
			float y2 = _vertices[i2].Y;
			float x3 = point.X;
			float y3 = point.Y;
			float d = (x3 - x1) * (y2 - y1) - (y3 - y1) * (x2 - x1);
			if (d > 0f)
			{
				pos++;
			}
			if (d < 0f)
			{
				neg++;
			}
			if (pos > 0 && neg > 0)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Adds the custom collider.
	/// </summary>
	protected override void AddCollider()
	{
		Vector2 loc = ShipLocation;
		Mathx.SinCos(ShipAngle, out var sin, out var cos);
		_vertices = new Vertices(Rules.Vertices.Length);
		_shipScale = Ship.WorldUniformScale;
		if (Part.FlipX)
		{
			for (int i = Rules.Vertices.Length - 1; i >= 0; i--)
			{
				Vector2 v = Rules.Vertices[i];
				v.X = 0f - v.X;
				v = v.RotateAroundOrigin(cos, sin) + loc;
				_vertices.Add(v * _shipScale);
			}
		}
		else
		{
			for (int j = 0; j < Rules.Vertices.Length; j++)
			{
				Vector2 v2 = Rules.Vertices[j].RotateAroundOrigin(cos, sin) + loc;
				_vertices.Add(v2 * _shipScale);
			}
		}
		Ship.Physics.AddCustomCollider(this, _vertices, GetDensity(), GetCollisionCategories(), Part);
	}

	/// <summary>
	/// Removes the custom collider.
	/// </summary>
	protected override void RemoveCollider()
	{
		Ship.Physics.RemoveCustomCollider(this);
	}
}

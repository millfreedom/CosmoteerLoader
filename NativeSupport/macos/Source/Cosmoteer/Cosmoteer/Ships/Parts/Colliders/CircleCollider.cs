using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Colliders;

/// <summary>
/// A part sub-component that creates a circular physics collider for the part.
/// </summary>
internal class CircleCollider : BaseCollider
{
	/// <summary>
	/// Gets the rules for this CircleCollider.
	/// </summary>
	public new CircleColliderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<CircleColliderRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new circle collider part component.
	/// </summary>
	public CircleCollider(CircleColliderRules rules)
		: base(rules, rotationSensitive: false)
	{
	}

	/// <summary>
	/// Returns whether this collider contains the specified ship-relative point.
	/// </summary>
	public override bool ContainsPoint(Vector2 point)
	{
		return point.DistanceSquaredTo(ShipLocation) <= Rules.Radius.Squared();
	}

	/// <summary>
	/// Adds the custom collider.
	/// </summary>
	protected override void AddCollider()
	{
		float scale = Ship.WorldUniformScale;
		Circle c = new Circle(ShipLocation * scale, Rules.Radius * scale);
		Ship.Physics.AddCustomCollider(this, c, GetDensity(), GetCollisionCategories(), Part);
	}

	/// <summary>
	/// Removes the custom collider.
	/// </summary>
	protected override void RemoveCollider()
	{
		Ship.Physics.RemoveCustomCollider(this);
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;

namespace Cosmoteer.Ships.Parts.Colliders;

/// <summary>
/// Base class for part sub-components that creates a custom physics collider for the part.
/// </summary>
internal abstract class BaseCollider : OperationalChainablePartComponent
{
	private static readonly ConditionalWeakTable<Part, List<BaseCollider>> s_partColliders = new ConditionalWeakTable<Part, List<BaseCollider>>();

	private readonly bool _rotationSensitive;

	private bool _hasCollider;

	/// <summary>
	/// Gets the rules for this BaseCollider.
	/// </summary>
	public new BaseColliderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BaseColliderRules>(base.Rules);
		}
	}

	/// <summary>
	/// Initializes a new collider part component.
	/// </summary>
	/// <param name="rotationSensitive">If true, changes in this component's rotation (in addition to location) will force the collider to be re-added.</param>
	protected BaseCollider(BaseColliderRules rules, bool rotationSensitive)
		: base(rules)
	{
		_rotationSensitive = rotationSensitive;
	}

	/// <summary>
	/// Returns whether this collider contains the specified ship-relative point.
	/// </summary>
	public abstract bool ContainsPoint(Vector2 point);

	/// <summary>
	/// Returns all of the custom colliders on the specified part.
	/// </summary>
	public static IEnumerable<BaseCollider> GetAllOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partColliders.TryGetValue(part, out List<BaseCollider> list))
		{
			return list.Where((BaseCollider c) => c.ToggleOperational);
		}
		return Enumerable.Empty<BaseCollider>();
	}

	/// <summary>
	/// Returns whether the specified part has any colliders overlapping the specified ship-relative point.
	/// </summary>
	public static bool PartHasColliderAtShipPoint(Part part, Vector2 shipPoint)
	{
		if (s_partColliders.TryGetValue(part, out List<BaseCollider> list))
		{
			foreach (BaseCollider c in list)
			{
				if (c.ToggleOperational && c.ContainsPoint(shipPoint))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified part has any colliders overlapping the specified visual world-relative point.
	/// </summary>
	public static bool PartHasColliderAtWorldPoint(Part part, Vector2 worldPoint)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Vector2 shipPoint = part.Ship.TransformPointFromWorld(worldPoint);
		return PartHasColliderAtShipPoint(part, shipPoint);
	}

	/// <summary>
	/// Returns whether the specified part has any colliders overlapping the specified deterministic world-relative point.
	/// </summary>
	public static bool PartHasColliderAtDetWorldPoint(Part part, Vector2 worldPoint)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Vector2 shipPoint = part.Ship.DetTransformPointFromWorld(worldPoint);
		return PartHasColliderAtShipPoint(part, shipPoint);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		List<BaseCollider> list = s_partColliders.GetValue(part, (Part _) => new List<BaseCollider>());
		list.Add(this);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		if (!s_partColliders.TryGetValue(part, out List<BaseCollider> list) || !list.Remove(this))
		{
			throw new InvalidOperationException("Was not associated with a part.");
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		if (Ship.Physics.Body != null)
		{
			AddCollider();
			_hasCollider = true;
			Ship.Physics.PhysicsWrapper.DestroyingBody += OnDestroyingBody;
		}
		else
		{
			Ship.Physics.PhysicsWrapper.CreatedBody += OnCreatedBody;
		}
		Ship.Parts.AddArbitraryMass(Rules.GetWeight() * Ship.UniformScale.Squared());
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		if (Ship.Physics.Body != null)
		{
			Ship.Physics.PhysicsWrapper.DestroyingBody -= OnDestroyingBody;
			RemoveCollider();
			_hasCollider = false;
		}
		else
		{
			Ship.Physics.PhysicsWrapper.CreatedBody -= OnCreatedBody;
		}
		Ship.Parts.AddArbitraryMass((0f - Rules.GetWeight()) * Ship.UniformScale.Squared());
	}

	/// <summary>
	/// Called when the ship's physics body has been created.
	/// </summary>
	private void OnCreatedBody(object? sender, EventArgs e)
	{
		Ship.Physics.PhysicsWrapper.CreatedBody -= OnCreatedBody;
		AddCollider();
		_hasCollider = true;
		Ship.Physics.PhysicsWrapper.DestroyingBody += OnDestroyingBody;
	}

	/// <summary>
	/// Called when the ship's physics body is about to be destroyed.
	/// </summary>
	private void OnDestroyingBody(object? sender, EventArgs e)
	{
		Ship.Physics.PhysicsWrapper.DestroyingBody -= OnDestroyingBody;
		RemoveCollider();
		_hasCollider = false;
		Ship.Physics.PhysicsWrapper.CreatedBody += OnCreatedBody;
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected sealed override void OnLocationChanged()
	{
		OnLocationRotationChanged();
	}

	/// <summary>
	/// Called when this part component's rotation has changed.
	/// </summary>
	protected sealed override void OnRotationChanged()
	{
		if (_rotationSensitive)
		{
			OnLocationRotationChanged();
		}
	}

	/// <summary>
	/// Called when either this component's ship-relative location or rotation has changed.
	/// </summary>
	private void OnLocationRotationChanged()
	{
		if (_hasCollider)
		{
			RemoveCollider();
			AddCollider();
		}
	}

	/// <summary>
	/// Adds the custom collider.
	/// </summary>
	protected abstract void AddCollider();

	/// <summary>
	/// Removes the custom collider.
	/// </summary>
	protected abstract void RemoveCollider();

	/// <summary>
	/// Returns the intended density for the collider.
	/// </summary>
	protected float GetDensity()
	{
		return Rules.Density ?? Part.Rules.Density;
	}

	/// <summary>
	/// Returns the intended collision categories for the collider.
	/// </summary>
	protected Category GetCollisionCategories()
	{
		return CollisionCategories.GetCollisionCategoriesFor(Part.Rules, Rules.IsHigh);
	}
}

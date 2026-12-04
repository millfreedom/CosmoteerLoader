using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Repairs;

/// <summary>
/// A single part that has been destroyed and can be repaired.
/// </summary>
internal class DestroyedPart : CommonBasePart
{
	/// <summary>
	/// Contains methods for DestroyedPartComponent that should only be called by DestroyedPart.
	/// </summary>
	public interface IDestroyedPartComponentMethods
	{
		/// <summary>
		/// Called when this component is added to a destroyed part.
		/// </summary>
		void OnAddedToPart(DestroyedPart part);

		/// <summary>
		/// Called when this component is removed from its destroyed part.
		/// </summary>
		void OnRemovedFromPart(DestroyedPart part);

		/// <summary>
		/// Called when this component's destroyed part is about to be added to a ship.
		/// </summary>
		void OnPartAttaching(Ship ship);

		/// <summary>
		/// Called when this component's destroyed part has been added to a ship.
		/// </summary>
		void OnPartAttached();

		/// <summary>
		/// Called when this component's destroyed part is about to be detached from its ship.
		/// </summary>
		void OnPartDetaching();

		/// <summary>
		/// Called when this component's destroyed part has been detached from its ship.
		/// </summary>
		void OnPartDetached(Ship ship);
	}

	private readonly List<DestroyedPartComponent> _components = new List<DestroyedPartComponent>();

	private readonly Dictionary<ID<PartComponentRules>, DestroyedPartComponent> _componentsByID = new Dictionary<ID<PartComponentRules>, DestroyedPartComponent>();

	/// <summary>
	/// Gets all of the sub-components of this blueprint part.
	/// </summary>
	public IEnumerable<DestroyedPartComponent> Components => _components;

	/// <summary>
	/// Gets the physical part matching this destroyed part, or null if there is no matching physical part.
	/// </summary>
	public Part? MatchingPhysicalPart => Ship?.Parts.GetMatchingPart(this);

	/// <summary>
	/// Gets the blueprint part matching this destroyed part, or null if there is no matching blueprint part.
	/// </summary>
	public BlueprintPart? MatchingBlueprintPart => Ship?.BlueprintParts.GetMatchingPart(this);

	/// <summary>
	/// Creates a new destroyed part record.
	/// </summary>
	public DestroyedPart(PartRules rules, IntVector2 loc, int rot, bool flipX)
		: base(rules, loc, rot, flipX)
	{
		using TempList<DestroyedPartComponent> components = TempList<DestroyedPartComponent>.Alloc();
		foreach (PartComponentRules pcr in rules.DestroyedComponents)
		{
			if (!pcr.OnlyWithRotation.HasValue || (pcr.OnlyWithRotation == rot && (!pcr.OnlyWithFlip.HasValue || pcr.OnlyWithFlip == flipX)))
			{
				components.Add(pcr.CreateDestroyedComponent());
			}
		}
		AddComponents(components);
	}

	/// <summary>
	/// Adds the specified destroyed component to this part.
	/// </summary>
	/// <remarks>
	/// When adding multiple components that may need to reference each other, use the AddComponents() method.
	/// </remarks>
	public void AddComponent(DestroyedPartComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		_components.Add(component);
		_componentsByID.Add(component.Rules.ID, component);
		((IDestroyedPartComponentMethods)component).OnAddedToPart(this);
		if (Ship != null)
		{
			((IDestroyedPartComponentMethods)component).OnPartAttaching(Ship);
			((IDestroyedPartComponentMethods)component).OnPartAttached();
		}
	}

	/// <summary>
	/// Adds the specified destroyed components to this part.
	/// </summary>
	/// <remarks>
	/// The components' OnAddedToPart() methods will be called after all components are registered
	/// so that each component can lookup the other components without worrying about order.
	/// </remarks>
	public void AddComponents(IList<DestroyedPartComponent> components)
	{
		if (components == null)
		{
			throw new ArgumentNullException("components");
		}
		for (int i = 0; i < components.Count; i++)
		{
			DestroyedPartComponent dpc = components[i];
			_components.Add(dpc);
			_componentsByID.Add(dpc.Rules.ID, dpc);
		}
		for (int j = 0; j < components.Count; j++)
		{
			IDestroyedPartComponentMethods dpcm = components[j];
			dpcm.OnAddedToPart(this);
			if (Ship != null)
			{
				dpcm.OnPartAttaching(Ship);
				dpcm.OnPartAttached();
			}
		}
	}

	/// <summary>
	/// Removes the specified destroyed component from this part.
	/// </summary>
	public void RemoveComponent(DestroyedPartComponent component)
	{
		if (component == null)
		{
			throw new ArgumentNullException("component");
		}
		_components.Remove(component);
		_componentsByID.Remove(component.Rules.ID);
		if (Ship != null)
		{
			((IDestroyedPartComponentMethods)component).OnPartDetaching();
			((IDestroyedPartComponentMethods)component).OnPartDetached(Ship);
		}
		((IDestroyedPartComponentMethods)component).OnRemovedFromPart(this);
	}

	/// <summary>
	/// Returns the destroyed component of the specified type that matches the specified ID.
	/// </summary>
	public T GetComponent<T>(ID<PartComponentRules> id) where T : class
	{
		if (_componentsByID.TryGetValue(id, out DestroyedPartComponent pc))
		{
			if (!(pc is T ret))
			{
				throw new InvalidOperationException($"Component '{id}' in part '{Rules.ID}' is not of type '{typeof(T)}'.");
			}
			return ret;
		}
		throw new InvalidOperationException($"No component named '{id}' in part '{Rules.ID}'.");
	}

	/// <summary>
	/// Returns the destroyed doors that border this destroyed part.
	/// </summary>
	public IEnumerable<DestroyedDoor> GetDestroyedDoors()
	{
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(Rect))
		{
			DestroyedDoor dd = Ship.DestroyedDoors[doorLoc];
			if (dd != null)
			{
				yield return dd;
			}
		}
	}

	/// <summary>
	/// Called when this part is about to be attached to the specified ship.
	/// </summary>
	protected sealed override void OnAttaching(Ship ship, out bool processComponentModifications)
	{
		processComponentModifications = false;
		foreach (DestroyedPartComponent dpc in _components)
		{
			((IDestroyedPartComponentMethods)dpc).OnPartAttaching(ship);
		}
	}

	/// <summary>
	/// Called when this part has been attached to a ship.
	/// </summary>
	protected sealed override void OnAttached(bool processComponentModifications)
	{
		foreach (DestroyedPartComponent dpc in _components)
		{
			((IDestroyedPartComponentMethods)dpc).OnPartAttached();
		}
	}

	/// <summary>
	/// Called when this part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnDetaching(out bool processComponentModifications)
	{
		processComponentModifications = false;
		foreach (DestroyedPartComponent dpc in _components)
		{
			((IDestroyedPartComponentMethods)dpc).OnPartDetaching();
		}
	}

	/// <summary>
	/// Called when this part has been detached from the specified ship.
	/// </summary>
	protected sealed override void OnDetached(Ship ship, bool processComponentModifications)
	{
		foreach (DestroyedPartComponent dpc in _components)
		{
			((IDestroyedPartComponentMethods)dpc).OnPartDetached(ship);
		}
	}

	/// <summary>
	/// Returns whether the ship has a door at the specified cell and travel direction.
	/// </summary>
	protected override bool ShipHasDoorAt(IntVector2 cell, TravelDirection dir)
	{
		return Ship.DestroyedDoors.HasDoorAt(cell, dir);
	}
}

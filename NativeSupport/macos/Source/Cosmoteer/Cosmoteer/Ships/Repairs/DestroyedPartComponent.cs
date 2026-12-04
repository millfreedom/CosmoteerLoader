using System;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;

namespace Cosmoteer.Ships.Repairs;

/// <summary>
/// The base class for destroyed part sub-components.
/// </summary>
internal abstract class DestroyedPartComponent : DestroyedPart.IDestroyedPartComponentMethods, IComparable<DestroyedPartComponent>
{
	/// <summary>
	/// Gets the destroyed part that contains this component.
	/// </summary>
	public DestroyedPart? Part { get; private set; }

	/// <summary>
	/// Gets the ship that contains the destroyed part containing this component.
	/// </summary>
	public Ship? Ship => Part?.Ship;

	/// <summary>
	/// Gets the simulation containing the ship that contains this component.
	/// </summary>
	public SimRoot? Sim => Part?.Sim;

	/// <summary>
	/// Gets the game containing the ship that contains this component.
	/// </summary>
	public GameRoot? Game => Part?.Game;

	/// <summary>
	/// Gets the rules for this destroyed part component.
	/// </summary>
	public PartComponentRules Rules { get; }

	/// <summary>
	/// Initializes a new destroyed part component.
	/// </summary>
	protected DestroyedPartComponent(PartComponentRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Compares this DestroyedPartComponent to the specified DestroyedPartComponent for the purposes of consistent ordering when transmitting state.
	/// </summary>
	public int CompareTo(DestroyedPartComponent? pc)
	{
		if (pc == null)
		{
			return 1;
		}
		int ret = Part.Location.CompareTo(pc.Part.Location);
		if (ret == 0)
		{
			return Rules.ID.CompareTo(pc.Rules.ID);
		}
		return ret;
	}

	/// <summary>
	/// Called when this component is added to a destroyed part.
	/// </summary>
	void DestroyedPart.IDestroyedPartComponentMethods.OnAddedToPart(DestroyedPart part)
	{
		Part = part;
		OnAddedToPart(part);
	}

	/// <summary>
	/// Called when this component is removed from its destroyed part.
	/// </summary>
	void DestroyedPart.IDestroyedPartComponentMethods.OnRemovedFromPart(DestroyedPart part)
	{
		OnRemovedFromPart(part);
		Part = null;
	}

	/// <summary>
	/// Called when this component's destroyed part is about to be added to a ship.
	/// </summary>
	void DestroyedPart.IDestroyedPartComponentMethods.OnPartAttaching(Ship ship)
	{
		OnPartAttaching(ship);
	}

	/// <summary>
	/// Called when this component's destroyed part has been added to a ship.
	/// </summary>
	void DestroyedPart.IDestroyedPartComponentMethods.OnPartAttached()
	{
		OnPartAttached();
	}

	/// <summary>
	/// Called when this component's destroyed part is about to be detached from its ship.
	/// </summary>
	void DestroyedPart.IDestroyedPartComponentMethods.OnPartDetaching()
	{
		OnPartDetaching();
	}

	/// <summary>
	/// Called when this component's destroyed part has been detached from its ship.
	/// </summary>
	void DestroyedPart.IDestroyedPartComponentMethods.OnPartDetached(Ship ship)
	{
		OnPartDetached(ship);
	}

	/// <summary>
	/// Called when this component is added to a destroyed part.
	/// </summary>
	protected virtual void OnAddedToPart(DestroyedPart part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its destroyed part.
	/// </summary>
	protected virtual void OnRemovedFromPart(DestroyedPart part)
	{
	}

	/// <summary>
	/// Called when this component's destroyed part is about to be added to a ship.
	/// </summary>
	protected virtual void OnPartAttaching(Ship ship)
	{
	}

	/// <summary>
	/// Called when this component's destroyed part has been added to a ship.
	/// </summary>
	protected virtual void OnPartAttached()
	{
	}

	/// <summary>
	/// Called when this component's destroyed part is about to be detached from its ship.
	/// </summary>
	protected virtual void OnPartDetaching()
	{
	}

	/// <summary>
	/// Called when this component's destroyed part has been detached from its ship.
	/// </summary>
	protected virtual void OnPartDetached(Ship ship)
	{
	}
}

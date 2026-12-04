using System;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling.Random;

namespace Cosmoteer.Ships.Blueprints;

/// <summary>
/// The base class for blueprint part sub-components.
/// </summary>
internal abstract class BlueprintPartComponent : IPartComponent<BlueprintPart>, BlueprintPart.IBlueprintPartComponentMethods, IComparable<BlueprintPartComponent>
{
	/// <summary>
	/// Gets the blueprint part that contains this component.
	/// </summary>
	public BlueprintPart? Part { get; private set; }

	/// <summary>
	/// Gets the ship that contains the blueprint part containing this component.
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

	public Rand Rand => Ship?.Rand ?? throw new Exception("Not attached to a ship.");

	/// <summary>
	/// Gets the rules for this blueprint part component.
	/// </summary>
	public PartComponentRules Rules { get; }

	/// <summary>
	/// Initializes a new blueprint part component.
	/// </summary>
	protected BlueprintPartComponent(PartComponentRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Should be called when the PartUIToggleStates for this component's part have been changed.
	/// </summary>
	public virtual void OnPartUIToggleStatesChanged()
	{
	}

	/// <summary>
	/// Compares this BlueprintPartComponent to the specified BlueprintPartComponent for the purposes of consistent ordering when transmitting state.
	/// </summary>
	public int CompareTo(BlueprintPartComponent? pc)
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
	/// Called when this component is added to a blueprint part.
	/// </summary>
	void BlueprintPart.IBlueprintPartComponentMethods.OnAddedToPart(BlueprintPart part)
	{
		Part = part;
		OnAddedToPart(part);
	}

	/// <summary>
	/// Called when this component is removed from its blueprint part.
	/// </summary>
	void BlueprintPart.IBlueprintPartComponentMethods.OnRemovedFromPart(BlueprintPart part)
	{
		OnRemovedFromPart(part);
		Part = null;
	}

	/// <summary>
	/// Called when this component's blueprint part is about to be added to a ship.
	/// </summary>
	void BlueprintPart.IBlueprintPartComponentMethods.OnPartAttaching(Ship ship)
	{
		OnPartAttaching(ship);
	}

	/// <summary>
	/// Called when this component's blueprint part has been added to a ship.
	/// </summary>
	void BlueprintPart.IBlueprintPartComponentMethods.OnPartAttached()
	{
		OnPartAttached();
	}

	/// <summary>
	/// Called when this component's blueprint part is about to be detached from its ship.
	/// </summary>
	void BlueprintPart.IBlueprintPartComponentMethods.OnPartDetaching()
	{
		OnPartDetaching();
	}

	/// <summary>
	/// Called when this component's blueprint part has been detached from its ship.
	/// </summary>
	void BlueprintPart.IBlueprintPartComponentMethods.OnPartDetached(Ship ship)
	{
		OnPartDetached(ship);
	}

	/// <summary>
	/// Called when this component is added to a blueprint part.
	/// </summary>
	protected virtual void OnAddedToPart(BlueprintPart part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its blueprint part.
	/// </summary>
	protected virtual void OnRemovedFromPart(BlueprintPart part)
	{
	}

	/// <summary>
	/// Called when this component's blueprint part is about to be added to a ship.
	/// </summary>
	protected virtual void OnPartAttaching(Ship ship)
	{
	}

	/// <summary>
	/// Called when this component's blueprint part has been added to a ship.
	/// </summary>
	protected virtual void OnPartAttached()
	{
	}

	/// <summary>
	/// Called when this component's blueprint part is about to be detached from its ship.
	/// </summary>
	protected virtual void OnPartDetaching()
	{
	}

	/// <summary>
	/// Called when this component's blueprint part has been detached from its ship.
	/// </summary>
	protected virtual void OnPartDetached(Ship ship)
	{
	}
}

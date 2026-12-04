using System;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;

namespace Cosmoteer.Ships.Blueprints.Graphics;

/// <summary>
/// The base class for BlueprintPart components that render graphics onto the ship's blueprints.
/// </summary>
internal abstract class BaseBlueprintPartGraphicsComponent : BlueprintPartComponent
{
	private bool _graphicsCreated;

	/// <summary>
	/// Gets whether these graphics are currently visible in the ship's blueprints.
	/// </summary>
	public bool IsVisible => _graphicsCreated;

	/// <summary>
	/// Initializes a new BaseBlueprintPartGraphicsComponent component.
	/// </summary>
	protected BaseBlueprintPartGraphicsComponent(PartComponentRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Refreshes the visibility of this component's graphics given the specified mode.
	/// Must be called at least once before any blueprints will be rendered.
	/// </summary>
	public void RefreshVisibility(BlueprintGraphicsMode mode)
	{
		bool visible = GetIsVisible(mode);
		if (visible && !_graphicsCreated)
		{
			CreateGraphics();
			_graphicsCreated = true;
		}
		else if (!visible && _graphicsCreated)
		{
			DestroyGraphics();
			_graphicsCreated = false;
		}
	}

	/// <summary>
	/// Returns whether the blueprint graphics should be visible given the specified mode.
	/// </summary>
	private bool GetIsVisible(BlueprintGraphicsMode mode)
	{
		switch (mode)
		{
		case BlueprintGraphicsMode.Full:
			return true;
		case BlueprintGraphicsMode.Delta:
			if (Part.MatchingPhysicalPart == null)
			{
				return Part.MatchingDestroyedPart == null;
			}
			return false;
		default:
			throw new ArgumentOutOfRangeException("mode", mode, null);
		}
	}

	/// <summary>
	/// Called when this component's blueprint part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		if (Ship.OptionalBlueprintRenderer != null && Sim != null)
		{
			RefreshVisibility(Sim.Overlays.BlueprintGraphicsMode);
		}
	}

	/// <summary>
	/// Called when this component's blueprint part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		if (_graphicsCreated)
		{
			DestroyGraphics();
			_graphicsCreated = false;
		}
	}

	/// <summary>
	/// Will be called when the blueprint graphics should be created.
	/// </summary>
	protected abstract void CreateGraphics();

	/// <summary>
	/// Will be called when the blueprint graphics should be destroyed.
	/// </summary>
	protected abstract void DestroyGraphics();
}

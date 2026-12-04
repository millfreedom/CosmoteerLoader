using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Cosmoteer.Ships.Parts.Overlays;

/// <summary>
/// The base class for part components that render overlays when the part or its ship is selected.
/// </summary>
internal abstract class PartOverlay : OperationalPartComponent
{
	private static readonly ConditionalWeakTable<Part, List<PartOverlay>> s_partOverlays = new ConditionalWeakTable<Part, List<PartOverlay>>();

	private static readonly ConditionalWeakTable<Ship, List<PartOverlay>> s_shipOverlays = new ConditionalWeakTable<Ship, List<PartOverlay>>();

	/// <summary>
	/// Gets the rules for this PartOverlay component.
	/// </summary>
	public new PartOverlayRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartOverlayRules>(base.Rules);
		}
	}

	/// <summary>
	/// Initializes a new PartOverlay component.
	/// </summary>
	protected PartOverlay(PartOverlayRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Renders the underlay.
	/// </summary>
	public virtual void DrawUnderlay(float camScale)
	{
	}

	/// <summary>
	/// Renders the overlay.
	/// </summary>
	public virtual void DrawOverlay(float camScale)
	{
	}

	/// <summary>
	/// Fills the specified collection with all of the PartOverlay components on the specified part.
	/// Only returns those components whose RenderWhenPartSelected is true.
	/// </summary>
	public static void GetAllOnPart(Part part, ICollection<PartOverlay> overlays)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (overlays == null)
		{
			throw new ArgumentNullException("overlays");
		}
		if (s_partOverlays.TryGetValue(part, out List<PartOverlay> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				overlays.Add(list[i]);
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all of the PartOverlay components on the specified ship.
	/// Only returns those components whose RenderWhenShipSelected is true.
	/// </summary>
	public static void GetAllOnShip(Ship ship, ICollection<PartOverlay> overlays)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (overlays == null)
		{
			throw new ArgumentNullException("overlays");
		}
		if (s_shipOverlays.TryGetValue(ship, out List<PartOverlay> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				overlays.Add(list[i]);
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.RenderWhenPartSelected)
		{
			List<PartOverlay> list = s_partOverlays.GetValue(part, (Part _) => new List<PartOverlay>());
			list.Add(this);
		}
		OnAddedToPart3(part);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected virtual void OnAddedToPart3(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (Rules.RenderWhenPartSelected && (!s_partOverlays.TryGetValue(part, out List<PartOverlay> list) || !list.Remove(this)))
		{
			throw new InvalidOperationException("Wasn't associated with the part.");
		}
		OnRemovedFromPart3(part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart3(Part part)
	{
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected sealed override void OnPartAttaching(Ship ship)
	{
		if (Rules.RenderWhenShipSelected)
		{
			List<PartOverlay> list = s_shipOverlays.GetValue(ship, (Ship _) => new List<PartOverlay>());
			list.Add(this);
		}
		OnPartAttaching2(ship);
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected virtual void OnPartAttaching2(Ship ship)
	{
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetached(Ship ship)
	{
		if (Rules.RenderWhenShipSelected && (!s_shipOverlays.TryGetValue(ship, out List<PartOverlay> list) || !list.Remove(this)))
		{
			throw new InvalidOperationException("Wasn't associated with the ship.");
		}
		OnPartDetached2(ship);
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected virtual void OnPartDetached2(Ship ship)
	{
	}
}

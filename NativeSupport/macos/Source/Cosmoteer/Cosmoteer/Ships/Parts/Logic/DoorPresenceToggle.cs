using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Doors;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part sub-component that is toggled depending on the existence of a door adjacent to the part.
/// </summary>
internal class DoorPresenceToggle : PartComponent, IPartComponentToggle, IComponentToggleProvider
{
	/// <summary>
	/// Gets the rules for this door presence toggle.
	/// </summary>
	public new DoorPresenceToggleRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<DoorPresenceToggleRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Creates a new DoorPresenceToggle component.
	/// </summary>
	public DoorPresenceToggle(DoorPresenceToggleRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		DoorLocation doorLoc = GetDoorLocation();
		if (Ship.Doors.HasDoorAt(doorLoc))
		{
			IsToggleOn = true;
			Ship.Doors.RegisterDoorRemoveHandler(doorLoc, OnDoorRemoved);
		}
		else
		{
			IsToggleOn = false;
			Ship.Doors.RegisterDoorAddHandler(doorLoc, OnDoorAdded);
		}
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		DoorLocation doorLoc = GetDoorLocation();
		if (IsToggleOn)
		{
			IsToggleOn = false;
			Ship.Doors.UnregisterDoorRemoveHandler(doorLoc, OnDoorRemoved);
		}
		else
		{
			Ship.Doors.UnregisterDoorAddHandler(doorLoc, OnDoorAdded);
		}
	}

	/// <summary>
	/// Called when a door is added in the location that we care about.
	/// </summary>
	private void OnDoorAdded(Door obj)
	{
		IsToggleOn = true;
		DoorLocation doorLoc = GetDoorLocation();
		Ship.Doors.UnregisterDoorAddHandler(doorLoc, OnDoorAdded);
		Ship.Doors.RegisterDoorRemoveHandler(doorLoc, OnDoorRemoved);
	}

	/// <summary>
	/// Called when a door is removed from the location that we care about.
	/// </summary>
	private void OnDoorRemoved(Door obj)
	{
		IsToggleOn = false;
		DoorLocation doorLoc = GetDoorLocation();
		Ship.Doors.UnregisterDoorRemoveHandler(doorLoc, OnDoorRemoved);
		Ship.Doors.RegisterDoorAddHandler(doorLoc, OnDoorAdded);
	}

	/// <summary>
	/// Returns the location of the door we care about.
	/// </summary>
	private DoorLocation GetDoorLocation()
	{
		IntVector2 cell = Part.Rules.GetShipRelativeCell(Rules.AdjacentCell, Part.Location, Part.Rotation, Part.FlipX);
		return DoorLocation.BetweenRectAndCell(Part.Rect, cell);
	}
}

using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// The base class for doors that allow passage through the walls of a ship.
/// </summary>
internal abstract class CommonBaseDoor : CommonBaseDoorsManager<CommonBaseDoor, Cosmoteer.Ships.Parts.CommonBasePart>.ICommonBaseDoorMembers, IGameObjectToolTip
{
	private Ship? p_ship;

	/// <summary>
	/// Gets the ship that contains this door.
	/// </summary>
	public Ship? Ship => p_ship;

	/// <summary>
	/// Gets or sets the ship that contains this door.
	/// </summary>
	Ship? CommonBaseDoorsManager<CommonBaseDoor, Cosmoteer.Ships.Parts.CommonBasePart>.ICommonBaseDoorMembers.Ship
	{
		set
		{
			if (value != p_ship)
			{
				if (p_ship != null)
				{
					OnDetaching();
				}
				p_ship = value;
				if (p_ship != null)
				{
					OnAttached();
				}
			}
		}
	}

	/// <summary>
	/// Gets the SimRoot that contains this door.
	/// </summary>
	public SimRoot? Sim => Ship?.Sim;

	/// <summary>
	/// Gets the GameRoot that contains this door.
	/// </summary>
	public GameRoot? Game => Ship?.Game;

	/// <summary>
	/// Gets the location of this door on the ship.
	/// </summary>
	public DoorLocation Location { get; }

	/// <summary>
	/// Gets the ship-relative location of the center of this door.
	/// </summary>
	public Vector2 LocalCenter => Location.Center;

	/// <summary>
	/// Gets the world-relative location of the center of this door.
	/// </summary>
	public Vector2 WorldCenter => Ship.TransformPointToWorld(LocalCenter);

	/// <summary>
	/// Gets the deterministic world-relative location of the center of this door.
	/// </summary>
	public Vector2 DetWorldCenter => Ship.DetTransformPointToWorld(LocalCenter);

	/// <summary>
	/// Gets the rules for this door.
	/// </summary>
	public DoorRules Rules { get; }

	/// <summary>
	/// Gets the text to display on the tool-tip.
	/// </summary>
	ITextProvider IGameObjectToolTip.ToolTipText => Rules.GetTooltipText();

	/// <summary>
	/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
	/// </summary>
	RotRect IGameObjectToolTip.WorldRect => Ship.TransformShapeToWorld(RotRect.CenteredOn(Location.Center, in Vector2.One, Direction.Zero));

	/// <summary>
	/// Gets whether this game object should display a tool-tip.
	/// </summary>
	bool IGameObjectToolTip.IsValid => Game != null;

	/// <summary>
	/// Initializes a new CommonBaseDoor.
	/// </summary>
	protected CommonBaseDoor(DoorRules rules, DoorLocation loc)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Location = loc;
		Rules = rules;
	}

	/// <summary>
	/// Returns the string representation of this door.
	/// </summary>
	public override string ToString()
	{
		return $"{{{Rules.ID}; Location={Location}}}";
	}

	/// <summary>
	/// Called when this door is attached to a ship.
	/// </summary>
	protected virtual void OnAttached()
	{
	}

	/// <summary>
	/// Called when this door is about to be detached from a ship.
	/// </summary>
	protected virtual void OnDetaching()
	{
	}
}

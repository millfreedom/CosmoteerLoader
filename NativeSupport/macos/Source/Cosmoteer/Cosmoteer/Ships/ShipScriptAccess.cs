using System;
using Cosmoteer.Data;
using Cosmoteer.Scripting;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;

namespace Cosmoteer.Ships;

/// <summary>
/// Exposes readonly ship data to game scripts.
/// </summary>
[ScriptAccessible]
public class ShipScriptAccess
{
	private readonly Ship _ship;

	public string Name => _ship.Metadata.PlainShipName;

	public int PlayerIndex => _ship.Metadata.PlayerIndex;

	public Vector2 Location => _ship.DetWorldCenter;

	public Direction Rotation => _ship.DetRotation;

	public Direction ForwardRotation => Rotation + (float)_ship.FlightDirection;

	public float Radius => _ship.WorldBoundingRadius;

	public Vector2 LinearVelocity => _ship.Physics.Body.LinearVelocity;

	public float AngularVelocity => _ship.Physics.Body.AngularVelocity;

	public int Parts => _ship.Parts.Count;

	public int CrewAssigned => _ship.Crew.Assigned.Count;

	public int CrewOnShip => _ship.Crew.OnShip.Count;

	public bool IsEnemiesWithLocalPlayer => _ship.IsEnemiesWithLocalPlayer;

	public bool CanBeAttackedByLocalPlayer => _ship.CanBeAttackedByLocalPlayer;

	public bool IsLocalPlayerShip => _ship.IsLocalPlayerShip;

	public bool IsSignificant => _ship.IsSignificant;

	public int Value => _ship.TotalPhysicalValue;

	public ShipScriptAccess? TargetShip => (_ship.Commands.CurConfirmedCommand as AttackCommand)?.Target.ScriptAccess;

	public ShipScriptAccess? FollowShip => (_ship.Commands.CurConfirmedCommand as FollowCommand)?.Target.ScriptAccess;

	public bool NeedsRepairs => _ship.NeedsRepairs;

	public bool ConstructionAllowed => _ship.IsConstructionLegal;

	public bool IsInNebula => _ship.Nebulas.Count > 0;

	public Vector2 Destination => _ship.Commands.CurConfirmedCommand?.GetDestination().Location ?? Location;

	public Direction? DestinationRotation => _ship.Commands.CurConfirmedCommand?.GetDestination().Rotation;

	public int RemainingCommandPoints => _ship.Commands.CommandPointsRemaining;

	public string? CommandType
	{
		get
		{
			Command curCommand = _ship.Commands.CurConfirmedCommand;
			if (curCommand != null && !curCommand.IsValid())
			{
				return null;
			}
			if (curCommand is MoveCommand)
			{
				return "move";
			}
			if (curCommand is AttackCommand)
			{
				return "attack";
			}
			return null;
		}
	}

	/// <summary>
	/// Creates a new ShipScriptAccess for the specified ship.
	/// </summary>
	internal ShipScriptAccess(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		_ship = ship;
	}

	public bool HasParts(string partCategory)
	{
		return _ship.Parts.HasPartsInCategory(new ID<PartCategory>(partCategory));
	}

	public bool IsEnemiesWith(ShipScriptAccess ship)
	{
		return _ship.IsEnemiesWith(ship._ship);
	}

	public bool CanBeAttackedBy(ShipScriptAccess ship)
	{
		return _ship.CanBeAttackedBy(ship._ship);
	}

	public bool HasBlueprintPartsInCategory(string category)
	{
		return _ship.BlueprintParts.HasPartsInCategory(new ID<PartCategory>(category));
	}

	public bool HasStatus(string idString, bool requireTicking = false)
	{
		ID<StatusType> id = new ID<StatusType>(idString);
		StatusType statusType = GameApp.Rules.Statuses[id];
		return _ship.Statuses.GetStatusCount(statusType, requireTicking) > 0;
	}

	public bool HasStatusValue(string idString, float minValue)
	{
		ID<StatusType> id = new ID<StatusType>(idString);
		StatusType statusType = GameApp.Rules.Statuses[id];
		return _ship.Statuses.HasStatus(statusType, minValue);
	}
}

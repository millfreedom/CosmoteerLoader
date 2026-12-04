using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Ships.Commands;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Formations;

/// <summary>
/// A formation that has been created and saved by the player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CustomFormation : Formation
{
	/// <summary>
	/// Stores information about a particular ship in the formation.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private readonly struct ShipInfo(ObjectID preferredShipID, ObjectID? followsID, int? followsIndex, float? followRadius, bool useWorldRelativeFollowAngle, Direction followAngle, FollowRotationMode followRotationMode, Direction followRot)
	{
		[Serialize]
		public readonly ObjectID PreferredShipID = preferredShipID;

		[Serialize]
		public readonly ObjectID? FollowsID = followsID;

		[Serialize]
		public readonly int? FollowsIndex = followsIndex;

		[Serialize]
		public readonly float? FollowRadius = followRadius;

		[Serialize]
		public readonly bool UseWorldRelativeFollowAngle = useWorldRelativeFollowAngle;

		[Serialize]
		public readonly Direction FollowAngle = followAngle;

		[Serialize]
		public readonly FollowRotationMode FollowRotationMode = followRotationMode;

		[Serialize]
		public readonly Direction FollowRotation = followRot;
	}

	[Serialize(Alias = "Ships", ReadContentOnly = true)]
	private readonly List<ShipInfo> _ships = new List<ShipInfo>();

	/// <summary>
	/// Puts the specified ships into formation.
	/// </summary>
	public override MPInput MakeFormationInput(IEnumerable<Ship> ships, CollisionAvoidanceFlags collisionAvoidance, bool playSound)
	{
		MPMultiInput mpInput = new MPMultiInput();
		TempList<Ship> remaining = TempList<Ship>.Alloc();
		TempList<Ship> added;
		try
		{
			added = TempList<Ship>.Alloc();
			try
			{
				remaining.AddRange(ships);
				if (remaining.Count <= 1)
				{
					return mpInput;
				}
				remaining.Sort(_CompareShips);
				MPEnqueueCommandsInput mpCmdsInput = new MPEnqueueCommandsInput(append: false, playSound);
				MPMultiInput mpClearInput = new MPMultiInput();
				for (int i = 0; i < _ships.Count; i++)
				{
					if (remaining.Count <= 0)
					{
						break;
					}
					ShipInfo si = _ships[i];
					Ship ship = _PullRemainingShip(si.PreferredShipID);
					Ship target = _GetTargetShip(si.FollowsID, si.FollowsIndex);
					if (target != null)
					{
						FollowCommand fc = new FollowCommand(ship, ship.Commands.AllocLocalCommandID(), target, collisionAvoidance, isTentative: false);
						fc.FollowRadius = si.FollowRadius;
						fc.UseWorldRelativeFollowAngle = si.UseWorldRelativeFollowAngle;
						fc.FollowAngle = (si.UseWorldRelativeFollowAngle ? si.FollowAngle : (si.FollowAngle + (Angle)target.FlightDirection));
						fc.RotationMode = si.FollowRotationMode;
						fc.Rotation = ((si.FollowRotationMode == FollowRotationMode.TargetRotationRelative) ? (si.FollowRotation + (Angle)target.FlightDirection) : si.FollowRotation);
						mpCmdsInput.Commands.Add(fc);
					}
					else if (ship.Commands.CurDisplayedCommand is FollowCommand)
					{
						mpClearInput.SubInputs.Add(MPRemoveCommandInput.ClearCommands(ship, autoCancelSalvageJobs: true));
					}
					else
					{
						mpInput.SubInputs.Add(new MPMakeLeadShipInput(ship));
					}
				}
				if (!mpClearInput.IsEmpty)
				{
					mpInput.SubInputs.Add(mpClearInput);
				}
				if (!mpCmdsInput.IsEmpty)
				{
					mpInput.SubInputs.Add(mpCmdsInput);
				}
				return mpInput;
			}
			finally
			{
				if (added != null)
				{
					((IDisposable)added).Dispose();
				}
			}
		}
		finally
		{
			if (remaining != null)
			{
				((IDisposable)remaining).Dispose();
			}
		}
		static int _CompareShips(Ship s1, Ship s2)
		{
			int res = s2.Parts.Mass.CompareTo(s1.Parts.Mass);
			if (res != 0)
			{
				return res;
			}
			return s1.UniqueID.CompareTo(s2.UniqueID);
		}
		Ship? _GetTargetShip(ObjectID? id, int? index)
		{
			if (id.HasValue)
			{
				Ship ret = added.Find((Ship s) => s.UniqueID == id.Value);
				if (ret != null)
				{
					return ret;
				}
			}
			if (index.HasValue && index.Value < added.Count)
			{
				return added[index.Value];
			}
			return null;
		}
		Ship _PullRemainingShip(ObjectID preferredShipID)
		{
			int i2 = remaining.FindIndex((Ship s) => s.UniqueID == preferredShipID);
			if (i2 < 0)
			{
				i2 = 0;
			}
			Ship ret = remaining[i2];
			remaining.RemoveAt(i2);
			added.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Creates a new CustomFormation from the current formation of the specified ships.
	/// </summary>
	public static CustomFormation? CreateFrom(IEnumerable<Ship> ships)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		using (TempList<Ship> sorted = TempList<Ship>.Alloc())
		{
			sorted.AddRange(ships);
			if (sorted.Count <= 1)
			{
				return null;
			}
			sorted.Sort(_CompareShips);
			CustomFormation ret = new CustomFormation();
			for (int i = 0; i < sorted.Count; i++)
			{
				Ship ship = sorted[i];
				if (ship.Commands.CurDisplayedCommand is FollowCommand { IsFormation: not false } fc && sorted.Contains(fc.Target))
				{
					ShipInfo si = new ShipInfo(ship.UniqueID, fc.Target.UniqueID, sorted.IndexOf(fc.Target), fc.FollowRadius, fc.UseWorldRelativeFollowAngle, fc.UseWorldRelativeFollowAngle ? fc.FollowAngle.Value : (fc.FollowAngle.Value - (Angle)fc.Target.FlightDirection), fc.RotationMode, (fc.RotationMode == FollowRotationMode.TargetRotationRelative) ? (fc.Rotation.Value - (Angle)fc.Target.FlightDirection) : fc.Rotation.Value);
					ret._ships.Add(si);
				}
				else
				{
					ShipInfo si2 = new ShipInfo(ship.UniqueID, null, null, 0f, useWorldRelativeFollowAngle: false, Direction.Zero, FollowRotationMode.TargetRotationRelative, Direction.Zero);
					ret._ships.Add(si2);
				}
			}
			return ret;
		}
		static int _CompareShips(Ship s1, Ship s2)
		{
			if (s1.Commands.IsFollowingInFormationDisplayed(s2))
			{
				return 1;
			}
			if (s2.Commands.IsFollowingInFormationDisplayed(s1))
			{
				return -1;
			}
			int res = s1.Metadata.FormationOrder.CompareTo(s2.Metadata.FormationOrder);
			if (res != 0)
			{
				return res;
			}
			res = s2.Parts.Mass.CompareTo(s1.Parts.Mass);
			if (res != 0)
			{
				return res;
			}
			return s1.UniqueID.CompareTo(s2.UniqueID);
		}
	}
}

using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Formations;

/// <summary>
/// A formation that organizes ships into a line with the slowest ship in the center.
/// The wings on each side of the center ship may be angled.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Line")]
[ReflectivePortableHashing(Explicit = true)]
internal class LineFormation : BuiltInFormation
{
	[Serialize]
	[PortableHash]
	public float RadiusFactor;

	[Serialize(Optional = true)]
	[PortableHash]
	public Direction LeftWingAngle = Direction.Up;

	[Serialize(Optional = true)]
	[PortableHash]
	public Direction RightWingAngle = Direction.Down;

	/// <summary>
	/// Puts the specified ships into formation.
	/// </summary>
	public override MPInput MakeFormationInput(IEnumerable<Ship> ships, CollisionAvoidanceFlags collisionAvoidance, bool playSound)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		MPMultiInput mpInput = new MPMultiInput();
		using (TempList<Ship> sorted = TempList<Ship>.Alloc())
		{
			sorted.AddRange(ships);
			if (sorted.Count <= 1)
			{
				return mpInput;
			}
			sorted.Sort(_CompareShips);
			Ship leadShip = sorted[0];
			if (leadShip.Commands.CurDisplayedCommand is FollowCommand)
			{
				mpInput.SubInputs.Add(MPRemoveCommandInput.ClearCommands(leadShip, autoCancelSalvageJobs: true));
			}
			else
			{
				mpInput.SubInputs.Add(new MPMakeLeadShipInput(leadShip));
			}
			float prevRadiusA = leadShip.WorldBoundingRadius;
			float prevRadiusB = leadShip.WorldBoundingRadius;
			float totalDistA = 0f;
			float totalDistB = 0f;
			MPEnqueueCommandsInput mpCmdsInput = new MPEnqueueCommandsInput(append: false, playSound);
			for (int i = 1; i < sorted.Count; i++)
			{
				bool isWingA = i % 2 == 1;
				Ship ship = sorted[i];
				float radius = ship.WorldBoundingRadius;
				float prevRadius = (isWingA ? prevRadiusA : prevRadiusB);
				float addedDist = radius + prevRadius + RadiusFactor * Mathx.Max(radius, prevRadius);
				if (isWingA)
				{
					totalDistA += addedDist;
				}
				else
				{
					totalDistB += addedDist;
				}
				FollowCommand fc = new FollowCommand(ship, ship.Commands.AllocLocalCommandID(), leadShip, collisionAvoidance, isTentative: false);
				fc.FollowRadius = (isWingA ? totalDistA : totalDistB);
				fc.FollowAngle = (isWingA ? RightWingAngle : LeftWingAngle) + (Angle)leadShip.FlightDirection;
				fc.Rotation = leadShip.FlightDirection - (Angle)ship.FlightDirection;
				fc.RotationMode = FollowRotationMode.TargetRotationRelative;
				mpCmdsInput.Commands.Add(fc);
				if (isWingA)
				{
					prevRadiusA = radius;
				}
				else
				{
					prevRadiusB = radius;
				}
			}
			mpInput.SubInputs.Add(mpCmdsInput);
			return mpInput;
		}
		static int _CompareShips(Ship s1, Ship s2)
		{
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

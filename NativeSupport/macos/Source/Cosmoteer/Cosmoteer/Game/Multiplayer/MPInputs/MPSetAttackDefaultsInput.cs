using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the attack defaults of a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetDefaultAttackRadius")]
internal class MPSetAttackDefaultsInput : MPInput
{
	/// <summary>
	/// Gets the ship whose default attack radius will be changed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the new default attack info for the ship, or null if it shouldn't have one.
	/// </summary>
	[Serialize]
	public AttackCommandDefaultInfo DefaultAttackInfo { get; private set; }

	/// <summary>
	/// Creates a new MPSetAttackDefaultsInput that sets the specified ship's default attack infos.
	/// </summary>
	public MPSetAttackDefaultsInput(Ship ship, AttackCommandDefaultInfo attackCommandDefaultInfo)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		DefaultAttackInfo = attackCommandDefaultInfo;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		if (Ship.ExistsInSim(game.Sim))
		{
			MPValue<float?> defAttackRadius = Ship.Metadata.DefaultAttackRadius;
			defAttackRadius.Displayed = DefaultAttackInfo.EdgeToEdgeFollowRadius;
			Ship.Metadata.DefaultAttackRadius = defAttackRadius;
			MPValue<Direction?> defAttackRot = Ship.Metadata.DefaultAttackRotation;
			defAttackRot.Displayed = DefaultAttackInfo.Rotation;
			Ship.Metadata.DefaultAttackRotation = defAttackRot;
			MPValue<Direction?> defAttackFollowAngle = Ship.Metadata.DefaultAttackFollowAngle;
			defAttackFollowAngle.Displayed = DefaultAttackInfo.FollowAngle;
			Ship.Metadata.DefaultAttackFollowAngle = defAttackFollowAngle;
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship != null && (force || (Ship.Commands.IsCommandableBy(playerIndex) && Ship.ExistsInSim(game.Sim, falseIfNoParts: false))))
		{
			Ship.Metadata.DefaultAttackRadius = new MPValue<float?>(DefaultAttackInfo.EdgeToEdgeFollowRadius);
			Ship.Metadata.DefaultAttackRotation = new MPValue<Direction?>(DefaultAttackInfo.Rotation);
			Ship.Metadata.DefaultAttackFollowAngle = new MPValue<Direction?>(DefaultAttackInfo.FollowAngle);
		}
	}
}

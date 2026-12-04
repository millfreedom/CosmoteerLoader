using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the home ship of a set of crew.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetCrewHomeShip")]
internal class MPSetCrewHomeShipInput : MPInput
{
	/// <summary>
	/// Gets a modifiable list of crews that should be assigned to the home ship.
	/// </summary>
	[Serialize(ReadContentOnly = true)]
	public List<CrewSoul?> Crews { get; } = new List<CrewSoul>();

	/// <summary>
	/// Gets the home ship to which the crew should be assigned.
	/// </summary>
	[Serialize]
	public Ship? HomeShip { get; private set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty
	{
		get
		{
			if (Crews.Count != 0)
			{
				return HomeShip == null;
			}
			return true;
		}
	}

	/// <summary>
	/// Needed for deserialization.
	/// </summary>
	private MPSetCrewHomeShipInput()
	{
	}

	/// <summary>
	/// Creates a new MPSetCrewHomeShipInput that sets the specified ship to be the assigned home of the specified crew.
	/// </summary>
	public MPSetCrewHomeShipInput(IEnumerable<CrewSoul> crew, Ship homeShip)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (homeShip == null)
		{
			throw new ArgumentNullException("homeShip");
		}
		Crews.AddRange(crew);
		HomeShip = homeShip;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (HomeShip == null || !HomeShip.ExistsInSim(game.Sim) || (!HomeShip.Commands.CanExecuteCrewCommandsFromLocalPlayer && !HomeShip.IsAlliesWith(playerIndex) && (!HomeShip.IsJunk || !HomeShip.Crew.Assigned.All((CrewSoul crewSoul) => crewSoul.PlayerIndex == playerIndex))))
		{
			return;
		}
		int additionalCrew = Enumerable.Count(Crews, (CrewSoul crewSoul) =>
		{
			Ship ship = crewSoul?.HomeShip;
			return ship != null && ship.Metadata.PlayerIndex != HomeShip.Metadata.PlayerIndex;
		});
		int maxAdditionalCrew = game.Sim.Mode.GetMaxAdditionalPlayerCrew(HomeShip.Metadata.PlayerIndex);
		if (additionalCrew > maxAdditionalCrew)
		{
			return;
		}
		foreach (CrewSoul c in Crews)
		{
			if (c?.HomeShip == null || !c.HomeShip.ExistsInSim(game.Sim) || !c.HomeShip.Commands.CanExecuteCrewCommandsFrom(playerIndex) || c.HomeShip.DetWorldBoundingCircle.DistanceTo(HomeShip.DetWorldBoundingCircle) > c.Rules.LoseHomeShipWarningDistance)
			{
				continue;
			}
			if (HomeShip.IsJunk)
			{
				HomeShip.Metadata.PlayerIndex = c.PlayerIndex;
				PartSaveData key;
				PartSaveData value;
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(HomeShip))
				{
					if (c.HomeShip != null)
					{
						rui.AddRoles(c.HomeShip.Roles, game.Sim.Rand, replaceExisting: true);
					}
					foreach (KeyValuePair<PartSaveData, PartSaveData> crewSourceTarget in HomeShip.Metadata.CrewSourceTargets)
					{
						crewSourceTarget.Deconstruct(out key, out value);
						PartSaveData source = key;
						PartSaveData target = value;
						rui.SourceTargetRemoves.Add(new SourceTargetChange(new PartInfo(source, HomeShip.Rules), new PartInfo(target, HomeShip.Rules)));
					}
					rui.Apply();
				}
				using ResourcesUpdateInfo rui2 = ResourcesUpdateInfo.Alloc(HomeShip);
				foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(HomeShip))
				{
					foreach (FlexResourceGrid.ResourceTile tile in frg)
					{
						if (tile.PreferredResourceType.Displayed.HasValue)
						{
							rui2.SetTileType(tile, null);
						}
					}
				}
				foreach (KeyValuePair<PartSaveData, PartSaveData> resourceSupplierTarget in HomeShip.Metadata.ResourceSupplierTargets)
				{
					resourceSupplierTarget.Deconstruct(out value, out key);
					PartSaveData source2 = value;
					PartSaveData target2 = key;
					rui2.SupplierTargetRemoves.Add(new SupplierTargetChange(new PartInfo(source2, HomeShip.Rules), new PartInfo(target2, HomeShip.Rules)));
				}
				rui2.Apply();
			}
			c.HomeShip?.Crew.UnassignCrew(c, killed: false);
			HomeShip.Crew.AssignCrew(c);
		}
	}
}

using System;
using System.Linq;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI.CommsModules;
using Cosmoteer.Ships.AI.StrategyModules;
using Halfling;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// A ship surrenders to another ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ShipSurrendered")]
internal class MPShipSurrenderedInput : MPInput
{
	[Serialize]
	public Ship? Surrenderer { get; private set; }

	[Serialize]
	public Ship? SurrenderingTo { get; private set; }

	[Serialize]
	public int SurrenderPrice { get; private set; }

	public MPShipSurrenderedInput(Ship surrenderer, Ship surrenderingTo, int surrenderPrice)
	{
		if (surrenderPrice <= 0)
		{
			throw new ArgumentOutOfRangeException("surrenderPrice");
		}
		Surrenderer = surrenderer;
		SurrenderingTo = surrenderingTo;
		SurrenderPrice = surrenderPrice;
	}

	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (SurrenderPrice < 0 || Surrenderer == null || SurrenderingTo == null)
		{
			return;
		}
		Ship aiShip = (Surrenderer.IsHumanPlayerShip ? SurrenderingTo : Surrenderer);
		Ship playerShip = (Surrenderer.IsHumanPlayerShip ? Surrenderer : SurrenderingTo);
		if (aiShip.AI == null)
		{
			return;
		}
		AIDialogueModule dModule = aiShip.AI.GetCommsModule<AIDialogueModule>();
		if (dModule == null)
		{
			return;
		}
		CareerSimModeManager mode = (CareerSimModeManager)Surrenderer.Sim.Mode;
		int? surrenderPrice = mode.GetSurrenderForPrice(Surrenderer, SurrenderingTo);
		if (!surrenderPrice.HasValue)
		{
			return;
		}
		float percentageDifference = Mathx.Abs((float)(surrenderPrice.Value - SurrenderPrice) / (float)surrenderPrice.Value);
		if (percentageDifference > mode.Rules.Dialogue.SurrenderValidCheckBufferMult)
		{
			return;
		}
		if (Surrenderer.IsHumanPlayerShip)
		{
			mode.SurrenderedToAIs.Add(aiShip.UniqueID);
			game.GetPlayerState(playerIndex, deterministic: true).AddMoney(-SurrenderPrice);
			FactionRules fr = FactionRules.GetFaction(SurrenderingTo.Metadata.PlayerIndex);
			if (fr != null)
			{
				mode.Wanted.RemoveFactionFromWanting(fr.ID);
			}
			else
			{
				foreach (Ship fleetShip in mode.Sim.Ships.Where((Ship s) => s.Metadata.Team == aiShip.Metadata.Team))
				{
					mode.AddTruce(fleetShip, playerShip, mode.Rules.Dialogue.PlayerSurrenderDuration, aiShip.DetWorldCenter);
				}
			}
		}
		else
		{
			dModule.WouldConsiderSurrenderingToPlayer = false;
			if (aiShip.AI != null)
			{
				FactionRules fr2 = FactionRules.GetFaction(aiShip.Metadata.Team);
				if (fr2 == null)
				{
					AIExitSectorModule aiExitSectorModule = aiShip.AI.GetStrategyModule<AIExitSectorModule>();
					if (aiExitSectorModule != null)
					{
						aiExitSectorModule.IsActivated = true;
					}
				}
			}
			mode.SurrenderedAIs.Add(aiShip.UniqueID);
			mode.AddTruce(aiShip, playerShip, mode.Rules.Dialogue.AISurrenderDuration);
			mode.AddProtectionAgreement(aiShip, playerShip, mode.Rules.Dialogue.AISurrenderDuration);
			aiShip.Statuses.ClearOnShipJunked();
			mode.AddInvincibleShip(aiShip, mode.Rules.Dialogue.AIInvincibilityOnSurrenderDuration);
		}
		if (SurrenderingTo.IsHumanPlayerShip)
		{
			using (TempList<PlayerState> players = TempList<PlayerState>.Alloc())
			{
				game.GetHumanPlayerStates(players, deterministic: true);
				int amountPerPlayer = SurrenderPrice / players.Count;
				foreach (PlayerState player in players)
				{
					player.AddMoney(amountPerPlayer);
				}
				return;
			}
		}
		dModule.WouldConsiderAcceptingSurrenderFromPlayer = false;
	}
}

using System;
using System.Collections.Generic;
using Cosmoteer.Factions;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// An AI comms module that permits the ship to Dialogue with other ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIDialogueModule : AICommsModule
{
	public class DialogueExchange
	{
		public string PrimaryDialogue { get; set; } = "";

		public ISprite? OverridePrimaryDialogueIcon { get; set; }

		public List<DialogueButton> Buttons { get; } = new List<DialogueButton>();
	}

	public class DialogueButton
	{
		public bool CloseOnClick;

		public string Text { get; set; } = "";

		public string? Tooltip { get; set; }

		public ISprite? OverrideIcon { get; set; }

		public EventHandler<EventArgs>? OnClick { get; set; }

		public bool SelfInputActive { get; set; } = true;
	}

	private DialogueExchange? _currentDialogue;

	/// <summary>
	/// Has the AI set its consideration values for surrendering yet?
	/// </summary>
	[Serialize(Optional = true)]
	private bool _surrenderConsiderationsSet;

	public AIDialogueModuleRules Rules { get; }

	/// <summary>
	/// Surrender considerations, set on first tick using Rand.  Will change after they surrender or under certain conditions
	/// </summary>
	[Serialize(Optional = true)]
	public bool WouldConsiderSurrenderingToPlayer { get; set; }

	[Serialize(Optional = true)]
	public bool WouldConsiderAcceptingSurrenderFromPlayer { get; set; }

	[Serialize(Optional = true)]
	public bool WouldConsiderDemandingSurrender { get; set; }

	[Serialize(Optional = true)]
	public bool WouldConsiderOfferingSurrender { get; set; }

	/// <summary>
	/// a random chosen value ratio to accept surrender in terms of firepower differences
	/// </summary>
	[Serialize(Optional = true)]
	public float ValueRatioDifferenceToSurrender { get; set; }

	/// <summary>
	/// Creates a new AIDialogueModule with the specified rules.
	/// </summary>
	public AIDialogueModule(AIDialogueModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Called to update this module for the specified ship.
	/// </summary>
	public override void OnAITick(Ship ship, ShipAI ai)
	{
		if (!_surrenderConsiderationsSet)
		{
			FillWillingToValues(ship, ai);
		}
		CareerSimModeManager simMode = (ship.Sim?.Mode as CareerSimModeManager) ?? null;
		if (simMode == null || simMode.OpenComms.ContainsKey(ship))
		{
			return;
		}
		Circle teamCheckCircle = new Circle(ship.DetWorldCenter, simMode.Rules.Dialogue.SurrenderAreaCheckRadius);
		using TempList<Ship> nearbyAllies = TempList<Ship>.Alloc();
		ship.Sim.Ships.DetFindIntersectingWith(teamCheckCircle, nearbyAllies, approximate: true, false, (Ship s) => s.Metadata.Team == ship.Metadata.Team);
		bool demandedSurrender = false;
		using TempHashSet<int> hailedPlayers = TempHashSet<int>.Alloc();
		foreach (Ship playerShip in simMode.Sim.Ships.HumanPlayerSignificantShips)
		{
			if (!simMode.AreEnemies(ship.Metadata.PlayerIndex, playerShip.Metadata.PlayerIndex) || hailedPlayers.Contains(playerShip.Metadata.PlayerIndex))
			{
				continue;
			}
			float distanceSquared = ship.DetWorldCenter.DistanceSquaredTo(playerShip.DetWorldCenter);
			if (!(distanceSquared > ship.Sensors.CommsRadius.Squared()) && !(distanceSquared > playerShip.Sensors.CommsRadius.Squared()) && ship.IsWithinSightOfPlayer(playerShip.Metadata.PlayerIndex))
			{
				Ship aiLeaderShip = simMode.GetDialogueLeaderAgainstPlayer(ship, nearbyAllies);
				if (aiLeaderShip == null)
				{
					aiLeaderShip = ship;
				}
				bool aiDefaultingToAcceptSurrender;
				if (WouldConsiderOfferingSurrender && simMode.GetSurrenderForPrice(ship, playerShip).HasValue)
				{
					AIHailPlayer(ship, playerShip);
					hailedPlayers.Add(playerShip.Metadata.PlayerIndex);
				}
				else if (aiLeaderShip == ship && WouldConsiderDemandingSurrender && simMode.GetSurrenderForPrice(playerShip, ship, out aiDefaultingToAcceptSurrender).HasValue && !aiDefaultingToAcceptSurrender)
				{
					AIHailPlayer(ship, playerShip);
					demandedSurrender = true;
					hailedPlayers.Add(playerShip.Metadata.PlayerIndex);
				}
			}
		}
		if (hailedPlayers.Count <= 0)
		{
			return;
		}
		WouldConsiderOfferingSurrender = false;
		WouldConsiderDemandingSurrender = false;
		if (!demandedSurrender)
		{
			return;
		}
		foreach (Ship shipInTeam in nearbyAllies)
		{
			AIDialogueModule dModule = shipInTeam.AI?.GetCommsModule<AIDialogueModule>();
			if (dModule != null)
			{
				dModule.WouldConsiderDemandingSurrender = false;
			}
		}
	}

	/// <summary>
	/// Returns whether the 'callee' ship with this module will Dialogue with the 'caller' ship,
	/// or null to defer the decision to lower-priority modules.
	/// </summary>
	public override bool? WillProvideDialogue(Ship caller, Ship callee)
	{
		return GetDialogueExchange(caller, callee) != null;
	}

	/// <summary>
	/// Return the dialogue exchange that the AI wants to give to the player.
	/// Return value may be updated after returning, and gets reused.
	/// </summary>
	public override DialogueExchange? GetDialogueExchange(Ship player, Ship aiShip)
	{
		if (player.IsEnemiesWith(aiShip))
		{
			CareerSimModeManager simMode = (player.Sim.Mode as CareerSimModeManager) ?? null;
			if (simMode == null)
			{
				return null;
			}
			int? surrenderForPrice = simMode.GetSurrenderForPrice(aiShip, player);
			if (surrenderForPrice.HasValue)
			{
				int aiSurrenderPrice = surrenderForPrice.GetValueOrDefault();
				return GetSurrenderDialogue(simMode, player, aiShip, playerSurrendering: false, aiSurrenderPrice);
			}
			surrenderForPrice = simMode.GetSurrenderForPrice(player, aiShip, out var aiDefaultingToAcceptSurrender);
			if (surrenderForPrice.HasValue)
			{
				int playerSurrenderPrice = surrenderForPrice.GetValueOrDefault();
				return GetSurrenderDialogue(simMode, player, aiShip, playerSurrendering: true, playerSurrenderPrice, aiDefaultingToAcceptSurrender);
			}
		}
		return null;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AICommsModule Clone(AIParameters? parameters)
	{
		return new AIDialogueModule(Rules);
	}

	public float GetChanceToSurrenderToPlayer(ShipAI ai)
	{
		return ai.Parameters?.ChanceToConsiderSurrenderingToPlayer ?? Rules.DefaultChanceToConsiderSurrenderingToPlayer;
	}

	/// <summary>
	/// Gets the surrender dialogue by filling in _currentDialogue and returning it.
	/// </summary>
	private DialogueExchange GetSurrenderDialogue(CareerSimModeManager simMode, Ship player, Ship ai, bool playerSurrendering, int surrenderPrice, bool aiDefaultingToAcceptSurrender = false)
	{
		if (_currentDialogue == null)
		{
			_currentDialogue = new DialogueExchange();
		}
		bool canAfford = simMode.GameMode.AllowDebt || surrenderPrice <= simMode.Game?.LocalPlayerSpendableMoney;
		int buttonCount = 0;
		if (_currentDialogue.Buttons.Count <= buttonCount)
		{
			_currentDialogue.Buttons.Add(new DialogueButton());
		}
		buttonCount++;
		if (_currentDialogue.Buttons.Count <= buttonCount)
		{
			_currentDialogue.Buttons.Add(new DialogueButton());
		}
		buttonCount++;
		if (playerSurrendering)
		{
			bool isPlayerWanted = simMode.Wanted.IsPlayerWantedBy(player.Metadata.PlayerIndex, ai.Metadata.PlayerIndex);
			string factionName = "";
			FactionRules fr = FactionRules.GetFaction(ai.Metadata.PlayerIndex);
			if (fr != null)
			{
				factionName = $"{fr.TextIconXml}{fr.NameKey}";
			}
			if (isPlayerWanted)
			{
				_currentDialogue.PrimaryDialogue = Strings.FormatText("Dialogue/Surrender/PlayerSurrenderPayBountyDialogue", ai.Metadata.XmlShipName, surrenderPrice.ToXmlCostString(canAfford), factionName);
				_currentDialogue.Buttons[0].Text = Strings.FormatText("Dialogue/Surrender/PlayerSurrenderPayBounty", surrenderPrice.ToXmlCostString(canAfford));
			}
			else
			{
				_currentDialogue.PrimaryDialogue = (aiDefaultingToAcceptSurrender ? Strings.FormatText("Dialogue/Surrender/PlayerSurrenderDefaultedDialogue", ai.Metadata.XmlShipName, surrenderPrice.ToXmlCostString(canAfford)) : Strings.FormatText("Dialogue/Surrender/PlayerSurrenderDialogue", ai.Metadata.XmlShipName, surrenderPrice.ToXmlCostString(canAfford)));
				_currentDialogue.Buttons[0].Text = Strings.FormatText("Dialogue/Surrender/PlayerSurrender", surrenderPrice.ToXmlCostString(canAfford));
			}
			_currentDialogue.Buttons[0].OverrideIcon = GameApp.Rules.CareerMode.Gui.Comms.OfferSurrenderIcon;
			_currentDialogue.Buttons[1].Text = Strings.FormatText("Dialogue/Surrender/DeclinePlayerSurrender");
		}
		else
		{
			_currentDialogue.PrimaryDialogue = Strings.FormatText("Dialogue/Surrender/AISurrenderDialogue", ai.Metadata.XmlShipName, surrenderPrice);
			_currentDialogue.Buttons[0].Text = Strings.FormatText("Dialogue/Surrender/AISurrender");
			_currentDialogue.Buttons[0].OverrideIcon = GameApp.Rules.CareerMode.Gui.Comms.AcceptSurrenderIcon;
			_currentDialogue.Buttons[1].Text = Strings.FormatText("Dialogue/Surrender/DeclineAISurrender");
		}
		Ship surrenderer = (playerSurrendering ? player : ai);
		Ship surrenderingTo = (playerSurrendering ? ai : player);
		_currentDialogue.Buttons[0].OnClick = (object? sender, EventArgs e) =>
		{
			surrenderer.Game.NetManager.EnqueueInput(new MPShipSurrenderedInput(surrenderer, surrenderingTo, surrenderPrice));
		};
		_currentDialogue.Buttons[1].OverrideIcon = GameApp.Rules.CareerMode.Gui.Comms.RejectSurrenderIcon;
		_currentDialogue.Buttons[1].CloseOnClick = true;
		if (_currentDialogue.Buttons.Count > buttonCount)
		{
			_currentDialogue.Buttons.RemoveRange(buttonCount, _currentDialogue.Buttons.Count - buttonCount);
		}
		_currentDialogue.Buttons[0].SelfInputActive = canAfford;
		return _currentDialogue;
	}

	private void FillWillingToValues(Ship aiShip, ShipAI ai)
	{
		Rand rand = new FastRand((uint)aiShip.UniqueID);
		float surrenderToPlayChance = GetChanceToSurrenderToPlayer(ai);
		WouldConsiderSurrenderingToPlayer = surrenderToPlayChance > 0f && rand.Single() <= surrenderToPlayChance;
		WouldConsiderAcceptingSurrenderFromPlayer = Rules.ChanceToConsiderAcceptingSurrenderFromPlayer > 0f && rand.Single() <= Rules.ChanceToConsiderAcceptingSurrenderFromPlayer;
		WouldConsiderOfferingSurrender = WouldConsiderSurrenderingToPlayer && Rules.ChanceToConsiderOfferingSurrender > 0f && rand.Single() <= Rules.ChanceToConsiderOfferingSurrender;
		WouldConsiderDemandingSurrender = WouldConsiderAcceptingSurrenderFromPlayer && Rules.ChanceToConsiderDemandingSurrender > 0f && rand.Single() <= Rules.ChanceToConsiderDemandingSurrender;
		ValueRatioDifferenceToSurrender = rand.Single(Rules.ValueRatioDifferenceRangeToSurrender);
		_surrenderConsiderationsSet = true;
	}

	private static void AIHailPlayer(Ship ship, Ship playerShip)
	{
		((CareerSimModeManager)ship.Sim.Mode).AIHailPlayer(ship, playerShip);
	}
}

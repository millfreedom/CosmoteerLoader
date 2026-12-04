using System;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// Allows the player to place a crew doodad.
/// </summary>
internal class PlaceCrewDoodadState : BaseSelectionState
{
	/// <summary>
	/// Places a crew doodad into a creative mode game.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "PlaceCrewDoodad")]
	public class MPPlaceCrewDoodadInput : MPInput
	{
		/// <summary>
		/// True if the crew should be spawned on a ship, or false if it should be spawned floating in space.
		/// </summary>
		[Serialize]
		public bool SpawnOnShip;

		/// <summary>
		/// The ship onto which the crew should be spawned if SpawnOnShip is true.
		/// </summary>
		[Serialize]
		public Ship? Ship;

		/// <summary>
		/// The ID of the crew doodad type being spawned.
		/// </summary>
		[Serialize]
		public ID<DoodadRules> DoodadID { get; private set; }

		/// <summary>
		/// The location of the crew either on the ship or in space.
		/// </summary>
		[Serialize]
		public Vector2 Location { get; private set; }

		/// <summary>
		/// Gets the allegiance of the crew.
		/// </summary>
		[Serialize]
		public int Allegiance { get; private set; }

		/// <summary>
		/// Creates a new MPPlaceCrewDoodadInput that places a crew doodad at the specified location.
		/// </summary>
		public MPPlaceCrewDoodadInput(ID<DoodadRules> doodadID, Ship? spawnOnShip, Vector2 loc, int allegiance)
		{
			DoodadID = doodadID;
			SpawnOnShip = spawnOnShip != null;
			Ship = spawnOnShip;
			Location = loc;
			Allegiance = allegiance;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (SpawnOnShip && Ship == null)
			{
				return;
			}
			CrewDoodadRules rules = (CrewDoodadRules)GameApp.Rules.GetDoodadRules(DoodadID);
			if (SpawnOnShip)
			{
				if (Ship != null)
				{
					IntVector2 cell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(Location);
					if (Ship.Paths.IsPassable(cell))
					{
						CrewSoul soul = _CreateSoul();
						Ship.Crew.AssignCrew(soul);
						ShipCrew sc = (ShipCrew)(soul.Form = new ShipCrew(soul, Location, game.Sim.Rand.Direction()));
						Ship.Crew.AddCrew(sc);
					}
				}
			}
			else
			{
				CrewSoul soul2 = _CreateSoul();
				SpaceCrew sc2 = (SpaceCrew)(soul2.Form = new SpaceCrew(soul2, Location, game.Sim.Rand.Direction()));
				game.Sim.Crew.AddSpaceCrew(sc2);
			}
			CrewSoul _CreateSoul()
			{
				uint bodyType = game.Sim.Rand.UInt32();
				uint skinColor = game.Sim.Rand.UInt32();
				uint hairColor = game.Sim.Rand.UInt32();
				uint appearanceSeed = CrewSoul.CreateAppearanceSeed(bodyType, skinColor, hairColor);
				return new CrewSoul(rules.Name, appearanceSeed, 0, Allegiance);
			}
		}
	}

	/// <summary>
	/// Gets the rules for the crew doodad being placed.
	/// </summary>
	public CrewDoodadRules Rules { get; }

	/// <summary>
	/// Creates a new PlaceCrewDoodadState.
	/// </summary>
	public PlaceCrewDoodadState(GameRoot game, CrewDoodadRules rules)
		: base(game)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		ISprite sprite = GameApp.Rules.Crew.BodyTypes[0].IconSprite;
		Rect r = Rect.CenteredOn(Sim.WorldMouseLoc, sprite.Size);
		App.Graphics.SetToMaterial(sprite);
		GraphicsManager graphics = App.Graphics;
		graphics.Color *= new Color(1f, 1f, 1f, 0.5f);
		App.Graphics.Draw<Quad>(new Quad(r, sprite));
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.Game.UseTool.WasPressed)
		{
			Ship ship = Sim.Ships.FindUnderPoint(Sim.WorldMouseLoc);
			Game.NetManager.EnqueueInput(new MPPlaceCrewDoodadInput(Rules.ID, ship, ship?.TransformPointFromWorld(Sim.WorldMouseLoc) ?? Sim.WorldMouseLoc, GetPlayerIndex()));
			App.Audio.Play(Game.Gui.Rules.GenericPutdownSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Returns the player index of the crew.
	/// </summary>
	private int GetPlayerIndex()
	{
		if (Rules.Allegiance.HasValue)
		{
			return Rules.Allegiance.Value;
		}
		int localPlayerIndex = Game.LocalPlayerIndex;
		if (localPlayerIndex < 0)
		{
			return 0;
		}
		return localPlayerIndex;
	}
}

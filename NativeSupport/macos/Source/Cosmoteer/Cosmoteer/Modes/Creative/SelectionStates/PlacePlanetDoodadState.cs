using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// Allows the player to place a planet doodad.
/// </summary>
internal class PlacePlanetDoodadState : BaseSelectionState
{
	/// <summary>
	/// Places a planet doodad into a creative mode game.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "PlacePlanetDoodad")]
	public class MPPlacePlanetDoodadInput : MPInput
	{
		private readonly bool _localSelect;

		/// <summary>
		/// The ID of the doodad planet type being spawned.
		/// </summary>
		[Serialize]
		public ID<DoodadRules> DoodadID { get; private set; }

		/// <summary>
		/// The random seed used to generate the planet.
		/// </summary>
		[Serialize]
		public uint Seed { get; private set; }

		/// <summary>
		/// The location of the planet.
		/// </summary>
		[Serialize]
		public Vector2 Location { get; private set; }

		/// <summary>
		/// The scale of the planet.
		/// </summary>
		[Serialize]
		public float Scale { get; private set; }

		/// <summary>
		/// The distance of the planet from the gameplay plane.
		/// </summary>
		[Serialize]
		public float Distance { get; private set; }

		/// <summary>
		/// Creates a new MPPlacePlantDoodadInput that places a planet doodad with the specified properties.
		/// </summary>
		public MPPlacePlanetDoodadInput(ID<DoodadRules> doodadID, uint seed, Vector2 loc, float scale, float distance, bool localSelect)
		{
			DoodadID = doodadID;
			Seed = seed;
			Location = loc;
			Scale = scale;
			Distance = distance;
			_localSelect = localSelect;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			PlanetDoodadRules rules = (PlanetDoodadRules)GameApp.Rules.GetDoodadRules(DoodadID);
			PlanetDoodad doodad = new PlanetDoodad(rules, Seed, Location, Scale, Distance, instant: false);
			game.Sim.Doodads.Add(doodad);
			if (_localSelect && playerID == game.NetManager.LocalPlayerID)
			{
				CreativeGameModeManager mode = (CreativeGameModeManager)game.Mode;
				game.Gui.ActivateSelectionState(mode.SelectObjectsState);
				mode.SelectObjectsState.SelectObject(doodad, append: false);
			}
		}
	}

	private static readonly CircleRenderer s_circleRenderer = new CircleRenderer();

	/// <summary>
	/// Gets the rules for the planet doodad being placed.
	/// </summary>
	public PlanetDoodadRules Rules { get; }

	/// <summary>
	/// Creates a new PlacePlanetDoodadState.
	/// </summary>
	public PlacePlanetDoodadState(GameRoot game, PlanetDoodadRules rules)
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
		float size = Rules.DefaultScale * PlanetDoodad.GetScaleFactor(Sim.Camera.Camera, Rules.DefaultDistance);
		Sim.Camera.ViewController.ZoomOutToFit(new Vector2(size, size) * 1.5f);
		Vector2 loc = (Inputs.CreativeMode.ZeroPlanetCoordinates ? PlanetDoodad.GetVisualLocationFromOrigin(Sim.Camera.Camera, Vector2.Zero, Rules.DefaultDistance) : Sim.WorldMouseLoc);
		s_circleRenderer.Thickness = size / 2f;
		s_circleRenderer.Draw(App.Graphics, loc, new Color(1f, 1f, 1f, 0.5f));
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.Game.UseTool.WasReleased)
		{
			Vector2 loc = (Inputs.CreativeMode.ZeroPlanetCoordinates ? Vector2.Zero : PlanetDoodad.GetOriginLocationFromVisual(Sim.Camera.Camera, Sim.WorldMouseLoc, Rules.DefaultDistance));
			Game.NetManager.EnqueueInput(new MPPlacePlanetDoodadInput(Rules.ID, App.Rand.UInt32(), loc, Rules.DefaultScale, Rules.DefaultDistance, !Inputs.Game.AppendSelection));
			App.Audio.Play(Game.Gui.Rules.GenericPutdownSound, AudioGroups.Interface);
			if (!Inputs.Game.AppendSelection)
			{
				Game.Gui.StateSelectionManager.ClearSelected();
			}
		}
	}
}

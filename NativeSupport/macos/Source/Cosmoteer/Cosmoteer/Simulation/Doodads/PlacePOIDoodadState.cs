using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Modes.Creative;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Allows the player to place a point of interest doodad.
/// </summary>
internal class PlacePOIDoodadState : BaseSelectionState
{
	/// <summary>
	/// Places a point of interest doodad into a creative mode game.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "PlacePOIDoodad")]
	public class MPPlacePOIDoodadInput : MPInput
	{
		private readonly bool _localSelect;

		/// <summary>
		/// The ID of the doodad ring type being spawned.
		/// </summary>
		[Serialize]
		public ID<DoodadRules> DoodadID { get; private set; }

		/// <summary>
		/// The location of the planet.
		/// </summary>
		[Serialize]
		public Vector2 Location { get; private set; }

		/// <summary>
		/// Creates a new MPPlacePOIDoodadInput that places a POI doodad with the specified properties.
		/// </summary>
		public MPPlacePOIDoodadInput(ID<DoodadRules> doodadID, Vector2 loc, bool localSelect)
		{
			DoodadID = doodadID;
			Location = loc;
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
			POIDoodadRules rules = (POIDoodadRules)GameApp.Rules.GetDoodadRules(DoodadID);
			POIDoodad doodad = new POIDoodad(rules, Location, new POIDoodadRules.Parameters());
			game.Sim.Doodads.Add(doodad);
			if (_localSelect && playerID == game.NetManager.LocalPlayerID)
			{
				CreativeGameModeManager mode = (CreativeGameModeManager)game.Mode;
				game.Gui.ActivateSelectionState(mode.SelectObjectsState);
				mode.SelectObjectsState.SelectObject(doodad, append: false);
			}
		}
	}

	/// <summary>
	/// Gets the rules for the POI doodad being placed.
	/// </summary>
	public POIDoodadRules Rules { get; }

	/// <summary>
	/// Creates a new PlacePOIDoodadState.
	/// </summary>
	public PlacePOIDoodadState(GameRoot game, POIDoodadRules rules)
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
		if (Rules.HudIcon != null)
		{
			App.Graphics.SetToMaterial(Rules.HudIcon);
			Vector2 iconSize = Game.Gui.TransformToPixels(Rules.HudIcon.Size) * Sim.Viewport.PixelOrthographicFactor * Sim.Camera.WorldUniformScale;
			Rect r = Rect.CenteredOn(Sim.WorldMouseLoc, in iconSize);
			Color c = Rules.HudIcon.Color * Settings.GetCurrentNeutralColor();
			c.A *= 0.5f;
			App.Graphics.Draw<Quad>(new Quad(r, c, Rules.HudIcon.UVRect));
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.Game.UseTool.WasReleased)
		{
			Game.NetManager.EnqueueInput(new MPPlacePOIDoodadInput(Rules.ID, Sim.WorldMouseLoc, !Inputs.Game.AppendSelection));
			if (!Inputs.Game.AppendSelection)
			{
				Game.Gui.StateSelectionManager.ClearSelected();
			}
			App.Audio.Play(Game.Gui.Rules.GenericPutdownSound, AudioGroups.Interface);
		}
	}
}

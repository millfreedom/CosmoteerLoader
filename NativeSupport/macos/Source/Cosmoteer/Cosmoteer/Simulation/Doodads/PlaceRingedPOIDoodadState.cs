using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Modes.Creative;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Allows the player to place a ringed point of interest doodad.
/// </summary>
internal class PlaceRingedPOIDoodadState : PlacePOIDoodadState
{
	/// <summary>
	/// Places a ring overlay doodad into a creative mode game.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "PlaceRingedPOIDoodad")]
	public class MPPlaceRingedPOIDoodadInput : MPInput
	{
		private readonly bool _localSelect;

		/// <summary>
		/// The ID of the doodad type being spawned.
		/// </summary>
		[Serialize]
		public ID<DoodadRules> DoodadID { get; private set; }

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
		/// Creates a new MPPlaceRingedPOIDoodadInput that places a ring overlay doodad with the specified properties.
		/// </summary>
		public MPPlaceRingedPOIDoodadInput(ID<DoodadRules> doodadID, Vector2 loc, float scale, bool localSelect)
		{
			DoodadID = doodadID;
			Location = loc;
			Scale = scale;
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
			RingedPOIDoodadRules rules = (RingedPOIDoodadRules)GameApp.Rules.GetDoodadRules(DoodadID);
			RingedPOIDoodad doodad = new RingedPOIDoodad(rules, Location, Scale, new POIDoodadRules.Parameters());
			game.Sim.Doodads.Add(doodad);
			if (_localSelect && playerID == game.NetManager.LocalPlayerID)
			{
				CreativeGameModeManager mode = (CreativeGameModeManager)game.Mode;
				game.Gui.ActivateSelectionState(mode.SelectObjectsState);
				mode.SelectObjectsState.SelectObject(doodad, append: false);
			}
		}
	}

	private RingedPOIDoodad.RingRenderer? _renderer;

	/// <summary>
	/// Gets the rules for the doodad being placed.
	/// </summary>
	public new RingedPOIDoodadRules Rules { get; }

	/// <summary>
	/// Creates a new PlaceRingedPOIDoodadState.
	/// </summary>
	public PlaceRingedPOIDoodadState(GameRoot game, RingedPOIDoodadRules rules)
		: base(game, rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		_renderer = new RingedPOIDoodad.RingRenderer(null, Rules, new POIDoodadRules.Parameters());
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_renderer?.Dispose();
		_renderer = null;
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		_renderer?.Draw(Sim.WorldMouseLoc, Rules.DefaultScale, Sim.Camera.WorldUniformScale, new Color(1f, 1f, 1f, 0.5f));
		base.DrawOverlay();
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.Game.UseTool.WasReleased)
		{
			Game.NetManager.EnqueueInput(new MPPlaceRingedPOIDoodadInput(Rules.ID, Sim.WorldMouseLoc, Rules.DefaultScale, !Inputs.Game.AppendSelection));
			if (!Inputs.Game.AppendSelection)
			{
				Game.Gui.StateSelectionManager.ClearSelected();
			}
		}
	}
}

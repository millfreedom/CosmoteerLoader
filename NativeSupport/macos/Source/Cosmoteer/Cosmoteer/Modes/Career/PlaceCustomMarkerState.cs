using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Allows the player to place custom markers onto the simulation map.
/// </summary>
internal class PlaceCustomMarkerState : BaseSelectionState
{
	/// <summary>
	/// Creates a custom marker at a specific location.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "CreateCustomMarker")]
	public class MPCreateCustomMarkerInput : MPInput
	{
		/// <summary>
		/// Gets the location of the new custom marker.
		/// </summary>
		[Serialize]
		public Vector2 Location { get; private set; }

		/// <summary>
		/// Gets the player's name for the new custom marker.
		/// </summary>
		[Serialize]
		public string CustomName { get; private set; }

		/// <summary>
		/// Creates a new MPCreateCustomMarkerInput.
		/// </summary>
		public MPCreateCustomMarkerInput(Vector2 loc, string customName)
		{
			Location = loc;
			CustomName = customName;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			POIDoodadRules rules = (POIDoodadRules)GameApp.Rules.GetDoodadRules(GameApp.Rules.CareerMode.CustomMarkerDoodad);
			POIDoodad doodad = new POIDoodad(rules, Location, new POIDoodadRules.Parameters())
			{
				CustomName = CustomName
			};
			game.Sim.Doodads.Add(doodad);
		}
	}

	/// <summary>
	/// Renames an existing custom marker.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "RenameCustomMarker")]
	public class MPRenameCustomMarkerInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the custom marker to be renamed.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Gets the player's name for the new custom marker.
		/// </summary>
		[Serialize]
		public string CustomName { get; private set; }

		/// <summary>
		/// Creates a new MPRenameCustomMarkerInput.
		/// </summary>
		public MPRenameCustomMarkerInput(ObjectID doodadID, string customName)
		{
			DoodadID = doodadID;
			CustomName = customName;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is POIDoodad d && d.Rules.ID == GameApp.Rules.CareerMode.CustomMarkerDoodad)
			{
				d.CustomName = CustomName;
			}
		}
	}

	/// <summary>
	/// Removes an existing custom marker.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DeleteCustomMarker")]
	public class MPDeleteCustomMarkerInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the custom marker to be deleted.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Creates a new MPDeleteCustomMarkerInput.
		/// </summary>
		public MPDeleteCustomMarkerInput(ObjectID doodadID)
		{
			DoodadID = doodadID;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is POIDoodad d && d.Rules.ID == GameApp.Rules.CareerMode.CustomMarkerDoodad)
			{
				game.Sim.Doodads.Remove(d, dispose: true);
			}
		}
	}

	private static string? s_lastMarkerName;

	private bool _dialogOpen;

	/// <summary>
	/// Gets the rules for the POI doodad being placed.
	/// </summary>
	public POIDoodadRules Rules { get; }

	/// <summary>
	/// Creates a new PlaceCustomMarkerState.
	/// </summary>
	public PlaceCustomMarkerState(GameRoot game)
		: base(game)
	{
		Rules = (POIDoodadRules)GameApp.Rules.GetDoodadRules(GameApp.Rules.CareerMode.CustomMarkerDoodad);
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		if (Game.Gui.Reacted || _dialogOpen)
		{
			return;
		}
		if (GetCustomMarkerUnderCursor() == null)
		{
			if (Rules.HudIcon != null)
			{
				App.Graphics.SetToMaterial(Rules.HudIcon);
				Vector2 iconSize = Game.Gui.TransformToPixels(Rules.HudIcon.Size) * Sim.Viewport.PixelOrthographicFactor * Sim.Camera.WorldUniformScale;
				Rect r = Rect.CenteredOn(Sim.WorldMouseLoc, in iconSize);
				Color c = Rules.HudIcon.Color * Settings.GetCurrentNeutralColor();
				App.Graphics.Draw<Quad>(new Quad(r, c, Rules.HudIcon.UVRect));
			}
			BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CareerMode/CreateCustomMarker"), background: false);
		}
		else
		{
			BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CareerMode/RenameDeleteCustomMarker"), background: false);
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		POIDoodad underCursor = GetCustomMarkerUnderCursor();
		if (underCursor == null)
		{
			if (Inputs.General.UIClick.WasPressed)
			{
				OnCreateMarker();
			}
		}
		else if (Inputs.General.UIClick.WasPressed)
		{
			OnRenameMarker(underCursor);
		}
		else if (Inputs.General.UIAltClick.WasReleased)
		{
			OnDeleteMarker(underCursor);
		}
	}

	/// <summary>
	/// Returns the custom marker doodad under the mouse cursor, if any.
	/// </summary>
	private POIDoodad? GetCustomMarkerUnderCursor()
	{
		POIDoodad d = Game.Gui.GetMouseOverIndicatorPOIDoodad();
		if (d != null && d.Rules.ID == GameApp.Rules.CareerMode.CustomMarkerDoodad)
		{
			return d;
		}
		return null;
	}

	/// <summary>
	/// Returns the default name to use for a new custom marker.
	/// </summary>
	private string? GetDefaultMarkerName(Vector2 worldMouseLoc)
	{
		string text = Sim.Ships.FindUnderPoint(worldMouseLoc, (Ship s) => s.IsWithinSightOfLocalPlayer)?.Metadata.PlainShipName;
		if (text == null)
		{
			text = s_lastMarkerName;
			if (text == null)
			{
				KeyString? descriptionKey = Rules.DescriptionKey;
				if (descriptionKey == null)
				{
					return null;
				}
				text = descriptionKey.Text;
			}
		}
		return text;
	}

	/// <summary>
	/// Called when the player clicks to create a custom marker at the current mouse location.
	/// </summary>
	private async void OnCreateMarker()
	{
		Vector2 loc = Sim.WorldMouseLoc;
		_dialogOpen = true;
		string defaultName = GetDefaultMarkerName(loc);
		string name = await TwoButtonTextEntryDialog.Show(Strings.GetText("CareerMode/CustomMarkerName"), defaultName);
		_dialogOpen = false;
		if (name != null)
		{
			if (name != defaultName)
			{
				s_lastMarkerName = name;
			}
			Game.NetManager.EnqueueInput(new MPCreateCustomMarkerInput(loc, name));
			if (!Inputs.Game.AppendSelection)
			{
				Game.Gui.StateSelectionManager.ClearSelected();
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to rename the specified custom marker.
	/// </summary>
	private async void OnRenameMarker(POIDoodad doodad)
	{
		_dialogOpen = true;
		string name = await TwoButtonTextEntryDialog.Show(Strings.GetText("CareerMode/CustomMarkerName"), doodad.CustomName ?? Rules.DescriptionKey?.Text);
		_dialogOpen = false;
		if (name != null)
		{
			Game.NetManager.EnqueueInput(new MPRenameCustomMarkerInput(doodad.UniqueID, name));
			if (!Inputs.Game.AppendSelection)
			{
				Game.Gui.StateSelectionManager.ClearSelected();
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to delete the specified custom marker.
	/// </summary>
	private void OnDeleteMarker(POIDoodad doodad)
	{
		Game.NetManager.EnqueueInput(new MPDeleteCustomMarkerInput(doodad.UniqueID));
		if (!Inputs.Game.AppendSelection)
		{
			Game.Gui.StateSelectionManager.ClearSelected();
		}
	}
}

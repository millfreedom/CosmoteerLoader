using System;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the player to create a new ship from scratch at a desired location.
/// </summary>
internal class NewShipState : BaseSelectionState
{
	private readonly Func<ShipRules> _getShipClass;

	/// <summary>
	/// Creates a new NewShipState.
	/// </summary>
	public NewShipState(GameRoot game, Func<ShipRules> getShipClass)
		: base(game)
	{
		if (getShipClass == null)
		{
			throw new ArgumentNullException("getShipClass");
		}
		_getShipClass = getShipClass;
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		ShipRules rules = _getShipClass();
		Vector2 size = (Vector2)rules.MaxBorders.Size * rules.ShipScale;
		Sim.Camera.ViewController.ZoomOutToFit(size);
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if (Inputs.Game.UseTool.WasReleased)
		{
			Vector2 loc = Sim.WorldMouseLoc;
			if (Sim.Mode.AllowStartNewShip(Game.LocalPlayerIndex, loc, out string _))
			{
				MPNewShipInput mpInput = new MPNewShipInput(_getShipClass().ID, Strings.GetText("Misc/DefaultShipName"), (Game.LocalPlayerIndex >= 0) ? Game.LocalPlayerIndex : 0, loc, Settings.DefaultRoles, Settings.DefaultPaintScheme);
				Game.NetManager.EnqueueInput(mpInput);
			}
			else
			{
				PlayErrorSound();
			}
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		ShipRules rules = _getShipClass();
		IntRect r = rules.MaxBorders;
		Vector2 loc = Sim.WorldMouseLoc;
		using (App.Graphics.PushTransformMultiply(Matrix.Translation(in loc) * Matrix.Scaling(rules.ShipScale, rules.ShipScale)))
		{
			App.Graphics.SetToMaterial(null);
			Color outerColor = (Sim.Mode.AllowStartNewShip(Game.LocalPlayerIndex, loc, out string errorText) ? Color.White : Color.Red);
			Color innerColor = outerColor;
			innerColor.A = 0.25f;
			for (int x = r.Left + 1; x <= r.Right - 1; x++)
			{
				Vector2 p1 = new Vector2(x, r.Top);
				Vector2 p2 = new Vector2(x, r.Bottom);
				App.Graphics.Draw<Seg>(new Seg(new Segment(in p1, in p2), innerColor));
			}
			for (int y = r.Top + 1; y <= r.Bottom - 1; y++)
			{
				Vector2 p3 = new Vector2(r.Left, y);
				Vector2 p4 = new Vector2(r.Right, y);
				App.Graphics.Draw<Seg>(new Seg(new Segment(in p3, in p4), innerColor));
			}
			App.Graphics.Draw<Seg>(new Seg(new Segment((Vector2)r.TopLeft, (Vector2)r.TopRight), outerColor));
			App.Graphics.Draw<Seg>(new Seg(new Segment((Vector2)r.TopRight, (Vector2)r.BottomRight), outerColor));
			App.Graphics.Draw<Seg>(new Seg(new Segment((Vector2)r.BottomRight, (Vector2)r.BottomLeft), outerColor));
			App.Graphics.Draw<Seg>(new Seg(new Segment((Vector2)r.BottomLeft, (Vector2)r.TopLeft), outerColor));
			if (!Game.Gui.Reacted)
			{
				BaseSelectionState.DrawTextUnderCursor(errorText ?? Strings.GetText("Hud/NewShip"));
			}
		}
	}
}

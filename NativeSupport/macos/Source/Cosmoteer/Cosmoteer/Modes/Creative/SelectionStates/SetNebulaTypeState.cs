using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Nebulas;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.SelectionStates;

/// <summary>
/// Allows the player to change the nebula types on the nebula grid.
/// </summary>
internal class SetNebulaTypeState : BaseSelectionState
{
	/// <summary>
	/// Sets the type of nebula for a given triangle coordinate.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetNebulaType")]
	public class MPSetNebulaTypeInput : MPInput
	{
		/// <summary>
		/// The coordinate of the triangle whose nebula type is being changed.
		/// </summary>
		[Serialize]
		public TriCoord Coord { get; private set; }

		/// <summary>
		/// The type of nebula to change to.
		/// </summary>
		[Serialize]
		public ID<NebulaTypeRules> NebulaType { get; private set; }

		/// <summary>
		/// Creates a new MPSetNebulaTypeInput.
		/// </summary>
		public MPSetNebulaTypeInput(TriCoord coord, ID<NebulaTypeRules> nebulaType)
		{
			Coord = coord;
			NebulaType = nebulaType;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			game.Sim.Nebulas[Coord] = NebulaType;
		}
	}

	/// <summary>
	/// Gets or sets the type of the nebula being set.
	/// </summary>
	public ID<NebulaTypeRules> NebulaType { get; set; }

	/// <summary>
	/// Gets the global NebulaRules.
	/// </summary>
	public NebulaRules Rules => GameApp.Rules.Nebulas;

	/// <summary>
	/// Gets whether the background grid should be hidden.
	/// </summary>
	public override bool HideBackgroundGrid => true;

	/// <summary>
	/// Creates a new SetNebulaTypeState.
	/// </summary>
	public SetNebulaTypeState(GameRoot game, ID<NebulaTypeRules> nebulaType)
		: base(game)
	{
		NebulaType = nebulaType;
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		DrawGrid(new Color(1f, 1f, 1f, 0.15f), Sim.WorldViewRect);
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		Sim.Nebulas.GetCoordUnderWorldPoint(Sim.WorldMouseLoc).GetCorners(out var c0, out var c1, out var c2);
		float triSize = Sim.Nebulas.TriangleSize;
		c0 *= triSize;
		c1 *= triSize;
		c2 *= triSize;
		Color c3 = ((GetNebulaType() != default(ID<NebulaTypeRules>)) ? Color.White : Color.Red);
		App.Graphics.SetToMaterial(null);
		App.Graphics.Draw<Seg>(new Seg(c0, c1, c3));
		App.Graphics.Draw<Seg>(new Seg(c1, c2, c3));
		App.Graphics.Draw<Seg>(new Seg(c2, c0, c3));
		Sim.Camera.ViewController.ZoomOutToFit(new Vector2(triSize * 1.5f));
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		if ((bool)Inputs.Game.UseTool || (bool)Inputs.CreativeMode.RemoveNebula)
		{
			TriCoord coord = Sim.Nebulas.GetCoordUnderWorldPoint(Sim.WorldMouseLoc);
			ID<NebulaTypeRules> type = GetNebulaType();
			if (Sim.Nebulas[coord] != type)
			{
				Game.NetManager.EnqueueInput(new MPSetNebulaTypeInput(coord, type));
				App.Audio.Play(Game.Gui.Rules.GenericPutdownSound, AudioGroups.Interface);
			}
		}
	}

	/// <summary>
	/// Gets the nebula type to set.
	/// </summary>
	private ID<NebulaTypeRules> GetNebulaType()
	{
		if ((bool)Inputs.Design.EraseCursorMode || (bool)Inputs.CreativeMode.RemoveNebula)
		{
			return default;
		}
		return NebulaType;
	}

	/// <summary>
	/// Draws a triangle grid of the specified color.
	/// </summary>
	private void DrawGrid(Color color, RotRect viewRect)
	{
		App.Graphics.SetToMaterial(null);
		default(TriCoord).GetCorners(out var c0, out var c1, out var c2);
		float lineDelta = 0.8660254f * Sim.Nebulas.TriangleSize;
		float lineOffset = 0.57735026f * Sim.Nebulas.TriangleSize;
		viewRect.GetCorners(out var r0, out var r1, out var r2, out var r3);
		DrawGridAxis(color, (c1 - c0).Normalize(), lineDelta, lineOffset, r0, r1, r2, r3);
		DrawGridAxis(color, (c2 - c1).Normalize(), lineDelta, lineOffset, r0, r1, r2, r3);
		DrawGridAxis(color, (c0 - c2).Normalize(), lineDelta, lineOffset, r0, r1, r2, r3);
	}

	/// <summary>
	/// Draws a single axis of the triangle grid.
	/// </summary>
	private static void DrawGridAxis(Color color, Vector2 axisNrml, float lineDelta, float lineOffset, Vector2 r0, Vector2 r1, Vector2 r2, Vector2 r3)
	{
		Vector2 axisPerp = axisNrml.Perp();
		float x0 = r0.Dot(in axisNrml);
		float x1 = r1.Dot(in axisNrml);
		float x2 = r2.Dot(in axisNrml);
		float x3 = r3.Dot(in axisNrml);
		float xMin = Mathx.Min(Mathx.Min(x0, x1), Mathx.Min(x2, x3));
		float xMax = Mathx.Max(Mathx.Max(x0, x1), Mathx.Max(x2, x3));
		Vector2 vx1 = axisNrml * xMin;
		Vector2 vx2 = axisNrml * xMax;
		float y0 = r0.Dot(in axisPerp);
		float y1 = r1.Dot(in axisPerp);
		float y2 = r2.Dot(in axisPerp);
		float y3 = r3.Dot(in axisPerp);
		float yMin = Mathx.Min(Mathx.Min(y0, y1), Mathx.Min(y2, y3));
		float yMax = Mathx.Max(Mathx.Max(y0, y1), Mathx.Max(y2, y3));
		for (float y4 = Mathx.MultipleCeiling(yMin - lineOffset, lineDelta) + lineOffset; y4 <= yMax; y4 += lineDelta)
		{
			Vector2 vy = axisPerp * y4;
			Vector2 p1 = vx1 + vy;
			Vector2 p2 = vx2 + vy;
			App.Graphics.Draw<Seg>(new Seg(p1, p2, color));
		}
	}
}

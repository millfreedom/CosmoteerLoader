using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// The base class for the crew and squad selection states.
/// </summary>
internal abstract class BaseCrewState : BaseSelectionState
{
	/// <summary>
	/// Gets the crew GUI rules.
	/// </summary>
	public CrewGuiRules Rules => GameApp.Rules.Game.GameGui.Crew;

	/// <summary>
	/// Initializes a new BaseCrewState.
	/// </summary>
	protected BaseCrewState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public virtual void GetContextButtons(List<Widget> btns)
	{
		if (btns == null)
		{
			throw new ArgumentNullException("btns");
		}
	}

	/// <summary>
	/// Returns the CrewSource under the mouse cursor, or null if there is none.
	/// </summary>
	protected CrewSource? GetSourceUnderCursor(Ship ship)
	{
		Part part = ship.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
		if (part != null)
		{
			return CrewSource.GetOnPart(part);
		}
		return null;
	}

	/// <summary>
	/// Draws a circle around the specified crew.
	/// </summary>
	protected void DrawCrewCircle(CrewSoul c, CircleRenderer cr, Color color)
	{
		cr.Draw(c.Form.GetVisualLocationOnShip(c.HomeShip), c.Rules.Radius, Sim.Camera.UniformScale, color);
	}

	/// <summary>
	/// Draws a line between the specified circle and rect.
	/// </summary>
	protected void DrawLine(Circle crewCircle, Rect rect, CappedLine line, float speed = 0f)
	{
		Vector2 p1 = rect.FindIntersection(new Segment(rect.Center, in crewCircle.Center)).Value.Point2;
		Vector2 p2 = crewCircle.ClampPoint(rect.Center);
		if (!crewCircle.Contains(in p1) && !rect.Contains(in p2))
		{
			float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
			line.Draw(p1, p2, Color.White, scale, (float)App.Clock.Time * speed * scale);
		}
	}

	/// <summary>
	/// Draws a line between the specified rects.
	/// </summary>
	protected void DrawLine(Rect rect1, Rect rect2, CappedLine line, float speed = 0f)
	{
		Vector2 p1 = rect2.FindIntersection(new Segment(rect2.Center, rect1.Center)).Value.Point2;
		Vector2 p2 = rect1.FindIntersection(new Segment(rect1.Center, rect2.Center)).Value.Point2;
		if (!rect1.Contains(in p1) && !rect2.Contains(in p2))
		{
			float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
			line.Draw(p1, p2, Color.White, scale, (float)App.Clock.Time * speed * scale);
		}
	}

	/// <summary>
	/// Draws a line between the specified rects.
	/// </summary>
	protected void DrawLine(Vector2 p1, Vector2 p2, CappedLine line, float speed = 0f, bool drawLine = true, bool drawBeginCap = true, bool drawEndCap = true)
	{
		float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
		line.Draw(p1, p2, Color.White, scale, (float)App.Clock.Time * speed * scale, drawLine, drawBeginCap, drawEndCap);
	}

	/// <summary>
	/// Draws the specified rectangle.
	/// </summary>
	protected void DrawRect(Ship ship, Rect rect, NineSlice nineSlice, Color color)
	{
		nineSlice.Draw(rect, Direction.Zero, color, Mathx.Sqrt(Sim.Camera.UniformScale));
	}

	/// <summary>
	/// Returns the parts that are mirrors to the specified part according to the current mirror settings.
	/// </summary>
	protected static IEnumerable<Part> GetMirroredParts(Part part, bool allowDuplicates = false)
	{
		return part.Ship?.Parts.GetMirroredParts(part, MirrorClass.Build, allowDuplicates) ?? Enumerable.Empty<Part>();
	}
}

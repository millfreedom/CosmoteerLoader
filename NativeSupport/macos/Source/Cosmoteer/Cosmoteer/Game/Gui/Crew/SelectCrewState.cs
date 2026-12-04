using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// The selection state active when the player is in the crew toolbox with the crew tab selected.
/// </summary>
internal class SelectCrewState : BaseCrewState
{
	private readonly Dictionary<CrewSoul, CircleRenderer> _drawSelectionCircles = new Dictionary<CrewSoul, CircleRenderer>();

	private readonly Dictionary<Part, NineSlice> _drawSourceRects = new Dictionary<Part, NineSlice>();

	private readonly Dictionary<CrewSoul, (Circle, Part, CappedLine)> _drawSourceLines = new Dictionary<CrewSoul, (Circle, Part, CappedLine)>();

	private readonly Dictionary<CrewSoul, CappedLine> _drawPathLines = new Dictionary<CrewSoul, CappedLine>();

	private readonly HashSet<CrewSoul> _drawCrewText = new HashSet<CrewSoul>();

	protected RotRect? _frSelectionRect;

	private bool _canSelect = true;

	/// <summary>
	/// Gets the crew that are currently selected by the player.
	/// </summary>
	public HashSet<CrewSoul> SelectedCrew { get; } = new HashSet<CrewSoul>();

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public override bool ClearOnEscape => false;

	/// <summary>
	/// Called when a crew has been selected.
	/// </summary>
	public event EventHandler<CrewSoul>? CrewSelected;

	/// <summary>
	/// Creates a new SelectCrewState.
	/// </summary>
	public SelectCrewState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		SelectedCrew.Clear();
		_drawSelectionCircles.Clear();
		_drawSourceRects.Clear();
		_drawSourceLines.Clear();
		_drawPathLines.Clear();
		_drawCrewText.Clear();
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		CullSelectedCrew();
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		if (!Game.Gui.Reacted)
		{
			using TempHashSet<CrewSoul> tentativeCrew = TempHashSet<CrewSoul>.Alloc();
			GetCrewToSelect(ship, tentativeCrew, out var selectedHomeQuarters);
			foreach (CrewSoul c in tentativeCrew)
			{
				_drawSelectionCircles[c] = Rules.TentativeCrewCircle;
				if (Settings.ShowCrewPaths)
				{
					_drawPathLines[c] = Rules.TentativeCrewPathLine;
				}
				if (Settings.ShowCrewHomes | selectedHomeQuarters)
				{
					Part sourcePart = c.CrewSource?.Part;
					if (sourcePart != null)
					{
						Circle circle = new Circle(c.Form.GetVisualLocationOnShip(ship), c.Rules.Radius);
						_drawSourceLines[c] = (circle, sourcePart, Rules.TentativeCrewLine);
						_drawSourceRects[sourcePart] = Rules.TentativeSquadNineSlice;
					}
				}
				if (!selectedHomeQuarters)
				{
					_drawCrewText.Add(c);
				}
			}
		}
		if (SelectedCrew.Count > 0 && (!Inputs.Game.Selection || (bool)Inputs.Game.AppendSelection || Game.Gui.Reacted))
		{
			foreach (CrewSoul c2 in SelectedCrew)
			{
				_drawSelectionCircles[c2] = Rules.SelectedCrewCircle;
				if (Settings.ShowCrewPaths)
				{
					_drawPathLines[c2] = Rules.SelectedCrewPathLine;
				}
				if (Settings.ShowCrewHomes)
				{
					Part sourcePart2 = c2.CrewSource?.Part;
					if (sourcePart2 != null)
					{
						Circle circle2 = new Circle(c2.Form.GetVisualLocationOnShip(ship), c2.Rules.Radius);
						_drawSourceLines[c2] = (circle2, sourcePart2, Rules.SelectedCrewLine);
						_drawSourceRects[sourcePart2] = Rules.SelectedSquadNineSlice;
					}
				}
			}
		}
		if (SelectedCrew.Count > 0 && !Game.Gui.Reacted)
		{
			Part sourcePart3 = GetSourceUnderCursor(ship)?.Part;
			if (sourcePart3 != null && !_drawSourceRects.ContainsKey(sourcePart3))
			{
				_drawSourceRects[sourcePart3] = Rules.TentativeSquadNineSlice;
			}
		}
		ship.Renderer.EnqueueOneTimePreCrewDrawCallback(DrawCrewUnderlays);
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		_drawPathLines.Clear();
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			foreach (var (circle, sourcePart, cl) in _drawSourceLines.Values)
			{
				DrawLine(circle, sourcePart.Rect, cl);
			}
			_drawSourceLines.Clear();
			foreach (var (sourcePart2, nineSlice2) in _drawSourceRects)
			{
				DrawRect(ship, sourcePart2.Rect, nineSlice2, Color.White);
			}
			_drawSourceRects.Clear();
			Color selectionColor = Settings.GetCurrentPlayerColor();
			foreach (var (c, cr) in _drawSelectionCircles)
			{
				DrawCrewCircle(c, cr, selectionColor);
			}
			foreach (SpaceCrew sc in _drawSelectionCircles.Keys.Select((CrewSoul crewSoul2) => crewSoul2.Form).OfType<SpaceCrew>())
			{
				Sim.Overlays.DrawO2BarFor(sc);
			}
			_drawSelectionCircles.Clear();
		}
		CrewSource sourceUnderCursor = (Game.Gui.Reacted ? null : GetSourceUnderCursor(ship));
		if (SelectedCrew.Count > 0 && sourceUnderCursor != null)
		{
			if (SelectedCrew.Any((CrewSoul crewSoul2) => crewSoul2.HasPathTo(sourceUnderCursor)))
			{
				BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CrewBox/AssignSource"));
			}
			else
			{
				BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CrewBox/NoPathToSource"));
			}
		}
		else if (_drawCrewText.Count == 1)
		{
			using TempStringBuilder tsb = TempStringBuilder.Alloc();
			CrewSoul c2 = _drawCrewText.GetAnyItem();
			StringBuilder stringBuilder = tsb.StringBuilder;
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
			handler.AppendLiteral("<b>");
			handler.AppendFormatted(StringTools.EscapeForXml(c2.Name));
			handler.AppendLiteral("</b>");
			stringBuilder2.AppendLine(ref handler);
			if (c2.Role != null)
			{
				tsb.StringBuilder.AppendLine(GetReadableTextColor(c2.Role.Color.Displayed).FormatWithXml(StringTools.EscapeForXml(c2.Role.Name)));
			}
			string jobName = c2.Job?.GetJobName(c2);
			if (jobName != null)
			{
				tsb.StringBuilder.AppendLine(StringTools.EscapeForXml(jobName));
			}
			BaseSelectionState.DrawTextUnderCursor(tsb.ToString().Trim());
		}
		else if (sourceUnderCursor != null)
		{
			Color c3 = GetReadableTextColor(sourceUnderCursor.Role.Color.Displayed);
			using TempStringBuilder tsb2 = TempStringBuilder.Alloc();
			StringBuilder stringBuilder = tsb2.StringBuilder;
			StringBuilder stringBuilder3 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
			handler.AppendLiteral("<b>");
			handler.AppendFormatted(c3.FormatWithXml(StringTools.EscapeForXml(sourceUnderCursor.Role.Name)));
			handler.AppendLiteral("</b>");
			stringBuilder3.AppendLine(ref handler);
			tsb2.StringBuilder.Append(Strings.FormatText("CrewBox/NumberOfCrew", sourceUnderCursor.AssignedCrew.Count, sourceUnderCursor.TotalCapacity));
			BaseSelectionState.DrawTextUnderCursor(tsb2.ToString());
		}
		_drawCrewText.Clear();
		RotRect? frSelectionRect = _frSelectionRect;
		if (frSelectionRect.HasValue && frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f)
		{
			RotRect worldSelectionRect = Sim.Camera.ViewController.TransformFrameShapeToWorld(_frSelectionRect.Value.Regularize());
			ISprite sprite = Rules.CrewSelectionFillSprite;
			App.Graphics.SetToMaterial(sprite);
			Color c4 = sprite.VertexColor * Settings.GetCurrentPlayerColor();
			App.Graphics.Draw<Quad>(new Quad(worldSelectionRect, c4, sprite.UVRect));
			ISprite sprite2 = Rules.CrewSelectionOutlineSprite;
			App.Graphics.SetToMaterial(sprite2);
			Color c5 = sprite2.VertexColor * Settings.GetCurrentPlayerColor();
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge1, c5, sprite2.UVRect.LeftEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge2, c5, sprite2.UVRect.TopEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge3, c5, sprite2.UVRect.RightEdge));
			App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge4, c5, sprite2.UVRect.BottomEdge));
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		CullSelectedCrew();
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		Game.Cursor = Rules.SelectCrewCursor;
		HandleHotkeys(ship);
		if (!_canSelect)
		{
			_canSelect = !Inputs.Game.Selection;
		}
		if (_frSelectionRect.HasValue && (bool)Inputs.Game.Selection && !Inputs.Game.Selection.WasPressed)
		{
			RotRect r = _frSelectionRect.Value;
			r.Rotation = Sim.Camera.ViewController.FRRotation;
			Vector2 rotatedMouseLoc = Sim.Camera.ViewController.FRMouseLoc.RotateAround(r.Location, 0f - (float)r.Rotation);
			r.Right = rotatedMouseLoc.X;
			r.Bottom = rotatedMouseLoc.Y;
			_frSelectionRect = r;
		}
		else
		{
			if (Inputs.Game.Selection.WasReleased && _frSelectionRect.HasValue)
			{
				OnSelectionFinished(ship);
			}
			if (!Game.Gui.Reacted && _canSelect)
			{
				_frSelectionRect = new RotRect(Sim.Camera.ViewController.FRMouseLoc, in Vector2.Zero, Sim.Camera.ViewController.FRRotation);
			}
			else
			{
				_frSelectionRect = null;
			}
		}
		if (SelectedCrew.Count <= 0)
		{
			return;
		}
		CrewSource source = GetSourceUnderCursor(ship);
		if (source == null)
		{
			return;
		}
		if (SelectedCrew.Any((CrewSoul c) => c.HasPathTo(source)))
		{
			Game.Cursor = Rules.AssignToSquadCursor;
			if (Inputs.Game.Command.WasPressed)
			{
				List<CrewSoul> crew = new List<CrewSoul>(SelectedCrew.Where((CrewSoul c) => c.HasPathTo(source)));
				Game.NetManager.EnqueueInput(new MPSetCrewSourceInput(crew, source));
				App.Audio.Play(Rules.AssignToSquadSound, AudioGroups.Interface);
			}
		}
		else
		{
			Game.Cursor = WidgetRules.Instance.InvalidCursor;
			if (Inputs.Game.Command.WasPressed)
			{
				Game.Gui.PlayErrorSound();
			}
		}
	}

	/// <summary>
	/// Called in place of Input() while input is disabled.
	/// </summary>
	public override void NoInput()
	{
		CullSelectedCrew();
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			HandleHotkeys(ship);
		}
	}

	/// <summary>
	/// Deselects any crew that no longer exist on the selected ship.
	/// </summary>
	public void CullSelectedCrew()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			SelectedCrew.RemoveWhere((CrewSoul c) => c.HomeShip != ship);
		}
		else
		{
			SelectedCrew.Clear();
		}
	}

	/// <summary>
	/// Draws crew underlays.
	/// </summary>
	public void DrawCrewUnderlays()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		float rot = Sim.Camera.WorldRotation - (float)ship.WorldRotation;
		foreach (CrewSoul c in CrewSoul.GetFavorites(ship))
		{
			App.Graphics.SetToMaterial(Rules.FavoriteUnderlaySprite);
			Rect r = Rect.CenteredOn(c.Form.GetVisualLocationOnShip(ship), Rules.FavoriteUnderlaySprite.Size * Mathx.Sqrt(Sim.Camera.WorldUniformScale));
			App.Graphics.Draw<Quad>(new Quad(r, rot, Rules.FavoriteUnderlaySprite));
		}
		foreach (var (c2, cl) in _drawPathLines)
		{
			CrewSoul.ICrewForm form = c2.Form;
			if (!(form is ShipCrew shipCrew))
			{
				if (form is SpaceCrew spaceCrew)
				{
					DrawPath(ship, spaceCrew, cl);
				}
			}
			else
			{
				DrawPath(ship, shipCrew, cl);
			}
		}
	}

	/// <summary>
	/// Deletes the currently-selected crew, but not before prompting the player for confirmation.
	/// </summary>
	public async void PromptToDeleteSelectedCrew()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null || (!Inputs.General.SuppressConfirmation && await TwoButtonDialog.Show(Strings.FormatText("CrewBox/RemoveSelectedConfirmFmt", SelectedCrew.Count)) == TwoButtonDialog.DialogResponse.Option2))
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
		sui.CrewIDsToFire.AddRange(SelectedCrew.Select((CrewSoul c) => c.UniqueID));
		Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.ManualCrewUpdate));
	}

	/// <summary>
	/// Returns the color to use for text that represents the specified role color.
	/// </summary>
	public static Color GetReadableTextColor(Color color)
	{
		color.ToHSV(out var h, out var s, out var v);
		v = Mathx.Max(v, 0.75f);
		s = Mathx.Min(s, 0.5f);
		return Color.FromHSV(h, s, v);
	}

	/// <summary>
	/// Called to handle any hotkeys.
	/// </summary>
	private void HandleHotkeys(Ship ship)
	{
		if ((bool)Inputs.Crew.SelectAll && SelectedCrew.AddRange(ship.Crew.Assigned) > 0)
		{
			App.Audio.Play(Rules.CrewSelectSound, AudioGroups.Interface);
		}
		if (Inputs.View.FocusSelected.WasPressed && SelectedCrew.Count > 0)
		{
			Sim.Camera.ViewController.FocusOn(SelectedCrew, Inputs.Game.AppendSelection, playSound: true);
		}
		if (SelectedCrew.Count > 0 && Inputs.Crew.RemoveSelected.WasPressed && Sim.Mode.AllowRemoveCrew(ship, automatic: false, out var _))
		{
			PromptToDeleteSelectedCrew();
		}
	}

	/// <summary>
	/// Called when the player finishes drag-selecting.
	/// </summary>
	private void OnSelectionFinished(Ship ship)
	{
		bool added = false;
		using TempHashSet<CrewSoul> tentativeCrew = TempHashSet<CrewSoul>.Alloc();
		GetCrewToSelect(ship, tentativeCrew, out var _);
		if (Inputs.Game.SelectSameTypedParts.WasReleased)
		{
			TempHashSet<Role?> roles = TempHashSet<Role>.Alloc(tentativeCrew.Select((CrewSoul crewSoul) => crewSoul.Role));
			try
			{
				tentativeCrew.AddRange(ship.Crew.Assigned.Where((CrewSoul crewSoul) => roles.Contains(crewSoul.Role)));
			}
			finally
			{
				if (roles != null)
				{
					((IDisposable)roles).Dispose();
				}
			}
		}
		if ((bool)Inputs.Game.AppendSelection)
		{
			if (tentativeCrew.Count == 1 && SelectedCrew.Contains(tentativeCrew.First()))
			{
				SelectedCrew.Remove(tentativeCrew.First());
			}
			else
			{
				foreach (CrewSoul c in tentativeCrew)
				{
					if (SelectedCrew.Add(c))
					{
						added = true;
						CrewSelected?.Invoke(this, c);
					}
				}
			}
		}
		else
		{
			SelectedCrew.Clear();
			foreach (CrewSoul c2 in tentativeCrew)
			{
				if (SelectedCrew.Add(c2))
				{
					added = true;
					CrewSelected?.Invoke(this, c2);
				}
			}
		}
		if (added)
		{
			App.Audio.Play(Rules.CrewSelectSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Fills the specified collection with the crew that should be selected.
	/// </summary>
	private void GetCrewToSelect(Ship ship, HashSet<CrewSoul> crew, out bool selectedHomeQuarters)
	{
		selectedHomeQuarters = false;
		if (!_frSelectionRect.HasValue)
		{
			return;
		}
		RotRect selectionRect = _frSelectionRect.Value.Regularize();
		using TempList<Part> parts = TempList<Part>.Alloc();
		ship.Parts.FindIntersectsWithLocalShape(selectionRect.Inflate(GameApp.Rules.Crew.Radius * 2f, GameApp.Rules.Crew.Radius * 2f), parts);
		foreach (Part part in parts)
		{
			if (part.CrewPresent == null)
			{
				continue;
			}
			foreach (ShipCrew c in part.CrewPresent)
			{
				if (c.Soul.HomeShip == ship && selectionRect.IntersectsWith(new Circle(c.VisualLocation, c.Rules.Radius)))
				{
					crew.Add(c.Soul);
					if (selectionRect.Size.Length < 0.01f)
					{
						return;
					}
				}
			}
		}
		using TempList<SpaceCrew> spaceCrew = TempList<SpaceCrew>.Alloc();
		Sim.Crew.FindSpaceCrewIntersectingWith(ship.TransformShapeToWorld(selectionRect), spaceCrew);
		foreach (SpaceCrew sc in spaceCrew)
		{
			if (sc.Soul.HomeShip == ship)
			{
				crew.Add(sc.Soul);
			}
		}
		if (crew.Count != 0 || !(selectionRect.Size.Length < 0.01f))
		{
			return;
		}
		Part part2 = ship.Parts.GetPartUnderShipPoint(selectionRect.Location);
		if (part2 != null)
		{
			CrewSource source = CrewSource.GetOnPart(part2);
			if (source != null)
			{
				crew.AddRange(source.AssignedCrew);
				selectedHomeQuarters = true;
			}
		}
	}

	/// <summary>
	/// Draws the path of the specified crew.
	/// </summary>
	private void DrawPath(Ship ship, ShipCrew c, CappedLine line)
	{
		if (!c.HasPath)
		{
			return;
		}
		float length;
		using (TempList<Vector2> path = TempList<Vector2>.Alloc())
		{
			c.GetRemainingPath(path);
			path.Insert(0, c.VisualLocation);
			Vector2 p1 = path[path.Count - 1];
			Vector2? p2 = null;
			length = 0f;
			for (int i = path.Count - 2; i >= 0; i--)
			{
				Vector2 p3 = path[i];
				if (!p2.HasValue || new Line(in p1, p2.Value).DistanceTo(in p3) < 0.01f)
				{
					p2 = p3;
				}
				else
				{
					_DrawPath(new Segment(p2.Value, in p1));
					p1 = p2.Value;
					p2 = p3;
				}
			}
			if (p2.HasValue)
			{
				_DrawPath(new Segment(p2.Value, in p1));
			}
		}
		void _DrawPath(Segment seg)
		{
			length += seg.Length;
			float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
			line.Draw(ship.TransformPointFrom(seg.Point1, c.Ship), ship.TransformPointFrom(seg.Point2, c.Ship), Color.White, scale, 0f - length - (float)App.Clock.Time * Rules.CrewPathLineUSpeed * scale);
		}
	}

	/// <summary>
	/// Draws the path of the specified crew.
	/// </summary>
	private void DrawPath(Ship ship, SpaceCrew c, CappedLine line)
	{
		Vector2? nextVisualDestination = c.NextVisualDestination;
		if (nextVisualDestination.HasValue)
		{
			Vector2 dest = nextVisualDestination.GetValueOrDefault();
			float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
			line.Draw(ship.TransformPointFromWorld(c.WorldLocation), ship.TransformPointFromWorld(dest), Color.White, scale, (float)(-App.Clock.Time) * Rules.CrewPathLineUSpeed * scale);
		}
	}
}

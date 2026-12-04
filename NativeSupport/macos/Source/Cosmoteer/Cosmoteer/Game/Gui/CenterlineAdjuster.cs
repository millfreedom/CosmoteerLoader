using System;
using System.Collections.Generic;
using System.ComponentModel;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Windows;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Displays and allows the player to adjust a ship's centerline.
/// </summary>
internal class CenterlineAdjuster : Widget
{
	/// <summary>
	/// Specifies which centerline is being adjusted.
	/// </summary>
	public enum Centerline
	{
		BuildX,
		BuildY,
		BuildNESW,
		BuildNWSE,
		PaintX,
		PaintY,
		PaintNESW,
		PaintNWSE
	}

	/// <summary>
	/// Allows a handle to be dragged to adjust the centerline.
	/// </summary>
	private class HandleDragController : BaseWidgetDragController
	{
		private readonly CenterlineAdjuster _ca;

		private Vector2 _shipOffset;

		/// <summary>
		/// Creates a new HandleDragController.
		/// </summary>
		public HandleDragController(CenterlineAdjuster ca)
		{
			if (ca == null)
			{
				throw new ArgumentNullException("ca");
			}
			_ca = ca;
		}

		/// <summary>
		/// Called when the user has started to drag the Widget.
		/// </summary>
		/// <param name="cursorStartLoc">The current location of the mouse cursor.</param>
		protected override void OnDragStarted(Vector2 cursorStartLoc)
		{
			Ship ship = _ca._getShip();
			if (ship != null)
			{
				_shipOffset = ToShipLoc(ship, Widget.ScreenRect.Center) - ToShipLoc(ship, cursorStartLoc);
			}
			else
			{
				_shipOffset = Vector2.Zero;
			}
		}

		/// <summary>
		/// Called as the user continues to drag the Widget.
		/// </summary>
		/// <param name="cursorStartLoc">The location of the mouse cursor when the drag was started.</param>
		/// <param name="totalCursorDelta">The difference between the current cursor location and its location when the drag was started.</param>
		/// <returns>Whether the drag caused a movement.</returns>
		protected override bool OnDragContinued(Vector2 cursorStartLoc, Vector2 totalCursorDelta)
		{
			Ship ship = _ca._getShip();
			if (ship == null)
			{
				return false;
			}
			Vector2 shipLoc = ToShipLoc(ship, Root.UIMouseLocation) + _shipOffset;
			Range<int> newCenterline = _ca.GetCenterlineFromShipLoc(ship, shipLoc);
			Range<int> curCenterline = _ca.GetShipCenterline(ship);
			if (newCenterline.Min + newCenterline.Max != curCenterline.Min + curCenterline.Max)
			{
				_ca.SetShipCenterline(ship, newCenterline);
				return true;
			}
			return false;
		}

		/// <summary>
		/// Converts the specified UI-relative point to a ship-relative point.
		/// </summary>
		private Vector2 ToShipLoc(Ship ship, Vector2 uiLoc)
		{
			Vector2 screenLoc = Root.TransformToPixels(uiLoc);
			Vector2 worldLoc = ship.Sim.Viewport.TransformScreenPointToWorld(screenLoc);
			return ship.TransformPointFromWorld(worldLoc);
		}
	}

	private static readonly List<(Direction, Cursor?)> CURSORS = new List<(Direction, Cursor)>
	{
		(Direction.Right, WindowBox.Default.ResizeController.ResizeRightCursor),
		(Direction.DownRight, WindowBox.Default.ResizeController.ResizeBottomRightCursor),
		(Direction.Down, WindowBox.Default.ResizeController.ResizeBottomCursor),
		(Direction.DownLeft, WindowBox.Default.ResizeController.ResizeBottomLeftCursor),
		(Direction.Left, WindowBox.Default.ResizeController.ResizeLeftCursor),
		(Direction.UpLeft, WindowBox.Default.ResizeController.ResizeTopLeftCursor),
		(Direction.Up, WindowBox.Default.ResizeController.ResizeTopCursor),
		(Direction.UpRight, WindowBox.Default.ResizeController.ResizeTopRightCursor)
	};

	private readonly GameGui _gameGui;

	private readonly Centerline _centerline;

	private readonly Func<Ship?> _getShip;

	private readonly Image _handle1;

	private readonly Image _handle2;

	private readonly HandleDragController _dragController1;

	private readonly HandleDragController _dragController2;

	/// <summary>
	/// Gets the rules for this CenterlineAdjuster.
	/// </summary>
	public MirrorLineRules Rules { get; }

	/// <summary>
	/// Creates a new CenterlineAdjuster.
	/// </summary>
	public CenterlineAdjuster(GameGui gameGui, MirrorLineRules rules, Centerline centerline, Func<Ship?> getShip)
	{
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		if (!Enum.IsDefined(centerline))
		{
			throw new InvalidEnumArgumentException("centerline", (int)centerline, typeof(Centerline));
		}
		if (getShip == null)
		{
			throw new ArgumentNullException("getShip");
		}
		Rules = rules;
		_gameGui = gameGui;
		_centerline = centerline;
		_getShip = getShip;
		Components.Add(new WidgetDelegatedRenderer(OnDrawCenterline, this));
		_handle1 = new Image(Rules.HandleSprite);
		_handle1.Size = Rules.HandleSize;
		_handle1.Sprite.ScaleMode = SpriteScaleMode.None;
		_dragController1 = new HandleDragController(this);
		_handle1.Components.Add(_dragController1);
		Components.Add(new WidgetSingleChild<Image>(this, _handle1));
		_handle2 = new Image(Rules.HandleSprite);
		_handle2.Size = Rules.HandleSize;
		_handle2.Sprite.ScaleMode = SpriteScaleMode.None;
		_dragController2 = new HandleDragController(this);
		_handle2.Components.Add(_dragController2);
		Components.Add(new WidgetSingleChild<Image>(this, _handle2));
		this.BeforeDrawWhileActive(OnUpdateHandles);
	}

	/// <summary>
	/// Called when the centerline should be rendered.
	/// </summary>
	private void OnDrawCenterline(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Ship ship = _getShip();
		if (ship != null)
		{
			Segment s = GetUISegment(ship);
			gfx.SetToMaterial(null);
			gfx.Draw<Seg>(new Seg(s, Rules.MirrorLineColor));
		}
	}

	/// <summary>
	/// Called when the positions of the handles should be updated.
	/// </summary>
	private void OnUpdateHandles(object? sender, EventArgs e)
	{
		Ship ship = _getShip();
		if (ship != null)
		{
			float scale = 1f / Mathx.Sqrt(_gameGui.Sim.Camera.UniformScale);
			Segment s = GetUISegment(ship);
			Vector2 handleSize = Rules.HandleSize * scale;
			_handle1.ScreenRect = Rect.CenteredOn(in s.Point1, in handleSize);
			_handle2.ScreenRect = Rect.CenteredOn(in s.Point2, in handleSize);
			Vector2 spriteSize = Rules.HandleSprite.Size * scale;
			_handle1.Sprite.DesiredSize = spriteSize;
			_handle2.Sprite.DesiredSize = spriteSize;
			Direction rot = s.Point1.DirectionTo(in s.Point2);
			_handle1.RenderSettings.Rotation = rot;
			_handle2.RenderSettings.Rotation = rot;
			Cursor cursor = GetCursor(rot);
			_dragController1.DragCursor = cursor;
			_dragController2.DragCursor = cursor;
		}
	}

	/// <summary>
	/// Returns the cursor that is the best match for the specified rotation.
	/// </summary>
	private static Cursor? GetCursor(Direction rot)
	{
		rot -= (float)Angle.Ninety;
		Angle bestAngle = new Angle(float.MaxValue);
		Cursor bestCursor = null;
		foreach (var cURSOR in CURSORS)
		{
			Direction d = cURSOR.Item1;
			Cursor c = cURSOR.Item2;
			Angle a = d.AngularDistanceTo(rot);
			if ((float)a < (float)bestAngle)
			{
				bestAngle = a;
				bestCursor = c;
			}
		}
		return bestCursor;
	}

	/// <summary>
	/// Returns a Segment in UI coordinates representing the ship's centerline as it should be rendered.
	/// </summary>
	private Segment GetUISegment(Ship ship)
	{
		float centerline = GetShipCenterlineValue(ship);
		IntRect bounds = GetShipBounds(ship).Inflate(4);
		Segment seg = default;
		switch (_centerline)
		{
		case Centerline.BuildX:
		case Centerline.PaintX:
			seg.Point1 = new Vector2(centerline, bounds.Top);
			seg.Point2 = new Vector2(centerline, bounds.Bottom);
			break;
		case Centerline.BuildY:
		case Centerline.PaintY:
			seg.Point1 = new Vector2(bounds.Left, centerline);
			seg.Point2 = new Vector2(bounds.Right, centerline);
			break;
		case Centerline.BuildNESW:
		case Centerline.PaintNESW:
		{
			Vector2 nwseOffset = new Vector2(1f, 1f) * centerline;
			seg.Point1 = new Vector2(-1f, 1f) * bounds.Top + nwseOffset;
			seg.Point2 = new Vector2(-1f, 1f) * bounds.Bottom + nwseOffset;
			break;
		}
		case Centerline.BuildNWSE:
		case Centerline.PaintNWSE:
		{
			Vector2 neswOffset = new Vector2(-1f, 1f) * centerline;
			seg.Point1 = new Vector2(1f, 1f) * bounds.Left + neswOffset;
			seg.Point2 = new Vector2(1f, 1f) * bounds.Right + neswOffset;
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		seg = ship.TransformShapeToWorld(seg);
		seg = _gameGui.Sim.Viewport.TransformScreenShapeFromWorld(seg);
		return Root.PixelToUIMatrix.TransformSegment(in seg);
	}

	/// <summary>
	/// Returns the ship's current centerline range.
	/// </summary>
	private Range<int> GetShipCenterline(Ship ship)
	{
		return _centerline switch
		{
			Centerline.BuildX => ship.Metadata.GetBuildCenterlineX(), 
			Centerline.BuildY => ship.Metadata.GetBuildCenterlineY(), 
			Centerline.BuildNESW => ship.Metadata.GetBuildCenterlineNESW(), 
			Centerline.BuildNWSE => ship.Metadata.GetBuildCenterlineNWSE(), 
			Centerline.PaintX => ship.Metadata.GetPaintCenterlineX(), 
			Centerline.PaintY => ship.Metadata.GetPaintCenterlineY(), 
			Centerline.PaintNESW => ship.Metadata.GetPaintCenterlineNESW(), 
			Centerline.PaintNWSE => ship.Metadata.GetPaintCenterlineNWSE(), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Returns the ship-relative coordinate of the centerline.
	/// </summary>
	private float GetShipCenterlineValue(Ship ship)
	{
		Range<int> r = GetShipCenterline(ship);
		return (float)(r.Min + r.Max) / 2f;
	}

	/// <summary>
	/// Returns the bounds of the ship in which the centerline should be rendered.
	/// </summary>
	private IntRect GetShipBounds(Ship ship)
	{
		switch (_centerline)
		{
		case Centerline.BuildX:
		case Centerline.BuildY:
			return ship.BlueprintParts.BoundingRect ?? ship.Rules.MaxBorders;
		case Centerline.BuildNESW:
		case Centerline.BuildNWSE:
			return ship.BlueprintParts.DiagonalBounds ?? ship.Rules.MaxDiagonalBorders;
		case Centerline.PaintX:
		case Centerline.PaintY:
			return ship.Parts.BoundingRect ?? ship.Rules.MaxBorders;
		case Centerline.PaintNESW:
		case Centerline.PaintNWSE:
			return ship.Parts.DiagonalBounds ?? ship.Rules.MaxDiagonalBorders;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns the centerline that is closest to the specified ship-relative location.
	/// </summary>
	private Range<int> GetCenterlineFromShipLoc(Ship ship, Vector2 shipLoc)
	{
		float val;
		Range<int> bounds;
		switch (_centerline)
		{
		case Centerline.BuildX:
		case Centerline.PaintX:
			val = shipLoc.X;
			bounds = ship.Rules.MaxBorders.XRange;
			break;
		case Centerline.BuildY:
		case Centerline.PaintY:
			val = shipLoc.Y;
			bounds = ship.Rules.MaxBorders.YRange;
			break;
		case Centerline.BuildNESW:
		case Centerline.PaintNESW:
			val = shipLoc.ScalarProjectOnto(new Vector2(1f, 1f)) * 0.70710677f;
			bounds = ship.Rules.MaxDiagonalBorders.XRange;
			break;
		case Centerline.BuildNWSE:
		case Centerline.PaintNWSE:
			val = shipLoc.ScalarProjectOnto(new Vector2(-1f, 1f)) * 0.70710677f;
			bounds = ship.Rules.MaxDiagonalBorders.YRange;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		float twiceVal = Mathx.Round(val * 2f);
		Range<int> ret = default;
		ret.Min = Mathx.Clamp((int)Mathx.Floor(twiceVal / 2f), bounds);
		ret.Max = Mathx.Clamp((int)Mathx.Floor((twiceVal + 1f) / 2f), bounds);
		return ret;
	}

	/// <summary>
	/// Sets the appropriate centerline of the specified ship to the specified value.
	/// </summary>
	private void SetShipCenterline(Ship ship, Range<int> centerline)
	{
		switch (_centerline)
		{
		case Centerline.BuildX:
			ship.Metadata.BuildCenterlineX = centerline;
			break;
		case Centerline.BuildY:
			ship.Metadata.BuildCenterlineY = centerline;
			break;
		case Centerline.BuildNESW:
			ship.Metadata.BuildCenterlineNESW = centerline;
			break;
		case Centerline.BuildNWSE:
			ship.Metadata.BuildCenterlineNWSE = centerline;
			break;
		case Centerline.PaintX:
			ship.Metadata.PaintCenterlineX = centerline;
			break;
		case Centerline.PaintY:
			ship.Metadata.PaintCenterlineY = centerline;
			break;
		case Centerline.PaintNESW:
			ship.Metadata.PaintCenterlineNESW = centerline;
			break;
		case Centerline.PaintNWSE:
			ship.Metadata.PaintCenterlineNWSE = centerline;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}
}

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// The selection state active when the player is making a local FTL jump.
/// </summary>
internal class LocalFtlJumpState : BaseSelectionState
{
	private bool _skipNextZoomRestore;

	private float _restoreCamZoom;

	private Halfling.Geometry.Vector2 _restoreCamLoc;

	private readonly List<Ship> _restoreFocusTargets = new List<Ship>();

	/// <summary>
	/// Gets the GameGuiRules.
	/// </summary>
	public GameGuiRules Rules => Game.Gui.Rules;

	/// <summary>
	/// Gets whether indicators should respond to user input.
	/// </summary>
	public override IndicatorInteractionsMode AllowIndicatorInteractions => IndicatorInteractionsMode.Partial;

	/// <summary>
	/// Initializes a new BaseSelectionState.
	/// </summary>
	public LocalFtlJumpState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		Halfling.Geometry.Vector2 center = Sim.Camera.WorldLocation;
		float greatestX = 0f;
		float greatestY = 0f;
		foreach (ObjectIndicatorSource source in ObjectIndicatorSource.GetAllInScene(Sim))
		{
			if (source is ShipIndicatorSource shipSource)
			{
				if (!shipSource.IsValidFtlDestination())
				{
					continue;
				}
			}
			else if (!(source is StasisLandmark { IsUsableFtlPointForLocalPlayer: not false }))
			{
				continue;
			}
			Halfling.Geometry.Vector2 distanceVector = System.Numerics.Vector2.Abs(source.WorldLocation - center);
			if (distanceVector.X > greatestX)
			{
				greatestX = distanceVector.X;
			}
			if (distanceVector.Y > greatestY)
			{
				greatestY = distanceVector.Y;
			}
		}
		Halfling.Geometry.Vector2 requiredSize = new Halfling.Geometry.Vector2(greatestX, greatestY);
		if (requiredSize == Halfling.Geometry.Vector2.Zero)
		{
			requiredSize = new Halfling.Geometry.Vector2(float.PositiveInfinity, float.PositiveInfinity);
		}
		else
		{
			requiredSize *= 2f * GameApp.Rules.Simulation.Camera.FTLZoomOutBufferMult;
		}
		if ((bool)Inputs.General.SuppressConfirmation != Settings.ZoomOutOnFtl && Sim.Camera.ViewController.ZoomOutToFit(requiredSize))
		{
			_skipNextZoomRestore = false;
			_restoreCamZoom = Sim.Camera.ViewController.FRZoomScale;
			_restoreCamLoc = Sim.Camera.WorldLocation;
			_restoreFocusTargets.Clear();
			_restoreFocusTargets.AddRange(Sim.Camera.ViewController.FocusTargets.OfType<Ship>());
			FixedPointFocusTarget focusTarget = new FixedPointFocusTarget(center);
			Sim.Camera.ViewController.FocusOn(focusTarget, append: false, playSound: false, cancelOnArrival: true, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
		}
		else
		{
			_skipNextZoomRestore = true;
		}
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		if (!Game.Gui.ShipGui.HasOpenToolbox && !_skipNextZoomRestore)
		{
			_restoreFocusTargets.RemoveAll((Ship ft) => !ft.ExistsInSim(Sim));
			if (_restoreFocusTargets.Count > 1)
			{
				Sim.Camera.ViewController.FocusOn(_restoreFocusTargets, append: false, playSound: false, clearFrameOfReference: true, clearFrameOfRotation: true);
			}
			else if (_restoreFocusTargets.Count == 1)
			{
				Sim.Camera.ViewController.FocusOn(_restoreFocusTargets[0], append: false, playSound: false, cancelOnArrival: false, setFrameOfReference: true, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: false, clearFrameOfRotation: true);
			}
			else
			{
				Sim.Camera.ViewController.FocusOn(new FixedPointFocusTarget(_restoreCamLoc), append: false, playSound: false, cancelOnArrival: true, setFrameOfReference: false, setFrameOfRotation: false, zeroFRRotation: false, clearFrameOfReference: true, clearFrameOfRotation: true);
			}
			Sim.Camera.ViewController.FRTargetZoomScale = _restoreCamZoom;
		}
		_skipNextZoomRestore = false;
		_restoreFocusTargets.Clear();
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		Halfling.Geometry.Vector2? dest = GetDestination(out var destID);
		bool canAfford = false;
		if (dest.HasValue)
		{
			Sim.GetTotalFtlJumpFuelCost(GetJumpingShips(dest), dest.Value, out canAfford);
		}
		Game.Cursor = ((dest.HasValue & canAfford) ? Rules.FtlJumpCursor : WidgetRules.Instance.InvalidCursor);
		if (Inputs.Game.UseTool.WasReleased)
		{
			if (dest.HasValue & canAfford)
			{
				PlotFtlJump(dest.Value, destID);
			}
			else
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
		Halfling.Geometry.Vector2? dest = GetDestination(out var destID);
		if (dest.HasValue)
		{
			Sim.GetTotalFtlJumpFuelCost(GetJumpingShips(dest), dest.Value, out var canAfford);
			if (canAfford)
			{
				Game.Cursor = Rules.FtlJumpCursor;
				if (Inputs.General.UIClick.WasReleased)
				{
					PlotFtlJump(dest.Value, destID);
				}
			}
			else
			{
				Game.Cursor = WidgetRules.Instance.InvalidCursor;
				if (Inputs.General.UIClick.WasReleased)
				{
					Game.Gui.PlayErrorSound();
				}
			}
		}
		else if (Game.Gui.UICommandContext != null)
		{
			Game.Cursor = WidgetRules.Instance.InvalidCursor;
			if (Inputs.General.UIClick.WasReleased)
			{
				Game.Gui.PlayErrorSound();
			}
		}
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		Halfling.Geometry.Vector2? dest = GetDestination(out var _);
		Halfling.Geometry.Vector2 end = dest ?? Sim.WorldMouseLoc;
		float scale = Sim.Camera.WorldUniformScale;
		foreach (Ship ship in GetJumpingShips(dest))
		{
			Rules.FtlJumpLine.Draw(ship.WorldCenter, end, dest.HasValue ? Color.White : new Color(1f, 1f, 1f, 0.5f), scale, (float)(-App.Clock.Time) * Rules.FtlJumpLinePulseSpeed * scale);
		}
	}

	/// <summary>
	/// Draws the state immediately after the gui is drawn.
	/// </summary>
	public override void DrawGuiOverlay()
	{
		using TempDictionary<Ship, (int, float)> fuelCostPerShip = TempDictionary<Ship, (int, float)>.Alloc();
		Halfling.Geometry.Vector2? dest = GetDestination(out var _);
		using TempList<Ship> ships = TempList<Ship>.Alloc(GetJumpingShips(dest));
		if (ships.Count == 0)
		{
			return;
		}
		int totalCost = ((!dest.HasValue) ? Sim.GetTotalFtlJumpFuelCost(ships, Sim.WorldMouseLoc, out var canAfford, fuelCostPerShip) : Sim.GetTotalFtlJumpFuelCost(ships, dest.Value, out canAfford, fuelCostPerShip));
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (ships.Count == 1)
			{
				Ship ship = ships[0];
				int available = ship.Ftl.GetTotalFuel();
				float km = fuelCostPerShip[ship].Item2 / 1000f;
				sb.AppendLine(Strings.FormatText("Hud/DistFmt", km));
				sb.Append(totalCost.ToXmlFuelCostAndAvailableString(available));
			}
			else
			{
				foreach (Ship ship2 in ships)
				{
					(int, float) tuple = fuelCostPerShip[ship2];
					int cost = tuple.Item1;
					float dist = tuple.Item2;
					int available2 = ship2.Ftl.GetTotalFuel();
					float km2 = dist / 1000f;
					StringBuilder stringBuilder = sb;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(5, 3, stringBuilder);
					handler.AppendFormatted(ship2.Metadata.XmlShipName);
					handler.AppendLiteral(": ");
					handler.AppendFormatted(cost.ToXmlFuelCostAndAvailableString(available2));
					handler.AppendLiteral(" (");
					handler.AppendFormatted(Strings.FormatText("Hud/DistFmt", km2));
					handler.AppendLiteral(")");
					stringBuilder.AppendLine(ref handler);
				}
				sb.Append(Strings.FormatText("GalaxyMap/TotalFuelCostFmt", totalCost.ToXmlFuelCostString(canAfford)));
			}
			BaseSelectionState.DrawTextUnderCursor(sb.ToString());
		}
	}

	/// <summary>
	/// Returns all of the ships that will be making the FTL jump.
	/// </summary>
	public IEnumerable<Ship> GetJumpingShips(Halfling.Geometry.Vector2? dest)
	{
		return Sim.PlayerInput.SelectedCommandExecutableShips.Where((Ship s) => s.Ftl.HasFtlDrives && (!dest.HasValue || s.DetWorldBoundingCircle.DistanceTo(dest.Value) >= s.Rules.LocalJumpMinDistance));
	}

	/// <summary>
	/// Plots an FTL jump to the specified destination.
	/// </summary>
	private void PlotFtlJump(Halfling.Geometry.Vector2 dest, ObjectID destID)
	{
		foreach (Ship ship in GetJumpingShips(dest))
		{
			FtlLocalJumpCommand cmd = new FtlLocalJumpCommand(ship, ship.Commands.AllocLocalCommandID(), destID);
			Game.NetManager.EnqueueInput(new MPEnqueueCommandsInput(cmd, append: false, playLocalSound: true));
		}
		Game.Gui.StateSelectionManager.ClearSelected();
		App.Audio.Play(GameApp.Rules.Game.GameGui.PlotCourseLocalSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Returns the currently-highlighted destination, or null if the player isn't highlighting one.
	/// </summary>
	private Halfling.Geometry.Vector2? GetDestination(out ObjectID destID)
	{
		CommandContext uICommandContext = Game.Gui.UICommandContext;
		if (!(uICommandContext is CommandContext.ShipContext sc))
		{
			if (uICommandContext is CommandContext.StasisLandmarkContext slc)
			{
				if (slc.Landmark.IsUsableFtlPointForLocalPlayer && !slc.Landmark.IsEnemy && GetJumpingShips(slc.Landmark.WorldLocation).Any())
				{
					destID = slc.Landmark.StasisSpawner.ReservedObjectID;
					return slc.Landmark.WorldLocation;
				}
			}
			else
			{
				Ship ship = Sim.PlayerInput.GetShipUnderCursor(_IsValid);
				if (ship != null)
				{
					destID = ship.UniqueID;
					return ship.DetWorldCenter;
				}
			}
		}
		else if (_IsValid(sc.Ship))
		{
			destID = sc.Ship.UniqueID;
			return sc.Ship.DetWorldCenter;
		}
		destID = default;
		return null;
		bool _IsValid(Ship dest)
		{
			using TempHashSet<int> playerIndexes = TempHashSet<int>.Alloc(from s in GetJumpingShips(dest.DetWorldCenter)
				where s != dest
				select s.Metadata.PlayerIndex);
			return playerIndexes.Any(dest.IsUsableFtlPointFor);
		}
	}
}

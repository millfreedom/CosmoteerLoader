using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Crew;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Overlays;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Async;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Simulation;

/// <summary>
/// Renders both overlays and underlays into game world space.
/// </summary>
internal class SimOverlayRenderer : SimComponent, IDisposable
{
	public const float SELECTION_CIRCLE_INFLATE = 1.5f;

	public const float TARGET_CIRCLE_INFLATE = 0.5f;

	private readonly TextRenderer _shipNameText;

	private readonly TextRenderer _partControlGroupsText;

	private readonly UntilValueTaskQueue<int> _beforeDrawUnderlaysTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterDrawUnderlaysTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _beforeDrawOverlaysTasks = new UntilValueTaskQueue<int>();

	private readonly UntilValueTaskQueue<int> _afterDrawOverlaysTasks = new UntilValueTaskQueue<int>();

	private float _backgroundDimT;

	private readonly List<Ship> _shipsUnderCursor = new List<Ship>();

	private readonly BatchedPartNineSliceRenderer _selectedPlayerPartNineSliceRenderer;

	private readonly BatchedPartNineSliceRenderer _selectedNeutralPartNineSliceRenderer;

	private readonly BatchedPartNineSliceRenderer _tentativePlayerPartNineSliceRenderer;

	private readonly BatchedPartNineSliceRenderer _tentativeNeutralPartNineSliceRenderer;

	private readonly BatchedPartNineSliceRenderer _focusPartNineSliceRenderer;

	private readonly BatchedPartNineSliceRenderer _salvageNineSliceRenderer;

	private readonly BatchedPartNineSliceRenderer _tentativeSalvageNineSliceRenderer;

	private readonly BatchedIconRenderer<Nugget> _selectedNuggetCollectIconRenderer;

	private readonly BatchedIconRenderer<Nugget> _tentativeNuggetCollectIconRenderer;

	private readonly BatchedCappedLineRenderer<IResourceSink, IResourceSource> _resourceTransferLineRenderer;

	private readonly BatchedCappedLineRenderer<Ship, CrewSoul> _selectedCrewLineRenderer;

	private readonly BatchedCappedLineRenderer<Ship, CrewSoul> _tentativeCrewLineRenderer;

	private readonly BatchedCappedLineRenderer<Ship, CrewSoul> _warningCrewLineRenderer;

	/// <summary>
	/// Gets the simulation GUI rules.
	/// </summary>
	public SimGuiRules Rules => Sim.Rules.SimGui;

	/// <summary>
	/// Gets the renderer for ship velocity info overlays.
	/// </summary>
	public ShipInfoOverlayRenderer ShipInfoOverlayRenderer { get; } = new ShipInfoOverlayRenderer();

	/// <summary>
	/// Gets or sets whether prohibited zones should be shown.
	/// </summary>
	public bool ShowProhibitedZones { get; set; }

	/// <summary>
	/// Gets how much the prohibited zones should be faded in.
	/// </summary>
	public float ProhibitedZoneOpacity { get; private set; }

	/// <summary>
	/// Gets or sets whether blueprints should be shown.
	/// </summary>
	public bool ShowBlueprints { get; set; }

	/// <summary>
	/// Gets how much the blueprints should be faded in and the physical ship structure darkened.
	/// </summary>
	public float BlueprintOpacity { get; private set; }

	/// <summary>
	/// Gets which part blueprints will be displayed.
	/// </summary>
	public BlueprintGraphicsMode BlueprintGraphicsMode { get; set; } = BlueprintGraphicsMode.Delta;

	/// <summary>
	/// Gets or sets whether redprints should be shown.
	/// </summary>
	public bool ShowRedprints { get; set; }

	/// <summary>
	/// Gets how much the redprints should be faded in.
	/// </summary>
	public float RedprintOpacity { get; private set; }

	/// <summary>
	/// Gets or sets whether the ship build grid should be shown.
	/// </summary>
	public bool ShowShipGrid { get; set; }

	/// <summary>
	/// Gets how much the ship build grid should be faded in.
	/// </summary>
	public float ShipGridOpacity { get; private set; }

	/// <summary>
	/// Gets or sets whether the background image should be dimmed.
	/// </summary>
	public bool DimBackground { get; set; }

	/// <summary>
	/// Gets or sets the amount by which the background should be dimmed.
	/// </summary>
	public float BackgroundDimOpacity => Mathx.Lerp(0f, Rules.BackgroundDimOpacity, _backgroundDimT);

	/// <summary>
	/// Gets a collection containing the follow circles that have been rendered this frame so far.
	/// </summary>
	public HashSet<Ship> FollowCirclesRendered { get; } = new HashSet<Ship>();

	/// <summary>
	/// Called when any custom overlays should be rendered.
	/// </summary>
	public event EventHandler<EventArgs>? DrawingCustomOverlays;

	/// <summary>
	/// Called when any custom underlays should be rendered.
	/// </summary>
	public event EventHandler<EventArgs>? DrawingCustomUnderlays;

	/// <summary>
	/// Creates the SimOverlayRenderer.
	/// </summary>
	public SimOverlayRenderer(SimRoot sim)
		: base(sim)
	{
		_shipNameText = new TextRenderer("", IntRect.Zero, PerformanceMode.Dynamic)
		{
			Font = WidgetRules.Instance.ShadowFont,
			HAlignment = HAlignment.Center,
			VAlignment = VAlignment.Top,
			Clip = false,
			UseOrthographicTransforms = true,
			XmlFormatting = true,
			FontSize = WidgetRules.Instance.Label.TextRenderer.FontSize,
			Color = WidgetRules.Instance.Label.TextRenderer.Color
		};
		_partControlGroupsText = new TextRenderer("", IntRect.Zero, PerformanceMode.Dynamic)
		{
			XmlFormatting = true,
			HAlignment = HAlignment.Center,
			VAlignment = VAlignment.Bottom,
			Clip = false,
			UseOrthographicTransforms = false,
			BackgroundColor = new Color(0f, 0f, 0f, 0.5f)
		};
		_selectedPlayerPartNineSliceRenderer = new BatchedPartNineSliceRenderer(Rules.SelectedPartNineSlice);
		_selectedNeutralPartNineSliceRenderer = new BatchedPartNineSliceRenderer(Rules.SelectedPartNineSlice);
		_tentativePlayerPartNineSliceRenderer = new BatchedPartNineSliceRenderer(Rules.TentativePartNineSlice);
		_tentativeNeutralPartNineSliceRenderer = new BatchedPartNineSliceRenderer(Rules.TentativePartNineSlice);
		_focusPartNineSliceRenderer = new BatchedPartNineSliceRenderer(Rules.FocusPartNineSlice);
		_salvageNineSliceRenderer = new BatchedPartNineSliceRenderer(Rules.ScheduledSalvageNineSlice, Rules.ScheduledSalvageReticleSprite);
		_tentativeSalvageNineSliceRenderer = new BatchedPartNineSliceRenderer(Rules.TentativeSalvageNineSlice, Rules.TentativeScheduledSalvageReticleSprite);
		_selectedNuggetCollectIconRenderer = new BatchedIconRenderer<Nugget>(Rules.SelectedScheduledNuggetCollectSprite);
		_tentativeNuggetCollectIconRenderer = new BatchedIconRenderer<Nugget>(Rules.TentativeScheduledNuggetCollectSprite);
		_resourceTransferLineRenderer = new BatchedCappedLineRenderer<IResourceSink, IResourceSource>(GameApp.Rules.Game.GameGui.Resources.ResourceTransferLine);
		_selectedCrewLineRenderer = new BatchedCappedLineRenderer<Ship, CrewSoul>(Rules.SelectedShipCrewLine);
		_tentativeCrewLineRenderer = new BatchedCappedLineRenderer<Ship, CrewSoul>(Rules.TentativeShipCrewLine);
		_warningCrewLineRenderer = new BatchedCappedLineRenderer<Ship, CrewSoul>(Rules.ShipCrewWarningLine);
		sim.BeforeDraw += OnBeforeDraw;
		sim.Rendering.UnderlayHook.AfterDraw += OnDrawUnderlays;
		sim.Rendering.ShipUpperStage.AfterDraw += OnDrawCrewUnderlays;
		sim.Rendering.OverlayHook.AfterDraw += OnDrawOverlays;
		sim.BeforeUpdate += _OnBeforeUpdate;
		sim.Components.Add(this);
		sim.Components.Add(new CustomDrawProxy(3100, OnDrawBlueprints));
		void _OnBeforeUpdate(object? sender, EventArgs e)
		{
			ShipInfoOverlayRenderer.ClearInactive();
		}
	}

	/// <summary>
	/// Releases the graphics memory allocated by this component.
	/// </summary>
	public void Dispose()
	{
		_selectedPlayerPartNineSliceRenderer.Dispose();
		_selectedNeutralPartNineSliceRenderer.Dispose();
		_tentativePlayerPartNineSliceRenderer.Dispose();
		_tentativeNeutralPartNineSliceRenderer.Dispose();
		_focusPartNineSliceRenderer.Dispose();
		_salvageNineSliceRenderer.Dispose();
		_tentativeSalvageNineSliceRenderer.Dispose();
		_selectedNuggetCollectIconRenderer.Dispose();
		_tentativeNuggetCollectIconRenderer.Dispose();
		_resourceTransferLineRenderer.Dispose();
		_selectedCrewLineRenderer.Dispose();
		_tentativeCrewLineRenderer.Dispose();
		_warningCrewLineRenderer.Dispose();
	}

	/// <summary>
	/// Draws a health and other status bars above the specified part.
	/// </summary>
	public void DrawStatusBarsFor(Part part, bool drawControlGroups = false, bool drawProgressBars = true, SceneViewport? showInViewport = null)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		RotRect worldRect = part.Ship.TransformShapeToWorld((RotRect)part.Rect);
		SceneViewport viewport = showInViewport ?? Sim.Viewport;
		Rect screenRect = viewport.TransformScreenShapeFromWorld(worldRect).BoundingRect;
		IntRect? region = viewport.Region;
		if (region.HasValue)
		{
			screenRect.Location -= (Vector2)region.Value.Location;
		}
		Vector2 curAnchor = new Vector2(screenRect.X + screenRect.Width / 2f, screenRect.Top);
		float damage = part.DamageFraction;
		float scale = Mathx.Pow(1f / viewport.Camera.Node.WorldUniformScale, 0.25f);
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
		{
			float width = 48f * scale * GuiRoot.GlobalUIScale;
			float height = 10f * scale * GuiRoot.GlobalUIScale;
			float padding = 1f * GuiRoot.GlobalUIScale;
			curAnchor.Y -= height;
			Rect outerRect = new Rect(curAnchor.X - width / 2f, curAnchor.Y, width, height);
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Quad>(new Quad(outerRect, Color.Black));
			Rect innerRect = outerRect.Inflate(0f - padding, 0f - padding);
			innerRect.Width *= 1f - damage;
			float blocks = (float)part.Rules.MaxHealth / Rules.HealthBarHPPerBlock;
			Rect innerUV = new Rect(0f, 0f, (1f - damage) * blocks, 1f).Inflate(-0.05f, 0f);
			Color color = new Color(Mathx.InverseLerp(0f, 0.5f, damage), Mathx.InverseLerp(1f, 0.5f, damage), 0f);
			App.Graphics.SetToMaterial(Rules.HealthBarBlockSprite);
			App.Graphics.Draw<Quad>(new Quad(innerRect, color, innerUV));
			curAnchor.Y += height;
			if (drawProgressBars && part.Ship.IsViewableByLocalPlayer)
			{
				float width2 = 48f * scale * GuiRoot.GlobalUIScale;
				foreach (IPartUIStatusBar statusBar in part.StatusBars)
				{
					float height2 = statusBar.StatusBarHeight * scale * GuiRoot.GlobalUIScale;
					Rect uiRect = new Rect(curAnchor.X - width2 / 2f, curAnchor.Y, width2, height2);
					statusBar.DrawUIStatusBar(uiRect);
					curAnchor.Y += height2;
				}
			}
			if (!drawControlGroups)
			{
				return;
			}
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				for (int i = 0; i < 10; i++)
				{
					if (!part.IsInControlGroup(i))
					{
						continue;
					}
					CustomInputInfo cii = Inputs.ControlGroups.SelectPartGroup[i].Primary ?? Inputs.ControlGroups.SelectPartGroup[i].Secondary;
					if (cii != null)
					{
						if (sb.Length > 0)
						{
							StringBuilder stringBuilder = sb;
							StringBuilder stringBuilder2 = stringBuilder;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
							handler.AppendLiteral(", ");
							handler.AppendFormatted(cii);
							stringBuilder2.Append(ref handler);
						}
						else
						{
							StringBuilder stringBuilder = sb;
							StringBuilder stringBuilder3 = stringBuilder;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
							handler.AppendLiteral(" ");
							handler.AppendFormatted(cii);
							stringBuilder3.Append(ref handler);
						}
					}
				}
				if (sb.Length > 0)
				{
					sb.Append(" ");
					_partControlGroupsText.Text = sb.ToString();
					_partControlGroupsText.Rect = new IntRect((IntVector2)curAnchor, in IntVector2.Zero);
					_partControlGroupsText.FontScale = GuiRoot.GlobalUIScale;
					_partControlGroupsText.Draw();
				}
			}
		}
	}

	/// <summary>
	/// Draws explicit targeting information for selected and tentative parts.
	/// </summary>
	public void DrawWeaponTargetOverlays(float camScale)
	{
		using TempHashSet<Ship> ships = TempHashSet<Ship>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				if (part.Ship != null)
				{
					ships.Add(part.Ship);
				}
			}
		}
		else
		{
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				ships.Add(ship);
			}
		}
		using TempDictionary<TargetOverlayInfo, Time> targets = TempDictionary<TargetOverlayInfo, Time>.Alloc();
		using TempDictionary<TargetLineOverlayInfo, Time> targetLines = TempDictionary<TargetLineOverlayInfo, Time>.Alloc();
		foreach (Ship ship2 in ships)
		{
			if (!ship2.Commands.CanExecuteCommandsFromLocalPlayer)
			{
				continue;
			}
			if (Sim.PlayerInput.SelectedParts.Count > 0)
			{
				foreach (Part part2 in Sim.PlayerInput.SelectedParts)
				{
					foreach (Weapon weapon in Weapon.GetAllOnPart(part2))
					{
						weapon.ExplicitTargets.GetTargetInfo(targets, targetLines, isWholeShip: false);
					}
				}
			}
			else
			{
				ship2.Weapons.GetTargetInfo(targets, targetLines, isWholeShip: true);
			}
		}
		Time value;
		foreach (KeyValuePair<TargetLineOverlayInfo, Time> item in targetLines)
		{
			item.Deconstruct(out var key, out value);
			TargetLineOverlayInfo info = key;
			Time timeGiven = value;
			float t = Mathx.InverseLerp(timeGiven + GameApp.Rules.Commands.WeaponTarget.TargetLineFadeOutDuration, timeGiven, App.Clock.Time);
			if (t > 0f)
			{
				DrawWeaponTargetLine(info, camScale, t);
			}
		}
		foreach (KeyValuePair<TargetOverlayInfo, Time> item2 in targets)
		{
			item2.Deconstruct(out var key2, out value);
			TargetOverlayInfo info2 = key2;
			Time timeGiven2 = value;
			Vector2 targetLoc = info2.Target.WorldCenter;
			if (info2.Target is Part targetPart)
			{
				Time timeSinceGiven = App.Clock.Time - timeGiven2;
				float duration = GameApp.Rules.Commands.WeaponTarget.TargetNineSliceShrinkDuration;
				if (timeSinceGiven >= 0f)
				{
					float t2 = Mathx.InverseLerp(0f, duration, timeSinceGiven);
					Color color = ((info2.NineSlice == GameApp.Rules.Commands.WeaponTarget.TargetNineSlice) ? Settings.GetCurrentEnemyColor() : Color.White);
					color.A *= t2;
					float sizeInflate = Mathx.Lerp(GameApp.Rules.Commands.WeaponTarget.TargetNineSliceShrinkFromInflate, 0f, t2);
					Rect r = Rect.CenteredOn(in targetLoc, targetPart.WorldSize + new Vector2(sizeInflate, sizeInflate) * 2f);
					info2.NineSlice.Draw(r, targetPart.Ship.Rotation, color);
				}
			}
			else if (info2.Target is Ship shipTarget)
			{
				Time timeSinceGiven2 = App.Clock.Time - timeGiven2;
				float duration2 = GameApp.Rules.Commands.WeaponTarget.TargetCircleShrinkDuration;
				if (timeSinceGiven2 >= 0f)
				{
					float t3 = Mathx.InverseLerp(0f, duration2, timeSinceGiven2);
					float sizeInflate2 = Mathx.Lerp(GameApp.Rules.Commands.WeaponTarget.TargetCircleShrinkFromInflate, 0f, t3);
					float radius = shipTarget.GetWorldBoundingRadius(0.5f) + sizeInflate2;
					float thicknessScale = (Sim.Rendering.IsRenderingMiniview ? Game.Gui.Miniview.CameraScale.Value : Sim.Camera.UniformScale);
					Color color2 = ((info2.Circle == GameApp.Rules.Commands.WeaponTarget.TargetCircle) ? Settings.GetCurrentEnemyColor() : Color.White);
					info2.Circle.Draw(targetLoc, radius, thicknessScale, color2);
				}
			}
			App.Graphics.SetToMaterial(info2.ReticleSprite);
			Rect r2 = Rect.CenteredOn(in targetLoc, info2.ReticleSprite.Size);
			Color color3 = ((info2.ReticleSprite == GameApp.Rules.Commands.WeaponTarget.ReticleSprite) ? Settings.GetCurrentEnemyColor() : Color.White);
			color3 *= info2.ReticleSprite.VertexColor;
			App.Graphics.Draw<Quad>(new Quad(r2, Sim.Camera.Rotation, color3, info2.ReticleSprite.UVRect));
		}
	}

	/// <summary>
	/// Draws one target line using the standard target presentation and specified opacity.
	/// </summary>
	public static void DrawWeaponTargetLine(TargetLineOverlayInfo info, float camScale, float opacity = 1f)
	{
		Color color = ((info.CappedLine == GameApp.Rules.Commands.WeaponTarget.TargetLine) ? Settings.GetCurrentEnemyColor() : Color.White);
		color.A *= opacity;
		info.CappedLine.Draw(info.Segment.Point1, info.Segment.Point2, color, Mathx.Pow(camScale, 0.5f));
	}

	/// <summary>
	/// Draws the oxygen bar for the specified SpaceCrew.
	/// </summary>
	public void DrawO2BarFor(SpaceCrew sc)
	{
		if (sc == null)
		{
			throw new ArgumentNullException("sc");
		}
		float scale = Mathx.Pow(1f / Sim.Camera.WorldUniformScale, 0.25f);
		float width = 32f * scale * GuiRoot.GlobalUIScale;
		float height = 6f * scale * GuiRoot.GlobalUIScale;
		float padding = 1f;
		Circle c = Sim.Viewport.TransformScreenShapeFromWorld(sc.WorldCircle);
		Rect outerRect = new Rect(c.Center.X - width / 2f, c.Center.Y - c.Radius - height - 4f, width, height);
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
		{
			App.Graphics.SetToMaterial(null);
			App.Graphics.Draw<Quad>(new Quad(outerRect, Color.Gray));
			Rect innerRect = outerRect.Inflate(0f - padding, 0f - padding);
			innerRect.Width *= sc.Oxygen;
			App.Graphics.Draw<Quad>(new Quad(innerRect, Color.Cyan));
		}
	}

	/// <summary>
	/// Returns the color factor for the specified ship.
	/// </summary>
	public Color GetShipColorFactor(Ship ship, float alpha)
	{
		bool selected = ((!Sim.Rendering.ForceShowRoofs.TryGetValue(ship, out var force)) ? ship.IsSelected : (!force));
		float darken = BlueprintOpacity;
		if (!selected)
		{
			darken = Mathx.Max(darken, _backgroundDimT);
		}
		else if (BlueprintGraphicsMode == BlueprintGraphicsMode.Delta)
		{
			darken = 0f;
		}
		Color ret = Color.Lerp(in Color.White, in Rules.ShipDarkenColor, darken);
		ret.A *= alpha;
		return ret;
	}

	/// <summary>
	/// Returns a task that is completed before the specified number of underlays are drawn.
	/// </summary>
	public Task UntilBeforeDrawUnderlays(int count = 1)
	{
		return _beforeDrawUnderlaysTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a task that is completed after the specified number of underlays are drawn.
	/// </summary>
	public Task UntilAfterDrawUnderlays(int count = 1)
	{
		return _afterDrawUnderlaysTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a task that is completed before the specified number of overlays are drawn.
	/// </summary>
	public Task UntilBeforeDrawOverlays(int count = 1)
	{
		return _beforeDrawOverlaysTasks.UntilDelta(count);
	}

	/// <summary>
	/// Returns a task that is completed after the specified number of overlays are drawn.
	/// </summary>
	public Task UntilAfterDrawOverlays(int count = 1)
	{
		return _afterDrawOverlaysTasks.UntilDelta(count);
	}

	/// <summary>
	/// Draws the weapon target context overlay for the specified part.
	/// </summary>
	public void DrawWeaponTargetContextOverlay(Part targetPart, bool setCursor = true, bool showStatusBars = true, bool showTooltip = true)
	{
		if (targetPart == null)
		{
			throw new ArgumentNullException("targetPart");
		}
		if (_HasValidWeapons())
		{
			Rect r = Rect.CenteredOn(targetPart.WorldCenter, targetPart.WorldSize);
			GameApp.Rules.Commands.WeaponTarget.TentativeTargetNineSlice.Draw(r, targetPart.Ship.Rotation, Settings.GetCurrentEnemyColor());
			if (setCursor)
			{
				Game.Cursor = Game.Gui.Rules.TargetCursor;
			}
			if (showStatusBars)
			{
				Sim.Overlays.DrawStatusBarsFor(targetPart);
			}
			if (showTooltip && Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(targetPart);
			}
		}
		bool _HasValidWeapons()
		{
			if (Sim.PlayerInput.HasSelectedWeapons())
			{
				return Sim.PlayerInput.HasSelectedWeapons((Weapon w) => w.Ship != null && w.Rules.CanBeGivenExplicitTarget && targetPart.Ship.DefaultToAttackFrom(w.Ship));
			}
			return Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Weapons.GetShipWideTargetableWeapons(confirmed: false).Any() && (targetPart.Ship.DefaultToAttackFrom(s) || (s.Commands.CurDisplayedCommand is AttackCommand attackCommand && attackCommand.Target == targetPart.Ship)));
		}
	}

	/// <summary>
	/// Draws the salvage context underlay for the specified ship.
	/// </summary>
	public void DrawSalvageContextUnderlay(Ship salvageShip, bool setCursor = true)
	{
		if (salvageShip == null)
		{
			throw new ArgumentNullException("salvageShip");
		}
		if (salvageShip.CanBeAttackedByLocalPlayer && !salvageShip.IsSelected)
		{
			bool canSalvage = salvageShip.CanBeSalvagedByLocalPlayer(Inputs.Game.AllowSalvageOwnShip);
			if (canSalvage)
			{
				Circle shipCircle = Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.GetShipSelectionCircle(salvageShip, ShowBlueprints, ShowRedprints);
				Color color = Color.White;
				ModifyColourByAllegiance(salvageShip, ref color);
				DrawShipCircle(salvageShip, Rules.TentativeSalvageCommandCircle, color, shipCircle);
			}
			if (setCursor)
			{
				Game.Cursor = (canSalvage ? Rules.SalvageCursor : WidgetRules.Instance.InvalidCursor);
			}
		}
	}

	/// <summary>
	/// Draws the salvage cancellation context underlay for the specified ship.
	/// </summary>
	public void DrawCancelSalvageContextUnderlay(Ship salvageShip, bool setCursor = true)
	{
		if (salvageShip == null)
		{
			throw new ArgumentNullException("salvageShip");
		}
		if (Sim.PlayerInput.SelectedCrewCommandableShips.SelectMany((Ship s) => s.Commands.DisplayedCommands).Any((Command c) => c is SalvageCommand salvageCommand && salvageCommand.Target == salvageShip))
		{
			Circle shipCircle = Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.GetShipSelectionCircle(salvageShip, ShowBlueprints, ShowRedprints);
			Color color = Color.White;
			ModifyColourByAllegiance(salvageShip, ref color);
			DrawShipCircle(salvageShip, Rules.CancelSalvageCommandCircle, color, shipCircle);
			if (setCursor)
			{
				Game.Cursor = Rules.CancelSalvageCollectCursor;
			}
		}
	}

	/// <summary>
	/// Draws the salvage context overlay for the specified part.
	/// </summary>
	public void DrawSalvageContextOverlay(Part salvagePart, bool setCursor = true, bool showStatusBars = true, bool showTooltip = true)
	{
		if (salvagePart == null)
		{
			throw new ArgumentNullException("salvagePart");
		}
		if (salvagePart.Ship.CanBeAttackedByLocalPlayer)
		{
			bool canSalvage = salvagePart.CanBeSalvagedByLocalPlayer(Inputs.Game.AllowSalvageOwnShip) && (salvagePart.Rules.IsCrewSalvageable || Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => s.Weapons.HasOperationalSalvageWeapons));
			if (canSalvage)
			{
				Vector2 size = salvagePart.WorldSize;
				Rect r = Rect.CenteredOn(salvagePart.WorldCenter, in size);
				Rules.TentativeSalvageNineSlice.Draw(r, salvagePart.Ship.Rotation, Color.White);
			}
			if (setCursor)
			{
				Game.Cursor = (canSalvage ? Rules.SalvageCursor : WidgetRules.Instance.InvalidCursor);
			}
			if (showStatusBars)
			{
				DrawStatusBarsFor(salvagePart);
			}
			if (showTooltip && Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(salvagePart);
			}
		}
	}

	/// <summary>
	/// Draws the salvage cancellation context overlay for the specified part.
	/// </summary>
	public void DrawCancelSalvageContextOverlay(Part salvagePart, bool setCursor = true, bool showStatusBars = true, bool showTooltip = true)
	{
		if (salvagePart == null)
		{
			throw new ArgumentNullException("salvagePart");
		}
		if (Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => s.Resources.IsSalvaging(salvagePart, MPValueType.Displayed)))
		{
			Vector2 size = salvagePart.WorldSize;
			Rect r = Rect.CenteredOn(salvagePart.WorldCenter, in size);
			Rules.CancelSalvageNineSlice.Draw(r, salvagePart.Ship.Rotation, Color.White);
			if (setCursor)
			{
				Game.Cursor = Rules.CancelSalvageCollectCursor;
			}
			if (showStatusBars)
			{
				DrawStatusBarsFor(salvagePart);
			}
			if (showTooltip && Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(salvagePart);
			}
		}
	}

	/// <summary>
	/// Draws the nugget context overlay for the specified nugget.
	/// </summary>
	public void DrawNuggetContextOverlay(Nugget nugget, bool setCursor = true, bool showTooltip = true)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		bool isValid = Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => nugget.Quantity - s.Resources.GetAnticipatedPickUp(nugget, MPValueType.Displayed) > 0 && s.Resources.HasCapacityFor(nugget, MPValueType.Displayed, allowPartial: true) && s.WorldBoundingCircle.DistanceTo(nugget.WorldLocation) < GameApp.Rules.Crew.LoseHomeShipWarningDistance) || ResourceTransferJob.GetTransferJobsFor(nugget, MPValueType.Displayed).Any((ResourceTransferJob j) => j.Ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && j.Ship.IsSelected);
		ISprite sprite = (isValid ? Rules.TentativeNuggetCollectSprite : Rules.TentativeNuggetCantCollectSprite);
		App.Graphics.SetToMaterial(sprite);
		App.Graphics.SetFloat(ShaderConstantIDs.PivotRotate, Sim.Camera.Rotation);
		App.Graphics.SetFloat(ShaderConstantIDs.PivotScale, Mathx.Sqrt(Sim.Camera.WorldUniformScale));
		Rect r = Rect.CenteredOn(nugget.WorldLocation, sprite.Size);
		PivotQuad quad = new PivotQuad(r, r.Center, sprite.VertexColor, sprite.UVRect);
		App.Graphics.Draw(in quad);
		if (setCursor)
		{
			Game.Cursor = (isValid ? Rules.NuggetCollectCursor : Rules.NuggetCantCollectCursor);
		}
		if (showTooltip)
		{
			Game.Gui.SetGameObjectForToolTip(nugget);
		}
		Game?.Gui.PlayerResourcesDisplay.ShowResource(nugget.ResourceType);
	}

	/// <summary>
	/// Draws the nugget cancellation context overlay for the specified nugget.
	/// </summary>
	public void DrawCancelNuggetContextOverlay(Nugget nugget, bool setCursor = true, bool showTooltip = true)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		if (Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => ResourceTransferJob.HasManualTransferJobsFor(s, MPValueType.Displayed, (ResourceTransferJob rtj) => rtj.Source == nugget)))
		{
			ISprite sprite = Rules.NuggetCancelCollectSprite;
			App.Graphics.SetToMaterial(sprite);
			App.Graphics.SetFloat(ShaderConstantIDs.PivotRotate, Sim.Camera.Rotation);
			App.Graphics.SetFloat(ShaderConstantIDs.PivotScale, Mathx.Sqrt(Sim.Camera.WorldUniformScale));
			Rect r = Rect.CenteredOn(nugget.WorldLocation, sprite.Size);
			PivotQuad quad = new PivotQuad(r, r.Center, sprite.VertexColor, sprite.UVRect);
			App.Graphics.Draw(in quad);
			if (setCursor)
			{
				Game.Cursor = Rules.CancelSalvageCollectCursor;
			}
			if (showTooltip)
			{
				Game.Gui.SetGameObjectForToolTip(nugget);
			}
			Game?.Gui.PlayerResourcesDisplay.ShowResource(nugget.ResourceType);
		}
	}

	/// <summary>
	/// Called every frame immediately before the game is rendered.
	/// </summary>
	private void OnBeforeDraw(object? sender, DrawEventArgs e)
	{
		if (DimBackground)
		{
			_backgroundDimT = Mathx.MoveToward(_backgroundDimT, 1f, App.Clock.DeltaTime / Rules.BackgroundTransitionDuration);
		}
		else
		{
			_backgroundDimT = Mathx.MoveToward(_backgroundDimT, 0f, App.Clock.DeltaTime / Rules.BackgroundTransitionDuration);
		}
	}

	/// <summary>
	/// Called when game underlays should be drawn.
	/// </summary>
	private void OnDrawUnderlays(object? sender, DrawEventArgs e)
	{
		if (Game == null || !Game.Gui.RootWidget.SelfActive)
		{
			return;
		}
		FollowCirclesRendered.Clear();
		if (ShowShipGrid)
		{
			ShipGridOpacity = Mathx.MoveToward(ShipGridOpacity, 1f, App.Clock.DeltaTime / Rules.GridTransitionDuration);
		}
		else
		{
			ShipGridOpacity = Mathx.MoveToward(ShipGridOpacity, 0f, App.Clock.DeltaTime / Rules.GridTransitionDuration);
		}
		if (ShipGridOpacity > 0f)
		{
			DrawSelectedShipGrid();
		}
		_beforeDrawUnderlaysTasks.Value++;
		if (!Sim.Rendering.IsRenderingMiniview)
		{
			ISelectionState state = Game.Gui.GetSelectionState();
			state?.DrawUnderlay();
			Sim.Mode.DrawUnderlay();
			DrawingCustomUnderlays?.Invoke(this, EventArgs.Empty);
			Sim.PlayerInput.GetPlayerInputState(out var showSelected, out var appendMode, out var widgetMode, out var focusMode, out var partsMode);
			_shipsUnderCursor.Clear();
			Sim.PlayerInput.GetShipsInSelectionRect(_shipsUnderCursor, !focusMode, !focusMode, focusMode);
			if (Sim.PlayerInput.IsPlayerControlEnabled || (Settings.ShowAllCommands && !Game.Gui.ShipGui.HasOpenToolbox))
			{
				DrawCommandUnderlays(showSelected, appendMode, widgetMode, focusMode);
			}
			if (state == null || !state.DisableSelectionOverlays)
			{
				DrawShipSelectionUnderlays(showSelected, focusMode, partsMode);
			}
			if (Sim.PlayerInput.IsPlayerControlEnabled)
			{
				DrawPartComponentUnderlays(e.Camera.Node.WorldUniformScale);
			}
			if (!focusMode && !Game.Gui.Reacted && Sim.PlayerInput.IsPlayerControlEnabled)
			{
				DrawContextUnderlays(partsMode);
			}
		}
		if (BlueprintGraphicsMode == BlueprintGraphicsMode.Delta)
		{
			if (ShowProhibitedZones)
			{
				ProhibitedZoneOpacity = Mathx.MoveToward(ProhibitedZoneOpacity, 1f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
			}
			else
			{
				ProhibitedZoneOpacity = Mathx.MoveToward(ProhibitedZoneOpacity, 0f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
			}
			if (ProhibitedZoneOpacity > 0f)
			{
				Sim.PlayerInput.GetSingleSelectedShip()?.BlueprintRenderer.DrawProhibitedZones(ProhibitedZoneOpacity);
			}
		}
		_afterDrawUnderlaysTasks.Value++;
	}

	/// <summary>
	/// Called when crew underlays should be rendered.
	/// </summary>
	private void OnDrawCrewUnderlays(object? sender, DrawEventArgs e)
	{
		if (Game == null || !Game.Gui.RootWidget.SelfActive || Sim.Rendering.IsRenderingMiniview)
		{
			return;
		}
		Sim.PlayerInput.GetPlayerInputState(out var showSelected, out var _, out var _, out var focusMode, out var partsMode);
		if (showSelected && ShipGridOpacity < 1f && Sim.PlayerInput.SelectedParts.Count == 0)
		{
			float alpha = 1f - ShipGridOpacity;
			_DrawSalvageTargets(Sim.PlayerInput.SelectedCrewCommandableShips, _salvageNineSliceRenderer, alpha);
			_DrawResourceNuggetPickups(Sim.PlayerInput.SelectedCrewCommandableShips, _resourceTransferLineRenderer, _selectedNuggetCollectIconRenderer, alpha);
		}
		if (!focusMode && partsMode != PartInputMode.On && (partsMode == PartInputMode.Off || _shipsUnderCursor.Count != 1 || _shipsUnderCursor[0] != Sim.PlayerInput.GetSingleSelectedShip()))
		{
			_DrawSalvageTargets(_shipsUnderCursor.Where((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer), _tentativeSalvageNineSliceRenderer, 1f);
			_DrawResourceNuggetPickups(_shipsUnderCursor.Where((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer), _resourceTransferLineRenderer, _tentativeNuggetCollectIconRenderer, 1f);
		}
		if (showSelected && ShipGridOpacity < 1f && Sim.PlayerInput.SelectedParts.Count == 0)
		{
			Color color = new Color(1f, 1f, 1f, 1f - ShipGridOpacity);
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				if (ship.IsLocalPlayerShip)
				{
					_DrawCrewLines(ship, _selectedCrewLineRenderer, _warningCrewLineRenderer, color);
				}
			}
			_selectedCrewLineRenderer.Draw(Sim, color);
			_warningCrewLineRenderer.Draw(Sim, color);
			foreach (Ship ship2 in Sim.PlayerInput.SelectedShips)
			{
				if (ship2.IsLocalPlayerShip)
				{
					_DrawCrewCircles(ship2, Rules.SelectedShipCrewCircle, Rules.ShipCrewWarningCircle, color);
				}
			}
		}
		if (focusMode)
		{
			return;
		}
		switch (partsMode)
		{
		default:
			if (_shipsUnderCursor.Count == 1 && _shipsUnderCursor[0] == Sim.PlayerInput.GetSingleSelectedShip())
			{
				break;
			}
			goto case PartInputMode.Off;
		case PartInputMode.Off:
			foreach (Ship ship3 in _shipsUnderCursor)
			{
				if (ship3.IsLocalPlayerShip)
				{
					_DrawCrewLines(ship3, _tentativeCrewLineRenderer, _warningCrewLineRenderer, Color.White);
				}
			}
			_tentativeCrewLineRenderer.Draw(Sim);
			_warningCrewLineRenderer.Draw(Sim);
			{
				foreach (Ship ship4 in _shipsUnderCursor)
				{
					if (ship4.IsLocalPlayerShip)
					{
						_DrawCrewCircles(ship4, Rules.TentativeShipCrewCircle, Rules.ShipCrewWarningCircle, Color.White);
					}
				}
				break;
			}
		case PartInputMode.On:
			break;
		}
		void _DrawCrewCircles(Ship ship5, CircleRenderer cr, CircleRenderer warningCR, Color value)
		{
			foreach (CrewSoul crew in ship5.Crew.OffShipAssigned)
			{
				bool hasWarning = crew.HasDistanceWarning;
				App.Graphics.SetVector2(ShaderConstantIDs.CircleCenter, crew.Form.WorldVisualLocation);
				(hasWarning ? warningCR : cr).Draw(crew.Form.WorldVisualLocation, crew.Rules.Radius, Sim.Camera.UniformScale, value);
			}
		}
		void _DrawCrewLines(Ship ship5, BatchedCappedLineRenderer<Ship, CrewSoul> lineRenderer, BatchedCappedLineRenderer<Ship, CrewSoul> warningLineRenderer, Color color2)
		{
			Circle shipCircle = ship5.GetWorldBoundingCircle(1.5f);
			foreach (CrewSoul crew in ship5.Crew.OffShipAssigned)
			{
				if (crew.HasDistanceWarning || Settings.ShowSpaceCrewLines)
				{
					Circle crewCircle = new Circle(crew.Form.WorldVisualLocation, crew.Rules.Radius);
					if (!shipCircle.IntersectsWith(in crewCircle))
					{
						Vector2 p1 = shipCircle.ClampPoint(in crewCircle.Center);
						Vector2 p2 = crewCircle.ClampPoint(in shipCircle.Center);
						if (crew.HasDistanceWarning)
						{
							_warningCrewLineRenderer.QueueLine(ship5, crew, p1, p2, 1f, Mathx.Sqrt(Sim.Camera.UniformScale));
						}
						else if (Settings.ShowSpaceCrewLines)
						{
							lineRenderer.QueueLine(ship5, crew, p1, p2);
						}
					}
				}
				if (Settings.ShowInteriors)
				{
					Ship onShip = crew.ShipCrew?.Ship;
					if (onShip != null)
					{
						Sim.Rendering.ForceShowRoofs[onShip] = false;
					}
				}
			}
		}
		void _DrawResourceNuggetPickups(IEnumerable<Ship> ships, BatchedCappedLineRenderer<IResourceSink, IResourceSource> lineRenderer, BatchedIconRenderer<Nugget> iconRenderer, float num)
		{
			using TempHashSet<Nugget> queuedNuggets = TempHashSet<Nugget>.Alloc();
			foreach (Ship ship5 in ships)
			{
				foreach (ResourceTransferJob job in ship5.Resources.GetTransferJobs(autoJobs: false))
				{
					if (job.ResourcesRequested.Displayed > job.ResourcesInHand && job.Source is Nugget n && n.Sim == Sim)
					{
						Ship sinkShip = job.Sink.Ship;
						if (sinkShip != null && sinkShip.Sim == Sim)
						{
							Time timeIssued = job.PlayerTimeIssued;
							float fade = Mathx.InverseLerp(timeIssued, timeIssued + Rules.ScheduledNuggetCollectTweenDuration, App.Clock.Time);
							if (Settings.ShowResourcePickupLines)
							{
								lineRenderer.QueueLine(job.Sink, n, job.Sink.WorldCenter, n.Location, fade);
							}
							if (queuedNuggets.Add(n))
							{
								float scale = Mathx.Lerp(Rules.ScheduledNuggetCollectTweenFromScale, 1f, fade);
								iconRenderer.QueueIcon(n, n.Location, fade, scale);
							}
						}
					}
				}
			}
			if (queuedNuggets.Count > 0)
			{
				Color c = GameApp.Rules.Game.GameGui.Resources.ResourceTransferLineUnselectedCrewColor;
				c.A *= num;
				lineRenderer.Draw(Sim, c);
				float zoomScale = Mathx.Sqrt(Sim.Camera.WorldUniformScale);
				iconRenderer.Draw(Sim, new Color(1f, 1f, 1f, num), zoomScale);
			}
			else
			{
				lineRenderer.Clear();
				iconRenderer.Clear();
			}
		}
		void _DrawSalvageTargets(IEnumerable<Ship> ships, BatchedPartNineSliceRenderer renderer, float a2)
		{
			using TempHashSet<Part> queuedTargets = TempHashSet<Part>.Alloc();
			foreach (Ship ship5 in ships)
			{
				foreach (SalvageJob job in ship5.Resources.GetSalvageJobs(MPValueType.Displayed, onlyUnfinished: false))
				{
					if (job.Enabled.Displayed && job.SalvagePart.ExistsInSim(Sim) && queuedTargets.Add(job.SalvagePart))
					{
						float salvageT = 1f - Mathx.InverseLerp(Rules.ScheduledSalvageProgressFadeRange, job.SalvagePart.GetSalvageEffectIntensity());
						Time timeSinceGiven = App.Clock.Time - job.PlayerTimeIssued;
						float duration = Rules.ScheduledSalvageNineSliceShrinkDuration;
						float t = Mathx.InverseLerp(0f, duration, timeSinceGiven);
						float a = t * salvageT;
						float inflate = Mathx.Lerp(Rules.ScheduledSalvageNineSliceShrinkFromInflate, 0f, t);
						renderer.QueueNineSlice(job.SalvagePart, a, inflate, salvageT);
					}
				}
			}
			if (queuedTargets.Count > 0)
			{
				renderer.Draw(Sim, new Color(1f, 1f, 1f, a2));
			}
			else
			{
				renderer.Clear();
			}
		}
	}

	/// <summary>
	/// Draws the build grid for the selected ship.
	/// </summary>
	private void DrawSelectedShipGrid()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		IntRect borders = ship.Rules.MaxBorders;
		Color color = Color.Lerp(in Rules.ShipGridLiveModeColor, in Rules.ShipGridBlueprintModeColor, (BlueprintGraphicsMode == BlueprintGraphicsMode.Full) ? BlueprintOpacity : 0f);
		color.A *= ShipGridOpacity;
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			App.Graphics.SetToMaterial(null);
			for (int x = borders.Left; x <= borders.Right; x++)
			{
				Vector2 p1 = new Vector2(x, borders.Top);
				Vector2 p2 = new Vector2(x, borders.Bottom);
				App.Graphics.Draw<Seg>(new Seg(new Segment(in p1, in p2), color));
			}
			for (int y = borders.Top; y <= borders.Bottom; y++)
			{
				Vector2 p3 = new Vector2(borders.Left, y);
				Vector2 p4 = new Vector2(borders.Right, y);
				App.Graphics.Draw<Seg>(new Seg(new Segment(in p3, in p4), color));
			}
		}
	}

	/// <summary>
	/// Draws the command underlays for the selected ships.
	/// </summary>
	private void DrawCommandUnderlays(bool showSelected, bool appendMode, bool widgetMode, bool focusMode)
	{
		float camScale = Sim.Camera.UniformScale;
		float pixelToWorldScale = Sim.PixelToWorldScale;
		if (!focusMode && !Settings.ShowAllCommands && (Sim.PlayerInput.SelectedShips.Count != 1 || !Sim.PlayerInput.HasPartsInSelectionRect(Sim.PlayerInput.SelectedShips.GetAnyItem())))
		{
			using TempList<Ship> ships = TempList<Ship>.Alloc();
			Sim.PlayerInput.GetCommandableShipsInSelectionRect(ships);
			foreach (Ship ship in ships)
			{
				if (!showSelected || !Sim.PlayerInput.IsShipSelected(ship))
				{
					ship.Commands.DrawCommandUnderlays(Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode: false);
				}
			}
		}
		if (!Settings.ShowAllCommands && (!showSelected || Sim.PlayerInput.SelectedShips.Count <= 0 || Sim.PlayerInput.SelectedParts.Count != 0))
		{
			return;
		}
		IEnumerable<Ship> enumerable;
		if (!Settings.ShowAllCommands)
		{
			IEnumerable<Ship> selectedCommandExecutableShips = Sim.PlayerInput.SelectedCommandExecutableShips;
			enumerable = selectedCommandExecutableShips;
		}
		else
		{
			enumerable = Sim.Ships.Where((Ship s) => s.Commands.CanExecuteCommandsFromLocalPlayer);
		}
		IEnumerable<Ship> ships2 = enumerable;
		foreach (Ship ship2 in ships2)
		{
			if (Sim.PlayerInput.PendingCommands.TryGetValue(ship2, out Command pendingCommand) && pendingCommand.IsValid())
			{
				if (appendMode)
				{
					ship2.Commands.DrawCommandUnderlays(Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode && ship2.IsSelected);
					pendingCommand.DrawUnderlay(ship2.Commands.NextDisplayedCommandOrigin, Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode: false, isPending: true);
				}
				else
				{
					pendingCommand.DrawUnderlay(ship2.WorldCenter, Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode, isPending: true);
				}
			}
			else
			{
				ship2.Commands.DrawCommandUnderlays(Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode && ship2.IsSelected);
			}
		}
	}

	/// <summary>
	/// Draws the selected and tentative circles around ships.
	/// </summary>
	private void DrawShipSelectionUnderlays(bool showSelected, bool focusMode, PartInputMode partsMode)
	{
		if (showSelected && ShipGridOpacity < 1f)
		{
			Color color = new Color(1f, 1f, 1f, 1f - ShipGridOpacity);
			foreach (Ship ship in Sim.PlayerInput.SelectedShips)
			{
				if (ship.ExistsInSim(Sim) && (Game == null || !Game.Gui.HasIndicatorFor(ship.IndicatorSource, false)))
				{
					Time selectedTime = Sim.PlayerInput.GetShipSelectedTime(ship).Value;
					float t = Mathx.InverseLerp(selectedTime, selectedTime + Rules.SelectedShipCircleTweenTime, App.Clock.Time);
					Color c = Color.Lerp(color * Rules.SelectedShipCircleTweenFromColor, in color, t);
					ModifyColourByAllegiance(ship, ref c);
					Circle shipCircle = Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.GetShipSelectionCircle(ship, ShowBlueprints, ShowRedprints);
					if (Sim.PlayerInput.SelectedParts.Count == 0)
					{
						CircleRenderer cr = (ship.IsHiddenToSight.HasValue ? Rules.HiddenSelectedShipCircle : Rules.SelectedShipCircle);
						DrawShipCircle(ship, cr, c, shipCircle);
					}
					ShipInfoOverlayRenderer.UpdateSmoothedVelocities(ship, App.Clock.DeltaTime);
					ShipInfoOverlayRenderer.DrawVelocitiesSmoothed(ship, c, shipCircle);
				}
			}
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				Ship ship2 = part.Ship;
				if (ship2 != null && !ShipInfoOverlayRenderer.IsActive(ship2) && ship2.ExistsInSim(Sim) && (Game == null || !Game.Gui.HasIndicatorFor(ship2.IndicatorSource, false)))
				{
					Color c2 = color;
					ModifyColourByAllegiance(ship2, ref c2);
					Circle shipCircle2 = Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.GetShipSelectionCircle(ship2, ShowBlueprints, ShowRedprints);
					ShipInfoOverlayRenderer.UpdateSmoothedVelocities(ship2, App.Clock.DeltaTime);
					ShipInfoOverlayRenderer.DrawVelocitiesSmoothed(ship2, c2, shipCircle2, Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.ShipDisplayCategory.Selected);
				}
			}
		}
		if (focusMode)
		{
			if (_shipsUnderCursor.Count != 1 || (Sim.Camera.ViewController.FrameOfReference != _shipsUnderCursor[0] && !_shipsUnderCursor[0].WorldBoundingCircle.Contains(Sim.Camera.WorldLocation)))
			{
				foreach (Ship ship3 in _shipsUnderCursor)
				{
					float radius = ship3.GetWorldBoundingRadius(1.5f);
					Rules.FocusShipCircle.Draw(ship3.WorldCenter, radius, Sim.Camera.UniformScale);
				}
			}
		}
		else if (partsMode != PartInputMode.On && (partsMode == PartInputMode.Off || _shipsUnderCursor.Count != 1 || _shipsUnderCursor[0] != Sim.PlayerInput.GetSingleSelectedShip()))
		{
			foreach (Ship ship4 in _shipsUnderCursor)
			{
				if (Sim.PlayerInput.WorldSelectionRect.Value.Size == Vector2.Zero)
				{
					if (Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CanExecuteCommandsFromLocalPlayer))
					{
						continue;
					}
					ISpecialCommandContext? specialCommandContext = ship4.SpecialCommandContext;
					if (specialCommandContext != null && specialCommandContext.SuppressTentativeSelectionCircle(ship4))
					{
						continue;
					}
				}
				if (!showSelected || !Sim.PlayerInput.IsShipSelected(ship4))
				{
					CircleRenderer cr2 = (ship4.IsHiddenToSight.HasValue ? Rules.HiddenTentativeShipCircle : Rules.TentativeShipCircle);
					Circle shipCircle3 = Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.GetShipSelectionCircle(ship4, ShowBlueprints, ShowRedprints);
					Color color2 = Color.White;
					ModifyColourByAllegiance(ship4, ref color2);
					DrawShipCircle(ship4, cr2, color2, shipCircle3);
					ShipInfoOverlayRenderer.UpdateSmoothedVelocities(ship4, App.Clock.DeltaTime);
					ShipInfoOverlayRenderer.DrawVelocitiesSmoothed(ship4, color2, shipCircle3, Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.ShipDisplayCategory.Selected);
				}
			}
		}
		if (Settings.VelocityIndicatorDisplayMode != VelocityIndicatorDisplayMode.All)
		{
			return;
		}
		TempList<Ship> onScreen = TempList<Ship>.Alloc();
		Sim.Ships.GetOnScreen(onScreen);
		foreach (Ship ship5 in onScreen)
		{
			if (!ShipInfoOverlayRenderer.IsActive(ship5) && !Game.Gui.HasIndicatorFor(ship5.IndicatorSource, false) && ship5.IsSignificant)
			{
				ShipInfoOverlayRenderer.UpdateSmoothedVelocities(ship5, App.Clock.DeltaTime);
				Color color3 = Color.White;
				ModifyColourByAllegiance(ship5, ref color3);
				ShipInfoOverlayRenderer.DrawVelocitiesSmoothed(ship5, color3, Cosmoteer.Simulation.Overlays.ShipInfoOverlayRenderer.GetShipSelectionCircle(ship5, ShowBlueprints, ShowRedprints));
			}
		}
	}

	private static void ModifyColourByAllegiance(Ship ship, ref Color color)
	{
		if (ship.Commands.CanExecuteCommandsFromLocalPlayer)
		{
			color *= Settings.GetCurrentPlayerColor();
		}
		else
		{
			color *= Settings.GetCurrentNeutralColor();
		}
	}

	/// <summary>
	/// Draws a circle around the specified ship.
	/// </summary>
	private void DrawShipCircle(Ship ship, CircleRenderer cr, Color color, Circle circle)
	{
		cr.Draw(circle, Sim.Camera.UniformScale, color);
	}

	/// <summary>
	/// Draws the selected and tentative boxes around parts.
	/// </summary>
	private void DrawPartSelectionBoxes(bool showSelected, bool appendMode, bool focusMode, PartInputMode partsMode)
	{
		if (showSelected && ShipGridOpacity < 1f && (!Inputs.Game.Selection | appendMode))
		{
			DrawSelectedPartBoxes();
			DrawSelectedPartStatusBars();
		}
		if (focusMode)
		{
			if (_shipsUnderCursor.Count != 1)
			{
				return;
			}
			if (Sim.Camera.ViewController.FrameOfReference == _shipsUnderCursor[0] || _shipsUnderCursor[0].WorldBoundingCircle.Contains(Sim.Camera.WorldLocation))
			{
				using (TempList<Part> parts = TempList<Part>.Alloc())
				{
					Sim.PlayerInput.GetPartsInSelectionRect(_shipsUnderCursor[0], parts);
					foreach (Part part in parts)
					{
						_focusPartNineSliceRenderer.QueueNineSlice(part);
					}
					_focusPartNineSliceRenderer.Draw(Sim);
					if (!Inputs.Game.Selection && parts.Count == 1)
					{
						DrawStatusBarsFor(parts[0]);
						if (Settings.PartToolTips && Game != null)
						{
							Game.Gui.SetGameObjectForToolTip(parts[0]);
						}
					}
					return;
				}
			}
			if (!Inputs.Game.Selection && _shipsUnderCursor[0].IsSelected)
			{
				Part part2 = Sim.PlayerInput.GetPartUnderCursor(_shipsUnderCursor[0]);
				if (part2 != null && Settings.PartToolTips && Game != null)
				{
					Game.Gui.SetGameObjectForToolTip(part2);
				}
			}
			return;
		}
		using TempList<Part> parts2 = TempList<Part>.Alloc();
		if (partsMode == PartInputMode.On)
		{
			foreach (Ship ship in _shipsUnderCursor)
			{
				Sim.PlayerInput.GetPartsInSelectionRect(ship, parts2);
			}
		}
		else if (_shipsUnderCursor.Count == 1)
		{
			Ship selectedShip = Sim.PlayerInput.GetSingleSelectedShip();
			if (selectedShip == _shipsUnderCursor[0])
			{
				Sim.PlayerInput.GetPartsInSelectionRect(selectedShip, parts2);
			}
		}
		bool hideTentativeOverlays = Game?.Gui.GetSelectionState()?.DisableTentativePartSelectionOverlays == true;
		if (partsMode != PartInputMode.Off && !hideTentativeOverlays)
		{
			foreach (Part part3 in parts2)
			{
				if (!showSelected || !Sim.PlayerInput.IsPartSelected(part3))
				{
					if (part3.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
					{
						_tentativePlayerPartNineSliceRenderer.QueueNineSlice(part3);
					}
					else
					{
						_tentativeNeutralPartNineSliceRenderer.QueueNineSlice(part3);
					}
				}
			}
			_tentativeNeutralPartNineSliceRenderer.Draw(Sim, Settings.GetCurrentNeutralColor());
			_tentativePlayerPartNineSliceRenderer.Draw(Sim, Settings.GetCurrentPlayerColor());
		}
		if (partsMode != PartInputMode.On && parts2.Count == 0)
		{
			foreach (Ship ship2 in Sim.PlayerInput.SelectedShips)
			{
				Sim.PlayerInput.GetPartsInSelectionRect(ship2, parts2);
			}
		}
		if (!Inputs.Game.Selection && parts2.Count == 1 && !hideTentativeOverlays)
		{
			DrawStatusBarsFor(parts2[0], drawControlGroups: true);
			if (Settings.PartToolTips && Game != null)
			{
				Game.Gui.SetGameObjectForToolTip(parts2[0]);
			}
		}
	}

	/// <summary>
	/// Draws the boxes for any selected parts.
	/// </summary>
	private void DrawSelectedPartBoxes()
	{
		foreach (Part part in Sim.PlayerInput.SelectedParts)
		{
			Ship? ship = part.Ship;
			if (ship != null && ship.ExistsInSim(Sim))
			{
				if (part.Ship.Commands.CanExecuteCommandsFromLocalPlayer)
				{
					_selectedPlayerPartNineSliceRenderer.QueueNineSlice(part);
				}
				else
				{
					_selectedNeutralPartNineSliceRenderer.QueueNineSlice(part);
				}
			}
		}
		float a = 1f - ShipGridOpacity;
		_selectedNeutralPartNineSliceRenderer.Draw(Sim, Settings.GetCurrentNeutralColor().MultiplyA(a));
		_selectedPlayerPartNineSliceRenderer.Draw(Sim, Settings.GetCurrentPlayerColor().MultiplyA(a));
	}

	/// <summary>
	/// Draws the status bars for the selected parts.
	/// </summary>
	private void DrawSelectedPartStatusBars()
	{
		if (!Settings.ShowSelectedPartStatusBars)
		{
			return;
		}
		foreach (Part part in Sim.PlayerInput.SelectedParts)
		{
			Ship? ship = part.Ship;
			if (ship != null && ship.ExistsInSim(Sim))
			{
				DrawStatusBarsFor(part, drawControlGroups: true);
			}
		}
	}

	/// <summary>
	/// Draws the oxygen bars for any crew under the mouse cursor.
	/// </summary>
	private void DrawCrewO2Bars()
	{
		using TempList<SpaceCrew> crew = TempList<SpaceCrew>.Alloc();
		Sim.Crew.FindSpaceCrewIntersectingWith(Sim.WorldMouseLoc, crew, (SpaceCrew c) => c.Soul.IsLocalPlayerCrew);
		foreach (SpaceCrew sc in crew)
		{
			DrawO2BarFor(sc);
		}
	}

	/// <summary>
	/// Draws the command context underlays
	/// </summary>
	private void DrawContextUnderlays(PartInputMode partMode)
	{
		bool partsSelected = Sim.PlayerInput.SelectedParts.Count > 0;
		CommandContext context = Sim.PlayerInput.GetCommandContext(!partsSelected && partMode != PartInputMode.On, allowPart: true, !partsSelected);
		if (!(context is CommandContext.ShipContext shipContext))
		{
			return;
		}
		Ship ship = shipContext.Ship;
		if (!ship.IsWithinSightOfLocalPlayer)
		{
			return;
		}
		ISpecialCommandContext? specialCommandContext = ship.SpecialCommandContext;
		if (specialCommandContext == null || !specialCommandContext.DrawContextCircle(ship))
		{
			if (ship.DefaultToAttack)
			{
				float radius = ship.GetWorldBoundingRadius(1.5f);
				Rules.TentativeAttackCommandCircle.Draw(ship.WorldCenter, radius, Sim.Camera.UniformScale, Settings.GetCurrentEnemyColor());
			}
			else
			{
				float radius2 = ship.GetWorldBoundingRadius(1.5f);
				Sim.Rules.SimGui.TentativeFollowCommandCircle.Draw(ship.WorldCenter, radius2, Sim.Camera.UniformScale, Settings.GetCurrentPlayerColor());
			}
		}
	}

	/// <summary>
	/// Draws the command context overlays
	/// </summary>
	private void DrawContextOverlays(PartInputMode partMode)
	{
		bool partsSelected = Sim.PlayerInput.SelectedParts.Count > 0;
		CommandContext context = Sim.PlayerInput.GetCommandContext(!partsSelected && partMode != PartInputMode.On, allowPart: true, !partsSelected);
		CommandContext.PartContext partContext = context as CommandContext.PartContext;
		if (partContext == null)
		{
			if (context is CommandContext.NuggetContext nuggetContext)
			{
				Nugget nugget = nuggetContext.Nugget;
				DrawNuggetContextOverlay(nugget);
			}
		}
		else if (partContext.Part.Ship.DefaultToAttack || Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CurDisplayedCommand is AttackCommand attackCommand && attackCommand.Target == partContext.Part.Ship))
		{
			DrawWeaponTargetContextOverlay(partContext.Part);
		}
		else if (!partsSelected && partContext.Part.Ship.IsJunk)
		{
			DrawSalvageContextOverlay(partContext.Part);
		}
		else if (partMode == PartInputMode.On)
		{
			DrawWeaponTargetContextOverlay(partContext.Part);
		}
	}

	/// <summary>
	/// Draws the mouseover underlays for any ship that the mouse cursor is currently over.
	/// </summary>
	private void DrawShipMouseoverOverlays()
	{
		Ship ship = Sim.PlayerInput.GetShipUnderCursor();
		if (!string.IsNullOrEmpty(ship?.Metadata.PlainShipName))
		{
			Vector2 worldPos = ship.WorldCenter + new Vector2(0f, ship.GetWorldBoundingRadius(1.5f)).RotateAroundOrigin(Sim.Camera.Rotation);
			IntVector2 screenPos = (IntVector2)ILSpyHelper_AsRefReadOnly(Sim.Viewport.TransformScreenPointFromWorld(worldPos));
			_shipNameText.Rect = new IntRect(in screenPos, in IntVector2.Zero);
			_shipNameText.Text = Sim.Mode.GetShipMouseOverText(ship);
			_shipNameText.FontScale = GuiRoot.GlobalUIScale;
			_shipNameText.Draw();
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Draws the underlays for any PartOverlay components for selected ships and parts.
	/// </summary>
	private void DrawPartComponentUnderlays(float camScale)
	{
		using TempList<PartOverlay> overlays = TempList<PartOverlay>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartOverlay.GetAllOnPart(part, overlays);
				for (int i = 0; i < overlays.Count; i++)
				{
					overlays[i].DrawUnderlay(camScale);
				}
				overlays.Clear();
			}
			return;
		}
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			PartOverlay.GetAllOnShip(ship, overlays);
			for (int j = 0; j < overlays.Count; j++)
			{
				overlays[j].DrawUnderlay(camScale);
			}
			overlays.Clear();
		}
	}

	/// <summary>
	/// Called when the ship's blueprints should be drawn.
	/// </summary>
	private void OnDrawBlueprints(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (BlueprintGraphicsMode == BlueprintGraphicsMode.Full)
		{
			if (ShowProhibitedZones)
			{
				ProhibitedZoneOpacity = Mathx.MoveToward(ProhibitedZoneOpacity, 1f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
			}
			else
			{
				ProhibitedZoneOpacity = Mathx.MoveToward(ProhibitedZoneOpacity, 0f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
			}
			if (ProhibitedZoneOpacity > 0f)
			{
				Sim.PlayerInput.GetSingleSelectedShip()?.BlueprintRenderer.DrawProhibitedZones(ProhibitedZoneOpacity);
			}
		}
		if (ShowBlueprints)
		{
			BlueprintOpacity = Mathx.MoveToward(BlueprintOpacity, 1f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
		}
		else
		{
			BlueprintOpacity = Mathx.MoveToward(BlueprintOpacity, 0f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
		}
		if (BlueprintOpacity > 0f)
		{
			Sim.PlayerInput.GetSingleSelectedShip()?.BlueprintRenderer.DrawBlueprints(BlueprintGraphicsMode, BlueprintOpacity);
		}
		if (ShowRedprints)
		{
			RedprintOpacity = Mathx.MoveToward(RedprintOpacity, 1f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
		}
		else
		{
			RedprintOpacity = Mathx.MoveToward(RedprintOpacity, 0f, App.Clock.DeltaTime / Rules.BlueprintTransitionDuration);
		}
		if (!(RedprintOpacity > 0f))
		{
			return;
		}
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandableShips)
		{
			ship.RedprintRenderer.DrawRedprints(RedprintOpacity);
		}
	}

	/// <summary>
	/// Called when the game overlays should be drawn.
	/// </summary>
	private void OnDrawOverlays(object? sender, DrawEventArgs e)
	{
		if (Game == null || !Game.Gui.RootWidget.SelfActive)
		{
			return;
		}
		_beforeDrawOverlaysTasks.Value++;
		ISelectionState state = Game.Gui.GetSelectionState();
		Sim.PlayerInput.GetPlayerInputState(out var showSelected, out var appendMode, out var widgetMode, out var focusMode, out var partsMode);
		if (Sim.PlayerInput.IsPlayerControlEnabled || Sim.Rendering.IsRenderingMiniview)
		{
			float camScale = e.Camera.Node.WorldUniformScale;
			DrawPartComponentOverlays(camScale);
			if (showSelected | appendMode)
			{
				DrawWeaponTargetOverlays(camScale);
			}
			if (!Sim.Rendering.IsRenderingMiniview)
			{
				DrawCrewO2Bars();
				CrewNameOverlayRenderer.DrawCrewNames(Sim);
				DrawCommandOverlays(showSelected, appendMode, widgetMode, focusMode);
				if (state == null || !state.DisableSelectionOverlays)
				{
					DrawPartSelectionBoxes(showSelected, appendMode, focusMode, partsMode);
				}
				if (!focusMode && !Game.Gui.Reacted && Sim.PlayerInput.IsPlayerControlEnabled)
				{
					DrawContextOverlays(partsMode);
				}
				DrawSelectionRect(focusMode);
			}
		}
		else
		{
			DrawSelectedPartBoxes();
			DrawSelectedPartStatusBars();
		}
		if (!Sim.Rendering.IsRenderingMiniview)
		{
			DrawingCustomOverlays?.Invoke(this, EventArgs.Empty);
			if (!Game.Gui.Reacted)
			{
				DrawShipMouseoverOverlays();
			}
		}
		_afterDrawOverlaysTasks.Value++;
		if (!Sim.Rendering.IsRenderingMiniview)
		{
			state?.DrawOverlay();
		}
	}

	/// <summary>
	/// Draws the overlays for any PartOverlay components for selected ships and parts.
	/// </summary>
	private void DrawPartComponentOverlays(float camScale)
	{
		using TempList<PartOverlay> overlays = TempList<PartOverlay>.Alloc();
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part part in Sim.PlayerInput.SelectedParts)
			{
				PartOverlay.GetAllOnPart(part, overlays);
				for (int i = 0; i < overlays.Count; i++)
				{
					overlays[i].DrawOverlay(camScale);
				}
				overlays.Clear();
			}
			return;
		}
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			PartOverlay.GetAllOnShip(ship, overlays);
			for (int j = 0; j < overlays.Count; j++)
			{
				overlays[j].DrawOverlay(camScale);
			}
			overlays.Clear();
		}
	}

	/// <summary>
	/// Draws the command overlays for the selected ships.
	/// </summary>
	private void DrawCommandOverlays(bool showSelected, bool appendMode, bool widgetMode, bool focusMode)
	{
		float camScale = Sim.Camera.UniformScale;
		float pixelToWorldScale = Sim.PixelToWorldScale;
		using TempHashSet<Part> renderedPartOverlays = TempHashSet<Part>.Alloc();
		using (DataStack.PushStackFrame(renderedPartOverlays))
		{
			if (!focusMode && !Settings.ShowAllCommands && (Sim.PlayerInput.SelectedShips.Count != 1 || !Sim.PlayerInput.HasPartsInSelectionRect(Sim.PlayerInput.SelectedShips.GetAnyItem())))
			{
				using TempList<Ship> ships = TempList<Ship>.Alloc();
				Sim.PlayerInput.GetCommandableShipsInSelectionRect(ships);
				foreach (Ship ship in ships)
				{
					if (!showSelected || !Sim.PlayerInput.IsShipSelected(ship))
					{
						ship.Commands.DrawCommandOverlays(Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode: false);
					}
				}
			}
			if (!Settings.ShowAllCommands && (!showSelected || Sim.PlayerInput.SelectedShips.Count <= 0 || Sim.PlayerInput.SelectedParts.Count != 0))
			{
				return;
			}
			IEnumerable<Ship> enumerable;
			if (!Settings.ShowAllCommands)
			{
				IEnumerable<Ship> selectedCommandExecutableShips = Sim.PlayerInput.SelectedCommandExecutableShips;
				enumerable = selectedCommandExecutableShips;
			}
			else
			{
				enumerable = Sim.Ships.Where((Ship s) => s.Commands.CanExecuteCommandsFromLocalPlayer);
			}
			IEnumerable<Ship> ships2 = enumerable;
			foreach (Ship ship2 in ships2)
			{
				if (Sim.PlayerInput.PendingCommands.TryGetValue(ship2, out Command pendingCommand) && pendingCommand.IsValid())
				{
					if (appendMode)
					{
						ship2.Commands.DrawCommandOverlays(Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode && ship2.IsSelected);
						pendingCommand.DrawOverlay(ship2.Commands.NextDisplayedCommandOrigin, Sim.WorldMouseLoc, Sim.Camera.UniformScale, pixelToWorldScale, widgetMode: false, isPending: true);
					}
					else
					{
						pendingCommand.DrawOverlay(ship2.WorldCenter, Sim.WorldMouseLoc, Sim.Camera.UniformScale, pixelToWorldScale, widgetMode, isPending: true);
					}
				}
				else
				{
					ship2.Commands.DrawCommandOverlays(Sim.WorldMouseLoc, camScale, pixelToWorldScale, widgetMode && ship2.IsSelected);
				}
			}
		}
	}

	/// <summary>
	/// Draws the selection rectangle.
	/// </summary>
	private void DrawSelectionRect(bool focusMode)
	{
		RotRect? worldSelectionRect = Sim.PlayerInput.WorldSelectionRect;
		if (worldSelectionRect.HasValue && !(worldSelectionRect.Value.Size == Vector2.Zero))
		{
			if (focusMode)
			{
				ISprite sprite = Rules.FocusFillSprite;
				App.Graphics.SetToMaterial(sprite);
				App.Graphics.Draw<Quad>(new Quad(worldSelectionRect.Value, sprite));
				ISprite sprite2 = Rules.FocusOutlineSprite;
				App.Graphics.SetToMaterial(sprite2);
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge1, sprite2.VertexColor, sprite2.UVRect.LeftEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge2, sprite2.VertexColor, sprite2.UVRect.TopEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge3, sprite2.VertexColor, sprite2.UVRect.RightEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge4, sprite2.VertexColor, sprite2.UVRect.BottomEdge));
			}
			else
			{
				ISprite sprite3 = Rules.SelectionFillSprite;
				App.Graphics.SetToMaterial(sprite3);
				Color c = sprite3.VertexColor * Settings.GetCurrentPlayerColor();
				App.Graphics.Draw<Quad>(new Quad(worldSelectionRect.Value, c, sprite3.UVRect));
				ISprite sprite4 = Rules.SelectionOutlineSprite;
				App.Graphics.SetToMaterial(sprite4);
				Color c2 = sprite4.VertexColor * Settings.GetCurrentPlayerColor();
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge1, c2, sprite4.UVRect.LeftEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge2, c2, sprite4.UVRect.TopEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge3, c2, sprite4.UVRect.RightEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Value.Edge4, c2, sprite4.UVRect.BottomEdge));
			}
		}
	}
}

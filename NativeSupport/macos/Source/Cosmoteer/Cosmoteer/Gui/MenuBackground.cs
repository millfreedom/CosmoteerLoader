using System;
using Cosmoteer.Backgrounds;
using Cosmoteer.Modes;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;

namespace Cosmoteer.Gui;

/// <summary>
/// Encapsulates the rendering of a menu background, planet, and logo as a single widget.
/// </summary>
internal class MenuBackground : SceneViewportWidget, IDisposable
{
	/// <summary>
	/// The SimModeManager for the menu background simulation.
	/// </summary>
	private class MenuBackgroundSimModeManager : SimModeManager
	{
		public MenuBackgroundSimModeManager(SimRoot sim)
			: base(sim)
		{
		}

		/// <summary>
		/// Returns whether the specified team has unlimited sight.
		/// </summary>
		public override bool TeamHasUnlimitedSightRange(int team)
		{
			return true;
		}
	}

	private readonly Direction _bgDirection = App.Rand.Direction();

	/// <summary>
	/// Gets the SimRoot that runs the background.
	/// </summary>
	public SimRoot Sim { get; }

	/// <summary>
	/// Gets the logo ship, if any, displayed on the background.
	/// </summary>
	public Ship? LogoShip { get; }

	/// <summary>
	/// Gets or sets whether the background should be moving.
	/// </summary>
	public bool MovingBackground { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the roof of the logo ship is rendered.
	/// </summary>
	public bool ShowLogoShipRoof { get; set; } = true;

	/// <summary>
	/// Performs common MenuBackground initialization tasks.
	/// </summary>
	private void CommonInit()
	{
		NineSlice.Flags = NineSliceFlags.None;
		AnchorRect = AnchorPresets.Fill;
		ViewportController.EnableViewportInput = false;
		Components.Insert(0, new WidgetDelegatedRenderer(OnBeforeDraw, this));
		Components.Add(new WidgetDelegatedRenderer(OnAfterDraw, this));
	}

	/// <summary>
	/// Creates a MenuBackground with the specified background key and optional planet and logo ship.
	/// </summary>
	public MenuBackground(BackgroundKey bgKey, Vector3? lightNormal = null, MenuBackgroundPlanetRules? planet = null, ShipFile? logoShip = null)
	{
		CommonInit();
		Sim = new SimRoot(null, null, bgKey, (SimRoot g) => new MenuBackgroundSimModeManager(g), 0uL, lightNormal);
		Sim.Rendering.Grid.SelfActive = false;
		Viewport = Sim.Viewport;
		if (logoShip != null)
		{
			LogoShip = logoShip.LoadFullShip(0, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: false);
			Sim.Ships.Add(LogoShip);
		}
		if (planet != null)
		{
			Vector2 shipCenter = LogoShip?.TransformShapeToWorld((Rect)LogoShip.Parts.BoundingRect.Value).Center ?? Vector2.Zero;
			PlanetDoodadRules planetRules = (PlanetDoodadRules)GameApp.Rules.GetDoodadRules(planet.DoodadID);
			PlanetDoodad planetDoodad = new PlanetDoodad(planetRules, planet.Seed, shipCenter, planet.Scale, 0f, instant: true, isForMenu: true)
			{
				Rotation = planet.Rotation
			};
			Sim.Doodads.Add(planetDoodad);
		}
	}

	/// <summary>
	/// Creates a MenuBackground using existing simulation and logo ships.
	/// </summary>
	private MenuBackground(SimRoot sim, Ship? logoShip, Direction bgDirection)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		CommonInit();
		Sim = sim;
		LogoShip = logoShip;
		_bgDirection = bgDirection;
		Viewport = Sim.Viewport;
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this widget.
	/// </summary>
	public void Dispose()
	{
		Sim.Dispose();
	}

	/// <summary>
	/// Returns a lightweight clone of this MenuBackground that uses the same underlying simulation.
	/// </summary>
	/// <param name="showLogoShip">Whether the logo ship (if it exists) will be shown in the returned clone.</param>
	public MenuBackground Clone(bool showLogoShip = true)
	{
		return new MenuBackground(Sim, showLogoShip ? LogoShip : null, _bgDirection);
	}

	/// <summary>
	/// Called immediately before the viewport is rendered.
	/// </summary>
	private void OnBeforeDraw(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Sim.Update();
		Sim.Viewport.PixelOrthographicFactor = GameApp.Rules.Simulation.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		Sim.Viewport.UpdateCameraLens();
		if (LogoShip != null)
		{
			Sim.Rendering.ForceShowRoofs[LogoShip] = ShowLogoShipRoof;
			Rect shipBounds = LogoShip.TransformShapeToWorld((Rect)LogoShip.Parts.BoundingRect.Value).Inflate(2f);
			Sim.Camera.WorldLocation = shipBounds.Center;
			Sim.Camera.ViewController.FRZoomScale = Mathx.Max(shipBounds.Width / Sim.Camera.Camera.LensSize.X, shipBounds.Height / Sim.Camera.Camera.LensSize.Y);
			Sim.Camera.ViewController.FRTargetZoomScale = Sim.Camera.ViewController.FRZoomScale;
			Sim.Viewport.RenderMask |= 322u;
		}
		else
		{
			Sim.Viewport.RenderMask &= 4294966973u;
		}
		if (MovingBackground)
		{
			BackgroundRenderer background = Sim.Rendering.Background;
			background.Offset += Vector2.FromAngle(_bgDirection) * App.Clock.DeltaTime * 0.25f;
		}
	}

	/// <summary>
	/// Called immediately after the viewport is rendered.
	/// </summary>
	private static void OnAfterDraw(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		App.Graphics.Clear(null, null, 0);
	}
}

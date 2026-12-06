using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Rendering;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A UI widget that renders a ship's icon and can be clicked.
/// </summary>
internal class ShipIconButton : Button
{
	private readonly Func<Color> _getColorFactor;

	private readonly bool _useShipLogoColorFactor;

	/// <summary>
	/// Gets the rules for this ShipIconButton.
	/// </summary>
	public GameGuiRules Rules => GameApp.Rules.Game.GameGui;

	/// <summary>
	/// Gets the GameRoot containing this ShipIconButton.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets or sets the ship, if any, to render on the button.
	/// </summary>
	public Ship? Ship { get; set; }

	/// <summary>
	/// Gets or sets the amounts which the logo should be inflated.
	/// </summary>
	public Borders InflateLogo { get; set; }

	/// <summary>
	/// Gets or sets whether the redprints for the ship should be shown.
	/// </summary>
	public bool ShowRedprints { get; set; }

	/// <summary>
	/// Creates a new ShipIconButton.
	/// </summary>
	public ShipIconButton(GameRoot game, Ship? ship, Func<Color> getColorFactor, bool useShipLogoColorFactor = true)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (getColorFactor == null)
		{
			throw new ArgumentNullException("getColorFactor");
		}
		Game = game;
		Ship = ship;
		_getColorFactor = getColorFactor;
		_useShipLogoColorFactor = useShipLogoColorFactor;
		StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
		StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
		StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
		StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
		Components.Insert(Components.IndexOf(StateNormalTextRenderer), new WidgetDelegatedRenderer(OnRender, StateNormalNineSlice));
	}

	/// <summary>
	/// Called when the ship ghost should be rendered.
	/// </summary>
	private void OnRender(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		if (Ship != null && Ship.ExistsInSim(Game.Sim))
		{
			if (Ship.IsDisposed)
			{
				throw new Exception("Ship is disposed!");
			}
			Color ghostColor = _getColorFactor() * colorScale;
			if (_useShipLogoColorFactor)
			{
				ghostColor *= Rules.ShipLogoColorFactor;
			}
			uiScreenRect = InflateLogo.ExtendRect(Rect.CenteredOn(uiScreenRect.Center, new Vector2(Mathx.Min(uiScreenRect.Width, uiScreenRect.Height))));
			Rect livingBounds = Ship.Parts.BoundingRect.Value;
			Rect shipBounds = livingBounds;
			if (ShowRedprints && Ship.DestroyedParts.Count > 0)
			{
				shipBounds = Rect.BoundRects(in shipBounds, (Rect)Ship.DestroyedParts.BoundingRect.Value);
			}
			Rect squareLivingBounds = Rect.CenteredOn(livingBounds.Center, new Vector2(Mathx.Max(livingBounds.Width, livingBounds.Height)));
			Rect squareShipBounds = Rect.CenteredOn(shipBounds.Center, new Vector2(Mathx.Max(shipBounds.Width, shipBounds.Height)));
			Rect iconRect = Rect.FromEdges(Mathx.Lerp(uiScreenRect.XRange, Mathx.InverseLerp(squareShipBounds.XRange, squareLivingBounds.Left)), Mathx.Lerp(uiScreenRect.YRange, Mathx.InverseLerp(squareShipBounds.YRange, squareLivingBounds.Top)), Mathx.Lerp(uiScreenRect.XRange, Mathx.InverseLerp(squareShipBounds.XRange, squareLivingBounds.Right)), Mathx.Lerp(uiScreenRect.YRange, Mathx.InverseLerp(squareShipBounds.YRange, squareLivingBounds.Bottom)));
			IntVector2 resolution = IntVector2.Max((IntVector2)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(iconRect.Size)), in IntVector2.One);
			Ship.Renderer.DrawIcon(ShipIconType.ShipsCard, resolution, iconRect, ghostColor);
			if (ShowRedprints && Ship.DestroyedParts.Count > 0)
			{
				Color redprintsColor = Rules.ShipLogoRedprintsColor * colorScale;
				float ghostScale = Mathx.Min(uiScreenRect.Width / shipBounds.Width, uiScreenRect.Height / shipBounds.Height);
				ghostScale /= Ship.UniformScale;
				Ship.RedprintRenderer.DrawRedprintsGhost(uiScreenRect.Center, Direction.Zero, redprintsColor, ghostScale, shipBounds.Center);
			}
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}
}

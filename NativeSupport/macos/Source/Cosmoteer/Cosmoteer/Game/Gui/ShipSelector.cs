using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to select a ship from a list of ships.
/// </summary>
internal class ShipSelector : DropList<ShipSelector.ShipItem>
{
	/// <summary>
	/// A list item that represents a single ship that the player can select.
	/// </summary>
	public class ShipItem : ListItem
	{
		/// <summary>
		/// Gets the ship represented by this item.
		/// </summary>
		public Ship Ship { get; }

		/// <summary>
		/// Creates a new ShipItem that represents the specified ship.
		/// </summary>
		public ShipItem(Ship ship)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			Ship = ship;
			Height = 48f;
			StateNormalTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
			StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
			StateHighlightedTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
			StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
			StatePressedTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
			StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
			StateDisabledTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
			StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
			SelectedTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
			SelectedTextRenderer.OversizeMode = OversizeMode.Wrap;
			Components.Add(new WidgetDelegatedRenderer(OnRenderShipLogo, this));
			Update();
		}

		/// <summary>
		/// Updates the current state of this item to match its ship.
		/// </summary>
		public void Update()
		{
			Text = Ship.Metadata.PlainShipName;
		}

		/// <summary>
		/// Called when the ship logo should be rendered.
		/// </summary>
		private void OnRenderShipLogo(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			uiScreenRect = new Rect(uiScreenRect.Location, new Vector2(uiScreenRect.Height, uiScreenRect.Height)).Inflate(-2f);
			DrawShipLogo(Ship, uiScreenRect, Settings.GetCurrentPlayerColor() * colorScale);
		}
	}

	/// <summary>
	/// Gets or sets the ship that is currently selected by the player, or null if there is no ship selected.
	/// </summary>
	public Ship? SelectedShip
	{
		get
		{
			return SelectedWidget?.Ship;
		}
		set
		{
			foreach (ShipItem item in ListBox.Children)
			{
				item.IsSelected = item.Ship == value;
			}
		}
	}

	/// <summary>
	/// Creates a new ShipSelector.
	/// </summary>
	public ShipSelector(IEnumerable<Ship>? ships = null, Ship? selectedShip = null)
	{
		Height = 50f;
		StateNormalTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
		StateNormalTextRenderer.HAlignment = HAlignment.Left;
		StateHighlightedTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
		StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
		StatePressedTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
		StatePressedTextRenderer.HAlignment = HAlignment.Left;
		StateDisabledTextRenderer.Padding = new Borders(58f, 0f, 0f, 0f);
		StateDisabledTextRenderer.HAlignment = HAlignment.Left;
		ListBox.SelectionManager.MinSelected = 0;
		Components.Add(new WidgetDelegatedRenderer(OnRenderSelectedShipLogo, StateNormalNineSlice));
		Update(ships ?? Enumerable.Empty<Ship>());
		SelectedShip = selectedShip;
	}

	/// <summary>
	/// Updates the list of ships that can be selected.
	/// </summary>
	public void Update(IEnumerable<Ship> ships)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		using TempDictionary<Ship, ShipItem> existing = TempDictionary<Ship, ShipItem>.Alloc();
		foreach (ShipItem item in ListBox.Children)
		{
			existing.Add(item.Ship, item);
		}
		int index = 0;
		foreach (Ship ship in ships)
		{
			if (existing.TryGetValue(ship, out var item2))
			{
				ListBox.Children.MoveChild(item2, index);
				existing.Remove(ship);
			}
			else
			{
				ListBox.Children.Insert(index, new ShipItem(ship));
			}
			index++;
		}
		foreach (ShipItem item3 in existing.Values)
		{
			ListBox.Children.Remove(item3);
		}
	}

	/// <summary>
	/// Draws a logo for the specified ship.
	/// </summary>
	private static void DrawShipLogo(Ship ship, Rect uiScreenRect, Color colorScale)
	{
		Rect shipBounds = ship.Parts.BoundingRect.Value;
		float ghostScale = Mathx.Min(uiScreenRect.Width / shipBounds.Width, uiScreenRect.Height / shipBounds.Height);
		ghostScale /= ship.UniformScale;
		ship.Renderer.DrawShipGhost(uiScreenRect.Center, Direction.Zero, colorScale, ghostScale, shipBounds.Center);
	}

	/// <summary>
	/// Called when the logo for the currently-selected ship should be rendered.
	/// </summary>
	private void OnRenderSelectedShipLogo(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		if (SelectedShip != null)
		{
			uiScreenRect = new Rect(uiScreenRect.Location, new Vector2(uiScreenRect.Height, uiScreenRect.Height)).Inflate(-2f);
			DrawShipLogo(SelectedShip, uiScreenRect, Settings.GetCurrentPlayerColor() * colorScale);
		}
	}
}

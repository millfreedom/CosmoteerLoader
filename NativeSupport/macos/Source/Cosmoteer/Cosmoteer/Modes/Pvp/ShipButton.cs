using System;
using System.IO;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.ToolTips;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// Allows the local player to change their ship during a multiplayer match.
/// </summary>
internal class ShipButton : SimpleBox, IDisposable
{
	/// <summary>
	/// Specifies how the user changes the selected ship.
	/// </summary>
	public enum ChangeStyle
	{
		None,
		LeftClick,
		RightClick
	}

	/// <summary>
	/// Identifies the current mode of a ShipButton.
	/// </summary>
	public enum ShipButtonMode
	{
		Empty,
		EmptyAddable,
		HasShip
	}

	private readonly ChangeStyle _changeStyle;

	private readonly bool _showCost;

	private readonly Button _emptyBtn;

	private readonly ImageButton _shipBtn;

	private readonly Button _addBtn;

	private readonly ImageButton _delBtn;

	private Texture? _iconTex;

	/// <summary>
	/// Gets the current mode of this ShipButton.
	/// </summary>
	public ShipButtonMode Mode { get; private set; }

	/// <summary>
	/// Gets or sets whether the ship should be clickable if this button has a ship.
	/// </summary>
	public bool ShipInputActive
	{
		get
		{
			return _shipBtn.SelfInputActive;
		}
		set
		{
			_shipBtn.SelfInputActive = value;
		}
	}

	/// <summary>
	/// Invoked when the player clicks this button while it is set to a ship.
	/// </summary>
	public event EventHandler<EventArgs>? ShipClicked;

	/// <summary>
	/// Invoked when the player clicks to add or change a ship.
	/// </summary>
	public event EventHandler<EventArgs>? AddOrChangeClicked;

	/// <summary>
	/// Invoked when the player clicks to remove a ship.
	/// </summary>
	public event EventHandler<EventArgs>? RemoveClicked;

	/// <summary>
	/// Creates a new ShipButton.
	/// </summary>
	public ShipButton(ChangeStyle changeStyle, bool showCost)
	{
		_changeStyle = changeStyle;
		_showCost = showCost;
		NineSlice.Flags = NineSliceFlags.None;
		Size = new Vector2(64f, 64f);
		_emptyBtn = new Button();
		_emptyBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_emptyBtn.SelfInputActive = false;
		AddChild(_emptyBtn);
		_shipBtn = new ImageButton();
		_shipBtn.SelfActive = false;
		_shipBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_shipBtn.Clicked += OnShipClicked;
		AddChild(_shipBtn);
		switch (changeStyle)
		{
		case ChangeStyle.LeftClick:
			_shipBtn.Clicked += OnAddOrChangeClicked;
			break;
		case ChangeStyle.RightClick:
			_shipBtn.ConfigureAltClick(Inputs.General.UIAltClick, OnAddOrChangeClicked, WidgetRules.Instance.RightClickCursor, evenWhenDisabled: true);
			break;
		}
		if (showCost)
		{
			_shipBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_shipBtn.StateNormalTextRenderer.Color = WidgetRules.Instance.MoneyTextColor;
			_shipBtn.StateNormalTextRenderer.FontSize = 14;
			_shipBtn.StateNormalTextRenderer.HAlignment = HAlignment.Left;
			_shipBtn.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
			_shipBtn.StateNormalTextRenderer.XmlFormatting = true;
			_shipBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_shipBtn.StateHighlightedTextRenderer.Color = WidgetRules.Instance.MoneyTextColor;
			_shipBtn.StateHighlightedTextRenderer.FontSize = 14;
			_shipBtn.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
			_shipBtn.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
			_shipBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			_shipBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_shipBtn.StatePressedTextRenderer.Color = WidgetRules.Instance.MoneyTextColor;
			_shipBtn.StatePressedTextRenderer.FontSize = 14;
			_shipBtn.StatePressedTextRenderer.HAlignment = HAlignment.Left;
			_shipBtn.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
			_shipBtn.StatePressedTextRenderer.XmlFormatting = true;
			_shipBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_shipBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.InsufficientMoneyTextColor;
			_shipBtn.StateDisabledTextRenderer.FontSize = 14;
			_shipBtn.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
			_shipBtn.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
			_shipBtn.StateDisabledTextRenderer.XmlFormatting = true;
		}
		_addBtn = new Button();
		_addBtn.SelfActive = false;
		_addBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_addBtn.TextProvider = Strings.KeyString("GameSetupScreen/AddShip");
		_addBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/AddShipTip");
		_addBtn.StateNormalTextRenderer.FontSize = 32;
		_addBtn.StateHighlightedTextRenderer.FontSize = 32;
		_addBtn.StatePressedTextRenderer.FontSize = 32;
		_addBtn.StateDisabledTextRenderer.FontSize = 32;
		_addBtn.Clicked += OnAddOrChangeClicked;
		AddChild(_addBtn);
		_delBtn = new ImageButton(WidgetRules.Instance.WindowBox.CloseButton);
		_delBtn.SelfActive = false;
		_delBtn.AnchorRect = AnchorPresets.TopRight;
		_delBtn.Rect = new Rect(-26f, 2f, 24f, 24f);
		_delBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/RemoveShipTip");
		_delBtn.Clicked += OnRemoveClicked;
		AddChild(_delBtn);
		SetEmpty();
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this ShipButton.
	/// </summary>
	public void Dispose()
	{
		_iconTex?.Dispose();
	}

	/// <summary>
	/// Sets this ShipButton to display the specified ship.
	/// </summary>
	public void SetHasShip(MPShipInit shipInit)
	{
		if (shipInit == null)
		{
			throw new ArgumentNullException("shipInit");
		}
		_iconTex?.Dispose();
		using MemoryStream ms = new MemoryStream(shipInit.IconData);
		using TextureData icon = TextureData.LoadFrom(ms);
		_iconTex = App.Graphics.Textures.Create(icon, TextureSampleMode.Point);
		_shipBtn.ImageSprite.CopySpriteFrom(_iconTex);
		_shipBtn.ToolTips.Text = "<b>" + StringTools.EscapeForXml(shipInit.ShipName) + "</b>\n" + shipInit.ShipCost.ToXmlCostString();
		if (_changeStyle == ChangeStyle.RightClick)
		{
			WidgetToolTips toolTips = _shipBtn.ToolTips;
			toolTips.Text = toolTips.Text + "\n\n" + Strings.GetText("Multiplayer/LeftClickBuyShip") + "\n" + Strings.GetText("Multiplayer/RightClickChangeShip");
		}
		_shipBtn.ToolTips.InputDisabledText = _shipBtn.ToolTips.Text;
		if (_showCost)
		{
			_shipBtn.Text = shipInit.ShipCost.ToXmlShortMoneyString();
		}
		_emptyBtn.SelfActive = false;
		_shipBtn.SelfActive = true;
		_addBtn.SelfActive = false;
		_delBtn.SelfActive = true;
		Mode = ShipButtonMode.HasShip;
	}

	/// <summary>
	/// Sets this ShipButton to be empty with no option of adding a ship.
	/// </summary>
	public void SetEmpty()
	{
		ClearShip();
		_emptyBtn.SelfActive = true;
		_shipBtn.SelfActive = false;
		_addBtn.SelfActive = false;
		_delBtn.SelfActive = false;
		Mode = ShipButtonMode.Empty;
	}

	/// <summary>
	/// Sets this ShipButton to be empty with an option to add a ship.
	/// </summary>
	public void SetEmptyAddable()
	{
		ClearShip();
		_emptyBtn.SelfActive = false;
		_shipBtn.SelfActive = false;
		_addBtn.SelfActive = true;
		_delBtn.SelfActive = false;
		Mode = ShipButtonMode.EmptyAddable;
	}

	/// <summary>
	/// Clears all ship data from this button.
	/// </summary>
	private void ClearShip()
	{
		_shipBtn.ImageSprite.CopySpriteFrom(null);
		_iconTex?.Dispose();
		_iconTex = null;
		_shipBtn.ToolTips.Text = "";
		_shipBtn.ToolTips.InputDisabledText = "";
	}

	/// <summary>
	/// Called when the user clicks on this button while it has a ship set.
	/// </summary>
	private void OnShipClicked(object? sender, EventArgs e)
	{
		ShipClicked?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the local player clicks to add or change a ship.
	/// </summary>
	private void OnAddOrChangeClicked(object? sender, EventArgs e)
	{
		AddOrChangeClicked?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the player clicks to remove this ship.s
	/// </summary>
	private void OnRemoveClicked(object? sender, EventArgs e)
	{
		RemoveClicked?.Invoke(this, EventArgs.Empty);
	}
}

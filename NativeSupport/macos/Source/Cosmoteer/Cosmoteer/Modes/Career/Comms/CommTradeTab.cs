using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// A tab of the CommWindow that allows the player to trade with the ship.
/// </summary>
internal class CommTradeTab
{
	private readonly List<TransferWidget<ID<ResourceRules>>> _tradeWidgets = new List<TransferWidget<ID<ResourceRules>>>();

	private readonly Label _totalLbl;

	private readonly Label _balanceLbl;

	private readonly Label _inProgressLbl;

	private readonly Button _doTradeBtn;

	private readonly Button _cancelTradeBtn;

	private readonly Label _tooFarLbl;

	private readonly Button _resetBtn;

	private bool _sellAllExcess;

	private bool _buyAllToCapacity;

	/// <summary>
	/// Gets the player ship making the call.
	/// </summary>
	public Ship Caller { get; }

	/// <summary>
	/// Gets the NPC ship receiving the call.
	/// </summary>
	public Ship Callee { get; }

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the CareerSimModeManager.
	/// </summary>
	public CareerSimModeManager SimMode => (CareerSimModeManager)Sim.Mode;

	/// <summary>
	/// Creates a new CommTradeTab.
	/// </summary>
	public CommTradeTab(ScrollBox pageBox, GameRoot game, Ship caller, Ship callee)
	{
		CommTradeTab commTradeTab = this;
		if (pageBox == null)
		{
			throw new ArgumentNullException("pageBox");
		}
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		Game = game;
		Caller = caller;
		Callee = callee;
		pageBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		pageBox.Children.BorderPadding = new Borders(10f);
		pageBox.Children.WidgetPadding = new Vector2(10f);
		pageBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
		SimpleBox headersBox = new SimpleBox();
		headersBox.NineSlice.Flags = NineSliceFlags.None;
		headersBox.Height = 29f;
		headersBox.Children.BorderPadding = new Borders(75f, 0f, 0f, 5f);
		pageBox.AddChild(headersBox);
		ShipIconButton calleeLogo = new ShipIconButton(game, Callee, () => WidgetRules.Instance.Label.TextRenderer.Color);
		calleeLogo.AnchorRect = AnchorPresets.LeftStretch;
		calleeLogo.Left = 0f;
		calleeLogo.Right = 70f;
		calleeLogo.InflateLogo = new Borders(3f);
		calleeLogo.StateNormalNineSlice.Flags = NineSliceFlags.None;
		calleeLogo.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
		calleeLogo.StatePressedNineSlice.Flags = NineSliceFlags.None;
		calleeLogo.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		calleeLogo.SelfInputActive = false;
		headersBox.AddChild(calleeLogo);
		ShipIconButton callerLogo = new ShipIconButton(game, Caller, () => WidgetRules.Instance.Label.TextRenderer.Color);
		callerLogo.AnchorRect = AnchorPresets.RightStretch;
		callerLogo.Left = -70f;
		callerLogo.Right = 0f;
		callerLogo.InflateLogo = new Borders(3f);
		callerLogo.StateNormalNineSlice.Flags = NineSliceFlags.None;
		callerLogo.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
		callerLogo.StatePressedNineSlice.Flags = NineSliceFlags.None;
		callerLogo.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		callerLogo.SelfInputActive = false;
		headersBox.AddChild(callerLogo);
		Label buyLbl = new Label();
		buyLbl.AnchorRect = AnchorPresets.LeftStretch;
		buyLbl.Left = 75f;
		buyLbl.Right = 235f;
		buyLbl.TextProvider = Strings.KeyString("CommWindow/BuyHeader");
		buyLbl.TextRenderer.FontSize = 24;
		headersBox.AddChild(buyLbl);
		Label sellLbl = new Label();
		sellLbl.AnchorRect = AnchorPresets.RightStretch;
		sellLbl.Left = -235f;
		sellLbl.Right = -75f;
		sellLbl.TextProvider = Strings.KeyString("CommWindow/SellHeader");
		sellLbl.TextRenderer.FontSize = 24;
		headersBox.AddChild(sellLbl);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonUp)
		{
			PercentileRect = new Rect(50f, 0f, 0f, 100f),
			Left = -12f,
			Right = 12f
		};
		headersBox.AddChild(menu);
		MenuItem sellExcess = menu.AddItem(Strings.KeyString("CommWindow/SellExcess"), null, delegate
		{
			commTradeTab._sellAllExcess = true;
		});
		sellExcess.ToolTips.TextProvider = Strings.KeyString("CommWindow/SellExcessTip");
		sellExcess.SelfInputActive = false;
		sellExcess.Activated += delegate
		{
			sellExcess.SelfInputActive = false;
			foreach (TransferWidget<ID<ResourceRules>> current in commTradeTab._tradeWidgets)
			{
				int resourceTotal = commTradeTab.Caller.Resources.GetResourceTotal(current.ResourceType);
				int desired = commTradeTab.Caller.Resources.GetDesired(current.ResourceType);
				if (resourceTotal > desired)
				{
					sellExcess.SelfInputActive = true;
					break;
				}
			}
		};
		MenuItem buyCapacity = menu.AddItem(Strings.KeyString("CommWindow/BuyCapacity"), null, delegate
		{
			commTradeTab._buyAllToCapacity = true;
		});
		buyCapacity.ToolTips.TextProvider = Strings.KeyString("CommWindow/BuyCapacityTip");
		buyCapacity.SelfInputActive = false;
		buyCapacity.Activated += delegate
		{
			buyCapacity.SelfInputActive = false;
			foreach (TransferWidget<ID<ResourceRules>> current in commTradeTab._tradeWidgets)
			{
				int resourceTotal = commTradeTab.Caller.Resources.GetResourceTotal(current.ResourceType);
				int desired = commTradeTab.Caller.Resources.GetDesired(current.ResourceType);
				if (resourceTotal < desired)
				{
					buyCapacity.SelfInputActive = true;
					break;
				}
			}
		};
		Task.Run(() =>
		{
			ResourceRules[] resources = GameApp.Rules.Resources;
			foreach (ResourceRules rr in resources)
			{
				if (rr.IsStackable)
				{
					TransferWidget<ID<ResourceRules>> tw = new TransferWidget<ID<ResourceRules>>(rr.ID, rr.PluralNameKey ?? rr.NameKey, rr.Icon, 1, (rr.MaxStackSize > 1) ? rr.MaxStackSize : 10, (int delta) => commTradeTab.GetTradeCost(rr.ID, delta), rr.DescriptionKey);
					tw.ToolTipDisplay = game.Gui.ToolTipLeft;
					tw.ContextMenuOpened += commTradeTab.OnTransferWidgetContextMenu;
					App.Director.ExecuteOnMainThread(() =>
					{
						pageBox.AddChild(tw);
						commTradeTab._tradeWidgets.Add(tw);
					});
				}
			}
		});
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.Height = 70f;
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		bottomBox.Children.BorderPadding = new Borders(10f);
		pageBox.DockedChildren.Insert(0, bottomBox);
		LayoutBox totalBox = new LayoutBox();
		totalBox.NineSlice.Flags = NineSliceFlags.None;
		totalBox.AnchorRect = AnchorPresets.Fill;
		totalBox.Left = 75f;
		totalBox.Right = 0f - pageBox.VerticalScrollBar.Width;
		bottomBox.AddChild(totalBox);
		_balanceLbl = new Label();
		_balanceLbl.PercentileRect = new Rect(0f, 0f, 100f, 40f);
		_balanceLbl.TextProvider = Strings.KeyString("CommWindow/Balance");
		_balanceLbl.TextRenderer.FontSize = 16;
		_balanceLbl.TextRenderer.HAlignment = HAlignment.Center;
		_balanceLbl.TextRenderer.VAlignment = VAlignment.Bottom;
		totalBox.AddChild(_balanceLbl);
		_totalLbl = new Label();
		_totalLbl.PercentileRect = new Rect(0f, 40f, 100f, 60f);
		_totalLbl.TextRenderer.FontSize = 24;
		_totalLbl.TextRenderer.XmlFormatting = true;
		_totalLbl.TextRenderer.HAlignment = HAlignment.Center;
		_totalLbl.TextRenderer.VAlignment = VAlignment.Top;
		totalBox.AddChild(_totalLbl);
		_inProgressLbl = new Label();
		_inProgressLbl.AnchorRect = AnchorPresets.Fill;
		_inProgressLbl.TextProvider = Strings.KeyString("CommWindow/TradeInProgress");
		_inProgressLbl.TextRenderer.XmlFormatting = true;
		_inProgressLbl.TextRenderer.HAlignment = HAlignment.Center;
		_inProgressLbl.TextRenderer.VAlignment = VAlignment.Center;
		totalBox.AddChild(_inProgressLbl);
		_doTradeBtn = new Button(WidgetRules.Instance.GoodButton);
		_doTradeBtn.AnchorRect = AnchorPresets.RightStretch;
		_doTradeBtn.TextProvider = Strings.KeyString("CommWindow/InitiateTrade");
		_doTradeBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_doTradeBtn.AutoSize.WidthPadding = 40f;
		_doTradeBtn.AutoSize.Anchor = new Vector2(1f, 0f);
		_doTradeBtn.Clicked += OnDoTradeClicked;
		bottomBox.AddChild(_doTradeBtn);
		_cancelTradeBtn = new Button(WidgetRules.Instance.BadButton);
		_cancelTradeBtn.SelfActive = false;
		_cancelTradeBtn.AnchorRect = AnchorPresets.RightStretch;
		_cancelTradeBtn.TextProvider = Strings.KeyString("CommWindow/CancelTrade");
		_cancelTradeBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_cancelTradeBtn.AutoSize.WidthPadding = 40f;
		_cancelTradeBtn.AutoSize.Anchor = new Vector2(1f, 0f);
		_cancelTradeBtn.Clicked += OnCancelTransferClicked;
		bottomBox.AddChild(_cancelTradeBtn);
		_tooFarLbl = new Label();
		_tooFarLbl.SelfActive = false;
		_tooFarLbl.AnchorRect = AnchorPresets.RightStretch;
		_tooFarLbl.TextProvider = Strings.KeyString("CommWindow/ShipsTooFar");
		_tooFarLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		_tooFarLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_tooFarLbl.AutoSize.WidthPadding = 40f;
		_tooFarLbl.AutoSize.Anchor = new Vector2(1f, 0f);
		bottomBox.AddChild(_tooFarLbl);
		_resetBtn = new Button();
		_resetBtn.AnchorRect = AnchorPresets.LeftStretch;
		_resetBtn.TextProvider = Strings.KeyString("CommWindow/Reset");
		_resetBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_resetBtn.AutoSize.WidthPadding = 40f;
		_resetBtn.Clicked += OnResetClicked;
		bottomBox.AddChild(_resetBtn);
		pageBox.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called every frame to update the state of this tab.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		using TempDictionary<ID<ResourceRules>, int> plannedShip1Deliveries = TempDictionary<ID<ResourceRules>, int>.Alloc();
		using TempDictionary<ID<ResourceRules>, int> plannedShip2Deliveries = TempDictionary<ID<ResourceRules>, int>.Alloc();
		using TempDictionary<TransferWidget<ID<ResourceRules>>, int> inProgressAmounts = TempDictionary<TransferWidget<ID<ResourceRules>>, int>.Alloc();
		int totalCost = 0;
		foreach (TransferWidget<ID<ResourceRules>> tw in _tradeWidgets)
		{
			tw.SelfActive = Caller.Resources.GetResourceTotal(tw.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) > 0 || Callee.Resources.GetResourceTotal(tw.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) > 0;
			if (tw.SelfActive)
			{
				int inProgress = Callee.Resources.GetRequestedManualTransferTo(tw.ResourceType, Caller, MPValueType.Displayed);
				inProgressAmounts.Add(tw, inProgress);
				if (tw.Delta > 0)
				{
					plannedShip2Deliveries.Add(tw.ResourceType, tw.Delta - tw.InProgress);
				}
				else if (tw.Delta < 0)
				{
					plannedShip1Deliveries.Add(tw.ResourceType, -tw.Delta + tw.InProgress);
				}
				totalCost += GetTradeCost(tw.ResourceType, tw.Delta) - GetTradeCost(tw.ResourceType, inProgress);
			}
		}
		bool hasDelta = false;
		bool hasInProgress = false;
		int localPlayerMoney = Game.LocalPlayerSpendableMoney;
		foreach (TransferWidget<ID<ResourceRules>> tw2 in _tradeWidgets)
		{
			if (tw2.SelfActive)
			{
				int inProgress2 = inProgressAmounts[tw2];
				int oldTradeCost = GetTradeCost(tw2.ResourceType, tw2.Delta - inProgress2);
				tw2.Update(Callee.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: true, MPValueType.Displayed) + inProgress2, Callee.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true, MPValueType.Displayed) + Mathx.Max(inProgress2, 0), Callee.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) + inProgress2, Callee.Resources.GetCapacityTotal(tw2.ResourceType, includeImplicit: true, includeUntyped: true, applyResourceLimit: true, plannedShip1Deliveries, MPValueType.Displayed), Callee.Metadata.HasResourceLimit(tw2.ResourceType, MPValueType.Displayed), Caller.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: true, MPValueType.Displayed) - inProgress2, Caller.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true, MPValueType.Displayed) - Mathx.Min(inProgress2, 0), Caller.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) - inProgress2, Caller.Resources.GetCapacityTotal(tw2.ResourceType, includeImplicit: true, includeUntyped: true, applyResourceLimit: true, plannedShip2Deliveries, MPValueType.Displayed), Caller.Metadata.HasResourceLimit(tw2.ResourceType, MPValueType.Displayed), inProgress2, localPlayerMoney - totalCost);
				if (_sellAllExcess)
				{
					SellExcessOf(tw2);
				}
				else if (_buyAllToCapacity)
				{
					BuyToCapacityOf(tw2);
				}
				if (tw2.Delta > 0)
				{
					plannedShip2Deliveries[tw2.ResourceType] = tw2.Delta - tw2.InProgress;
				}
				else if (tw2.Delta < 0)
				{
					plannedShip1Deliveries[tw2.ResourceType] = -tw2.Delta + tw2.InProgress;
				}
				int newTradeCost = GetTradeCost(tw2.ResourceType, tw2.Delta - inProgress2);
				totalCost += newTradeCost - oldTradeCost;
				hasDelta |= tw2.Delta != tw2.InProgress;
				hasInProgress |= tw2.InProgress != 0;
			}
		}
		_sellAllExcess = false;
		_buyAllToCapacity = false;
		if (totalCost != 0)
		{
			_totalLbl.Text = totalCost.ToXmlCostString(Game);
		}
		else
		{
			_totalLbl.Text = "<gray>" + 0.ToXmlMoneyString() + "</gray>";
		}
		_cancelTradeBtn.SelfActive = hasInProgress && !hasDelta;
		_doTradeBtn.SelfActive = !_cancelTradeBtn.SelfActive && Caller.DetWorldBoundingCircle.DistanceTo(Callee.DetWorldBoundingCircle) <= GameApp.Rules.Crew.LoseHomeShipWarningDistance;
		bool hasFunds = totalCost <= localPlayerMoney || totalCost <= 0;
		_doTradeBtn.SelfInputActive = (hasDelta & hasFunds) && !Caller.Ftl.IsPreparingToJump;
		_doTradeBtn.ToolTips.InputDisabledTextProvider = (Caller.Ftl.IsPreparingToJump ? Strings.KeyString("CommWindow/InitiateTradeFTLDisabledTip") : null);
		Button doTradeBtn = _doTradeBtn;
		KeyString textProvider;
		if (hasFunds)
		{
			textProvider = (hasInProgress ? Strings.KeyString("CommWindow/UpdateTrade") : Strings.KeyString("CommWindow/InitiateTrade"));
		}
		else
		{
			textProvider = Strings.KeyString("CommWindow/InsufficientFunds");
		}
		doTradeBtn.TextProvider = textProvider;
		_tooFarLbl.SelfActive = !_doTradeBtn.SelfActive && !_cancelTradeBtn.SelfActive;
		_resetBtn.SelfInputActive = hasDelta;
		_inProgressLbl.SelfActive = hasInProgress && !hasDelta;
		_totalLbl.SelfActive = !_inProgressLbl.SelfActive;
		_balanceLbl.SelfActive = !_inProgressLbl.SelfActive;
	}

	/// <summary>
	/// Returns the total cost or refund of the specified trade.
	/// </summary>
	private int GetTradeCost(ID<ResourceRules> resourceType, int delta)
	{
		ResourceRules rr = resourceType.GetResourceRules();
		if (delta >= 0)
		{
			return SimMode.GetResourceBuyCost(rr.ID, Callee.Metadata.PlayerIndex) * delta;
		}
		return SimMode.GetResourceSellRefund(rr.ID, Callee.Metadata.PlayerIndex) * delta;
	}

	/// <summary>
	/// Called when the player clicks to initiate the trade.
	/// </summary>
	private void OnDoTradeClicked(object? sender, EventArgs e)
	{
		if (CrewAndResourceTransferWindow.DoMultiResourceTransfer(Game, Callee, Caller, _tradeWidgets, trade: true, Caller))
		{
			App.Audio.Play(Game.Rules.GameGui.StartTradeSound, AudioGroups.Interface);
		}
		else
		{
			App.Audio.Play(GameApp.Rules.Game.GameGui.ErrorSound, AudioGroups.Interface);
			OneButtonDialog.Show(Strings.GetText("CrewAndResourceTransfer/ResourceFailure"));
		}
		OnResetClicked(null, null);
	}

	/// <summary>
	/// Called when the player clicks to cancel the existing transfers.
	/// </summary>
	private void OnCancelTransferClicked(object? sender, EventArgs e)
	{
		CrewAndResourceTransferWindow.CancelMultiResourceTransfer(Callee, Caller, _tradeWidgets);
	}

	/// <summary>
	/// Called when the player clicks to reset the trade.
	/// </summary>
	private void OnResetClicked(object? sender, EventArgs? e)
	{
		foreach (TransferWidget<ID<ResourceRules>> tw in _tradeWidgets)
		{
			tw.Delta = tw.InProgress;
		}
	}

	/// <summary>
	/// Called when the player opens the context menu of a transfer widget.
	/// </summary>
	private void OnTransferWidgetContextMenu(object? sender, ContextMenu menu)
	{
		TransferWidget<ID<ResourceRules>> tw = (TransferWidget<ID<ResourceRules>>)sender;
		MenuItem sellExcess = menu.AddItem(Strings.KeyString("CommWindow/SellExcess"));
		sellExcess.ToolTips.TextProvider = Strings.KeyString("CommWindow/SellExcessTip");
		sellExcess.SelfInputActive = false;
		sellExcess.Activated += delegate
		{
			int resourceTotal = Caller.Resources.GetResourceTotal(tw.ResourceType);
			int desired = Caller.Resources.GetDesired(tw.ResourceType);
			sellExcess.SelfInputActive = resourceTotal > desired && tw.MaxTransferLeft > 0;
		};
		sellExcess.Clicked += delegate
		{
			SellExcessOf(tw);
		};
		MenuItem buyCapacity = menu.AddItem(Strings.KeyString("CommWindow/BuyCapacity"));
		buyCapacity.ToolTips.TextProvider = Strings.KeyString("CommWindow/BuyCapacityTip");
		buyCapacity.SelfInputActive = false;
		buyCapacity.Activated += delegate
		{
			int resourceTotal = Caller.Resources.GetResourceTotal(tw.ResourceType);
			int desired = Caller.Resources.GetDesired(tw.ResourceType);
			buyCapacity.SelfInputActive = resourceTotal < desired && tw.MaxTransferRight > 0;
		};
		buyCapacity.Clicked += delegate
		{
			BuyToCapacityOf(tw);
		};
		if (tw.InProgress == 0)
		{
			return;
		}
		MenuItem cancel = menu.AddItem(Strings.KeyString("CommWindow/CancelTrade"));
		cancel.Clicked += delegate
		{
			using TempList<TransferWidget<ID<ResourceRules>>> tempList = TempList<TransferWidget<ID<ResourceRules>>>.Alloc();
			tempList.Add(tw);
			CrewAndResourceTransferWindow.CancelMultiResourceTransfer(Callee, Caller, tempList);
		};
	}

	/// <summary>
	/// Sets the specified TransferWidget to sell all of its excess resources.
	/// </summary>
	private void SellExcessOf(TransferWidget<ID<ResourceRules>> tw)
	{
		int current = Caller.Resources.GetResourceTotal(tw.ResourceType);
		int desired = Caller.Resources.GetDesired(tw.ResourceType);
		int delta = Mathx.Min(current - desired, tw.MaxTransferLeft);
		if (delta > 0)
		{
			tw.Delta = -delta;
		}
	}

	/// <summary>
	/// Sets the specified TransferWidget to buy up to its capacity.
	/// </summary>
	private void BuyToCapacityOf(TransferWidget<ID<ResourceRules>> tw)
	{
		int current = Caller.Resources.GetResourceTotal(tw.ResourceType);
		int desired = Caller.Resources.GetDesired(tw.ResourceType);
		int delta = Mathx.Min(desired - current, tw.MaxTransferRight);
		if (delta > 0)
		{
			tw.Delta = delta;
		}
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// Allows the player to transfer resources between ships.
/// </summary>
internal class CrewAndResourceTransferWindow : WindowBox
{
	private static readonly ConditionalWeakTable<GameRoot, CrewAndResourceTransferWindow> s_openWindows = new ConditionalWeakTable<GameRoot, CrewAndResourceTransferWindow>();

	private readonly SelectCrewState? _selectCrewState;

	private readonly ShipSelector _ship1;

	private readonly ShipSelector _ship2;

	private readonly Ship _defaultShip1;

	private readonly Ship? _defaultShip2;

	private readonly TransferWidget<object?> _crewTransfer;

	private readonly List<TransferWidget<ID<ResourceRules>>> _transferWidgets = new List<TransferWidget<ID<ResourceRules>>>();

	private readonly Button _doTransferBtn;

	private readonly Button _cancelTransferBtn;

	private readonly Label _tooFarLbl;

	private readonly Button _resetBtn;

	private bool _restockShip1;

	private bool _restockShip2;

	private bool _transferExcessShip1;

	private bool _transferExcessShip2;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Creates the CrewAndResourceTransferWindow.
	/// </summary>
	private CrewAndResourceTransferWindow(GameRoot game, Ship defaultShip1, Ship? defaultShip2 = null, SelectCrewState? selectCrewState = null)
	{
		CrewAndResourceTransferWindow crewAndResourceTransferWindow = this;
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		_selectCrewState = selectCrewState;
		_defaultShip1 = defaultShip1;
		_defaultShip2 = defaultShip2;
		TitleTextProvider = Strings.KeyString("CrewAndResourceTransfer/Title");
		Size = new Vector2(700f, 600f);
		ResizeController.MinSize = new Vector2(700f, 400f);
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f);
		SimpleBox shipsBox = new SimpleBox();
		shipsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		shipsBox.DockMode = DockMode.Top;
		shipsBox.NineSlice.Flags = NineSliceFlags.Bottom;
		shipsBox.Height = 71f;
		shipsBox.Children.BorderPadding = new Borders(65f, 10f, 10f, 10f);
		DockedChildren.InsertAbove(TitleBox, shipsBox);
		_ship1 = new ShipSelector();
		_ship1.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_ship1.Right = -25f;
		shipsBox.AddChild(_ship1);
		_ship2 = new ShipSelector();
		_ship2.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		_ship2.Left = 25f;
		shipsBox.AddChild(_ship2);
		Label arrows = new Label();
		arrows.PercentileRect = new Rect(50f, 0f, 0f, 100f);
		arrows.Left = -25f;
		arrows.Right = 25f;
		arrows.Top = -35f;
		arrows.Text = "⇄";
		arrows.TextRenderer.FontSize = 40;
		shipsBox.AddChild(arrows);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonUp)
		{
			Left = -12f,
			Right = 12f,
			Top = -24f,
			Bottom = 0f,
			AnchorRect = AnchorPresets.BottomCenter
		};
		shipsBox.AddChild(menu);
		MenuItem restockToCapacityShip1 = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/RestockResourcesLeft"), null, delegate
		{
			crewAndResourceTransferWindow._restockShip1 = true;
		});
		restockToCapacityShip1.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesTip");
		restockToCapacityShip1.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesDisabledTip");
		restockToCapacityShip1.SelfInputActive = false;
		restockToCapacityShip1.Activated += delegate
		{
			restockToCapacityShip1.SelfInputActive = false;
			if (crewAndResourceTransferWindow._ship1.SelectedShip != null)
			{
				if (crewAndResourceTransferWindow._ship1.SelectedShip.Crew.RemainingCrewCapacity <= 0)
				{
					foreach (TransferWidget<ID<ResourceRules>> current in crewAndResourceTransferWindow._transferWidgets)
					{
						int resourceTotal = crewAndResourceTransferWindow._ship1.SelectedShip.Resources.GetResourceTotal(current.ResourceType);
						int desired = crewAndResourceTransferWindow._ship1.SelectedShip.Resources.GetDesired(current.ResourceType);
						if (resourceTotal < desired)
						{
							restockToCapacityShip1.SelfInputActive = true;
							break;
						}
					}
					return;
				}
				restockToCapacityShip1.SelfInputActive = true;
			}
		};
		MenuItem restockToCapacityShip2 = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/RestockResourcesRight"), null, delegate
		{
			crewAndResourceTransferWindow._restockShip2 = true;
		});
		restockToCapacityShip2.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesTip");
		restockToCapacityShip2.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesDisabledTip");
		restockToCapacityShip2.SelfInputActive = false;
		restockToCapacityShip2.Activated += delegate
		{
			restockToCapacityShip2.SelfInputActive = false;
			if (crewAndResourceTransferWindow._ship2.SelectedShip != null)
			{
				if (crewAndResourceTransferWindow._ship2.SelectedShip.Crew.RemainingCrewCapacity <= 0)
				{
					foreach (TransferWidget<ID<ResourceRules>> current in crewAndResourceTransferWindow._transferWidgets)
					{
						int resourceTotal = crewAndResourceTransferWindow._ship2.SelectedShip.Resources.GetResourceTotal(current.ResourceType);
						int desired = crewAndResourceTransferWindow._ship2.SelectedShip.Resources.GetDesired(current.ResourceType);
						if (resourceTotal < desired)
						{
							restockToCapacityShip2.SelfInputActive = true;
							break;
						}
					}
					return;
				}
				restockToCapacityShip2.SelfInputActive = true;
			}
		};
		menu.AddSeparator();
		MenuItem transferExcessShip1 = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/TransferExcessLeft"), null, delegate
		{
			crewAndResourceTransferWindow._transferExcessShip1 = true;
		});
		transferExcessShip1.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessTip");
		transferExcessShip1.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessDisabledTip");
		transferExcessShip1.SelfInputActive = false;
		transferExcessShip1.Activated += delegate
		{
			transferExcessShip1.SelfInputActive = false;
			if (crewAndResourceTransferWindow._ship1.SelectedShip != null)
			{
				foreach (TransferWidget<ID<ResourceRules>> current in crewAndResourceTransferWindow._transferWidgets)
				{
					int resourceTotal = crewAndResourceTransferWindow._ship1.SelectedShip.Resources.GetResourceTotal(current.ResourceType);
					int desired = crewAndResourceTransferWindow._ship1.SelectedShip.Resources.GetDesired(current.ResourceType);
					if (resourceTotal > desired)
					{
						transferExcessShip1.SelfInputActive = true;
						break;
					}
				}
			}
		};
		MenuItem transferExcessShip2 = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/TransferExcessRight"), null, delegate
		{
			crewAndResourceTransferWindow._transferExcessShip2 = true;
		});
		transferExcessShip2.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessTip");
		transferExcessShip2.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessTip");
		transferExcessShip2.SelfInputActive = false;
		transferExcessShip2.Activated += delegate
		{
			transferExcessShip2.SelfInputActive = false;
			if (crewAndResourceTransferWindow._ship2.SelectedShip != null)
			{
				foreach (TransferWidget<ID<ResourceRules>> current in crewAndResourceTransferWindow._transferWidgets)
				{
					int resourceTotal = crewAndResourceTransferWindow._ship2.SelectedShip.Resources.GetResourceTotal(current.ResourceType);
					int desired = crewAndResourceTransferWindow._ship2.SelectedShip.Resources.GetDesired(current.ResourceType);
					if (resourceTotal > desired)
					{
						transferExcessShip2.SelfInputActive = true;
						break;
					}
				}
			}
		};
		_crewTransfer = new TransferWidget<object>(null, Strings.KeyString("CrewAndResourceTransfer/Crew"), Game.Rules.GameGui.Crew.TransferCrewIcon);
		_crewTransfer.Delta = _selectCrewState?.SelectedCrew.Count ?? 0;
		AddChild(_crewTransfer);
		Task.Run(() =>
		{
			ResourceRules[] resources = GameApp.Rules.Resources;
			foreach (ResourceRules resourceRules in resources)
			{
				if (resourceRules.IsStackable)
				{
					TransferWidget<ID<ResourceRules>> tw = new TransferWidget<ID<ResourceRules>>(resourceRules.ID, resourceRules.PluralNameKey ?? resourceRules.NameKey, resourceRules.Icon, 1, (resourceRules.MaxStackSize > 1) ? resourceRules.MaxStackSize : 10, null, resourceRules.DescriptionKey);
					tw.ToolTipDisplay = game.Gui.ToolTipLeft;
					tw.ContextMenuOpened += crewAndResourceTransferWindow.OnTransferWidgetContextMenu;
					App.Director.ExecuteOnMainThread(() =>
					{
						crewAndResourceTransferWindow.AddChild(tw);
						crewAndResourceTransferWindow._transferWidgets.Add(tw);
					});
				}
			}
		});
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		bottomBox.Height = 70f;
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top;
		bottomBox.Children.BorderPadding = new Borders(10f);
		DockedChildren.InsertAbove(shipsBox, bottomBox);
		_doTransferBtn = new Button(WidgetRules.Instance.GoodButton);
		_doTransferBtn.AnchorRect = AnchorPresets.RightStretch;
		_doTransferBtn.TextProvider = Strings.KeyString("CrewAndResourceTransfer/InitiateTransfer");
		_doTransferBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_doTransferBtn.AutoSize.WidthPadding = 40f;
		_doTransferBtn.AutoSize.Anchor = new Vector2(1f, 0f);
		_doTransferBtn.Clicked += OnDoTransferClicked;
		bottomBox.AddChild(_doTransferBtn);
		_cancelTransferBtn = new Button(WidgetRules.Instance.BadButton);
		_cancelTransferBtn.SelfActive = false;
		_cancelTransferBtn.AnchorRect = AnchorPresets.RightStretch;
		_cancelTransferBtn.TextProvider = Strings.KeyString("CrewAndResourceTransfer/CancelTransfer");
		_cancelTransferBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_cancelTransferBtn.AutoSize.WidthPadding = 40f;
		_cancelTransferBtn.AutoSize.Anchor = new Vector2(1f, 0f);
		_cancelTransferBtn.Clicked += OnCancelTransferClicked;
		bottomBox.AddChild(_cancelTransferBtn);
		_tooFarLbl = new Label();
		_tooFarLbl.SelfActive = false;
		_tooFarLbl.AnchorRect = AnchorPresets.RightStretch;
		_tooFarLbl.TextProvider = Strings.KeyString("CrewAndResourceTransfer/ShipsTooFar");
		_tooFarLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		_tooFarLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_tooFarLbl.AutoSize.WidthPadding = 40f;
		_tooFarLbl.AutoSize.Anchor = new Vector2(1f, 0f);
		bottomBox.AddChild(_tooFarLbl);
		_resetBtn = new Button();
		_resetBtn.AnchorRect = AnchorPresets.LeftStretch;
		_resetBtn.TextProvider = Strings.KeyString("CrewAndResourceTransfer/Reset");
		_resetBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_resetBtn.AutoSize.WidthPadding = 40f;
		_resetBtn.Clicked += OnResetClicked;
		bottomBox.AddChild(_resetBtn);
		Parented += OnParented;
		Unparenting += OnUnparenting;
		this.BeforeInputWhileActive(OnUpdatingUIState);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
		OnUpdatingUIState(null, null);
		if (_selectCrewState != null)
		{
			WeakEventHandler.Subscribe<SelectCrewState, CrewSoul>(_selectCrewState, "CrewSelected", OnCrewSelected);
		}
	}

	/// <summary>
	/// Opens a CrewAndResourceTransferWindow if one is not already open.
	/// </summary>
	public static void OpenWindow(GameRoot game, Ship defaultShip, Ship? defaultShip2 = null, SelectCrewState? selectCrewState = null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (s_openWindows.TryGetValue(game, out CrewAndResourceTransferWindow window))
		{
			game.Gui.FloatingWindows.Children.RaiseToFront(window);
			return;
		}
		window = new CrewAndResourceTransferWindow(game, defaultShip, defaultShip2, selectCrewState);
		game.Gui.FloatingWindows.AddChild(window);
		window.SelfRenderingDeactivated += delegate
		{
			game.Gui.FloatingWindows.Children.Remove(window);
		};
		s_openWindows.Add(game, window);
	}

	/// <summary>
	/// Closes any open ResourceTransferWindows.
	/// </summary>
	public static void CloseAny(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (s_openWindows.TryGetValue(game, out CrewAndResourceTransferWindow window))
		{
			window.SelfActive = false;
		}
	}

	/// <summary>
	/// Returns whether the local player has at least two ships that can either send or receive crew.
	/// </summary>
	public static bool HasValidShips(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		using TempList<Ship> sendShips = TempList<Ship>.Alloc();
		foreach (Ship sendShip in sim.Ships)
		{
			if (IsValidSendShip(sendShip))
			{
				sendShips.Add(sendShip);
			}
		}
		if (sendShips.Count == 0)
		{
			return false;
		}
		foreach (Ship receiveShip in sim.Ships)
		{
			if (!IsValidReceiveShip(receiveShip, null))
			{
				continue;
			}
			foreach (Ship sendShip2 in sendShips)
			{
				if (IsValidReceiveShip(receiveShip, sendShip2))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Performs a multiple-type resource transfer between the specified ships according to the specified transfer widgets.
	/// </summary>
	public static bool DoMultiResourceTransfer(GameRoot game, Ship ship1, Ship ship2, IEnumerable<TransferWidget<ID<ResourceRules>>> transferWidgets, bool trade = false, Ship? perspectiveShip = null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (ship1 == null)
		{
			throw new ArgumentNullException("ship1");
		}
		if (ship2 == null)
		{
			throw new ArgumentNullException("ship2");
		}
		if (transferWidgets == null)
		{
			throw new ArgumentNullException("transferWidgets");
		}
		using TempHashSet<IResourceSink> usedSinks = TempHashSet<IResourceSink>.Alloc();
		bool successful = true;
		foreach (TransferWidget<ID<ResourceRules>> tw in transferWidgets)
		{
			int delta = tw.Delta - tw.InProgress;
			if (delta > 0)
			{
				int toCancel = Mathx.Min(-Mathx.Min(tw.InProgress, 0), delta);
				if (toCancel > 0)
				{
					delta -= CancelTransfers(ship2, ship1, tw.ResourceType, toCancel);
				}
				if (delta > 0)
				{
					delta -= DoTransfer(game, ship1, ship2, tw.ResourceType, delta, usedSinks, trade ? TradeType.Buy : TradeType.None, perspectiveShip);
				}
			}
			else if (delta < 0)
			{
				int toCancel2 = Mathx.Min(Mathx.Max(tw.InProgress, 0), -delta);
				if (toCancel2 > 0)
				{
					delta += CancelTransfers(ship1, ship2, tw.ResourceType, toCancel2);
				}
				if (delta < 0)
				{
					delta += DoTransfer(game, ship2, ship1, tw.ResourceType, -delta, usedSinks, trade ? TradeType.Sell : TradeType.None, perspectiveShip);
				}
			}
			successful &= delta == 0;
		}
		return successful;
	}

	/// <summary>
	/// Cancels multiple resource transfers according to the specified transfer widgets.
	/// </summary>
	public static void CancelMultiResourceTransfer(Ship ship1, Ship ship2, IEnumerable<TransferWidget<ID<ResourceRules>>> transferWidgets)
	{
		if (ship1 == null)
		{
			throw new ArgumentNullException("ship1");
		}
		if (ship2 == null)
		{
			throw new ArgumentNullException("ship2");
		}
		if (transferWidgets == null)
		{
			throw new ArgumentNullException("transferWidgets");
		}
		foreach (TransferWidget<ID<ResourceRules>> tw in transferWidgets)
		{
			if (tw.InProgress > 0)
			{
				CancelTransfers(ship1, ship2, tw.ResourceType, tw.InProgress);
			}
			else if (tw.InProgress < 0)
			{
				CancelTransfers(ship2, ship1, tw.ResourceType, -tw.InProgress);
			}
		}
	}

	/// <summary>
	/// Called every frame to update the state of this window.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs? e)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		GetEligibleSendShips(ships);
		ships.Sort((Ship s1, Ship s2) => string.Compare(s1.Metadata.PlainShipName, s2.Metadata.PlainShipName, StringComparison.CurrentCulture));
		_ship1.Update(ships);
		if (_ship1.SelectedShip == null && ships.Contains(_defaultShip1))
		{
			_ship1.SelectedShip = _defaultShip1;
		}
		_ship1.SelfInputActive = ships.Count > 0;
		Ship ship1 = _ship1.SelectedShip;
		ships.Clear();
		GetEligibleReceiveShips(ships, _ship1.SelectedShip);
		if (ship1 != null)
		{
			ships.Sort((Ship s1, Ship s2) =>
			{
				float num = s1.DetWorldBoundingCircle.DistanceTo(ship1.DetWorldBoundingCircle);
				float value = s2.DetWorldBoundingCircle.DistanceTo(ship1.DetWorldBoundingCircle);
				return num.CompareTo(value);
			});
		}
		else
		{
			ships.Sort((Ship s1, Ship s2) => string.Compare(s1.Metadata.PlainShipName, s2.Metadata.PlainShipName, StringComparison.CurrentCulture));
		}
		_ship2.Update(ships);
		ShipSelector ship2 = _ship2;
		if (ship2.SelectedShip == null)
		{
			Ship ship3 = (ship2.SelectedShip = ((_defaultShip2 != null && ships.Contains(_defaultShip2)) ? _defaultShip2 : ships.FirstOrDefault()));
		}
		_ship2.SelfInputActive = ships.Count > 0;
		Ship ship5 = _ship2.SelectedShip;
		bool shipsValid = ship1 != null && ship5 != null;
		using TempDictionary<ID<ResourceRules>, int> plannedShip1Deliveries = TempDictionary<ID<ResourceRules>, int>.Alloc();
		using TempDictionary<ID<ResourceRules>, int> plannedShip2Deliveries = TempDictionary<ID<ResourceRules>, int>.Alloc();
		foreach (TransferWidget<ID<ResourceRules>> tw in _transferWidgets)
		{
			tw.SelfActive = shipsValid && (ship1.Resources.GetResourceTotal(tw.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) > 0 || ship5.Resources.GetResourceTotal(tw.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) > 0);
			if (tw.SelfActive)
			{
				if (tw.Delta > 0)
				{
					plannedShip2Deliveries.Add(tw.ResourceType, tw.Delta);
				}
				else if (tw.Delta < 0)
				{
					plannedShip1Deliveries.Add(tw.ResourceType, -tw.Delta);
				}
			}
		}
		bool ship1CanSend = ship1 != null && ship1.Commands.CanExecuteCrewCommandsFromLocalPlayer;
		bool ship2CanSend = ship5?.Commands.CanExecuteCrewCommandsFromLocalPlayer ?? false;
		bool hasDelta = false;
		bool hasInProgress = false;
		_crewTransfer.Update(ship1?.Crew.Assigned.Count ?? 0, (ship1 != null && ship1.Commands.CanExecuteCrewCommandsFromLocalPlayer) ? ship1.Crew.Assigned.Count : 0, ship1?.Crew.Assigned.Count ?? 0, (ship1 != null) ? GetCrewCapacityWithCrewLimitWhenReceivingFrom(ship1, ship5) : 0, maxLeftLimited: false, ship5?.Crew.Assigned.Count ?? 0, (ship5 != null && ship5.Commands.CanExecuteCrewCommandsFromLocalPlayer) ? ship5.Crew.Assigned.Count : 0, ship5?.Crew.Assigned.Count ?? 0, (ship5 != null) ? GetCrewCapacityWithCrewLimitWhenReceivingFrom(ship5, ship1) : 0, maxRightLimited: false);
		_crewTransfer.SelfInputActive = ship1 != null && ship5 != null;
		hasDelta |= _crewTransfer.Delta != _crewTransfer.InProgress;
		foreach (TransferWidget<ID<ResourceRules>> tw2 in _transferWidgets)
		{
			if (!tw2.SelfActive)
			{
				continue;
			}
			tw2.SelfInputActive = shipsValid;
			int inProgress = (shipsValid ? ship1.Resources.GetRequestedManualTransferTo(tw2.ResourceType, ship5, MPValueType.Displayed) : 0);
			tw2.Update((ship1?.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: true, MPValueType.Displayed) ?? 0) + inProgress, (ship1CanSend ? ship1.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true, MPValueType.Displayed) : 0) + Mathx.Max(inProgress, 0), (ship1?.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) ?? 0) + inProgress, ship1?.Resources.GetCapacityTotal(tw2.ResourceType, includeImplicit: true, includeUntyped: true, applyResourceLimit: true, plannedShip1Deliveries) ?? 0, ship1?.Metadata.HasResourceLimit(tw2.ResourceType, MPValueType.Displayed) ?? false, (ship5?.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: true, MPValueType.Displayed) ?? 0) - inProgress, (ship2CanSend ? ship5.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true, MPValueType.Displayed) : 0) - Mathx.Min(inProgress, 0), (ship5?.Resources.GetResourceTotal(tw2.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, MPValueType.Displayed) ?? 0) - inProgress, ship5?.Resources.GetCapacityTotal(tw2.ResourceType, includeImplicit: true, includeUntyped: true, applyResourceLimit: true, plannedShip2Deliveries) ?? 0, ship5?.Metadata.HasResourceLimit(tw2.ResourceType, MPValueType.Displayed) ?? false, inProgress);
			hasDelta |= tw2.Delta != tw2.InProgress;
			hasInProgress |= tw2.InProgress != 0;
			if (shipsValid)
			{
				if (_restockShip1)
				{
					RestockResourceToCapacityOf(ship1, tw2, isLeftShip: true);
				}
				else if (_restockShip2)
				{
					RestockResourceToCapacityOf(ship5, tw2, isLeftShip: false);
				}
				else if (_transferExcessShip1)
				{
					TransferExcessResourcesFrom(ship1, tw2, isLeftShip: true);
				}
				else if (_transferExcessShip2)
				{
					TransferExcessResourcesFrom(ship5, tw2, isLeftShip: false);
				}
			}
		}
		_restockShip1 = false;
		_restockShip2 = false;
		_transferExcessShip1 = false;
		_transferExcessShip2 = false;
		_cancelTransferBtn.SelfActive = hasInProgress && !hasDelta;
		_doTransferBtn.SelfActive = !_cancelTransferBtn.SelfActive && (!shipsValid || ship1.DetWorldBoundingCircle.DistanceTo(ship5.DetWorldBoundingCircle) <= GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		_doTransferBtn.SelfInputActive = hasDelta & shipsValid;
		_tooFarLbl.SelfActive = !_doTransferBtn.SelfActive && !_cancelTransferBtn.SelfActive;
		_resetBtn.SelfInputActive = hasDelta;
	}

	/// <summary>
	/// Adds the ships that are eligible to send resources to the specified list.
	/// </summary>
	private void GetEligibleSendShips(ICollection<Ship> ships)
	{
		foreach (Ship ship in Sim.Ships)
		{
			if (IsValidSendShip(ship))
			{
				ships.Add(ship);
			}
		}
	}

	/// <summary>
	/// Adds the ships that are eligible to receive resources to the specified list.
	/// </summary>
	private void GetEligibleReceiveShips(ICollection<Ship> ships, Ship? selected)
	{
		foreach (Ship ship in Sim.Ships)
		{
			if (ship != selected && IsValidReceiveShip(ship, selected))
			{
				ships.Add(ship);
			}
		}
	}

	/// <summary>
	/// Returns whether the ship is valid for sending resources.
	/// </summary>
	private static bool IsValidSendShip(Ship ship)
	{
		if (ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && ship.IsWithinSightOfLocalPlayer)
		{
			if (ship.Crew.Assigned.Count > 0)
			{
				return true;
			}
			ResourceRules[] resources = GameApp.Rules.Resources;
			foreach (ResourceRules rr in resources)
			{
				if (rr.IsStackable && ship.Resources.GetCapacityTotal(rr.ID) > 0)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the ship is valid for receiving resources or crew.
	/// </summary>
	private static bool IsValidReceiveShip(Ship ship, Ship? selected)
	{
		if (selected != null && (ship.DetWorldBoundingCircle.DistanceTo(selected.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance || (!ship.Commands.IsCommandableBy(selected.Metadata.PlayerIndex) && !_IsJunkOrAlly())))
		{
			return false;
		}
		if (!ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && !_IsJunkOrAlly())
		{
			return false;
		}
		if (!ship.IsWithinSightOfLocalPlayer)
		{
			return false;
		}
		if (GetCrewCapacityWithCrewLimitWhenReceivingFrom(ship, selected) > 0)
		{
			return true;
		}
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (rr.IsStackable && ship.Resources.GetCapacityTotal(rr.ID) > 0)
			{
				return true;
			}
		}
		return false;
		bool _IsJunkOrAlly()
		{
			if (!ship.IsJunk || !ship.Crew.Assigned.All((CrewSoul c) => c.PlayerIndex == ship.Game.LocalPlayerIndex))
			{
				return ship.IsAlliesWithLocalPlayer;
			}
			return true;
		}
	}

	/// <summary>
	/// Called when this window is parented.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		ScreenRect = Rect.CenteredOn(Parent.RectProvider.ScreenRect.Size / 2f, Size);
		BoundsProvider = Parent.RectProvider;
	}

	/// <summary>
	/// Called when this window is unparented.
	/// </summary>
	private void OnUnparenting(object? sender, ParentEventArgs e)
	{
		BoundsProvider = null;
		s_openWindows.Remove(Game);
	}

	/// <summary>
	/// Called when the player clicks to initiate the transfer.
	/// </summary>
	private void OnDoTransferClicked(object? sender, EventArgs e)
	{
		if (_ship1.SelectedShip == null || _ship2.SelectedShip == null)
		{
			return;
		}
		bool crewTransferFail = ((_crewTransfer.Delta > 0) ? (!DoCrewTransfer(_ship1.SelectedShip, _ship2.SelectedShip, _crewTransfer.Delta)) : (_crewTransfer.Delta < 0 && !DoCrewTransfer(_ship2.SelectedShip, _ship1.SelectedShip, -_crewTransfer.Delta)));
		bool resourceTransferFail = !DoMultiResourceTransfer(Game, _ship1.SelectedShip, _ship2.SelectedShip, _transferWidgets);
		if (!crewTransferFail && !resourceTransferFail)
		{
			App.Audio.Play(Game.Rules.GameGui.Resources.PutDownResourcesSound, AudioGroups.Interface);
		}
		else
		{
			App.Audio.Play(GameApp.Rules.Game.GameGui.ErrorSound, AudioGroups.Interface);
			if (crewTransferFail & resourceTransferFail)
			{
				OneButtonDialog.Show(Strings.GetText("CrewAndResourceTransfer/CrewFailure") + "\n\n" + Strings.GetText("CrewAndResourceTransfer/ResourceFailure"));
			}
			else if (crewTransferFail)
			{
				OneButtonDialog.Show(Strings.GetText("CrewAndResourceTransfer/CrewFailure"));
			}
			else
			{
				OneButtonDialog.Show(Strings.GetText("CrewAndResourceTransfer/ResourceFailure"));
			}
		}
		OnResetClicked(null, null);
	}

	/// <summary>
	/// Called when the player clicks to cancel the existing transfers.
	/// </summary>
	private void OnCancelTransferClicked(object? sender, EventArgs e)
	{
		if (_ship1.SelectedShip != null && _ship2.SelectedShip != null)
		{
			CancelMultiResourceTransfer(_ship1.SelectedShip, _ship2.SelectedShip, _transferWidgets);
		}
	}

	/// <summary>
	/// Transfers the specified type and amount of resource between the specified ships.
	/// </summary>
	/// <returns>The number of resources actually transferred</returns>
	private static int DoTransfer(GameRoot game, Ship fromShip, Ship toShip, ID<ResourceRules> resourceType, int amount, HashSet<IResourceSink> usedSinks, TradeType tradeType, Ship? perspectiveShip)
	{
		int requestedAmount = amount;
		TempList<(IResourceSink Sink, int AnticipatedCapacity, float Distance)> sinks;
		TempDictionary<IResourceSink, int> scheduled;
		using (TempList<(IResourceSource, int, float)> sources = TempList<(IResourceSource, int, float)>.Alloc())
		{
			fromShip.Resources.SearchAllAvailableResourceSources(toShip, resourceType, MPValueType.Displayed, sources, perspectiveShip);
			sources.Sort(_CompareSources);
			sinks = TempList<(IResourceSink, int, float)>.Alloc();
			try
			{
				toShip.Resources.SearchAllAvailableResourceSinks(fromShip, resourceType, MPValueType.Displayed, sinks, perspectiveShip);
				sinks.Sort(_CompareSinks);
				scheduled = TempDictionary<IResourceSink, int>.Alloc();
				try
				{
					for (int i = 0; i < sources.Count; i++)
					{
						if (amount <= 0)
						{
							break;
						}
						var (source, sourceResources, _) = sources[i];
						while (sourceResources > 0 && amount > 0)
						{
							var (sink, sinkCapacity) = _FindSink(source);
							if (sink == null)
							{
								break;
							}
							int pricePerResource = tradeType switch
							{
								TradeType.Buy => game.Sim.Mode.GetResourceBuyCost(resourceType, source.Ship?.Metadata.PlayerIndex), 
								TradeType.Sell => game.Sim.Mode.GetResourceSellRefund(resourceType, sink.Ship?.Metadata.PlayerIndex), 
								_ => 0, 
							};
							int subAmount = Mathx.Min(amount, Mathx.Min(sourceResources, sinkCapacity));
							CommandID jobID = MPMoveResourcesInput.GetJobOwner(source, sink, game.LocalPlayerIndex).Jobs.AllocLocalJobID();
							game.NetManager.EnqueueInput(new MPMoveResourcesInput(source, sink, subAmount, jobID, sticky: false, tradeType, pricePerResource));
							amount -= subAmount;
							sourceResources -= subAmount;
							scheduled.TryGetValue(sink, out var scheduledAmount);
							scheduled[sink] = scheduledAmount + subAmount;
						}
					}
					foreach (IResourceSink sink2 in scheduled.Keys)
					{
						usedSinks.Add(sink2);
					}
					return requestedAmount - amount;
				}
				finally
				{
					if (scheduled != null)
					{
						((IDisposable)scheduled).Dispose();
					}
				}
			}
			finally
			{
				if (sinks != null)
				{
					((IDisposable)sinks).Dispose();
				}
			}
		}
		static int _CompareSinks((IResourceSink Sink, int AnticipatedCapacity, float Distance) s1, (IResourceSink Sink, int AnticipatedCapacity, float Distance) s2)
		{
			int p1 = s1.Sink.GetSortPriority(externalDelivery: false, MPValueType.Displayed);
			int ret = s2.Sink.GetSortPriority(externalDelivery: false, MPValueType.Displayed).CompareTo(p1);
			if (ret != 0)
			{
				return ret;
			}
			return s1.Distance.CompareTo(s2.Distance);
		}
		static int _CompareSources((IResourceSource Source, int AnticipatedResources, float Distance) s1, (IResourceSource Source, int AnticipatedResources, float Distance) s2)
		{
			int ret = s1.Source.SortPriority.CompareTo(s2.Source.SortPriority);
			if (ret != 0)
			{
				return ret;
			}
			return s1.Distance.CompareTo(s2.Distance);
		}
		(IResourceSink?, int) _FindSink(IResourceSource resourceSource)
		{
			for (int j = 0; j < sinks.Count; j++)
			{
				IResourceSink sink3;
				int capacity;
				(sink3, capacity, _) = sinks[j];
				if (!usedSinks.Contains(sink3))
				{
					scheduled.TryGetValue(sink3, out var scheduledAmount2);
					capacity -= scheduledAmount2;
					if (capacity > 0 && resourceSource.IsSinkReachable(sink3, allowDifferentShips: true, allowAirlockTraversal: true))
					{
						return (sink3, capacity);
					}
				}
			}
			return (null, 0);
		}
	}

	/// <summary>
	/// Transfers the specified amount of crew between the specified ships.
	/// </summary>
	/// <returns>Whether ALL of the crew were able to be transferred.</returns>
	private bool DoCrewTransfer(Ship fromShip, Ship toShip, int amount)
	{
		if (!Airlock.HasOnShip(fromShip) || !Airlock.HasOnShip(toShip))
		{
			return false;
		}
		bool moreThanSelected = amount > (_selectCrewState?.SelectedCrew.Count ?? 0);
		List<CrewSoul> toTransfer = new List<CrewSoul>();
		if (_selectCrewState != null)
		{
			List<CrewSoul> selectedCrew = new List<CrewSoul>(_selectCrewState.SelectedCrew.Where(_CanTransfer));
			selectedCrew.Sort(_CompareCrew);
			while (amount > 0 && selectedCrew.Count > 0)
			{
				CrewSoul c = selectedCrew[0];
				selectedCrew.RemoveAt(0);
				toTransfer.Add(c);
				amount--;
			}
		}
		if ((amount > 0) & moreThanSelected)
		{
			List<CrewSoul> availableCrew = new List<CrewSoul>(fromShip.Crew.Assigned.Where((CrewSoul crewSoul) => (_selectCrewState == null || !_selectCrewState.SelectedCrew.Contains(crewSoul)) && _CanTransfer(crewSoul)));
			availableCrew.Sort(_CompareCrew);
			while (amount > 0 && availableCrew.Count > 0)
			{
				CrewSoul c2 = availableCrew[0];
				availableCrew.RemoveAt(0);
				toTransfer.Add(c2);
				amount--;
			}
		}
		if (toTransfer.Count > 0)
		{
			Game.NetManager.EnqueueInput(new MPSetCrewHomeShipInput(toTransfer, toShip));
		}
		return amount == 0;
		static bool _CanTransfer(CrewSoul crewSoul)
		{
			if (crewSoul.Form is ShipCrew sc)
			{
				return Airlock.HasContiguousWith(sc.CurrentPart, sc.CurrentCell);
			}
			return true;
		}
		static int _CompareCrew(CrewSoul crewSoul, CrewSoul crewSoul2)
		{
			int p1 = crewSoul.Role?.AssignmentPriority ?? int.MinValue;
			int p2 = crewSoul2.Role?.AssignmentPriority ?? int.MinValue;
			int ret = p1.CompareTo(p2);
			if (ret != 0)
			{
				return ret;
			}
			p1 = _GetValidJob(crewSoul)?.GetPriority(crewSoul) ?? int.MinValue;
			p2 = _GetValidJob(crewSoul2)?.GetPriority(crewSoul2) ?? int.MinValue;
			return p1.CompareTo(p2);
		}
		static Job? _GetValidJob(CrewSoul crewSoul)
		{
			Job job = crewSoul.Job;
			if (job != null && job.IsValidFor(crewSoul))
			{
				return job;
			}
			return null;
		}
	}

	/// <summary>
	/// Cancels existing transfers between the specified ships.
	/// </summary>
	/// <returns>The number of resources actually canceled.</returns>
	private static int CancelTransfers(Ship fromShip, Ship toShip, ID<ResourceRules> resourceType, int amount)
	{
		int requestedAmount = amount;
		using (TempList<ResourceTransferJob> jobs = TempList<ResourceTransferJob>.Alloc())
		{
			if (fromShip.Commands.CanExecuteCrewCommandsFromLocalPlayer)
			{
				jobs.AddRange(fromShip.Resources.GetTransferJobs(autoJobs: false).Where(_ValidateJob));
			}
			if (toShip.Commands.CanExecuteCrewCommandsFromLocalPlayer)
			{
				jobs.AddRange(toShip.Resources.GetTransferJobs(autoJobs: false).Where(_ValidateJob));
			}
			jobs.Sort((ResourceTransferJob j1, ResourceTransferJob j2) => j1.ResourcesInHand.CompareTo(j2.ResourcesInHand));
			using TempDictionary<ResourceTransferJob, int> cancelCounts = TempDictionary<ResourceTransferJob, int>.Alloc();
			int i = 0;
			while (amount > 0 && i < jobs.Count)
			{
				ResourceTransferJob job = jobs[i];
				int uncarried = Mathx.Max(job.ResourcesRequested.Displayed - job.ResourcesInHand, 0);
				int toCancel = Mathx.Min(amount, uncarried);
				cancelCounts.AddCount(job, toCancel);
				amount -= toCancel;
				i++;
			}
			int i2 = 0;
			while (amount > 0 && i2 < jobs.Count)
			{
				ResourceTransferJob job2 = jobs[i2];
				int toCancel2 = Mathx.Min(amount, job2.ResourcesInHand);
				cancelCounts.AddCount(job2, toCancel2);
				amount -= toCancel2;
				i2++;
			}
			foreach (var (job3, cancelAmount) in cancelCounts)
			{
				fromShip.Game.NetManager.EnqueueInput(new MPCancelMoveResourcesInput(job3, cancelAmount));
			}
			return requestedAmount - amount;
		}
		bool _ValidateJob(ResourceTransferJob resourceTransferJob2)
		{
			if (resourceTransferJob2.ResourceType == resourceType && resourceTransferJob2.Source?.Ship == fromShip)
			{
				return resourceTransferJob2.Sink.Ship == toShip;
			}
			return false;
		}
	}

	/// <summary>
	/// Called when the player clicks to reset the transfer.
	/// </summary>
	private void OnResetClicked(object? sender, EventArgs? e)
	{
		foreach (TransferWidget<ID<ResourceRules>> tw in _transferWidgets)
		{
			tw.Delta = tw.InProgress;
		}
		_crewTransfer.Delta = 0;
	}

	/// <summary>
	/// Returns the crew capacity of this ship when receiving crew from the specified ship.
	/// </summary>
	private static int GetCrewCapacityWithCrewLimitWhenReceivingFrom(Ship ship, Ship? fromShip)
	{
		int remaining = ship.Crew.RemainingCrewCapacity;
		int fromPlayer = fromShip?.Metadata.PlayerIndex ?? ship.Metadata.PlayerIndex;
		if (fromPlayer == ship.Metadata.PlayerIndex)
		{
			return ship.Crew.Assigned.Count + remaining;
		}
		int maxAdditional = ship.Sim.Mode.GetMaxAdditionalPlayerCrew(ship.Metadata.PlayerIndex);
		return ship.Crew.Assigned.Count + Mathx.Min(remaining, maxAdditional);
	}

	/// <summary>
	/// Called when the player selects crew.
	/// </summary>
	private void OnCrewSelected(object? sender, CrewSoul c)
	{
		if (_ship1.SelectedShip == c.HomeShip)
		{
			_crewTransfer.Delta = _selectCrewState.SelectedCrew.Count;
		}
		else if (_ship2.SelectedShip == c.HomeShip)
		{
			_crewTransfer.Delta = -_selectCrewState.SelectedCrew.Count;
		}
	}

	/// <summary>
	/// Sets the specified TransferWidget to buy up to its capacity.
	/// </summary>
	private static void RestockResourceToCapacityOf(Ship ship, TransferWidget<ID<ResourceRules>> tw, bool isLeftShip)
	{
		int current = ship.Resources.GetResourceTotal(tw.ResourceType);
		int desired = ship.Resources.GetDesired(tw.ResourceType);
		int delta = Mathx.Min(desired - current, isLeftShip ? tw.MaxTransferLeft : tw.MaxTransferRight);
		if (delta > 0)
		{
			tw.Delta = (isLeftShip ? (-delta) : delta);
		}
	}

	/// <summary>
	/// Sets the specified TransferWidget to transfer any excess resources from the specified ship to the other ship.
	/// </summary>
	private static void TransferExcessResourcesFrom(Ship ship, TransferWidget<ID<ResourceRules>> tw, bool isLeftShip)
	{
		int current = ship.Resources.GetResourceTotal(tw.ResourceType);
		int desired = ship.Resources.GetDesired(tw.ResourceType);
		int delta = Mathx.Min(current - desired, isLeftShip ? tw.MaxTransferRight : tw.MaxTransferLeft);
		if (delta > 0)
		{
			tw.Delta = (isLeftShip ? delta : (-delta));
		}
	}

	private void OnTransferWidgetContextMenu(object? sender, ContextMenu menu)
	{
		TransferWidget<ID<ResourceRules>> tw = (TransferWidget<ID<ResourceRules>>)sender;
		menu.AddSeparator();
		MenuItem restockShipLeft = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/RestockResourcesLeft"));
		restockShipLeft.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesTip");
		restockShipLeft.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesDisabledTip");
		restockShipLeft.SelfInputActive = false;
		restockShipLeft.Activated += delegate
		{
			restockShipLeft.SelfInputActive = false;
			if (_ship1.SelectedShip != null)
			{
				int resourceTotal = _ship1.SelectedShip.Resources.GetResourceTotal(tw.ResourceType);
				int desired = _ship1.SelectedShip.Resources.GetDesired(tw.ResourceType);
				restockShipLeft.SelfInputActive = resourceTotal < desired && tw.MaxTransferLeft > 0;
			}
		};
		restockShipLeft.Clicked += delegate
		{
			if (_ship1.SelectedShip != null)
			{
				RestockResourceToCapacityOf(_ship1.SelectedShip, tw, isLeftShip: true);
			}
		};
		MenuItem restockShipRight = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/RestockResourcesRight"));
		restockShipRight.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesTip");
		restockShipRight.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/RestockResourcesDisabledTip");
		restockShipRight.SelfInputActive = false;
		restockShipRight.Activated += delegate
		{
			restockShipRight.SelfInputActive = false;
			if (_ship2.SelectedShip != null)
			{
				int resourceTotal = _ship2.SelectedShip.Resources.GetResourceTotal(tw.ResourceType);
				int desired = _ship2.SelectedShip.Resources.GetDesired(tw.ResourceType);
				restockShipRight.SelfInputActive = resourceTotal < desired && tw.MaxTransferRight > 0;
			}
		};
		restockShipRight.Clicked += delegate
		{
			if (_ship2.SelectedShip != null)
			{
				RestockResourceToCapacityOf(_ship2.SelectedShip, tw, isLeftShip: false);
			}
		};
		menu.AddSeparator();
		MenuItem transferExcessLeft = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/TransferExcessLeft"));
		transferExcessLeft.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessTip");
		transferExcessLeft.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessDisabledTip");
		transferExcessLeft.SelfInputActive = false;
		transferExcessLeft.Activated += delegate
		{
			transferExcessLeft.SelfInputActive = false;
			if (_ship1.SelectedShip != null)
			{
				int resourceTotal = _ship1.SelectedShip.Resources.GetResourceTotal(tw.ResourceType);
				int desired = _ship1.SelectedShip.Resources.GetDesired(tw.ResourceType);
				transferExcessLeft.SelfInputActive = resourceTotal > desired && tw.MaxTransferRight > 0;
			}
		};
		transferExcessLeft.Clicked += delegate
		{
			if (_ship1.SelectedShip != null)
			{
				TransferExcessResourcesFrom(_ship1.SelectedShip, tw, isLeftShip: true);
			}
		};
		MenuItem transferExcessRight = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/TransferExcessRight"));
		transferExcessRight.ToolTips.TextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessTip");
		transferExcessRight.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewAndResourceTransfer/TransferExcessTip");
		transferExcessRight.SelfInputActive = false;
		transferExcessRight.Activated += delegate
		{
			transferExcessRight.SelfInputActive = false;
			if (_ship2.SelectedShip != null)
			{
				int resourceTotal = _ship2.SelectedShip.Resources.GetResourceTotal(tw.ResourceType);
				int desired = _ship2.SelectedShip.Resources.GetDesired(tw.ResourceType);
				transferExcessRight.SelfInputActive = resourceTotal > desired && tw.MaxTransferLeft > 0;
			}
		};
		transferExcessRight.Clicked += delegate
		{
			if (_ship2.SelectedShip != null)
			{
				TransferExcessResourcesFrom(_ship2.SelectedShip, tw, isLeftShip: false);
			}
		};
		if (tw.InProgress == 0)
		{
			return;
		}
		menu.AddSeparator();
		MenuItem cancel = menu.AddItem(Strings.KeyString("CrewAndResourceTransfer/CancelTransfer"));
		cancel.Clicked += delegate
		{
			if (_ship1.SelectedShip != null && _ship2.SelectedShip != null)
			{
				using (TempList<TransferWidget<ID<ResourceRules>>> tempList = TempList<TransferWidget<ID<ResourceRules>>>.Alloc())
				{
					tempList.Add(tw);
					CancelMultiResourceTransfer(_ship1.SelectedShip, _ship2.SelectedShip, tempList);
				}
			}
		};
	}
}

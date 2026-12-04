using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Layout;
using Halfling.Gui.Triggers;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Input;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// The toolbox that allows the player to manage all of the resources on a ship.
/// </summary>
internal class ResourcesToolbox : LayoutBox, IShipToolbox
{
	/// <summary>
	/// A button that displays a resource along with the total amount of that resource stored on the ship. Can be selected.
	/// </summary>
	private class ResourceButton : ImageListItem
	{
		private readonly ResourcesToolbox _toolbox;

		private readonly ResourceRules _rr;

		private readonly WidgetTextRenderer _countText;

		private float _total = float.MinValue;

		private float _capacity = float.MinValue;

		private float _anticipated = float.MinValue;

		private bool _limited;

		/// <summary>
		/// Creates the ResourceButton for the specified type of resource.
		/// </summary>
		public ResourceButton(ResourcesToolbox toolbox, ResourceRules rr)
			: base(rr.Icon, WidgetRules.Instance.ToolButton)
		{
			ResourceButton resourceButton = this;
			_toolbox = toolbox;
			_rr = rr;
			Width = 80f;
			Height = 112f;
			SelfInputActive = rr.IsStackable;
			StateNormalNineSlice.Flags = NineSliceFlags.All;
			StateHighlightedNineSlice.Flags = NineSliceFlags.All;
			StatePressedNineSlice.Flags = NineSliceFlags.All;
			StateDisabledNineSlice.Flags = NineSliceFlags.All;
			SelectedNineSlice.Flags = NineSliceFlags.All;
			ImageRectController.InnerRectMode = InnerRectMode.Top;
			ImageRectController.InnerRectSize = rr.Icon?.Size ?? Vector2.Zero;
			ImageRectController.BorderPadding = new Borders(0f, 20f + rr.IconButtonVerticalOffset, 0f, 0f);
			TextProvider = rr.PluralNameKey ?? rr.NameKey;
			ToolTips.Text = " ";
			ToolTips.InputDisabledText = " ";
			StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			StateNormalTextRenderer.FontSize = 12;
			StateNormalTextRenderer.HAlignment = HAlignment.Center;
			StateNormalTextRenderer.VAlignment = VAlignment.Top;
			StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
			StateNormalTextRenderer.RectProvider = StateNormalNineSlice;
			StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			StateHighlightedTextRenderer.FontSize = 12;
			StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
			StateHighlightedTextRenderer.VAlignment = VAlignment.Top;
			StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
			StateHighlightedTextRenderer.RectProvider = StateHighlightedNineSlice;
			StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			StatePressedTextRenderer.FontSize = 12;
			StatePressedTextRenderer.HAlignment = HAlignment.Center;
			StatePressedTextRenderer.VAlignment = VAlignment.Top;
			StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
			StatePressedTextRenderer.RectProvider = StatePressedNineSlice;
			StateDisabledTextRenderer.CopySettingsFrom(StateNormalTextRenderer);
			StateDisabledTextRenderer.RectProvider = StateDisabledNineSlice;
			SelectedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			SelectedTextRenderer.FontSize = 12;
			SelectedTextRenderer.HAlignment = HAlignment.Center;
			SelectedTextRenderer.VAlignment = VAlignment.Top;
			SelectedTextRenderer.OversizeMode = OversizeMode.Wrap;
			SelectedTextRenderer.RectProvider = SelectedNineSlice;
			SelectionController.EnableDeselect = true;
			SelectionController.DeselectWhenDeactivated = true;
			ToolTips.AboutToBeDisplayed += delegate
			{
				string tooltipValueText = rr.GetTooltipValueText(toolbox.Sim);
				resourceButton.ToolTips.Text = Strings.FormatText("ResourcesBox/SetTypeTipFmt", rr.PluralNameKey ?? rr.NameKey, rr.DescriptionKey, rr.NameKey, tooltipValueText);
				resourceButton.ToolTips.InputDisabledText = Strings.FormatText("ResourcesBox/TypeTipFmt", rr.PluralNameKey ?? rr.NameKey, rr.DescriptionKey, tooltipValueText);
			};
			_countText = new WidgetTextRenderer(StateNormalTextRenderer.RectProvider);
			_countText.CopySettingsFrom(StateNormalTextRenderer);
			_countText.FontSize = 20;
			_countText.VAlignment = VAlignment.Bottom;
			_countText.XmlFormatting = true;
			_countText.Font = WidgetRules.Instance.ShadowFont;
			_countText.Color = WidgetRules.Instance.GoodTextColor;
			_countText.OversizeMode = OversizeMode.Shrink;
			Components.Add(_countText);
			Selected += OnSelected;
			Deselected += OnDeselected;
			MouseEntered += OnMouseEntered;
			MouseLeft += OnMouseLeft;
			ConfigureAltClick(Inputs.General.UIAltClick, cursor: WidgetRules.Instance.RightClickCursor, onAltClicked: OnRightClicked);
		}

		/// <summary>
		/// Updates the information displayed on this ResourceButton.
		/// </summary>
		public void Update()
		{
			if (!Settings.ShowAllResourceTypes && _toolbox._ship.Resources.GetCapacityTotal(_rr.ID, includeImplicit: true, includeUntyped: false) <= 0 && _toolbox._ship.Resources.GetResourceTotal(_rr.ID) <= 0)
			{
				SelfActive = false;
			}
			else if (_toolbox.Game.Gui.GetSelectionState() is SupplyChainState)
			{
				SelfActive = true;
				SelfInputActive = false;
			}
			else if (_toolbox.Game.Mode.IsResourceLocked(_rr))
			{
				SelfActive = true;
				SelfInputActive = false;
			}
			else
			{
				SelfActive = _rr.IsStackable;
				SelfInputActive = SelfActive;
			}
			if (!SelfActive)
			{
				return;
			}
			float total = (float)_toolbox._ship.Resources.GetResourceTotal(_rr.ID) / _rr.QuantityDisplayDivisor;
			float capacity = (float)_toolbox._ship.Resources.GetCapacityTotal(_rr.ID) / _rr.QuantityDisplayDivisor;
			float anticipated = (float)_toolbox._ship.Resources.GetResourceNetAnticipated(_rr.ID, MPValueType.Displayed) / _rr.QuantityDisplayDivisor;
			bool limited = _toolbox._ship.Metadata.HasResourceLimit(_rr.ID, MPValueType.Displayed);
			if (!total.Equals(_total) || !capacity.Equals(_capacity) || !anticipated.Equals(_anticipated) || limited != _limited)
			{
				string antStr = anticipated.ToString(_rr.QuantityDisplayFormat);
				string totalStr = total.ToString(_rr.QuantityDisplayFormat);
				string capStr = "/" + capacity.ToString(_rr.QuantityDisplayFormat);
				if (limited)
				{
					capStr = "<limited_color>" + capStr + "*</limited_color>";
				}
				if (anticipated > 0f)
				{
					_countText.Text = $"{totalStr}\n<gray><s12><regular>+{antStr}</regular> {capStr}</s12></gray>";
				}
				else if (anticipated < 0f)
				{
					_countText.Text = $"{totalStr}\n<gray><s12><bad>{antStr}</bad> {capStr}</s12></gray>";
				}
				else
				{
					_countText.Text = totalStr + "\n<gray><s12>" + capStr + "</s12></gray>";
				}
				_total = total;
				_capacity = capacity;
				_anticipated = anticipated;
				_limited = limited;
			}
		}

		/// <summary>
		/// Called when this resource button has been selected.
		/// </summary>
		private void OnSelected(object? sender, EventArgs e)
		{
			_toolbox.SelectedResourceType = _rr.ID;
		}

		/// <summary>
		/// Called when this resource button has been deselected.
		/// </summary>
		private void OnDeselected(object? sender, EventArgs e)
		{
			if (_toolbox.SelectedResourceType == _rr.ID)
			{
				_toolbox.SelectedResourceType = null;
			}
		}

		/// <summary>
		/// Called when the mouse cursor enters the bounds of this resource button.
		/// </summary>
		private void OnMouseEntered(object? sender, EventArgs e)
		{
			_toolbox.HoveredResourceType = _rr.ID;
		}

		/// <summary>
		/// Called when the mouse cursor leaves the bounds of this resource button.
		/// </summary>
		private void OnMouseLeft(object? sender, EventArgs e)
		{
			if (_toolbox.HoveredResourceType == _rr.ID)
			{
				_toolbox.HoveredResourceType = null;
			}
		}

		/// <summary>
		/// Called when this resource button is right-clicked.
		/// </summary>
		private void OnRightClicked(object? sender, EventArgs e)
		{
			Ship ship = _toolbox._ship;
			if (ship != null)
			{
				int count = ship.Resources.GetResourceTotal(_rr.ID, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true);
				int desired = ship.Resources.GetDesired(_rr.ID);
				ContextMenu menu = new ContextMenu();
				MenuItem ejectSome = menu.AddItem(Strings.KeyString("ResourcesBox/EjectSome"), null, OnEjectSomeClicked);
				ejectSome.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/EjectSomeTip");
				ejectSome.SelfInputActive = count > 0;
				MenuItem ejectAll = menu.AddItem(Strings.KeyString("ResourcesBox/EjectAll"), null, OnEjectAllClicked);
				ejectAll.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/EjectAllTip");
				ejectAll.SelfInputActive = count > 0;
				MenuItem ejectExcess = menu.AddItem(Strings.KeyString("ResourcesBox/EjectExcess"), null, OnEjectExcessClicked);
				ejectExcess.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/EjectExcessTip");
				ejectExcess.SelfInputActive = count > 0 && count > desired;
				MenuItem pinResourceDisplay = menu.AddItem(Strings.KeyString("ResourcesBox/PinResourceDisplay"), null, OnPinResourceDisplay);
				pinResourceDisplay.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/PinResourceDisplayTip");
				pinResourceDisplay.SelfActive = !_toolbox.Game.Gui.PlayerResourcesDisplay.PinedResources.Contains(_rr.ID);
				MenuItem unpinResourceDisplay = menu.AddItem(Strings.KeyString("ResourcesBox/UnpinResourceDisplay"), null, OnUnpinResourceDisplay);
				unpinResourceDisplay.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/UnpinResourceDisplayTip");
				unpinResourceDisplay.SelfActive = _toolbox.Game.Gui.PlayerResourcesDisplay.PinedResources.Contains(_rr.ID);
				menu.ShowNear(Root, ScreenRect, Corner.TopLeft, Corner.BottomLeft);
			}
		}

		/// <summary>
		/// Called when the player clicks to eject a specific number of resources.
		/// </summary>
		private async void OnEjectSomeClicked(object? sender, EventArgs e)
		{
			Ship ship = _toolbox._ship;
			int count;
			if (ship != null)
			{
				count = ship.Resources.GetResourceTotal(_rr.ID, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true);
				int capacity = ship.Resources.GetCapacityTotal(_rr.ID);
				string msg = Strings.FormatText("ResourcesBox/EjectSomeDialogFmt", _rr.TextIconXml, _rr.PluralNameKey ?? _rr.NameKey, count, capacity);
				TwoButtonTextEntryDialog dialog = new TwoButtonTextEntryDialog(msg, "", null, null, _Validate);
				dialog.TextEditField.TextEditController.CharFilter = CharFilters.UnsignedInteger;
				await App.Director.PushState(dialog);
				if (dialog.Text != null && _ValidateAndGet(dialog.Text, out var toEject) && _toolbox._ship?.Sim == _toolbox.Sim)
				{
					count = ship.Resources.GetResourceTotal(_rr.ID, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true);
					toEject = Mathx.Min(toEject, count);
					EjectResources(ship, toEject);
				}
			}
			bool _Validate(string str)
			{
				int amount;
				return _ValidateAndGet(str, out amount);
			}
			bool _ValidateAndGet(string str, out int amount)
			{
				if (int.TryParse(str, out amount) && amount > 0)
				{
					return amount <= count;
				}
				return false;
			}
		}

		/// <summary>
		/// Called when the player clicks to eject all resources.
		/// </summary>
		private void OnEjectAllClicked(object? sender, EventArgs e)
		{
			Ship ship = _toolbox._ship;
			if (ship != null)
			{
				int count = ship.Resources.GetResourceTotal(_rr.ID, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true);
				if (count > 0)
				{
					EjectResources(ship, count);
				}
			}
		}

		/// <summary>
		/// Called when the player clicks to eject any resources in excess of the desired capacity.
		/// </summary>
		private void OnEjectExcessClicked(object? sender, EventArgs e)
		{
			Ship ship = _toolbox._ship;
			if (ship != null)
			{
				int count = ship.Resources.GetResourceTotal(_rr.ID, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true);
				int desired = ship.Resources.GetDesired(_rr.ID);
				if (count > 0 && count > desired)
				{
					EjectResources(ship, count - desired);
				}
			}
		}

		/// <summary>
		/// Pins the quantity and capacity of the ships resources in the top right corner.
		/// </summary>
		private void OnPinResourceDisplay(object? sender, EventArgs e)
		{
			_toolbox.Game.Gui.PlayerResourcesDisplay.PinResource(_rr.ID);
		}

		/// <summary>
		/// Unpins the quantity and capacity of ships resources in the top right corner.
		/// </summary>
		private void OnUnpinResourceDisplay(object? sender, EventArgs e)
		{
			_toolbox.Game.Gui.PlayerResourcesDisplay.UnpinResource(_rr.ID);
		}

		/// <summary>
		/// Ejects the specified number of resources from the ship.
		/// </summary>
		private void EjectResources(Ship ship, int amount)
		{
			if (amount <= 0)
			{
				return;
			}
			using TempList<(IResourceSource, int)> sources = TempList<(IResourceSource, int)>.Alloc();
			ship.Resources.GetAllAvailableResourceSources(_rr.ID, MPValueType.Displayed, sources, includeAnticipatedPickups: true, null, sortBestFirst: true);
			for (int i = 0; i < sources.Count; i++)
			{
				if (amount <= 0)
				{
					break;
				}
				(IResourceSource, int) tuple = sources[i];
				IResourceSource source = tuple.Item1;
				int stored = tuple.Item2;
				int toEject = Mathx.Min(stored, amount);
				if (toEject > 0)
				{
					IntRect? tileRect = source.TileRect;
					Airlock? nearestContiguousWith;
					if (tileRect.HasValue)
					{
						IntRect tileRect2 = tileRect.GetValueOrDefault();
						nearestContiguousWith = Airlock.GetNearestContiguousWith(source.Ship, tileRect2.Location);
					}
					else
					{
						nearestContiguousWith = Airlock.GetNearestContiguousWith(source.Part);
					}
					Airlock a = nearestContiguousWith;
					if (a != null)
					{
						_toolbox.Game.NetManager.EnqueueInput(new MPMoveResourcesInput(source, a, toEject, ship.Jobs.AllocLocalJobID()));
						amount -= toEject;
					}
				}
			}
			if (amount > 0)
			{
				OneButtonDialog.Show(Strings.GetText("ResourcesBox/EjectFailed"));
			}
		}
	}

	/// <summary>
	/// Stores information needed to render the overlays for a specified resource grid.
	/// </summary>
	private readonly struct GridOverlayInfo
	{
		public readonly Rect Rect;

		public readonly bool? IsConsuming;

		public readonly bool? IsSupplying;

		public GridOverlayInfo(ISpatialResourceStorageContainer storageContainer, Dictionary<IResourceConsumerTarget, ResourceConsumer> shipConsumers)
		{
			Rect = storageContainer.UIRect.Value;
			if (storageContainer is IResourceConsumerTarget consumerTarget && shipConsumers.TryGetValue(consumerTarget, out ResourceConsumer consumer))
			{
				IsConsuming = consumer.IsConsumptionEnabled.Displayed;
			}
			else
			{
				IsConsuming = null;
			}
			IsSupplying = ((storageContainer is IManagedResourceComponent managed) ? managed.IsAutomaticSupplyEnabled : ((bool?)null));
		}

		public GridOverlayInfo(Airlock a)
		{
			Rect = a.UITileRect;
			IsConsuming = false;
			IsSupplying = null;
		}
	}

	/// <summary>
	/// Stores information needed to render the overlays for a specific resource tile.
	/// </summary>
	private readonly struct TileOverlayInfo(ISpatialResourceStorage storage, IManagedResourceComponent container)
	{
		public readonly int Count = storage.Resources;

		public readonly int RequestDelta = storage.GetAnticipatedDelta(MPValueType.Displayed);

		public readonly ID<ResourceRules>? ActualType = storage.ResourceType;

		public readonly ID<ResourceRules>? PreferredType = storage.PreferredResourceType;

		public readonly bool PreferredTypeModifiable = container.ResourceFlexibility == ResourceTypeFlexibility.ContainsFlexible;

		public readonly bool AlwaysShowPreferredType = container.AlwaysShowPreferredType;

		public readonly Vector2 Center = storage.UIRect.Value.Center;
	}

	/// <summary>
	/// Renders the number of resources for a given tile.
	/// </summary>
	private class TileCountRenderer : IDisposable
	{
		private readonly TextRenderer _tr;

		private int _count;

		private int _delta;

		/// <summary>
		/// Creates a new TileCountRenderer.
		/// </summary>
		public TileCountRenderer(ResourceGuiRules rules)
		{
			_tr = new TextRenderer("", IntVector2.Zero, PerformanceMode.Dynamic);
			_tr.Font = WidgetRules.Instance.ShadowFont;
			_tr.FontSize = rules.TileCountTextFontSize;
			_tr.Color = rules.TileCountTextColor;
			_tr.HAlignment = rules.TileCountTextHAlignment;
			_tr.VAlignment = rules.TileCountTextVAlignment;
			_tr.XmlFormatting = true;
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this TileCountRenderer.
		/// </summary>
		public void Dispose()
		{
			_tr.Dispose();
		}

		/// <summary>
		/// Draws the specified resource count at the current zero location.
		/// This expects a transform to be already set so that text rendered at the zero location will appear in the correct location.
		/// </summary>
		public void Draw(int count, int delta, Color colorFactor)
		{
			_tr.FontScale = GuiRoot.GlobalUIScale;
			if (count != _count || delta != _delta)
			{
				_count = count;
				_delta = delta;
				if (delta > 0)
				{
					if (count > 0)
					{
						_tr.Text = string.Format(GameApp.Rules.Game.GameGui.Resources.TileCountIncreaseFmt, count, delta);
					}
					else
					{
						_tr.Text = string.Format(GameApp.Rules.Game.GameGui.Resources.TileCountZeroIncreaseFmt, delta);
					}
				}
				else if (delta < 0)
				{
					_tr.Text = string.Format(GameApp.Rules.Game.GameGui.Resources.TileCountDecreaseFmt, count, Mathx.Abs(delta));
				}
				else
				{
					_tr.Text = count.ToString();
				}
			}
			_tr.Draw(colorFactor);
		}
	}

	private readonly List<ResourceButton> _resourceButtons = new List<ResourceButton>();

	private readonly Dictionary<Vector2, TileCountRenderer> _tileCountRenderers = new Dictionary<Vector2, TileCountRenderer>();

	private Ship? _ship;

	private Ship? _overlayShip;

	private readonly ImageButton _undoBtn;

	private readonly ImageButton _redoBtn;

	private readonly ImageListItem _grabToolBtn;

	private readonly ImageListItem _clearToolBtn;

	private readonly ToggledImageButton _supplyToolBtn;

	private readonly LayoutBox _contextBox;

	private readonly MenuItem _cancelTransfersBtn;

	private readonly CenterlineAdjuster _centerlineX;

	private readonly CenterlineAdjuster _centerlineY;

	private readonly CenterlineAdjuster _centerlineNESW;

	private readonly CenterlineAdjuster _centerlineNWSE;

	private ResourceLimitsWindow? _resourceLimitsWindow;

	private readonly Dictionary<ResourceConsumer, ConsumptionToggleButton> _consumptionToggleButtons = new Dictionary<ResourceConsumer, ConsumptionToggleButton>();

	private readonly Dictionary<IToggledResourceSupplier, SupplyToggleButton> _supplyToggleButtons = new Dictionary<IToggledResourceSupplier, SupplyToggleButton>();

	private bool _wasInDirectControlMode;

	private Direction _prevCameraTargetRot;

	private float _prevCameraTargetZoom;

	private bool _firstActiveFrame;

	/// <summary>
	/// Gets the GameRoot that owns this toolbox.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this toolbox.
	/// </summary>
	public ResourceGuiRules Rules => Game.Rules.GameGui.Resources;

	/// <summary>
	/// Gets the primary widget that should be used for determining placement of the tool buttons.
	/// </summary>
	public Widget PrimaryWidget { get; }

	/// <summary>
	/// Gets the type of resource currently selected by the player.
	/// </summary>
	public ID<ResourceRules>? SelectedResourceType { get; private set; }

	/// <summary>
	/// Gets the type of resource currently being hovered over by the player.
	/// </summary>
	public ID<ResourceRules>? HoveredResourceType { get; private set; }

	/// <summary>
	/// Creates the resource toolbox.
	/// </summary>
	public ResourcesToolbox(GameRoot game, GameGui gameGui)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		Game = game;
		AnchorRect = AnchorPresets.Fill;
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Auto;
		SelfActive = false;
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(0f, 50f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		Triggers.Add(new WidgetActivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.OpenResourcesMenuSound, AudioGroups.Interface);
		}));
		Triggers.Add(new WidgetDeactivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.CloseNonCommsMenuSound, AudioGroups.Interface);
		}));
		ToolTipDisplay = gameGui.ToolTipAbove;
		WindowBox windowBox = new WindowBox(WidgetRules.Instance.FixedWindowBox);
		windowBox.TitleTextProvider = Strings.KeyString("ResourcesBox/Title");
		windowBox.TitleLabel.TextRenderer.HAlignment = HAlignment.Left;
		windowBox.TitleLabel.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
		windowBox.Height = 168f;
		windowBox.DockMode = DockMode.Bottom;
		windowBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		windowBox.ResizeController.SelfActive = false;
		windowBox.DragController.SelfActive = false;
		windowBox.TitleBox.DockedChildren.BorderPadding = new Borders(2f, 0f, 2f, 0f);
		windowBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		windowBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		windowBox.HorizontalScrollBar.SelfActive = false;
		windowBox.VerticalScrollBar.SelfActive = false;
		windowBox.RaiseController.SelfActive = false;
		windowBox.AutoClose = false;
		windowBox.CloseButton.Clicked += OnCloseClicked;
		windowBox.CloseButton.Hotkey = Inputs.Resources.OpenClose;
		DockedChildren.Add(windowBox);
		gameGui.IndicatorBlockers.Add(windowBox);
		PrimaryWidget = windowBox;
		_contextBox = new LayoutBox();
		_contextBox.AnchorRect = AnchorPresets.BottomStretch;
		_contextBox.Top = -60f;
		_contextBox.NineSlice.Flags = NineSliceFlags.None;
		_contextBox.InputBlockMode = InputBlockMode.Auto;
		_contextBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterBottom;
		_contextBox.Children.BorderPadding = new Borders(0f, 0f, 0f, 10f);
		_contextBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_contextBox.Children.ClipChildren = false;
		_contextBox.DockedChildren.ClipChildren = false;
		_contextBox.DockedChildren.CullChildren = false;
		AddChild(_contextBox);
		_undoBtn = new ImageButton(WidgetRules.Instance.UndoButton);
		_undoBtn.DockMode = DockMode.Left;
		_undoBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/UndoTip");
		_undoBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("ResourcesBox/NothingToUndo");
		_undoBtn.Clicked += OnUndoClicked;
		_undoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		_undoBtn.InputActivated += delegate
		{
			_undoBtn.ImageSprite.Shader = null;
		};
		_undoBtn.InputDeactivated += delegate
		{
			_undoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		windowBox.TitleBox.DockedChildren.Add(_undoBtn);
		_redoBtn = new ImageButton(WidgetRules.Instance.RedoButton);
		_redoBtn.DockMode = DockMode.Left;
		_redoBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/RedoTip");
		_redoBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("ResourcesBox/NothingToRedo");
		_redoBtn.Clicked += OnRedoClicked;
		_redoBtn.InputActivated += delegate
		{
			_redoBtn.ImageSprite.Shader = null;
		};
		_redoBtn.InputDeactivated += delegate
		{
			_redoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		windowBox.TitleBox.DockedChildren.Add(_redoBtn);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuUp);
		windowBox.TitleBox.DockedChildren.Add(menu);
		MenuItem save = menu.AddItem(Strings.KeyString("Hud/SaveShip"), null, OnSaveClicked);
		save.ToolTips.TextProvider = Strings.KeyString("Hud/SaveShipTip");
		menu.AddSeparator();
		MenuItem transferResources = menu.AddItem(Strings.KeyString("ResourcesBox/TransferCrewOrResources"), null, OnTransferResourcesClicked);
		transferResources.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/TransferCrewOrResourcesTip");
		menu.MenuBox.Activated += delegate
		{
			transferResources.SelfInputActive = CrewAndResourceTransferWindow.HasValidShips(Sim);
		};
		_cancelTransfersBtn = menu.AddItem(Strings.KeyString("ResourcesBox/CancelTransfers"), null, OnCancelTransfersClicked);
		menu.MenuBox.Activated += delegate
		{
			_cancelTransfersBtn.SelfInputActive = GetAllTransferJobs(manualOnly: true).Any();
		};
		MenuItem restockResources = menu.AddItem(Strings.KeyString("ResourcesBox/RestockResources"), null, delegate
		{
			if (_ship != null)
			{
				Game.NetManager.EnqueueInput(new MPRestockResourcesInput(_ship));
			}
		});
		restockResources.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/RestockResourcesTip");
		menu.MenuBox.Activated += delegate
		{
			restockResources.SelfActive = Sim.Mode.AllowFreeBuild;
		};
		menu.AddSeparator();
		MenuItem clearTypesItem = menu.AddItem(Strings.KeyString("ResourcesBox/ClearTileTypes"), null, OnClearTileTypesClicked);
		clearTypesItem.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ClearTileTypesTip");
		MenuItem clearSupplyTargetsItem = menu.AddItem(Strings.KeyString("ResourcesBox/ClearAllSupplyTargets"), null, OnClearSupplyTargetsClicked);
		clearSupplyTargetsItem.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ClearAllSupplyTargetsTip");
		menu.AddItem(Strings.KeyString("ResourcesBox/SetResourceLimits"), null, delegate
		{
			ShowResourceLimitsWindow();
		});
		menu.AddSeparator();
		MenuToggleItem showCounts = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("ResourcesBox/ShowResourceCounts"), Settings.ShowResourceCounts);
		showCounts.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ShowResourceCountsTip");
		showCounts.SelectionChanged += delegate
		{
			Settings.ShowResourceCounts = showCounts.IsSelected;
		};
		MenuToggleItem showTransfers = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("ResourcesBox/ShowResourceTransfers"), Settings.ShowResourceTransfers);
		showTransfers.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ShowResourceTransfersTip");
		showTransfers.SelectionChanged += delegate
		{
			Settings.ShowResourceTransfers = showTransfers.IsSelected;
		};
		MenuToggleItem showAllResources = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("ResourcesBox/ShowAllResources"), Settings.ShowAllResourceTypes);
		showAllResources.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ShowAllResourcesTip");
		showAllResources.SelectionChanged += delegate
		{
			Settings.ShowAllResourceTypes = showAllResources.IsSelected;
		};
		MenuToggleItem showUnselectedResourceAssignment = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("ResourcesBox/ShowUnselectedResourceAssignment"), Settings.ShowUnselectedResourceAssignment);
		showUnselectedResourceAssignment.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ShowUnselectedResourceAssignmentTip");
		showUnselectedResourceAssignment.SelectionChanged += delegate
		{
			Settings.ShowUnselectedResourceAssignment = showUnselectedResourceAssignment.IsSelected;
		};
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		buttonsBox.DockMode = DockMode.Left;
		buttonsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		buttonsBox.NineSlice.Flags = NineSliceFlags.Right;
		buttonsBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopRightHorizontal, wrap: false, 2);
		buttonsBox.Children.BorderPadding = new Borders(10f);
		buttonsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		windowBox.DockedChildren.Add(buttonsBox);
		_clearToolBtn = new ImageListItem(Rules.ClearToolIcon, WidgetRules.Instance.ToolButton);
		_clearToolBtn.Size = new Vector2(50f, 50f);
		_clearToolBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ClearToolTip");
		_clearToolBtn.Hotkey = Inputs.Resources.ClearTool;
		_clearToolBtn.StateNormalNineSlice.Flags = NineSliceFlags.All;
		_clearToolBtn.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
		_clearToolBtn.StatePressedNineSlice.Flags = NineSliceFlags.All;
		_clearToolBtn.StateDisabledNineSlice.Flags = NineSliceFlags.All;
		_clearToolBtn.SelectedNineSlice.Flags = NineSliceFlags.All;
		_clearToolBtn.SelectionController.EnableDeselect = true;
		_clearToolBtn.SelectionController.DeselectWhenDeactivated = true;
		_clearToolBtn.SelfInputActivated += delegate
		{
			_clearToolBtn.ImageSprite.Shader = null;
		};
		_clearToolBtn.SelfInputDeactivated += delegate
		{
			_clearToolBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		buttonsBox.AddChild(_clearToolBtn);
		_clearToolBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		gameGui.SelectionStates.Add(_clearToolBtn, new SetResourceTileTypeState(game, null));
		_grabToolBtn = new ImageListItem(Rules.GrabToolIcon, WidgetRules.Instance.ToolButton);
		_grabToolBtn.Size = new Vector2(50f, 50f);
		_grabToolBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/GrabToolTip");
		_grabToolBtn.Hotkey = Inputs.Resources.GrabTool;
		_grabToolBtn.StateNormalNineSlice.Flags = NineSliceFlags.All;
		_grabToolBtn.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
		_grabToolBtn.StatePressedNineSlice.Flags = NineSliceFlags.All;
		_grabToolBtn.StateDisabledNineSlice.Flags = NineSliceFlags.All;
		_grabToolBtn.SelectedNineSlice.Flags = NineSliceFlags.All;
		_grabToolBtn.SelectionController.EnableDeselect = true;
		_grabToolBtn.SelectionController.DeselectWhenDeactivated = true;
		_grabToolBtn.SelfInputActivated += delegate
		{
			_grabToolBtn.ImageSprite.Shader = null;
		};
		_grabToolBtn.SelfInputDeactivated += delegate
		{
			_grabToolBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		buttonsBox.AddChild(_grabToolBtn);
		_grabToolBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		gameGui.SelectionStates.Add(_grabToolBtn, new MoveResourcesState(game));
		_supplyToolBtn = new ToggledImageButton(Rules.SupplyChainToolOffIcon, WidgetRules.Instance.FlatSwitchButton);
		_supplyToolBtn.Size = new Vector2(50f, 50f);
		_supplyToolBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/SupplyToolTip");
		_supplyToolBtn.Hotkey = Inputs.Resources.SupplyTool;
		_supplyToolBtn.SelectionController.EnableDeselect = true;
		_supplyToolBtn.Selected += delegate
		{
			_supplyToolBtn.ImageSprite.CopySpriteFrom(Rules.SupplyChainToolOnIcon);
		};
		_supplyToolBtn.Deselected += delegate
		{
			_supplyToolBtn.ImageSprite.CopySpriteFrom(Rules.SupplyChainToolOffIcon);
		};
		buttonsBox.AddChild(_supplyToolBtn);
		_supplyToolBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		gameGui.SelectionStates.Add(_supplyToolBtn, new SupplyChainState(game, this));
		AddMirrorModeButton(buttonsBox);
		ScrollBox resourceList = new ScrollBox();
		resourceList.AnchorRect = AnchorPresets.Fill;
		resourceList.NineSlice.Flags = NineSliceFlags.None;
		resourceList.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		resourceList.Children.BorderPadding = new Borders(10f);
		resourceList.Children.WidgetPadding = new Vector2(5f);
		resourceList.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		resourceList.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		resourceList.VerticalScrollBar.IncrementAmount = 117f;
		resourceList.VerticalScrollBar.PageSize = 117f;
		resourceList.ScrollWheelController.IncrementAmount = -117f;
		windowBox.AddChild(resourceList);
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (rr.Icon != null)
			{
				ResourceButton btn = new ResourceButton(this, rr);
				resourceList.AddChild(btn);
				btn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
				gameGui.SelectionStates.Add(btn, new SetResourceTileTypeState(game, rr.ID));
				_resourceButtons.Add(btn);
			}
		}
		_centerlineX = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildX, () => _ship);
		_centerlineX.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineX.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineX);
		_centerlineY = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildY, () => _ship);
		_centerlineY.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineY.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineY);
		_centerlineNESW = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildNESW, () => _ship);
		_centerlineNESW.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNESW.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNESW);
		_centerlineNWSE = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildNWSE, () => _ship);
		_centerlineNWSE.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNWSE.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNWSE);
		showUnselectedResourceAssignment.ComponentToggles[showUnselectedResourceAssignment] = new SelectionStateToggle(_supplyToolBtn.SelectionController, onWhenSelected: true);
		clearTypesItem.ComponentToggles[clearTypesItem] = new SelectionStateToggle(_supplyToolBtn.SelectionController, onWhenSelected: false);
		clearSupplyTargetsItem.ComponentToggles[clearSupplyTargetsItem] = new SelectionStateToggle(_supplyToolBtn.SelectionController, onWhenSelected: true);
		showCounts.ComponentToggles[showCounts] = new SelectionStateToggle(_supplyToolBtn.SelectionController, onWhenSelected: false);
		showTransfers.ComponentToggles[showTransfers] = new SelectionStateToggle(_supplyToolBtn.SelectionController, onWhenSelected: false);
		WidgetRules.AddBlur(windowBox);
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
		RenderingActivated += OnRenderingActivated;
		RenderingDeactivated += OnRenderingDeactivated;
		this.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Adjusts the GUI-relative viewing rect to take this toolbox into consideration.
	/// </summary>
	public void AdjustViewingRect(ref Rect viewRect)
	{
		viewRect.Bottom = PrimaryWidget.ScreenRect.Top;
	}

	/// <summary>
	/// Opens the resource limits window.
	/// </summary>
	public void ShowResourceLimitsWindow()
	{
		if (_resourceLimitsWindow == null)
		{
			_resourceLimitsWindow = new ResourceLimitsWindow(Game);
			Game.Gui.FloatingWindows.AddChild(_resourceLimitsWindow);
		}
		_resourceLimitsWindow.SelfActive = true;
		Game.Gui.FloatingWindows.Children.RaiseToFront(_resourceLimitsWindow);
	}

	/// <summary>
	/// Adds the mirror mode toggle button to the specified box.
	/// </summary>
	private void AddMirrorModeButton(LayoutBox box)
	{
		ToggledImageButton mirrorBtn = new ToggledImageButton(Rules.MirrorOffSprite, WidgetRules.Instance.FlatSwitchButton);
		mirrorBtn.Size = new Vector2(50f, 50f);
		mirrorBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/MirrorToggleTip");
		mirrorBtn.Hotkey = Inputs.Design.ToggleMirrorMode;
		mirrorBtn.SelectionController.EnableSelect = true;
		mirrorBtn.SelectionController.EnableDeselect = true;
		box.AddChild(mirrorBtn);
		mirrorBtn.SelfInputActivated += delegate
		{
			mirrorBtn.ImageSprite.Shader = null;
		};
		mirrorBtn.SelfInputDeactivated += delegate
		{
			mirrorBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		mirrorBtn.Activated += delegate
		{
			mirrorBtn.IsSelected = _ship?.Metadata.BuildMirrorEnabled ?? false;
		};
		mirrorBtn.Selected += delegate
		{
			if (_ship != null)
			{
				_ship.Metadata.BuildMirrorEnabled = true;
			}
			mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOnSprite);
		};
		mirrorBtn.Deselected += delegate
		{
			if (_ship != null)
			{
				_ship.Metadata.BuildMirrorEnabled = false;
			}
			mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOffSprite);
		};
		mirrorBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			ContextMenu contextMenu = new ContextMenu();
			SelectionManager selectionManager = new SelectionManager();
			foreach (MirrorAxis axis in Enum.GetValues(typeof(MirrorAxis)))
			{
				MenuToggleItem menuToggleItem = contextMenu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("MirrorAxis/" + axis));
				menuToggleItem.SelectionController.SelectionManager = selectionManager;
				Ship? ship = _ship;
				menuToggleItem.IsSelected = ship != null && ship.Metadata.BuildMirrorAxis == axis;
				menuToggleItem.Selected += delegate
				{
					if (_ship != null)
					{
						_ship.Metadata.BuildMirrorAxis = axis;
					}
				};
			}
			contextMenu.AddSeparator();
			MenuItem menuItem = contextMenu.AddItem(Strings.KeyString("ResourcesBox/ResetMirrorLines"));
			menuItem.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/ResetMirrorLinesTip");
			menuItem.SelfInputActive = _ship != null && (_ship.Metadata.BuildCenterlineX.HasValue || _ship.Metadata.BuildCenterlineY.HasValue || _ship.Metadata.BuildCenterlineNESW.HasValue || _ship.Metadata.BuildCenterlineNWSE.HasValue);
			menuItem.Clicked += delegate
			{
				if (_ship != null)
				{
					_ship.Metadata.BuildCenterlineX = null;
					_ship.Metadata.BuildCenterlineY = null;
					_ship.Metadata.BuildCenterlineNESW = null;
					_ship.Metadata.BuildCenterlineNWSE = null;
				}
			};
			contextMenu.ShowNear(Root, mirrorBtn.ScreenRect, Corner.TopLeft, Corner.BottomLeft);
		}, WidgetRules.Instance.RightClickCursor);
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (Sim.PlayerInput.GetSingleSelectedShip() != _ship)
		{
			OnCloseClicked(null, null);
			return;
		}
		if (!_ship.Commands.IsCommandableByLocalPlayer || (!_ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && !_ship.IsConstructionLegal))
		{
			OnCloseClicked(null, null);
			return;
		}
		if (Game.Gui.StateSelectionManager.SelectedCount == 0)
		{
			_grabToolBtn.IsSelected = true;
		}
		_undoBtn.SelfActive = true;
		_undoBtn.SelfInputActive = _ship.ResourcesHistory.HasUndo;
		if (_undoBtn.SelfInputActive && Inputs.Design.Undo.WasPressed)
		{
			OnUndoClicked(null, null);
		}
		_redoBtn.SelfActive = true;
		_redoBtn.SelfInputActive = _ship.ResourcesHistory.HasRedo;
		if (_redoBtn.SelfInputActive && Inputs.Design.Redo.WasPressed)
		{
			OnRedoClicked(null, null);
		}
		for (int i = 0; i < _resourceButtons.Count; i++)
		{
			_resourceButtons[i].Update();
		}
		_centerlineX.SelfActive = _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.Vertical) != 0;
		_centerlineY.SelfActive = _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.Horizontal) != 0;
		_centerlineNESW.SelfActive = _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNESW) != 0;
		_centerlineNWSE.SelfActive = _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNWSE) != 0;
		_grabToolBtn.SelfInputActive = !_supplyToolBtn.IsSelected;
		_clearToolBtn.SelfInputActive = !_supplyToolBtn.IsSelected;
		using TempList<Widget> stateBtns = TempList<Widget>.Alloc();
		if (Game.Gui.GetSelectionState() is BaseResourcesState state)
		{
			state.GetContextButtons(stateBtns);
		}
		using List<Widget>.Enumerator enumerator = stateBtns.GetEnumerator();
		Widget nextStateBtn = (enumerator.MoveNext() ? enumerator.Current : null);
		for (int j = 0; j < _contextBox.Children.Count; j++)
		{
			Widget child = _contextBox.Children[j];
			if (child == nextStateBtn)
			{
				nextStateBtn = (enumerator.MoveNext() ? enumerator.Current : null);
				continue;
			}
			Game.Gui.IndicatorBlockers.Remove(child);
			_contextBox.Children.RemoveAt(j);
			j--;
		}
		while (nextStateBtn != null)
		{
			_contextBox.AddChild(nextStateBtn);
			Game.Gui.IndicatorBlockers.Add(nextStateBtn);
			nextStateBtn = (enumerator.MoveNext() ? enumerator.Current : null);
		}
	}

	/// <summary>
	/// Called when the build toolbox is activated.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		_ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (_ship == null)
		{
			SelfActive = false;
			return;
		}
		Game.Gui.ShipGui.OverrideShowShipInteriors = true;
		_wasInDirectControlMode = Game.Gui.ShipGui.ShipsCard.DirectControlEnabled;
		_prevCameraTargetRot = ((Sim.Camera.ViewController.FrameOfRotation != null) ? Direction.Zero : Sim.Camera.ViewController.FRTargetRotation);
		_prevCameraTargetZoom = Sim.Camera.ViewController.FRTargetZoomScale;
		Sim.Camera.ViewController.FRTargetZoomScale = Sim.Camera.ViewController.FRZoomScale;
		Root.AddOneTimePreDrawCallback(delegate
		{
			if (_ship != null)
			{
				float num = _ship.GetWorldBoundingRadius(1f) * 2f;
				if (Sim.Camera.ViewController.ZoomInToFit(new Vector2(num, num)) || !_ship.WorldBoundingCircle.Contains(Sim.Camera.WorldLocation))
				{
					Sim.Camera.ViewController.FocusOn(_ship, append: false, playSound: false, cancelOnArrival: true);
				}
				Sim.Camera.ViewController.SetFrameOfReference(new UnbreakableFrameOfReference(_ship));
				Sim.Camera.ViewController.SetFrameOfRotation(Settings.ResourcesAutoRotate ? new UnbreakableFrameOfRotation(_ship) : null, keepWorldRotation: true, Settings.ResourcesAutoRotate);
				if (Settings.ResourcesAutoRotate)
				{
					Sim.Camera.ViewController.FRTargetRotation = _ship.FlightDirection + Angle.Ninety;
				}
			}
		}, int.MaxValue);
		Sim.Overlays.ShowShipGrid = true;
		Sim.Overlays.DimBackground = true;
		_supplyToolBtn.IsSelected = CrewToolbox.WasInTargetMode;
	}

	/// <summary>
	/// Called when the build toolbox is deactivated.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		CrewToolbox.WasInTargetMode = _supplyToolBtn.IsSelected;
		_supplyToolBtn.IsSelected = false;
		Game.Gui.ShipGui.OverrideShowShipInteriors = null;
		Game.Gui.ShipGui.ShipsCard.DirectControlEnabled = _wasInDirectControlMode;
		Sim.Camera.ViewController.SetFrameOfReference(Sim.Camera.ViewController.IsFocusedOn(_ship, only: true) ? _ship : null);
		Sim.Camera.ViewController.SetFrameOfRotation(null);
		if (Settings.ResourcesAutoRotate)
		{
			Sim.Camera.ViewController.FRTargetRotation = _prevCameraTargetRot;
		}
		if (Settings.RestoreZoomOnToolboxExit)
		{
			Sim.Camera.ViewController.FRTargetZoomScale = _prevCameraTargetZoom;
			Sim.Camera.ViewController.TempSuppressZoomAtCursor = true;
		}
		_centerlineX.SelfActive = false;
		_centerlineY.SelfActive = false;
		_centerlineNESW.SelfActive = false;
		_centerlineNWSE.SelfActive = false;
		Sim.Overlays.ShowShipGrid = false;
		Sim.Overlays.DimBackground = false;
		if (_resourceLimitsWindow != null)
		{
			_resourceLimitsWindow.SelfActive = false;
		}
		_ship = null;
	}

	/// <summary>
	/// Called when this toolbox starts rendering itself.
	/// </summary>
	private void OnRenderingActivated(object? sender, EventArgs e)
	{
		Sim.Overlays.DrawingCustomOverlays += OnDrawOverlays;
		_firstActiveFrame = true;
	}

	/// <summary>
	/// Called when this toolbox stops rendering itself.
	/// </summary>
	private void OnRenderingDeactivated(object? sender, EventArgs e)
	{
		Sim.Overlays.DrawingCustomOverlays -= OnDrawOverlays;
		ClearOverlayCaches();
	}

	/// <summary>
	/// Clears the cached overlay objects.
	/// </summary>
	private void ClearOverlayCaches()
	{
		foreach (TileCountRenderer tcr in _tileCountRenderers.Values)
		{
			tcr.Dispose();
		}
		_tileCountRenderers.Clear();
		foreach (ConsumptionToggleButton btn in _consumptionToggleButtons.Values)
		{
			Game.Gui.RootWidget.Children.Remove(btn);
		}
		_consumptionToggleButtons.Clear();
		foreach (SupplyToggleButton btn2 in _supplyToggleButtons.Values)
		{
			Game.Gui.RootWidget.Children.Remove(btn2);
		}
		_supplyToggleButtons.Clear();
	}

	/// <summary>
	/// Called to render any custom ship overlays.
	/// </summary>
	private void OnDrawOverlays(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			_overlayShip = _ship;
		}
		if (_overlayShip == null || _overlayShip.Sim != Sim)
		{
			return;
		}
		RotRect shipViewRect = _overlayShip.TransformShapeFromWorld(Sim.WorldViewRect);
		if (Game.Gui.GetSelectionState() is SupplyChainState)
		{
			ClearOverlayCaches();
			using TempList<TileOverlayInfo> flexTiles = TempList<TileOverlayInfo>.Alloc();
			foreach (IManagedResourceComponent managedComponent in _overlayShip.ResourceStorages.ManualResourceSuppliers)
			{
				if (managedComponent.ResourceFlexibility == ResourceTypeFlexibility.None || !shipViewRect.IntersectsWith((Rect)managedComponent.Part.Rect))
				{
					continue;
				}
				ISpatialResourceStorage spatialStorage2;
				if (managedComponent.IsComposite(out ICompositeResourceStorageContainer composite))
				{
					foreach (ISimpleResourceStorage subStorage in composite.SubStorages)
					{
						if (subStorage is ISpatialResourceStorage spatialStorage)
						{
							flexTiles.Add(new TileOverlayInfo(spatialStorage, managedComponent));
						}
					}
				}
				else if (managedComponent.IsSpatialStorage(out spatialStorage2))
				{
					flexTiles.Add(new TileOverlayInfo(spatialStorage2, managedComponent));
				}
			}
			using (App.Graphics.PushTransformMultiply(_overlayShip.WorldTransform))
			{
				DrawTileTypeOverlays(flexTiles);
				return;
			}
		}
		if (_firstActiveFrame)
		{
			_firstActiveFrame = false;
			return;
		}
		using TempDictionary<IResourceConsumerTarget, ResourceConsumer> consumers = TempDictionary<IResourceConsumerTarget, ResourceConsumer>.Alloc();
		using TempList<IToggledResourceSupplier> suppliers = TempList<IToggledResourceSupplier>.Alloc();
		using TempList<GridOverlayInfo> grids = TempList<GridOverlayInfo>.Alloc();
		using TempList<TileOverlayInfo> tiles = TempList<TileOverlayInfo>.Alloc();
		foreach (ResourceConsumer rc in ResourceConsumer.GetAllOnShip(_overlayShip))
		{
			if (rc.Rules.HasConsumptionToggle && shipViewRect.IntersectsWith((Rect)rc.Part.Rect))
			{
				consumers.Add(rc.Storage, rc);
			}
		}
		bool isSetResourceState = Game.Gui.GetSelectionState() is SetResourceTileTypeState;
		foreach (IManagedResourceComponent resourceComponent in _overlayShip.ResourceStorages.RegisteredComponents)
		{
			if (!shipViewRect.IntersectsWith((Rect)resourceComponent.Part.Rect))
			{
				continue;
			}
			if (resourceComponent is IToggledResourceSupplier { IsToggleable: not false } toggleableSupplier)
			{
				suppliers.Add(toggleableSupplier);
			}
			if (!(resourceComponent is ISpatialResourceStorageContainer { UIRect: not null } storageContainer))
			{
				continue;
			}
			if (resourceComponent.ResourceFlexibility != ResourceTypeFlexibility.None || !isSetResourceState)
			{
				grids.Add(new GridOverlayInfo(storageContainer, consumers));
			}
			if (resourceComponent is ICompositeResourceStorageContainer composite2)
			{
				foreach (ISimpleResourceStorage subStorage2 in composite2.SubStorages)
				{
					tiles.Add(new TileOverlayInfo((ISpatialResourceStorage)subStorage2, resourceComponent));
				}
			}
			else
			{
				tiles.Add(new TileOverlayInfo((ISpatialResourceStorage)resourceComponent, resourceComponent));
			}
		}
		BaseResourcesState obj = Game.Gui.GetSelectionState() as BaseResourcesState;
		if (obj != null && obj.ShowAirlockTiles)
		{
			foreach (Airlock a in Airlock.GetAllOnShip(_overlayShip))
			{
				if (shipViewRect.IntersectsWith((Rect)a.Part.Rect))
				{
					grids.Add(new GridOverlayInfo(a));
				}
			}
		}
		using (App.Graphics.PushTransformMultiply(_overlayShip.WorldTransform))
		{
			DrawStorageHighlightOverlays(grids);
			DrawStorageBoxes(grids);
			DrawTileTypeOverlays(tiles);
			if (Settings.ShowResourceTransfers)
			{
				DrawScheduledTransfers();
			}
			if (Settings.ShowResourceCounts)
			{
				DrawTileCountOverlays(tiles);
			}
		}
		UpdateConsumptionToggleButtons(consumers);
		UpdateSupplyToggleButtons(suppliers);
	}

	/// <summary>
	/// Draws an overlay that dims all of the ship except for storages.
	/// </summary>
	private void DrawStorageHighlightOverlays(List<GridOverlayInfo> grids)
	{
		App.Graphics.Clear(null, null, 0);
		StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
		ChannelMask oldMask = App.Graphics.ChannelWriteMask;
		App.Graphics.SetToMaterial(null);
		App.Graphics.StencilBufferMode = new StencilBufferMode(0, 1, 1, StencilComparison.AlwaysPass, StencilModification.ReplaceWithReference);
		App.Graphics.ChannelWriteMask = ChannelMask.None;
		foreach (GridOverlayInfo grid in grids)
		{
			App.Graphics.Draw<Quad>(new Quad(grid.Rect));
		}
		using (App.Graphics.PushTransform(Sim.Viewport.WorldToViewportTransform))
		{
			Circle search = _overlayShip.WorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
			using TempList<Nugget> nuggets = TempList<Nugget>.Alloc();
			Sim.Nuggets.FindIntersectingWith(search, nuggets);
			foreach (Nugget n in nuggets)
			{
				Rules.NuggetHighlightCircle.Draw(App.Graphics, n.WorldLocation, Color.White);
			}
		}
		App.Graphics.SetToMaterial(null);
		App.Graphics.StencilBufferMode = new StencilBufferMode(1, 0, 1, StencilComparison.NotEqual, StencilModification.None);
		App.Graphics.ChannelWriteMask = oldMask;
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
		{
			Color c = Rules.StorageHighlightDimColor * RenderSettings.ColorScale;
			App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f), c));
		}
		App.Graphics.StencilBufferMode = oldStencil;
	}

	/// <summary>
	/// Draws the boxes around all of the ship storages.
	/// </summary>
	private void DrawStorageBoxes(List<GridOverlayInfo> grids)
	{
		TempFastRand rand = TempFastRand.Alloc(0uL);
		foreach (GridOverlayInfo grid in grids)
		{
			rand.Reseed((ulong)(((long)grid.Rect.Location.GetHashCode() << 32) | (uint)grid.Rect.Size.GetHashCode()));
			float t = Mathx.Wave(App.Clock.Time + rand.Time(0f, Rules.StorageHighlightColorLerpInterval), Rules.StorageHighlightColorLerpInterval);
			Color c = RenderSettings.ColorScale * Color.Lerp(in Rules.StorageHighlightColorLerpRange.Min, in Rules.StorageHighlightColorLerpRange.Max, t);
			bool? isConsuming = grid.IsConsuming;
			NineSlice ns;
			if (isConsuming.HasValue)
			{
				ns = ((isConsuming == true) ? Rules.StorageHighlightConsumptionOnNineSlice : Rules.StorageHighlightConsumptionOffNineSlice);
			}
			else
			{
				isConsuming = grid.IsSupplying;
				if (isConsuming.HasValue)
				{
					ns = ((isConsuming == true) ? Rules.StorageHighlightSupplyOnNineSlice : Rules.StorageHighlightSupplyOffNineSlice);
				}
				else
				{
					ns = Rules.StorageHighlightNineSlice;
				}
			}
			ns.Draw(grid.Rect, Direction.Zero, c);
		}
	}

	/// <summary>
	/// Draws the tile type icons for all the storage grid tiles.
	/// </summary>
	private void DrawTileTypeOverlays(TempList<TileOverlayInfo> tiles)
	{
		using TempDictionary<ID<ResourceRules>, TempList<TileOverlayInfo>> tilesByType = TempDictionary<ID<ResourceRules>, TempList<TileOverlayInfo>>.Alloc();
		for (int i = 0; i < tiles.Count; i++)
		{
			TileOverlayInfo tile = tiles[i];
			ID<ResourceRules>? preferredType = tile.PreferredType;
			if (preferredType.HasValue)
			{
				ID<ResourceRules> type = preferredType.GetValueOrDefault();
				if (!tilesByType.TryGetValue(type, out var list))
				{
					tilesByType.Add(type, list = TempList<TileOverlayInfo>.Alloc());
				}
				list.Add(tile);
			}
		}
		ID<ResourceRules>? selectedType = HoveredResourceType ?? SelectedResourceType;
		bool eraseMode = (bool)Inputs.Resources.ClearToolMode || (Game.Gui.GetSelectionState() is SetResourceTileTypeState setResourceTileTypeState && !setResourceTileTypeState.ResourceType.HasValue);
		foreach (KeyValuePair<ID<ResourceRules>, TempList<TileOverlayInfo>> item in tilesByType)
		{
			item.Deconstruct(out var key, out var value);
			ID<ResourceRules> preferredType2 = key;
			TempList<TileOverlayInfo> list2 = value;
			ResourceRules rr = preferredType2.GetResourceRules();
			if (rr.Overlay == null)
			{
				continue;
			}
			App.Graphics.SetToMaterial(rr.Overlay);
			GraphicsManager graphics = App.Graphics;
			graphics.Color *= RenderSettings.ColorScale;
			for (int j = 0; j < list2.Count; j++)
			{
				TileOverlayInfo tile2 = list2[j];
				bool eraseable = eraseMode && tile2.PreferredTypeModifiable;
				if (!tile2.AlwaysShowPreferredType && selectedType != preferredType2 && tile2.Count > 0)
				{
					ID<ResourceRules>? preferredType = tile2.ActualType;
					key = preferredType2;
					if (preferredType.HasValue && preferredType.GetValueOrDefault() == key && !eraseable)
					{
						continue;
					}
				}
				RotRect rect = RotRect.CenteredOn(in tile2.Center, rr.Overlay.Size, Sim.Camera.WorldRotation - (float)_overlayShip.Rotation);
				Quad quad = new Quad(rect, rr.Overlay);
				if (tile2.Count > 0)
				{
					key = preferredType2;
					ID<ResourceRules>? preferredType = tile2.ActualType;
					if (key != preferredType)
					{
						quad.MultiplyColor(Rules.TileTypeOverlayIncorrectColor);
					}
					else
					{
						preferredType = selectedType;
						key = preferredType2;
						if ((preferredType == key) | eraseable)
						{
							quad.MultiplyColor(Rules.TileTypeOverlaySelectedPresentColor);
						}
						else if (tile2.AlwaysShowPreferredType)
						{
							quad.MultiplyColor(Rules.TileTypeOverlayUnselectedEmptyColor);
						}
					}
				}
				else
				{
					ID<ResourceRules>? preferredType = selectedType;
					key = preferredType2;
					if ((preferredType == key) | eraseable)
					{
						quad.MultiplyColor(Rules.TileTypeOverlaySelectedEmptyColor);
					}
					else
					{
						quad.MultiplyColor(Rules.TileTypeOverlayUnselectedEmptyColor);
					}
				}
				App.Graphics.Draw(in quad);
			}
		}
	}

	/// <summary>
	/// Draws lines indicating resource transfers that have been scheduled.
	/// </summary>
	private void DrawScheduledTransfers()
	{
		ID<ResourceRules>? selectedType = HoveredResourceType ?? SelectedResourceType;
		bool hadManualJobs = false;
		foreach (ResourceTransferJob job in GetAllTransferJobs())
		{
			if (job.Sim == null || job.Ship == null || job.Sink.Ship == null)
			{
				continue;
			}
			_ShowInterior(job.Sink.Ship);
			bool selected = selectedType == (ID<ResourceRules>?)job.ResourceType;
			bool isManual = job.IsManual && job.ResourcesRequested.Displayed > job.ResourcesInHand;
			hadManualJobs |= job.IsManual;
			if (((job.AnticipatedPickUp > 0) | isManual) && job.Source?.Sim == Sim)
			{
				Color color;
				if (selected)
				{
					color = ((job.Source is Nugget) ? Rules.ResourceTransferLineSelectedCrewColor : Rules.ResourceTransferLineSelectedSourceColor);
				}
				else
				{
					color = ((job.Source is Nugget) ? Rules.ResourceTransferLineUnselectedCrewColor : Rules.ResourceTransferLineUnselectedSourceColor);
				}
				_DrawLine(job.Source.GetVisualLocationOnShip(_overlayShip), job.Sink.GetVisualLocationOnShip(_overlayShip, job.Source), color);
				_ShowInterior(job.Source?.Ship);
			}
			if (job.ResourcesInHand <= 0)
			{
				continue;
			}
			Color color2 = (selected ? Rules.ResourceTransferLineSelectedCrewColor : Rules.ResourceTransferLineUnselectedCrewColor);
			foreach (CrewSoul c in job.AssignedCrew)
			{
				if (c.CarriedResource.QuantityOfType(job.ResourceType) > 0)
				{
					_DrawLine(c.Form.GetVisualLocationOnShip(_overlayShip), job.Sink.GetVisualLocationOnShip(_overlayShip, c), color2);
					_ShowInterior(c.CurrentShip);
				}
			}
		}
		_cancelTransfersBtn.SelfInputActive = hadManualJobs;
		void _DrawLine(Vector2 sourceLoc, Vector2 sinkLoc, Color c2)
		{
			Rules.ResourceTransferLine.Draw(sinkLoc, sourceLoc, c2 * RenderSettings.ColorScale);
		}
		void _ShowInterior(Ship? ship)
		{
			if (ship != null && ship.Metadata.PlayerIndex == _overlayShip.Metadata.PlayerIndex)
			{
				Sim.Rendering.ForceShowRoofs[ship] = false;
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all resource transfer jobs that are relevant for the selected ship.
	/// </summary>
	private IEnumerable<ResourceTransferJob> GetAllTransferJobs(bool manualOnly = false)
	{
		foreach (ResourceTransferJob job in ResourceTransferJob.GetTransferJobsFor(_overlayShip, MPValueType.Displayed))
		{
			if ((!manualOnly || job.IsManual) && job.ResourceTypeRules.IsStackable && (job.Sink.Ship == _overlayShip || job.Source?.Ship == _overlayShip))
			{
				yield return job;
			}
		}
	}

	/// <summary>
	/// Draws the number of resources in each tile that has resources.
	/// </summary>
	private void DrawTileCountOverlays(TempList<TileOverlayInfo> tiles)
	{
		float alpha = Mathx.InverseLerp(4f, 1f, Sim.Camera.WorldUniformScale);
		if (alpha <= 0f)
		{
			return;
		}
		Color color = RenderSettings.ColorScale;
		color.A *= alpha;
		Matrix scale = Matrix.Scaling(1f / Sim.Camera.WorldScale);
		using TempHashSet<Vector2> unusedRenderers = TempHashSet<Vector2>.Alloc(_tileCountRenderers.Keys);
		using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(App.Graphics)))
		{
			for (int i = 0; i < tiles.Count; i++)
			{
				TileOverlayInfo tile = tiles[i];
				if (tile.Count > 0 || tile.RequestDelta != 0)
				{
					if (!_tileCountRenderers.TryGetValue(tile.Center, out TileCountRenderer tcr))
					{
						_tileCountRenderers.Add(tile.Center, tcr = new TileCountRenderer(Rules));
					}
					unusedRenderers.Remove(tile.Center);
					Vector2 worldLoc = _overlayShip.TransformPointToWorld(tile.Center);
					worldLoc += Rules.TileCountTextOffset.RotateAroundOrigin(Sim.Camera.WorldRotation);
					Vector2 screenLoc = Sim.Viewport.TransformScreenPointFromWorld(worldLoc);
					using (App.Graphics.PushTransformMultiply(Matrix.Translation(in screenLoc) * scale))
					{
						tcr.Draw(tile.Count, tile.RequestDelta, color);
					}
				}
			}
		}
		foreach (Vector2 shipCell in unusedRenderers)
		{
			_tileCountRenderers[shipCell].Dispose();
			_tileCountRenderers.Remove(shipCell);
		}
	}

	/// <summary>
	/// Updates all of the existing consumption toggle buttons.
	/// </summary>
	private void UpdateConsumptionToggleButtons(Dictionary<IResourceConsumerTarget, ResourceConsumer> consumers)
	{
		using TempHashSet<ResourceConsumer> unusedButtons = TempHashSet<ResourceConsumer>.Alloc(_consumptionToggleButtons.Keys);
		foreach (ResourceConsumer consumer in consumers.Values)
		{
			if (!_consumptionToggleButtons.TryGetValue(consumer, out ConsumptionToggleButton btn))
			{
				btn = new ConsumptionToggleButton(consumer);
				Game.Gui.RootWidget.Children.Insert(0, btn);
				_consumptionToggleButtons.Add(consumer, btn);
			}
			Rect uiGridRect = ((ISpatialResourceStorageContainer)consumer.Storage).UIRect.Value;
			btn.Update(RenderSettings.ColorScale, uiGridRect);
			unusedButtons.Remove(consumer);
		}
		foreach (ResourceConsumer consumer2 in unusedButtons)
		{
			ConsumptionToggleButton btn2 = _consumptionToggleButtons[consumer2];
			Game.Gui.RootWidget.Children.Remove(btn2);
			_consumptionToggleButtons.Remove(consumer2);
		}
	}

	/// <summary>
	/// Updates all of the existing supply toggle buttons.
	/// </summary>
	private void UpdateSupplyToggleButtons(List<IToggledResourceSupplier> suppliers)
	{
		using TempHashSet<IToggledResourceSupplier> unusedButtons = TempHashSet<IToggledResourceSupplier>.Alloc(_supplyToggleButtons.Keys);
		foreach (IToggledResourceSupplier storage in suppliers)
		{
			if (!_supplyToggleButtons.TryGetValue(storage, out SupplyToggleButton btn))
			{
				btn = new SupplyToggleButton(storage);
				Game.Gui.RootWidget.Children.Insert(0, btn);
				_supplyToggleButtons.Add(storage, btn);
			}
			Rect uiGridRect = storage.UIRect.Value;
			btn.Update(RenderSettings.ColorScale, uiGridRect);
			unusedButtons.Remove(storage);
		}
		foreach (IToggledResourceSupplier storage2 in unusedButtons)
		{
			SupplyToggleButton btn2 = _supplyToggleButtons[storage2];
			Game.Gui.RootWidget.Children.Remove(btn2);
			_supplyToggleButtons.Remove(storage2);
		}
	}

	/// <summary>
	/// Called when the window box's close button is clicked.
	/// </summary>
	private void OnCloseClicked(object? sender, EventArgs? e)
	{
		SelfActive = false;
	}

	/// <summary>
	/// Called when the player has clicked to perform an undo.
	/// </summary>
	private void OnUndoClicked(object? sender, EventArgs? e)
	{
		if (_ship != null && _ship.ResourcesHistory.HasUndo && _ship.ResourcesHistory.LatestUndo.CanApply())
		{
			DoHistoryStep(_ship.ResourcesHistory.LatestUndo, _ship.ResourcesHistory.PerformUndo);
		}
	}

	/// <summary>
	/// Called when the player has clicked to perform a redo.
	/// </summary>
	private void OnRedoClicked(object? sender, EventArgs? e)
	{
		if (_ship != null && _ship.ResourcesHistory.HasRedo && _ship.ResourcesHistory.LatestRedo.CanApply())
		{
			DoHistoryStep(_ship.ResourcesHistory.LatestRedo, _ship.ResourcesHistory.PerformRedo);
		}
	}

	/// <summary>
	/// Performs a single history undo or redo step.
	/// </summary>
	private void DoHistoryStep(ResourcesUpdateInfo rui, Action performStep)
	{
		using (rui.Retain())
		{
			performStep();
			if (rui.IsAdditive)
			{
				if (rui.SupplierTargetAdds.Count > 0 || rui.SupplyToggleChanges.Count > 0)
				{
					App.Audio.Play(Rules.AddSupplyTargetSound, AudioGroups.Interface);
				}
				else
				{
					App.Audio.Play(Rules.SetResourceTypeSound, AudioGroups.Interface);
				}
			}
			else if (rui.SupplierTargetRemoves.Count > 0)
			{
				App.Audio.Play(Rules.RemoveSupplyTargetSound, AudioGroups.Interface);
			}
			else
			{
				App.Audio.Play(Rules.ClearResourceTypeSound, AudioGroups.Interface);
			}
			_supplyToolBtn.IsSelected = rui.SupplierTargetAdds.Count > 0 || rui.SupplierTargetRemoves.Count > 0;
		}
	}

	/// <summary>
	/// Called when the player clicks to save the ship design.
	/// </summary>
	private void OnSaveClicked(object? sender, EventArgs e)
	{
		_ship?.ShowSaveDialog(renameShip: true);
	}

	/// <summary>
	/// Called when the player clicks to clear all tile type designations.
	/// </summary>
	private void OnClearTileTypesClicked(object? sender, EventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(_ship);
		rui.SetAllTileTypes(null);
		_ship.ResourcesHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
		App.Audio.Play(Rules.ClearResourceTypeSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player clicks to clear all supply targets on the ship.
	/// </summary>
	private void OnClearSupplyTargetsClicked(object? sender, EventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(_ship);
		foreach (var (source, target) in _ship.Metadata.ResourceSupplierTargets)
		{
			rui.SupplierTargetRemoves.Add(new SupplierTargetChange(new PartInfo(source, _ship.Rules), new PartInfo(target, _ship.Rules)));
		}
		_ship.ResourcesHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
		App.Audio.Play(Rules.RemoveSupplyTargetSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player clicks to transfer resources between ships.
	/// </summary>
	private void OnTransferResourcesClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			CrewAndResourceTransferWindow.OpenWindow(Game, _ship);
		}
	}

	/// <summary>
	/// Called when the player clicks to cancel all pending resource transfers.
	/// </summary>
	private void OnCancelTransfersClicked(object? sender, EventArgs e)
	{
		foreach (ResourceTransferJob job in GetAllTransferJobs(manualOnly: true))
		{
			Game.NetManager.EnqueueInput(new MPCancelMoveResourcesInput(job));
		}
	}
}

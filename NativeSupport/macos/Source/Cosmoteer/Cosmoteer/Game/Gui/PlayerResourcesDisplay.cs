using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Displays relevant resource quantities to the player.
/// </summary>
internal class PlayerResourcesDisplay : LayoutBox
{
	/// <summary>
	/// Contains cached values for a specific type of resource.
	/// </summary>
	private class CachedValues
	{
		public ID<ResourceRules> ResourceType;

		public int Quantity = int.MinValue;

		public int Capacity = int.MinValue;

		public bool? CapacityLimited;

		public int Delta = int.MinValue;
	}

	private const float ALPHA_SPEED = 4f;

	private readonly LayoutBox<Label, Widget> _icons;

	private readonly LayoutBox<Label, Widget> _quantities;

	private readonly LayoutBox<Label, Widget> _deltas;

	private readonly LayoutBox<Label, Widget> _capacities;

	private readonly List<CachedValues> _cached = new List<CachedValues>();

	private readonly Dictionary<ID<ResourceRules>, (int OverrideQuantity, int OverrideCapacity, bool OverrideCapacityLimited, int OverrideDelta)?> _resourcesToShow = new Dictionary<ID<ResourceRules>, (int, int, bool, int)?>();

	private ResourceDisplayMode? _overrideResourceDisplayMode;

	private readonly ShipCost _additionalAnticipatedCosts = ShipCost.Alloc();

	private readonly Dictionary<ID<ResourceRules>, (Time FlashTime, int FlashCount, Time FlashInterval)> _flashes = new Dictionary<ID<ResourceRules>, (Time, int, Time)>();

	/// <summary>
	/// Gets the GameRoot that owns this PlayerResourcesDisplay.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the list of resources that are always displayed.
	/// </summary>
	public HashSet<ID<ResourceRules>> PinedResources { get; } = new HashSet<ID<ResourceRules>>();

	/// <summary>
	/// Creates the PlayerResourcesDisplay for the specified game.
	/// </summary>
	public PlayerResourcesDisplay(GameRoot game, GameGui gui)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gui == null)
		{
			throw new ArgumentNullException("gui");
		}
		Game = game;
		NineSlice.Flags = NineSliceFlags.None;
		AnchorRect = AnchorPresets.TopRight;
		Location = new Vector2(-10f, 40f);
		InputBlockMode = InputBlockMode.Never;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.Anchor = new Vector2(1f, 0f);
		ToolTipDisplay = gui.ToolTipLeft;
		Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		_deltas = new LayoutBox<Label, Widget>();
		_deltas.NineSlice.Flags = NineSliceFlags.None;
		_deltas.InputBlockMode = InputBlockMode.Never;
		_deltas.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_deltas.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_deltas.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopRightVertical;
		_deltas.Children.WidgetPadding = new Vector2(4f);
		AddChild(_deltas);
		_icons = new LayoutBox<Label, Widget>();
		_icons.NineSlice.Flags = NineSliceFlags.None;
		_icons.InputBlockMode = InputBlockMode.Never;
		_icons.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_icons.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_icons.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftVertical;
		_icons.Children.WidgetPadding = new Vector2(4f);
		AddChild(_icons);
		_quantities = new LayoutBox<Label, Widget>();
		_quantities.NineSlice.Flags = NineSliceFlags.None;
		_quantities.InputBlockMode = InputBlockMode.Never;
		_quantities.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_quantities.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_quantities.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftVertical;
		_quantities.Children.WidgetPadding = new Vector2(4f);
		AddChild(_quantities);
		_capacities = new LayoutBox<Label, Widget>();
		_capacities.NineSlice.Flags = NineSliceFlags.None;
		_capacities.InputBlockMode = InputBlockMode.Never;
		_capacities.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_capacities.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_capacities.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftVertical;
		_capacities.Children.WidgetPadding = new Vector2(4f);
		AddChild(_capacities);
		this.BeforeDrawWhileActive(OnUpdateResources);
	}

	/// <summary>
	/// Shows the specified type of resource for one frame.
	/// </summary>
	public void ShowResource(ID<ResourceRules> resourceType)
	{
		_resourcesToShow.TryAdd(resourceType, null);
	}

	/// <summary>
	/// Shows the specified type of resource for one frame.
	/// </summary>
	public void ShowResource(ID<ResourceRules> resourceType, int overrideQuantity, int overrideCapacity, bool overrideCapacityLimited, int overrideDelta)
	{
		_resourcesToShow[resourceType] = (overrideQuantity, overrideCapacity, overrideCapacityLimited, overrideDelta);
	}

	/// <summary>
	/// Shows all of the stackable resource types for one frame.
	/// </summary>
	public void ShowAllStackable()
	{
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (rr.IsStackable)
			{
				_resourcesToShow.TryAdd(rr.ID, null);
			}
		}
	}

	/// <summary>
	/// Shows all of the stackable resource types that exist on any of the selected ships.
	/// </summary>
	public void ShowOwnedStackable()
	{
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (rr.IsStackable && Sim.PlayerInput.SelectedCommandableShips.Any((Ship s) => s.Resources.GetResourceTotal(rr.ID) > 0 || s.Resources.GetResourceNetAnticipated(rr.ID, MPValueType.Displayed) != 0))
			{
				_resourcesToShow.TryAdd(rr.ID, null);
			}
		}
	}

	/// <summary>
	/// Shows all resources that can be used to construct ships of the currently-selected type(s).
	/// </summary>
	public void ShowConstructionResources()
	{
		using TempHashSet<ShipRules> ships = TempHashSet<ShipRules>.Alloc();
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandableShips)
		{
			ships.Add(ship.Rules);
		}
		foreach (ShipRules sr in ships)
		{
			foreach (ID<ResourceRules> resoruceType in sr.ConstructionResources)
			{
				_resourcesToShow.TryAdd(resoruceType, null);
			}
		}
	}

	/// <summary>
	/// Shows all the usable construction resources for the specified ship.
	/// </summary>
	public void ShowUsableConstructionResourcesFor(Ship ship, Dictionary<ID<ResourceRules>, int>? cachedUsableResources = null)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		foreach (ID<ResourceRules> resourceType in ship.Rules.ConstructionResources)
		{
			int quantity = ((cachedUsableResources != null) ? cachedUsableResources.GetCount(resourceType) : ship.Resources.GetUsableConstructionResourceTotal(resourceType, ship.Sim.Mode.GetConstructionMode(ship) == ConstructionMode.CrewResources, MPValueType.Displayed));
			int capacity = ship.Resources.GetUsableConstructionResourceCapacity(resourceType);
			bool capLimited = ship.Metadata.HasResourceLimit(resourceType, MPValueType.Displayed);
			ShowResource(resourceType, quantity, capacity, capLimited, 0);
		}
	}

	/// <summary>
	/// Overrides the user's resource display mode for one frame.
	/// </summary>
	public void OverrideResourceDisplayMode(ResourceDisplayMode mode)
	{
		_overrideResourceDisplayMode = mode;
	}

	/// <summary>
	/// Adds the specified costs as additional costs that are anticipated to be subtracted from the displayed resources.
	/// </summary>
	public void AddAdditionalAnticipatedCosts(ShipCost costs)
	{
		if (costs == null)
		{
			throw new ArgumentNullException("costs");
		}
		_additionalAnticipatedCosts.AddCosts(costs);
	}

	/// <summary>
	/// Causes the specified resource to flash red.
	/// </summary>
	public void FlashResource(ID<ResourceRules> resourceType, int flashCount, Time flashInterval)
	{
		_flashes[resourceType] = (App.Clock.Time, flashCount, flashInterval);
	}

	/// <summary>
	/// Causes the specified resources to flash red.
	/// </summary>
	public void FlashResources(IEnumerable<ID<ResourceRules>> resourceTypes, int flashCount, Time flashInterval)
	{
		if (resourceTypes == null)
		{
			throw new ArgumentNullException("resourceTypes");
		}
		foreach (ID<ResourceRules> resourceType in resourceTypes)
		{
			FlashResource(resourceType, flashCount, flashInterval);
		}
	}

	/// <summary>
	/// Pins a resource to always show it.
	/// </summary>
	public void PinResource(ID<ResourceRules> resourceType)
	{
		PinedResources.Add(resourceType);
		Game.LocalPlayerMemory.PinedResources.Add(resourceType);
	}

	/// <summary>
	/// Unpins a resource to no longer always show it.
	/// </summary>
	public void UnpinResource(ID<ResourceRules> resourceType)
	{
		PinedResources.Remove(resourceType);
		Game.LocalPlayerMemory.PinedResources.Remove(resourceType);
	}

	/// <summary>
	/// Called every frame before rendering to update the displayed resources.
	/// </summary>
	private void OnUpdateResources(object? sender, EventArgs e)
	{
		switch (_overrideResourceDisplayMode ?? Settings.ResourceDisplayMode)
		{
		case ResourceDisplayMode.All:
			ShowAllStackable();
			break;
		case ResourceDisplayMode.Owned:
			ShowOwnedStackable();
			break;
		case ResourceDisplayMode.Construction:
			ShowConstructionResources();
			break;
		}
		ShowPinedResources();
		_overrideResourceDisplayMode = null;
		int nextLabelIndex = 0;
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			GetResourceCounts(rr.ID, out var quantity, out var capacity, out var capacityLimited, out var anticipated);
			if ((anticipated != 0 && rr.IsStackable) || _resourcesToShow.ContainsKey(rr.ID))
			{
				if (_icons.Children.Count > nextLabelIndex)
				{
					_icons.Children[nextLabelIndex].SelfActive = true;
					_quantities.Children[nextLabelIndex].SelfActive = true;
					_deltas.Children[nextLabelIndex].SelfActive = true;
					_capacities.Children[nextLabelIndex].SelfActive = true;
					UpdateResource(quantity, capacity, capacityLimited, anticipated, _icons.Children[nextLabelIndex], _quantities.Children[nextLabelIndex], _deltas.Children[nextLabelIndex], _capacities.Children[nextLabelIndex], _cached[nextLabelIndex], rr);
				}
				else
				{
					Label iconLbl = new Label();
					iconLbl.Height = 24f;
					iconLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
					iconLbl.TextRenderer.FontSize = 20;
					iconLbl.TextRenderer.HAlignment = HAlignment.Left;
					iconLbl.TextRenderer.VAlignment = VAlignment.Center;
					iconLbl.TextRenderer.XmlFormatting = true;
					iconLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
					_icons.AddChild(iconLbl);
					Label quantityLbl = new Label(iconLbl);
					_quantities.AddChild(quantityLbl);
					Label deltaLbl = new Label(iconLbl);
					_deltas.AddChild(deltaLbl);
					Label capacityLbl = new Label(iconLbl);
					_capacities.AddChild(capacityLbl);
					iconLbl.ToolTips.RectProvider = deltaLbl;
					quantityLbl.ToolTips.RectProvider = deltaLbl;
					capacityLbl.ToolTips.RectProvider = deltaLbl;
					CachedValues cached = new CachedValues();
					_cached.Add(cached);
					UpdateResource(quantity, capacity, capacityLimited, anticipated, iconLbl, quantityLbl, deltaLbl, capacityLbl, cached, rr);
				}
				nextLabelIndex++;
			}
		}
		for (; nextLabelIndex < _icons.Children.Count; nextLabelIndex++)
		{
			_icons.Children[nextLabelIndex].SelfActive = false;
			_quantities.Children[nextLabelIndex].SelfActive = false;
			_deltas.Children[nextLabelIndex].SelfActive = false;
			_capacities.Children[nextLabelIndex].SelfActive = false;
		}
		_resourcesToShow.Clear();
		_additionalAnticipatedCosts.Clear();
		if (Game.Gui.Miniview.IsMouseOver)
		{
			RenderSettings.ColorScale = new Color(1f, 1f, 1f, Mathx.Max(RenderSettings.ColorScale.A - (float)App.Clock.DeltaTime * 4f, 0f));
		}
		else
		{
			RenderSettings.ColorScale = new Color(1f, 1f, 1f, Mathx.Min(RenderSettings.ColorScale.A + (float)App.Clock.DeltaTime * 4f, 1f));
		}
	}

	/// <summary>
	/// Updates the specified label to show the info for the specified resource.
	/// </summary>
	private void UpdateResource(int quantity, int capacity, bool capacityLimited, int anticipated, Label iconLbl, Label quantityLbl, Label deltaLbl, Label capacityLbl, CachedValues cached, ResourceRules rr)
	{
		if (rr.ID != cached.ResourceType)
		{
			iconLbl.Text = rr.TextIconXml ?? "";
			iconLbl.ToolTips.TextProvider = rr.PluralNameKey;
			quantityLbl.ToolTips.TextProvider = rr.PluralNameKey;
			deltaLbl.ToolTips.TextProvider = rr.PluralNameKey;
			cached.ResourceType = rr.ID;
		}
		if (quantity != cached.Quantity)
		{
			quantityLbl.Text = ((float)quantity / rr.QuantityDisplayDivisor).ToString(rr.QuantityDisplayFormat);
			cached.Quantity = quantity;
		}
		if (capacity != cached.Capacity || capacityLimited != cached.CapacityLimited)
		{
			string capacityStr = ((float)capacity / rr.QuantityDisplayDivisor).ToString(rr.QuantityDisplayFormat);
			if (capacityLimited)
			{
				capacityLbl.Text = " <s16><limited_color>/" + capacityStr + "*</limited_color></s16>";
			}
			else
			{
				capacityLbl.Text = " <s16><gray>/" + capacityStr + "</gray></s16>";
			}
			cached.Capacity = capacity;
			cached.CapacityLimited = capacityLimited;
		}
		if (anticipated != cached.Delta)
		{
			if (anticipated <= 0)
			{
				if (anticipated < 0)
				{
					deltaLbl.Text = "<s16><bad>" + _GetDeltaStr() + "</bad> </s16>";
				}
				else
				{
					deltaLbl.Text = "";
				}
			}
			else
			{
				deltaLbl.Text = "<s16><good>+" + _GetDeltaStr() + "</good> </s16>";
			}
			cached.Delta = anticipated;
		}
		if (_flashes.TryGetValue(rr.ID, out (Time, int, Time) flash) && Mathx.Blink(App.Clock.Time - flash.Item1, flash.Item3, flash.Item3, flash.Item2) > 0.5f)
		{
			iconLbl.TextRenderer.Color = WidgetRules.Instance.InsufficientMoneyTextColor;
			quantityLbl.TextRenderer.Color = WidgetRules.Instance.InsufficientMoneyTextColor;
		}
		else
		{
			iconLbl.TextRenderer.Color = WidgetRules.Instance.Label.TextRenderer.Color;
			quantityLbl.TextRenderer.Color = ((quantity >= 0) ? WidgetRules.Instance.Label.TextRenderer.Color : WidgetRules.Instance.InsufficientMoneyTextColor);
		}
		string _GetDeltaStr()
		{
			return ((float)anticipated / rr.QuantityDisplayDivisor).ToString(rr.QuantityDisplayFormat);
		}
	}

	/// <summary>
	/// Outputs the total quantity, count, and anticipated delta across all selected ships for the specified resource type.
	/// </summary>
	private void GetResourceCounts(ID<ResourceRules> resourceType, out int quantity, out int capacity, out bool capacityLimited, out int anticipated)
	{
		if (_resourcesToShow.TryGetValue(resourceType, out (int, int, bool, int)? overrides) && overrides.HasValue)
		{
			quantity = overrides.Value.Item1;
			capacity = overrides.Value.Item2;
			capacityLimited = overrides.Value.Item3;
			anticipated = overrides.Value.Item4;
		}
		else
		{
			quantity = 0;
			capacity = 0;
			capacityLimited = false;
			anticipated = 0;
			foreach (Ship ship in Sim.PlayerInput.SelectedCommandableShips)
			{
				quantity += ship.Resources.GetResourceTotal(resourceType);
				capacity += ship.Resources.GetCapacityTotal(resourceType);
				capacityLimited = capacityLimited || ship.Metadata.HasResourceLimit(resourceType, MPValueType.Displayed);
				anticipated += ship.Resources.GetResourceNetAnticipated(resourceType, MPValueType.Displayed);
			}
		}
		anticipated -= _additionalAnticipatedCosts.Resources.GetCount(resourceType);
	}

	/// <summary>
	/// Shows all the pinned resources.
	/// </summary>
	private void ShowPinedResources()
	{
		foreach (ID<ResourceRules> rr in PinedResources)
		{
			_resourcesToShow.TryAdd(rr, null);
		}
	}
}

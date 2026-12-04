using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Layout;
using Microsoft.Scripting.Utils;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Handles and displays Stat and config widgets for the <see cref="T:Cosmoteer.Game.Gui.Build.BuildToolbox" />.
/// </summary>
internal class BuildToolboxStatsGui : LayoutBox
{
	private class StatToggleButton : ImageListItem
	{
		public ID<StatToggleButtonRules> ID { get; }

		public int SortPriority { get; }

		public StatToggleButton(ID<StatToggleButtonRules> id, StatToggleButtonRules rules, ImageListItem? copySettingsFrom)
			: this(id, rules.Icon, copySettingsFrom, rules.SortPriority, rules.TooltipKey, rules.EnabledByDefault)
		{
		}

		public StatToggleButton(ID<StatToggleButtonRules> id, ISprite icon, ImageListItem? copySettingsFrom, int sortPriority, string tooltipKey, bool enabledByDefault)
			: base(icon, copySettingsFrom)
		{
			CopySettingsFrom(WidgetRules.Instance.FlatButton);
			ID = id;
			SortPriority = sortPriority;
			ToolTips.TextProvider = Strings.KeyString(tooltipKey);
			Size = new Vector2(32f, 32f);
			SelectionController.EnableDeselect = true;
			IsSelected = Settings.BuildStatToggleStates.GetValueOrDefault(id, enabledByDefault);
			SelectionController.SelectionChanged += OnSelectionStateChanged;
		}

		private void OnSelectionStateChanged(object? sender, EventArgs e)
		{
			Settings.BuildStatToggleStates[ID] = IsSelected;
		}
	}

	private class FTLOverlayStatBar : IShipStatWidget
	{
		private readonly ShipStatBar _statBar;

		private readonly SimpleToggle _activeToggle = new SimpleToggle(isOn: true);

		public bool IsMouseOver => _statBar.IsMouseOver;

		public Widget StatWidget => _statBar;

		public FTLOverlayStatBar(BuildToolbox toolbox, IToggle? requiredToggle)
		{
			_statBar = new ShipStatBar(Strings.KeyString("BuildBox/FtlEfficiency"), toolbox.Rules.StatsGui.FtlStatSprite, toolbox.Rules.StatsGui.StatBarSegmentSprite, toolbox.Rules.StatsGui.StatBarColorLerp, toolbox.Rules.StatsGui.DefaultStatLabel);
			_statBar.ShowIdeal = false;
			_statBar.ProvidedValueFormatter = (float f) => $"{f:0}%";
			IToggle toggle;
			if (requiredToggle == null)
			{
				IToggle activeToggle = _activeToggle;
				toggle = activeToggle;
			}
			else
			{
				IToggle activeToggle = new AndToggle(_activeToggle, requiredToggle);
				toggle = activeToggle;
			}
			IToggle selfToggle = toggle;
			_statBar.ComponentToggles[_statBar] = selfToggle;
		}

		public void Update(float efficiency, bool isFtlPending)
		{
			_statBar.Update(0f, float.IsNaN(efficiency) ? 0f : (efficiency * 100f), 100f, 0f, null);
			_activeToggle.IsOn = isFtlPending || !float.IsNaN(efficiency);
		}

		bool IShipStatWidget.Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
		{
			throw new NotSupportedException();
		}
	}

	private class CommandPointStatBar : IShipStatWidget
	{
		public ShipStatBar StatBar { get; }

		Widget IShipStatWidget.StatWidget => StatBar;

		public CommandPointStatBar(BuildToolbox toolbox, IToggle? requiredToggle)
		{
			BuildToolboxStatsGuiRules rules = toolbox.Rules.StatsGui;
			StatBar = new ShipStatBar(Strings.KeyString("BuildBox/CommandPoints"), rules.CommandPointsSprite, rules.StatBarSegmentSprite, new Range<Color>(rules.CommandPointsInsufficientColor, rules.CommandPointsSufficientColor), rules.DefaultStatLabel)
			{
				CustomValueTextKey = "BuildBox/CommandPointsFmt",
				CustomTooltipTextKey = "BuildBox/CommandPointsTip",
				ShowIdeal = false,
				InvertColors = true,
				InvertBar = true,
				FadePastIdeal = false
			};
			if (requiredToggle != null)
			{
				StatBar.ComponentToggles[StatBar] = requiredToggle;
			}
		}

		public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
		{
			float provided = partsManager.CommandPointsUsed;
			float ideal = partsManager.CommandPointsProvided;
			float capacity = partsManager.CommandPointsProvided - partsManager.CommandPointsUsed;
			StatBar.Update(ideal, provided, ideal, capacity, null, capacity < 0f);
			return true;
		}
	}

	private class HudInfoStatLabel : Label, IShipStatWidget
	{
		private readonly BuildToolbox _toolbox;

		public Widget StatWidget => this;

		public HudInfoStatLabel(BuildToolbox toolbox)
		{
			_toolbox = toolbox;
			TextRenderer.HAlignment = HAlignment.Center;
			TextRenderer.OversizeMode = OversizeMode.Wrap;
			TextRenderer.XmlFormatting = true;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		}

		public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
		{
			Text = (_toolbox.Game.Gui.GetSelectionState() as BaseBuildState)?.HudInfo ?? "";
			return SelfActive = Text.Length > 0;
		}
	}

	private class CoordinatesStatLabel : Label, IShipStatWidget
	{
		Widget IShipStatWidget.StatWidget => this;

		public CoordinatesStatLabel()
		{
			PercentileWidth = 100f;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			TextRenderer.HAlignment = HAlignment.Center;
		}

		public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
		{
			IntVector2 coords = Ship.GetCellFromShipLoc(partsManager.Ship.TransformPointFromWorld(partsManager.Sim.WorldMouseLoc));
			Text = Strings.FormatText("BuildBox/CoordsFmt", coords.X, coords.Y);
			return true;
		}
	}

	private class MassStatLabel : Label, IShipStatWidget
	{
		private readonly BuildToolbox _toolbox;

		private readonly SimpleToggle _activeToggle = new SimpleToggle(isOn: true);

		Widget IShipStatWidget.StatWidget => this;

		public MassStatLabel(BuildToolbox toolbox, IToggle? requiredToggle)
		{
			_toolbox = toolbox;
			PercentileWidth = 100f;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			TextRenderer.HAlignment = HAlignment.Center;
			TextRenderer.XmlFormatting = true;
			IToggle toggle;
			if (requiredToggle == null)
			{
				IToggle activeToggle = _activeToggle;
				toggle = activeToggle;
			}
			else
			{
				IToggle activeToggle = new AndToggle(_activeToggle, requiredToggle);
				toggle = activeToggle;
			}
			IToggle selfToggle = toggle;
			ComponentToggles[this] = selfToggle;
		}

		public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
		{
			if (_toolbox.IsEditingBlueprints)
			{
				_activeToggle.IsOn = false;
				return false;
			}
			_activeToggle.IsOn = true;
			Text = Strings.FormatText("BuildBox/TotalMassFmt", partsManager.Ship.Physics.DisplayMass);
			return true;
		}
	}

	private class ValueStatLabel : Label, IShipStatWidget
	{
		private readonly BuildToolbox _toolbox;

		Widget IShipStatWidget.StatWidget => this;

		public ValueStatLabel(BuildToolbox toolbox)
		{
			_toolbox = toolbox;
			PercentileWidth = 100f;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			TextRenderer.HAlignment = HAlignment.Center;
			TextRenderer.XmlFormatting = true;
		}

		public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
		{
			if (_toolbox.IsEditingBlueprints)
			{
				Ship ship = partsManager.Ship;
				int crewValue = (ship.Crew.Assigned.Count + data.CrewCountDelta) * GameApp.Rules.Crew.CostPerCrew;
				int totalValue = ship.BaseBlueprintCost + crewValue + partsManager.GetTotalStoredResourceValue();
				Text = Strings.FormatText("BuildBox/TotalBlueprintValueFmt", totalValue.ToXmlCostString());
				return true;
			}
			Text = Strings.FormatText("BuildBox/TotalShipValueFmt", partsManager.Ship.TotalPhysicalValue.ToXmlCostString());
			return true;
		}
	}

	private const float EXPANDED_STATS_CENTERING_WIDTH = 150f;

	private readonly BuildToolbox _toolbox;

	private readonly List<IShipStatWidget> _rulesStatWidgets = new List<IShipStatWidget>();

	private readonly ValueStatLabel _valueStatLabel;

	private readonly MassStatLabel _massStatLabel;

	private readonly CoordinatesStatLabel _coordinatesStatLabel;

	private readonly HudInfoStatLabel _hudInfoStatLabel;

	private readonly CommandPointStatBar _commandPointStatBar;

	private readonly FTLOverlayStatBar _ftlStatBar;

	private readonly StatToggleButton _centerOfMassToggle;

	public BuildToolboxStatsGuiRules Rules => _toolbox.Rules.StatsGui;

	public bool IsFtlHovered => _ftlStatBar.IsMouseOver;

	public bool ShowCenterOfMass => _centerOfMassToggle.IsSelected;

	public BuildToolboxStatsGui(BuildToolbox toolbox, GameGui gameGui, Action<LayoutBox> addConfigOptions)
	{
		BuildToolboxStatsGui buildToolboxStatsGui = this;
		_toolbox = toolbox;
		AnchorRect = AnchorPresets.BottomRight;
		AutoSize.Anchor = Vector2.One;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		NineSlice.Flags = NineSliceFlags.None;
		ToolTipDisplay = gameGui.ToolTipRight;
		InputBlockMode = InputBlockMode.Auto;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchBottomToTop;
		Children.ClipChildren = false;
		Children.CullChildren = false;
		DockedChildren.ClipChildren = false;
		DockedChildren.CullChildren = false;
		LayoutBox layoutBox = new LayoutBox();
		layoutBox.Name = "Stat Toggles Box";
		layoutBox.AutoSize.AutoWidthMode = AutoSizeMode.CalculateOnly;
		layoutBox.AutoSize.MaxWidth = Rules.MaxToggleContainerWidth;
		layoutBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		layoutBox.NineSlice.Flags = NineSliceFlags.None;
		layoutBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.BottomRightVertical, wrap: true, 2);
		layoutBox.Children.BorderPadding = new Borders(10f);
		layoutBox.Children.WidgetPadding = new Vector2(5f, 5f);
		layoutBox.Children.ClipChildren = false;
		layoutBox.Children.CullChildren = false;
		layoutBox.ToolTipDisplay = gameGui.ToolTipAbove;
		layoutBox.InputBlockMode = InputBlockMode.Auto;
		LayoutBox togglesBox = layoutBox;
		Children.Add(togglesBox);
		LayoutBox layoutBox2 = new LayoutBox();
		layoutBox2.Name = "Stats Box";
		layoutBox2.AutoSize.AutoWidthMode = AutoSizeMode.CalculateOnly;
		layoutBox2.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		layoutBox2.NineSlice.Flags = NineSliceFlags.None;
		layoutBox2.Children.LayoutAlgorithm = LayoutAlgorithms.StretchBottomToTop;
		layoutBox2.Children.BorderPadding = new Borders(10f);
		layoutBox2.Children.WidgetPadding = new Vector2(10f, 10f);
		layoutBox2.Children.ClipChildren = false;
		layoutBox2.Children.CullChildren = false;
		layoutBox2.DockedChildren.ClipChildren = false;
		layoutBox2.DockedChildren.CullChildren = false;
		layoutBox2.InputBlockMode = InputBlockMode.Auto;
		LayoutBox statsBox = layoutBox2;
		Children.Add(statsBox);
		Dictionary<ID<StatToggleButtonRules>, StatToggleButton> togglesByID = new Dictionary<ID<StatToggleButtonRules>, StatToggleButton>();
		foreach (ToggledShipStatWidgetRules statWidgetRules in Enumerable.Reverse(Rules.StatWidgets))
		{
			IShipStatWidget statWidget = statWidgetRules.Rules.CreateGui(Rules, _GetRequiredToggle(statWidgetRules.ToggleButtonID));
			_rulesStatWidgets.Add(statWidget);
			_Add(statWidget);
		}
		_Add(_ftlStatBar = new FTLOverlayStatBar(toolbox, _GetRequiredToggle(Rules.FtlStatToggleButtonID)));
		_Add(_commandPointStatBar = new CommandPointStatBar(toolbox, _GetRequiredToggle(Rules.CommandPointsStatToggleButtonID)));
		addConfigOptions(this);
		_Add(_hudInfoStatLabel = new HudInfoStatLabel(toolbox));
		statsBox.AddChild(WrapCenteredFromRight(_coordinatesStatLabel = new CoordinatesStatLabel(), 150f));
		ComponentToggles[_coordinatesStatLabel] = _GetRequiredToggle(Rules.CoordinatesStatToggleButtonID);
		gameGui.IndicatorBlockers.Add(_coordinatesStatLabel);
		_centerOfMassToggle = _GetOrCreateToggleButton(Rules.CenterOfMassToggleButtonID, () => !buildToolboxStatsGui._toolbox.IsEditingBlueprints);
		_centerOfMassToggle.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/NotInBlueprintMode");
		_massStatLabel = new MassStatLabel(toolbox, _GetRequiredToggleBtn(Rules.MassStatToggleButtonID, out var massStatBtn, () => !buildToolboxStatsGui._toolbox.IsEditingBlueprints));
		massStatBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/NotInBlueprintMode");
		statsBox.AddChild(WrapCenteredFromRight(_massStatLabel, 150f));
		gameGui.IndicatorBlockers.Add(_massStatLabel);
		statsBox.AddChild(WrapCenteredFromRight(_valueStatLabel = new ValueStatLabel(toolbox), 150f));
		ComponentToggles[_valueStatLabel] = _GetRequiredToggle(Rules.ValueStatToggleButtonID);
		gameGui.IndicatorBlockers.Add(_valueStatLabel);
		ShipDirectionChooser directionChooser = new ShipDirectionChooser(toolbox.Game);
		directionChooser.ToolTips.TextProvider = Strings.KeyString("BuildBox/FlightDirectionTip");
		statsBox.AddChild(WrapCenteredFromRight(directionChooser, 150f));
		ComponentToggles[directionChooser] = _GetRequiredToggle(Rules.DirectionChooserToggleButtonID);
		gameGui.IndicatorBlockers.Add(directionChooser);
		IList<StatToggleButton> sortedToggles = togglesByID.Values.ToSortedList((StatToggleButton a, StatToggleButton b) => a.SortPriority.CompareTo(b.SortPriority));
		foreach (StatToggleButton statToggle in sortedToggles)
		{
			togglesBox.AddChild(statToggle);
			gameGui.IndicatorBlockers.Add(statToggle);
		}
		void _Add(IShipStatWidget shipStatWidget)
		{
			statsBox.AddChild(shipStatWidget.StatWidget);
			gameGui.IndicatorBlockers.Add(shipStatWidget.StatWidget);
		}
		StatToggleButton _GetOrCreateToggleButton(ID<StatToggleButtonRules> id, Func<bool>? enabledCondition = null)
		{
			if (!togglesByID.TryGetValue(id, out StatToggleButton toggleButton))
			{
				toggleButton = new StatToggleButton(id, buildToolboxStatsGui.Rules.StatToggleButtons[id], buildToolboxStatsGui.Rules.DefaultStatToggleButton);
				togglesByID.Add(id, toggleButton);
				if (enabledCondition != null)
				{
					Shader originalShader = toggleButton.ImageSprite.Shader;
					toggleButton.BeforeInputWhileActive(delegate
					{
						toggleButton.SelfInputActive = enabledCondition();
						toggleButton.ImageSprite.Shader = (toggleButton.SelfInputActive ? originalShader : WidgetRules.Instance.DisabledIconShader);
					});
					toggleButton.ComponentToggles[toggleButton.SelectedNineSlice] = new AndToggle(new SelectionStateToggle(toggleButton.SelectionController, onWhenSelected: true), new NotToggle(toggleButton.ComponentToggles[toggleButton.StateDisabledNineSlice]));
				}
			}
			return toggleButton;
		}
		[return: NotNullIfNotNull("toggleId")]
		IToggle? _GetRequiredToggle(ID<StatToggleButtonRules>? toggleId, Func<bool>? enabledCondition = null)
		{
			StatToggleButton btn;
			return _GetRequiredToggleBtn(toggleId, out btn, enabledCondition);
		}
		[return: NotNullIfNotNull("toggleId")]
		IToggle? _GetRequiredToggleBtn(ID<StatToggleButtonRules>? toggleId, [NotNullIfNotNull("toggleId")] out StatToggleButton? btn, Func<bool>? enabledCondition = null)
		{
			if (toggleId.HasValue)
			{
				btn = _GetOrCreateToggleButton(toggleId.Value, enabledCondition);
				return new SelectionStateToggle(btn.SelectionController, onWhenSelected: true);
			}
			btn = null;
			return null;
		}
	}

	public void Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
	{
		foreach (IShipStatWidget statWidget in _rulesStatWidgets)
		{
			statWidget.Update(partsManager, data, autoHide);
		}
		_valueStatLabel.Update(partsManager, data, autoHide);
		_massStatLabel.Update(partsManager, data, autoHide);
		_coordinatesStatLabel.Update(partsManager, data, autoHide);
		_hudInfoStatLabel.Update(partsManager, data, autoHide);
		_commandPointStatBar.Update(partsManager, data, autoHide);
	}

	public void UpdateFtlBar(float efficiency, bool isFtlPending)
	{
		_ftlStatBar.Update(efficiency, isFtlPending);
	}

	public void FlashCommandPointsBar()
	{
		_commandPointStatBar.StatBar.Flash(WidgetRules.Instance.BadTextColor, _toolbox.Rules.ErrorFlashCount, _toolbox.Rules.ErrorFlashInterval);
	}

	private static Widget WrapCenteredFromRight(Widget child, float centerWithinWidth)
	{
		SimpleBox simpleBox = new SimpleBox();
		simpleBox.NineSlice.Flags = NineSliceFlags.None;
		simpleBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		simpleBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		simpleBox.InputBlockMode = InputBlockMode.Auto;
		SimpleBox baseBox = simpleBox;
		baseBox.ComponentToggles[baseBox] = new SelfActiveStateToggle(child, onWhenActive: true);
		LayoutBox layoutBox = new LayoutBox();
		layoutBox.NineSlice.Flags = NineSliceFlags.None;
		layoutBox.AnchorRect = AnchorPresets.TopRight;
		layoutBox.Left = 0f - centerWithinWidth;
		layoutBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		layoutBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterMiddleByColumn;
		LayoutBox centeringBox = layoutBox;
		baseBox.AddChild(centeringBox);
		centeringBox.AddChild(child);
		return baseBox;
	}
}

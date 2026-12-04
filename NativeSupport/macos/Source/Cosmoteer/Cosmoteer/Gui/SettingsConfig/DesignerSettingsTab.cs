using System.Collections.Generic;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains ship designer settings.
/// </summary>
internal class DesignerSettingsTab : SettingsTab
{
	private static readonly List<DefaultBuildTool> SELECTABLE_DEFAULT_BUILD_TOOLS = new List<DefaultBuildTool>
	{
		DefaultBuildTool.Grab,
		DefaultBuildTool.Select
	};

	private static readonly List<DefaultDecalTool> SELECTABLE_DEFAULT_DECAL_TOOLS = new List<DefaultDecalTool>
	{
		DefaultDecalTool.Grab,
		DefaultDecalTool.Select
	};

	private bool _buildShowNearestPaths = Settings.BuildShowNearestPaths;

	private bool _buildAutoRotate = Settings.BuildAutoRotate;

	private bool _buildAutoInteriors = Settings.BuildAutoInteriors;

	private bool _buildAllowOverwrite = Settings.BuildAllowOverwrite;

	private bool _partialRefundConfirmation = Settings.RequirePartialRefundConfirmation;

	private bool _buildAllowInsufficientCommand = Settings.BuildAllowInsufficientCommand;

	private bool _grabLeavesCorridors = Settings.GrabLeavesCorridors;

	private bool _buildAutoDoors = Settings.BuildAutoDoors;

	private bool _discardWhenCanceling = Settings.DiscardBlueprintsWhenCanceling;

	private bool _blueprintAutoPause = Settings.BlueprintAutoPause;

	private bool _constructExitsBuild = Settings.ConstructExitsBuild;

	private bool _showInvalidBlueprints = Settings.ShowInvalidBlueprints;

	private bool _showMissingPartsWarning = Settings.ShowMissingPartsWarning;

	private bool _showAutoRemovedParts = Settings.ShowAutoRemovedParts;

	private bool _partToolTipsDefaultToStats = Settings.PartToolTipsDefaultToStats;

	private bool _shiftClickToDragPartsAndDecals = Settings.ShiftClickToDragPartsAndDecals;

	private DefaultBuildTool _defaultBuildTool = Settings.DefaultBuildTool;

	private int _rowsOfParts = Settings.RowsOfParts;

	private bool _paintAutoRotate = Settings.PaintAutoRotate;

	private bool _paintAllowOverwrite = Settings.PaintAllowOverwrite;

	private bool _showAutoRemovedDecals = Settings.ShowAutoRemovedDecals;

	private DefaultDecalTool _defaultDecalTool = Settings.DefaultDecalTool;

	private bool _crewAutoRotate = Settings.CrewAutoRotate;

	private bool _resourcesAutoRotate = Settings.ResourcesAutoRotate;

	private bool _repairAutoDoors = Settings.RepairAutoDoors;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (Settings.BuildShowNearestPaths == _buildShowNearestPaths && Settings.BuildAutoRotate == _buildAutoRotate && Settings.BuildAutoInteriors == _buildAutoInteriors && Settings.BuildAllowOverwrite == _buildAllowOverwrite && Settings.RequirePartialRefundConfirmation == _partialRefundConfirmation && Settings.BuildAllowInsufficientCommand == _buildAllowInsufficientCommand && Settings.GrabLeavesCorridors == _grabLeavesCorridors && Settings.BuildAutoDoors == _buildAutoDoors && Settings.DiscardBlueprintsWhenCanceling == _discardWhenCanceling && Settings.BlueprintAutoPause == _blueprintAutoPause && Settings.ConstructExitsBuild == _constructExitsBuild && Settings.ShowInvalidBlueprints == _showInvalidBlueprints && Settings.ShowMissingPartsWarning == _showMissingPartsWarning && Settings.ShowAutoRemovedParts == _showAutoRemovedParts && Settings.PartToolTipsDefaultToStats == _partToolTipsDefaultToStats && Settings.ShiftClickToDragPartsAndDecals == _shiftClickToDragPartsAndDecals && Settings.DefaultBuildTool == _defaultBuildTool && Settings.RowsOfParts == _rowsOfParts && Settings.PaintAutoRotate == _paintAutoRotate && Settings.PaintAllowOverwrite == _paintAllowOverwrite && Settings.ShowAutoRemovedDecals == _showAutoRemovedDecals && Settings.DefaultDecalTool == _defaultDecalTool && Settings.CrewAutoRotate == _crewAutoRotate && Settings.ResourcesAutoRotate == _resourcesAutoRotate)
		{
			return Settings.RepairAutoDoors != _repairAutoDoors;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.BuildShowNearestPaths = _buildShowNearestPaths;
		Settings.BuildAutoRotate = _buildAutoRotate;
		Settings.BuildAutoInteriors = _buildAutoInteriors;
		Settings.BuildAllowOverwrite = _buildAllowOverwrite;
		Settings.RequirePartialRefundConfirmation = _partialRefundConfirmation;
		Settings.BuildAllowInsufficientCommand = _buildAllowInsufficientCommand;
		Settings.GrabLeavesCorridors = _grabLeavesCorridors;
		Settings.BuildAutoDoors = _buildAutoDoors;
		Settings.DiscardBlueprintsWhenCanceling = _discardWhenCanceling;
		Settings.BlueprintAutoPause = _blueprintAutoPause;
		Settings.ConstructExitsBuild = _constructExitsBuild;
		Settings.ShowInvalidBlueprints = _showInvalidBlueprints;
		Settings.ShowMissingPartsWarning = _showMissingPartsWarning;
		Settings.ShowAutoRemovedParts = _showAutoRemovedParts;
		Settings.PartToolTipsDefaultToStats = _partToolTipsDefaultToStats;
		Settings.ShiftClickToDragPartsAndDecals = _shiftClickToDragPartsAndDecals;
		Settings.DefaultBuildTool = _defaultBuildTool;
		Settings.RowsOfParts = _rowsOfParts;
		Settings.PaintAutoRotate = _paintAutoRotate;
		Settings.PaintAllowOverwrite = _paintAllowOverwrite;
		Settings.ShowAutoRemovedDecals = _showAutoRemovedDecals;
		Settings.DefaultDecalTool = _defaultDecalTool;
		Settings.CrewAutoRotate = _crewAutoRotate;
		Settings.ResourcesAutoRotate = _resourcesAutoRotate;
		Settings.RepairAutoDoors = _repairAutoDoors;
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		LayoutBox buildBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Designer/BuildLbl"));
		ToggleButton buildShowNearestPaths = new ToggleButton(ToggleButton.Style.Check);
		buildShowNearestPaths.TextProvider = Strings.KeyString("Settings/Designer/BuildShowNearestPaths");
		buildShowNearestPaths.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildShowNearestPathsTip");
		buildShowNearestPaths.Height = 32f;
		buildShowNearestPaths.IsSelected = _buildShowNearestPaths;
		buildBox.AddChild(buildShowNearestPaths);
		buildShowNearestPaths.SelectionChanged += delegate
		{
			_buildShowNearestPaths = buildShowNearestPaths.IsSelected;
		};
		ToggleButton buildAutoRotate = new ToggleButton(ToggleButton.Style.Check);
		buildAutoRotate.TextProvider = Strings.KeyString("Settings/Designer/BuildAutoRotate");
		buildAutoRotate.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildAutoRotateTip");
		buildAutoRotate.Height = 32f;
		buildAutoRotate.IsSelected = _buildAutoRotate;
		buildBox.AddChild(buildAutoRotate);
		buildAutoRotate.SelectionChanged += delegate
		{
			_buildAutoRotate = buildAutoRotate.IsSelected;
		};
		ToggleButton buildAutoInteriors = new ToggleButton(ToggleButton.Style.Check);
		buildAutoInteriors.TextProvider = Strings.KeyString("Settings/Designer/BuildAutoInterior");
		buildAutoInteriors.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildAutoInteriorTip");
		buildAutoInteriors.Height = 32f;
		buildAutoInteriors.IsSelected = _buildAutoInteriors;
		buildBox.AddChild(buildAutoInteriors);
		buildAutoInteriors.SelectionChanged += delegate
		{
			_buildAutoInteriors = buildAutoInteriors.IsSelected;
		};
		ToggleButton buildAllowOverwrite = new ToggleButton(ToggleButton.Style.Check);
		buildAllowOverwrite.TextProvider = Strings.KeyString("Settings/Designer/BuildAllowOverwrite");
		buildAllowOverwrite.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildAllowOverwriteTip");
		buildAllowOverwrite.Height = 32f;
		buildAllowOverwrite.IsSelected = _buildAllowOverwrite;
		buildBox.AddChild(buildAllowOverwrite);
		buildAllowOverwrite.SelectionChanged += delegate
		{
			_buildAllowOverwrite = buildAllowOverwrite.IsSelected;
		};
		ToggleButton partialRefundConfirmation = new ToggleButton(ToggleButton.Style.Check);
		partialRefundConfirmation.TextProvider = Strings.KeyString("Settings/Designer/RequirePartialRefundConfirmation");
		partialRefundConfirmation.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/RequirePartialRefundConfirmationTip");
		partialRefundConfirmation.Height = 32f;
		partialRefundConfirmation.IsSelected = _partialRefundConfirmation;
		buildBox.AddChild(partialRefundConfirmation);
		partialRefundConfirmation.SelectionChanged += delegate
		{
			_partialRefundConfirmation = partialRefundConfirmation.IsSelected;
		};
		ToggleButton buildAllowInsufficientCommand = new ToggleButton(ToggleButton.Style.Check);
		buildAllowInsufficientCommand.TextProvider = Strings.KeyString("Settings/Designer/BuildAllowInsufficientCommand");
		buildAllowInsufficientCommand.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildAllowInsufficientCommandTip");
		buildAllowInsufficientCommand.Height = 32f;
		buildAllowInsufficientCommand.IsSelected = _buildAllowInsufficientCommand;
		buildBox.AddChild(buildAllowInsufficientCommand);
		buildAllowInsufficientCommand.SelectionChanged += delegate
		{
			_buildAllowInsufficientCommand = buildAllowInsufficientCommand.IsSelected;
		};
		ToggleButton grabLeavesCorridors = new ToggleButton(ToggleButton.Style.Check);
		grabLeavesCorridors.TextProvider = Strings.KeyString("Settings/Designer/GrabLeavesCorridors");
		grabLeavesCorridors.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/GrabLeavesCorridorsTip");
		grabLeavesCorridors.Height = 32f;
		grabLeavesCorridors.IsSelected = _grabLeavesCorridors;
		buildBox.AddChild(grabLeavesCorridors);
		grabLeavesCorridors.SelectionChanged += delegate
		{
			_grabLeavesCorridors = grabLeavesCorridors.IsSelected;
		};
		ToggleButton buildAutoDoors = new ToggleButton(ToggleButton.Style.Check);
		buildAutoDoors.TextProvider = Strings.KeyString("Settings/Designer/BuildAutoDoors");
		buildAutoDoors.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildAutoDoorsTip");
		buildAutoDoors.Height = 32f;
		buildAutoDoors.IsSelected = _buildAutoDoors;
		buildBox.AddChild(buildAutoDoors);
		buildAutoDoors.SelectionChanged += delegate
		{
			_buildAutoDoors = buildAutoDoors.IsSelected;
		};
		ToggleButton repairAutoDoors = new ToggleButton(ToggleButton.Style.Check);
		repairAutoDoors.TextProvider = Strings.KeyString("Settings/Designer/RepairAutoDoors");
		repairAutoDoors.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/RepairAutoDoorsTip");
		repairAutoDoors.Height = 32f;
		repairAutoDoors.IsSelected = _repairAutoDoors;
		buildBox.AddChild(repairAutoDoors);
		repairAutoDoors.SelectionChanged += delegate
		{
			_repairAutoDoors = repairAutoDoors.IsSelected;
		};
		ToggleButton discardWhenCanceling = new ToggleButton(ToggleButton.Style.Check);
		discardWhenCanceling.TextProvider = Strings.KeyString("Settings/Designer/DiscardWhenCanceling");
		discardWhenCanceling.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/DiscardWhenCancelingTip");
		discardWhenCanceling.Height = 32f;
		discardWhenCanceling.IsSelected = _discardWhenCanceling;
		buildBox.AddChild(discardWhenCanceling);
		discardWhenCanceling.SelectionChanged += delegate
		{
			_discardWhenCanceling = discardWhenCanceling.IsSelected;
		};
		ToggleButton blueprintAutoPause = new ToggleButton(ToggleButton.Style.Check);
		blueprintAutoPause.TextProvider = Strings.KeyString("Settings/Designer/BlueprintAutoPause");
		blueprintAutoPause.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BlueprintAutoPauseTip");
		blueprintAutoPause.Height = 32f;
		blueprintAutoPause.IsSelected = _blueprintAutoPause;
		buildBox.AddChild(blueprintAutoPause);
		blueprintAutoPause.SelectionChanged += delegate
		{
			_blueprintAutoPause = blueprintAutoPause.IsSelected;
		};
		ToggleButton constructExitsBuild = new ToggleButton(ToggleButton.Style.Check);
		constructExitsBuild.TextProvider = Strings.KeyString("Settings/Designer/ConstructExitsBuild");
		constructExitsBuild.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ConstructExitsBuildTip");
		constructExitsBuild.Height = 32f;
		constructExitsBuild.IsSelected = _constructExitsBuild;
		buildBox.AddChild(constructExitsBuild);
		constructExitsBuild.SelectionChanged += delegate
		{
			_constructExitsBuild = constructExitsBuild.IsSelected;
		};
		ToggleButton showInvalidBlueprints = new ToggleButton(ToggleButton.Style.Check);
		showInvalidBlueprints.TextProvider = Strings.KeyString("Settings/Designer/ShowInvalidBlueprints");
		showInvalidBlueprints.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ShowInvalidBlueprintsTip");
		showInvalidBlueprints.Height = 32f;
		showInvalidBlueprints.IsSelected = _showInvalidBlueprints;
		buildBox.AddChild(showInvalidBlueprints);
		showInvalidBlueprints.SelectionChanged += delegate
		{
			_showInvalidBlueprints = showInvalidBlueprints.IsSelected;
		};
		ToggleButton showMissingPartsWarning = new ToggleButton(ToggleButton.Style.Check);
		showMissingPartsWarning.TextProvider = Strings.KeyString("Settings/Designer/ShowMissingPartsWarning");
		showMissingPartsWarning.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ShowMissingPartsWarningTip");
		showMissingPartsWarning.Height = 32f;
		showMissingPartsWarning.IsSelected = _showMissingPartsWarning;
		buildBox.AddChild(showMissingPartsWarning);
		showMissingPartsWarning.SelectionChanged += delegate
		{
			_showMissingPartsWarning = showMissingPartsWarning.IsSelected;
		};
		ToggleButton showAutoRemovedParts = new ToggleButton(ToggleButton.Style.Check);
		showAutoRemovedParts.TextProvider = Strings.KeyString("Settings/Designer/ShowAutoRemovedParts");
		showAutoRemovedParts.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ShowAutoRemovedPartsTip");
		showAutoRemovedParts.Height = 32f;
		showAutoRemovedParts.IsSelected = _showAutoRemovedParts;
		buildBox.AddChild(showAutoRemovedParts);
		showAutoRemovedParts.SelectionChanged += delegate
		{
			_showAutoRemovedParts = showAutoRemovedParts.IsSelected;
		};
		ToggleButton defaultToStats = new ToggleButton(ToggleButton.Style.Check);
		defaultToStats.TextProvider = Strings.KeyString("Settings/Designer/PartToolTipsDefaultToStats");
		defaultToStats.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/PartToolTipsDefaultToStatsTip");
		defaultToStats.Height = 32f;
		defaultToStats.IsSelected = _partToolTipsDefaultToStats;
		buildBox.AddChild(defaultToStats);
		defaultToStats.SelectionChanged += delegate
		{
			_partToolTipsDefaultToStats = defaultToStats.IsSelected;
		};
		ToggleButton shiftClickToDragPartsAndDecals = new ToggleButton(ToggleButton.Style.Check);
		shiftClickToDragPartsAndDecals.TextProvider = Strings.KeyString("Settings/Designer/ShiftClickToDragPartsAndDecals");
		shiftClickToDragPartsAndDecals.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ShiftClickToDragPartsAndDecalsTip");
		shiftClickToDragPartsAndDecals.StateNormalTextRenderer.XmlFormatting = true;
		shiftClickToDragPartsAndDecals.StateHighlightedTextRenderer.XmlFormatting = true;
		shiftClickToDragPartsAndDecals.StatePressedTextRenderer.XmlFormatting = true;
		shiftClickToDragPartsAndDecals.StateDisabledTextRenderer.XmlFormatting = true;
		shiftClickToDragPartsAndDecals.Height = 32f;
		shiftClickToDragPartsAndDecals.IsSelected = _shiftClickToDragPartsAndDecals;
		buildBox.AddChild(shiftClickToDragPartsAndDecals);
		shiftClickToDragPartsAndDecals.SelectionChanged += delegate
		{
			_shiftClickToDragPartsAndDecals = shiftClickToDragPartsAndDecals.IsSelected;
		};
		DropList defaultBuildTool = new DropList();
		defaultBuildTool.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/DefaultBuildToolTip");
		DataBinder<SelectableButton, DefaultBuildTool> defaultBuildToolBinding = defaultBuildTool.ListBox.Children.BindToData(SELECTABLE_DEFAULT_BUILD_TOOLS, (DefaultBuildTool mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case DefaultBuildTool.Grab:
				listItem.TextProvider = Strings.KeyString("Settings/Designer/BuildGrabTool");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildGrabToolTip");
				break;
			case DefaultBuildTool.Select:
				listItem.TextProvider = Strings.KeyString("Settings/Designer/BuildSelectTool");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/BuildSelectToolTip");
				break;
			}
			return listItem;
		});
		defaultBuildTool.SelectedWidget = (defaultBuildToolBinding.HasWidgetForData(_defaultBuildTool) ? defaultBuildToolBinding.GetWidgetForData(_defaultBuildTool) : defaultBuildToolBinding.GetWidgetForData(DefaultBuildTool.Grab));
		buildBox.AddChild(UITools.WrapInLabeledBox(defaultBuildTool, Strings.KeyString("Settings/Designer/DefaultBuildTool"), 40f));
		defaultBuildTool.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_defaultBuildTool = defaultBuildToolBinding.GetDataForWidget(defaultBuildTool.SelectedWidget);
		};
		DropList rowsOfParts = new DropList();
		rowsOfParts.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/RowsOfPartsTip");
		for (int i = 0; i < 3; i++)
		{
			ListItem li = new ListItem();
			li.Text = (i + 1).ToString();
			rowsOfParts.AddChild(li);
		}
		rowsOfParts.ListBox.Children[Mathx.Clamp(_rowsOfParts, 1, 3) - 1].IsSelected = true;
		buildBox.AddChild(UITools.WrapInLabeledBox(rowsOfParts, Strings.KeyString("Settings/Designer/RowsOfParts"), 40f));
		rowsOfParts.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_rowsOfParts = rowsOfParts.ListBox.Children.IndexOf(rowsOfParts.SelectedWidget) + 1;
		};
		LayoutBox paintBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Designer/PaintLbl"));
		ToggleButton paintAutoRotate = new ToggleButton(ToggleButton.Style.Check);
		paintAutoRotate.TextProvider = Strings.KeyString("Settings/Designer/PaintAutoRotate");
		paintAutoRotate.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/PaintAutoRotateTip");
		paintAutoRotate.Height = 32f;
		paintAutoRotate.IsSelected = _paintAutoRotate;
		paintBox.AddChild(paintAutoRotate);
		paintAutoRotate.SelectionChanged += delegate
		{
			_paintAutoRotate = paintAutoRotate.IsSelected;
		};
		ToggleButton paintAllowOverwrite = new ToggleButton(ToggleButton.Style.Check);
		paintAllowOverwrite.TextProvider = Strings.KeyString("Settings/Designer/PaintAllowOverwrite");
		paintAllowOverwrite.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/PaintAllowOverwriteTip");
		paintAllowOverwrite.Height = 32f;
		paintAllowOverwrite.IsSelected = _paintAllowOverwrite;
		paintBox.AddChild(paintAllowOverwrite);
		paintAllowOverwrite.SelectionChanged += delegate
		{
			_paintAllowOverwrite = paintAllowOverwrite.IsSelected;
		};
		ToggleButton showAutoRemovedDecals = new ToggleButton(ToggleButton.Style.Check);
		showAutoRemovedDecals.TextProvider = Strings.KeyString("Settings/Designer/ShowAutoRemovedDecals");
		showAutoRemovedDecals.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ShowAutoRemovedDecalsTip");
		showAutoRemovedDecals.Height = 32f;
		showAutoRemovedDecals.IsSelected = _showAutoRemovedDecals;
		paintBox.AddChild(showAutoRemovedDecals);
		showAutoRemovedDecals.SelectionChanged += delegate
		{
			_showAutoRemovedDecals = showAutoRemovedDecals.IsSelected;
		};
		DropList defaultDecalTool = new DropList();
		defaultDecalTool.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/DefaultPaintToolTip");
		DataBinder<SelectableButton, DefaultDecalTool> defaultDecalToolBinding = defaultDecalTool.ListBox.Children.BindToData(SELECTABLE_DEFAULT_DECAL_TOOLS, (DefaultDecalTool mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case DefaultDecalTool.Grab:
				listItem.TextProvider = Strings.KeyString("Settings/Designer/PaintGrabTool");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/PaintGrabToolTip");
				break;
			case DefaultDecalTool.Select:
				listItem.TextProvider = Strings.KeyString("Settings/Designer/PaintSelectTool");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/PaintSelectToolTip");
				break;
			}
			return listItem;
		});
		defaultDecalTool.SelectedWidget = (defaultDecalToolBinding.HasWidgetForData(_defaultDecalTool) ? defaultDecalToolBinding.GetWidgetForData(_defaultDecalTool) : defaultDecalToolBinding.GetWidgetForData(DefaultDecalTool.Grab));
		paintBox.AddChild(UITools.WrapInLabeledBox(defaultDecalTool, Strings.KeyString("Settings/Designer/DefaultPaintTool"), 40f));
		defaultDecalTool.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_defaultDecalTool = defaultDecalToolBinding.GetDataForWidget(defaultDecalTool.SelectedWidget);
		};
		LayoutBox crewBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Designer/CrewLbl"));
		ToggleButton crewAutoRotate = new ToggleButton(ToggleButton.Style.Check);
		crewAutoRotate.TextProvider = Strings.KeyString("Settings/Designer/CrewAutoRotate");
		crewAutoRotate.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/CrewAutoRotateTip");
		crewAutoRotate.Height = 32f;
		crewAutoRotate.IsSelected = _crewAutoRotate;
		crewBox.AddChild(crewAutoRotate);
		crewAutoRotate.SelectionChanged += delegate
		{
			_crewAutoRotate = crewAutoRotate.IsSelected;
		};
		LayoutBox resourcesBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Designer/ResourcesLbl"));
		ToggleButton resourcesAutoRotate = new ToggleButton(ToggleButton.Style.Check);
		resourcesAutoRotate.TextProvider = Strings.KeyString("Settings/Designer/ResourcesAutoRotate");
		resourcesAutoRotate.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ResourcesAutoRotateTip");
		resourcesAutoRotate.Height = 32f;
		resourcesAutoRotate.IsSelected = _resourcesAutoRotate;
		resourcesBox.AddChild(resourcesAutoRotate);
		resourcesAutoRotate.SelectionChanged += delegate
		{
			_resourcesAutoRotate = resourcesAutoRotate.IsSelected;
		};
		WidgetRules.AddChildrenLocationTweens(page.Children);
		WidgetRules.AddChildrenLocationTweens(buildBox.Children);
		WidgetRules.AddChildrenLocationTweens(paintBox.Children);
		WidgetRules.AddChildrenLocationTweens(crewBox.Children);
		WidgetRules.AddChildrenLocationTweens(resourcesBox.Children);
	}
}

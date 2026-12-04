using System;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Allows the player to configure what exactly gets loaded when loading a ship's blueprints.
/// </summary>
internal class LoadBlueprintsOptionsDialog : DialogBase
{
	private readonly ToggleButton? _loadPaint;

	private readonly ToggleButton? _loadRoles;

	private readonly DropList? _addOrReplaceRoles;

	private readonly ToggleButton? _loadCrew;

	private readonly ToggleButton? _loadResources;

	private readonly ToggleButton? _loadFlightInfo;

	private readonly ToggleButton? _loadTextInfo;

	/// <summary>
	/// Gets whether the user canceled the load operation.
	/// </summary>
	public bool WasCanceled { get; private set; }

	/// <summary>
	/// Gets whether the player has chosen to also load the ship's paint design.
	/// </summary>
	public bool LoadPaint => _loadPaint?.IsSelected ?? false;

	/// <summary>
	/// Gets whether the player has chosen to also load the ship's crew roles.
	/// </summary>
	public bool LoadRoles => _loadRoles?.IsSelected ?? false;

	/// <summary>
	/// If true, the existing roles should be discarded and replaced with the new roles.
	/// If false, the new roles should be added to the existing roles.
	/// </summary>
	public bool ReplaceExistingRoles => (bool?)_addOrReplaceRoles?.SelectedWidget?.UserData == true;

	/// <summary>
	/// Gets whether the player has chosen to also load the ship's crew assignments.
	/// </summary>
	public bool LoadCrew => _loadCrew?.IsSelected ?? false;

	/// <summary>
	/// Gets whether the player has chosen to also load the ship's resource assignments.
	/// </summary>
	public bool LoadResources => _loadResources?.IsSelected ?? false;

	/// <summary>
	/// Gets whether the player has chosen to also load the ship's flight direction and attack defaults
	/// </summary>
	public bool LoadFlightInfo => _loadFlightInfo?.IsSelected ?? false;

	/// <summary>
	/// Gets whether the player has chosen to also load the ship's title, description, and author
	/// </summary>
	public bool LoadTextInfo => _loadTextInfo?.IsSelected ?? false;

	/// <summary>
	/// Creates a new LoadBlueprintsOptionsDialog.
	/// </summary>
	public LoadBlueprintsOptionsDialog(ITextProvider message, bool allowLoadPaint = true, bool allowLoadRoles = true, bool allowLoadCrew = true, bool allowLoadResources = true, bool allowLoadText = true, bool allowLoadFlightInfo = true)
	{
		LayoutBox outerBox = new LayoutBox();
		outerBox.AnchorRect = AnchorPresets.Center;
		outerBox.X = -250f;
		outerBox.Width = 500f;
		outerBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		outerBox.AutoSize.Anchor = Vector2.Half;
		outerBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		outerBox.Children.BorderPadding = new Borders(10f);
		outerBox.Children.WidgetPadding = new Vector2(10f);
		outerBox.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		AddChild(outerBox);
		Label lbl = new Label();
		lbl.TextProvider = message;
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		lbl.TextRenderer.XmlFormatting = true;
		outerBox.AddChild(lbl);
		outerBox.AddChild(new MenuSeparator());
		if (allowLoadPaint)
		{
			_loadPaint = new ToggleButton(ToggleButton.Style.Check);
			_loadPaint.TextProvider = Strings.KeyString("BuildBox/LoadBlueprintsAlsoPaint");
			_loadPaint.IsSelected = Settings.LoadBlueprintPaint;
			outerBox.AddChild(_loadPaint);
		}
		if (allowLoadRoles)
		{
			LayoutBox rolesBox = new LayoutBox();
			rolesBox.NineSlice.Flags = NineSliceFlags.None;
			rolesBox.Height = ToggleButton.DefaultCheck.Height;
			outerBox.AddChild(rolesBox);
			_loadRoles = new ToggleButton(ToggleButton.Style.Check);
			_loadRoles.TextProvider = Strings.KeyString("BuildBox/LoadBlueprintsAlsoCrewRoles");
			_loadRoles.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_loadRoles.IsSelected = Settings.LoadBlueprintRoles;
			rolesBox.AddChild(_loadRoles);
			_addOrReplaceRoles = new DropList();
			_addOrReplaceRoles.DockMode = DockMode.Right;
			_addOrReplaceRoles.PercentileWidth = 50f;
			_addOrReplaceRoles.SelfActive = _loadRoles.IsSelected;
			_loadRoles.SelectionController.SelectionChanged += delegate
			{
				_addOrReplaceRoles.SelfActive = _loadRoles.IsSelected;
			};
			rolesBox.DockedChildren.Add(_addOrReplaceRoles);
			ListItem addRolesItem = new ListItem
			{
				TextProvider = Strings.KeyString("CrewBox/PasteRolesAdd"),
				UserData = false
			};
			_addOrReplaceRoles.AddChild(addRolesItem);
			ListItem replaceRolesItem = new ListItem
			{
				TextProvider = Strings.KeyString("CrewBox/PasteRolesReplace"),
				UserData = true
			};
			_addOrReplaceRoles.AddChild(replaceRolesItem);
			addRolesItem.IsSelected = !Settings.LoadBlueprintReplaceInsteadOfAdd;
			replaceRolesItem.IsSelected = Settings.LoadBlueprintReplaceInsteadOfAdd;
		}
		if (allowLoadCrew)
		{
			_loadCrew = new ToggleButton(ToggleButton.Style.Check);
			_loadCrew.TextProvider = Strings.KeyString("BuildBox/LoadBlueprintsAlsoCrewAssignments");
			_loadCrew.IsSelected = Settings.LoadBlueprintCrew;
			outerBox.AddChild(_loadCrew);
		}
		if (allowLoadResources)
		{
			_loadResources = new ToggleButton(ToggleButton.Style.Check);
			_loadResources.TextProvider = Strings.KeyString("BuildBox/LoadBlueprintsAlsoResourceAssignments");
			_loadResources.IsSelected = Settings.LoadBlueprintResources;
			outerBox.AddChild(_loadResources);
		}
		if (allowLoadFlightInfo)
		{
			_loadFlightInfo = new ToggleButton(ToggleButton.Style.Check);
			_loadFlightInfo.TextProvider = Strings.KeyString("BuildBox/LoadBlueprintsAlsoFlightInfo");
			_loadFlightInfo.IsSelected = Settings.LoadBlueprintsFlightInfo;
			outerBox.AddChild(_loadFlightInfo);
		}
		if (allowLoadText)
		{
			_loadTextInfo = new ToggleButton(ToggleButton.Style.Check);
			_loadTextInfo.TextProvider = Strings.KeyString("BuildBox/LoadBlueprintsAlsoTextInfo");
			_loadTextInfo.IsSelected = Settings.LoadBlueprintTextInfo;
			outerBox.AddChild(_loadTextInfo);
		}
		outerBox.AddChild(new MenuSeparator());
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.Height = 50f;
		buttonsBox.NineSlice.Flags = NineSliceFlags.None;
		outerBox.Children.Add(buttonsBox);
		Button okayBtn = new Button(WidgetRules.Instance.OkayButton);
		okayBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		okayBtn.Right = -5f;
		okayBtn.TextProvider = Strings.KeyString("Misc/Okay");
		okayBtn.Hotkey = Inputs.General.Confirm;
		okayBtn.Clicked += OnOkayClicked;
		buttonsBox.AddChild(okayBtn);
		Button cancelBtn = new Button();
		cancelBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		buttonsBox.AddChild(cancelBtn);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(outerBox);
	}

	/// <summary>
	/// Called when the user clicks okay.
	/// </summary>
	private void OnOkayClicked(object? sender, EventArgs e)
	{
		UpdateSettings();
		WasCanceled = false;
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the user clicks cancel.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		WasCanceled = true;
		App.Director.PopState(this);
	}

	private void UpdateSettings()
	{
		if (_loadPaint != null)
		{
			Settings.LoadBlueprintPaint = _loadPaint.IsSelected;
		}
		if (_loadRoles != null)
		{
			Settings.LoadBlueprintRoles = _loadRoles.IsSelected;
		}
		if (_addOrReplaceRoles != null)
		{
			Settings.LoadBlueprintReplaceInsteadOfAdd = (bool?)_addOrReplaceRoles?.SelectedWidget?.UserData == true;
		}
		if (_loadCrew != null)
		{
			Settings.LoadBlueprintCrew = _loadCrew.IsSelected;
		}
		if (_loadResources != null)
		{
			Settings.LoadBlueprintResources = _loadResources.IsSelected;
		}
		if (_loadFlightInfo != null)
		{
			Settings.LoadBlueprintsFlightInfo = _loadFlightInfo.IsSelected;
		}
		if (_loadTextInfo != null)
		{
			Settings.LoadBlueprintTextInfo = _loadTextInfo.IsSelected;
		}
	}
}

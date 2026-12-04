using System;
using System.Collections.Generic;
using Cosmoteer.Localization;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains camera settings.
/// </summary>
internal class CameraSettingsTab : SettingsTab
{
	private static readonly List<EdgePanMode> SELECTABLE_EDGE_PAN_MODES = new List<EdgePanMode>
	{
		EdgePanMode.None,
		EdgePanMode.Analog,
		EdgePanMode.EightWay
	};

	private static readonly List<MiniviewCombatMode> SELECTABLE_MINIVIEW_COMBAT_MODES = new List<MiniviewCombatMode>
	{
		MiniviewCombatMode.DontShow,
		MiniviewCombatMode.ShowPlayer,
		MiniviewCombatMode.ShowEnemy,
		MiniviewCombatMode.Auto
	};

	private static readonly List<MiniviewNonCombatMode> SELECTABLE_MINIVIEW_NON_COMBAT_MODES = new List<MiniviewNonCombatMode>
	{
		MiniviewNonCombatMode.DontShow,
		MiniviewNonCombatMode.ShowPlayer,
		MiniviewNonCombatMode.Auto
	};

	private EdgePanMode _edgePanMode = Settings.EdgePanMode;

	private float _edgePanSpeed = Settings.EdgePanSpeed;

	private float _keyPanSpeed = Settings.KeyboardPanSpeed;

	private float _keyZoomSpeed = Settings.KeyboardZoomSpeed;

	private float _keyRotSpeed = Settings.KeyboardRotSpeed;

	private bool _enableMouseWheelZoom = Settings.EnableMouseWheelZoom;

	private float _wheelZoomSpeed = Settings.MouseWheelZoomSpeed;

	private bool _invertWheelZoom = Settings.InvertMouseWheelZoom;

	private bool _wheelZoomAtCursor = Settings.MouseWheelZoomAtCursor;

	private bool _restoreZoom = Settings.RestoreZoomOnToolboxExit;

	private bool _zoomOutOnFtl = Settings.ZoomOutOnFtl;

	private bool _directControlViewFollowsCursor = Settings.DirectControlViewFollowsCursor;

	private bool _directControlAutoZoom = Settings.DirectControlAutoZoomView;

	private bool _directControlAutoRotate = Settings.DirectControlAutoRotateView;

	private bool _directControlLockCameraToShip = Settings.DirectControlLockCameraToShip;

	private bool _autoTrack = Settings.AutoTrackOnScreenShips;

	private bool _stickyFocus = Settings.StickyFocus;

	private bool _showMidpointFocusWidget = Settings.ShowMidpointFocusWidget;

	private bool _rotateMinimap = Settings.RotateMinimap;

	private MiniviewCombatMode _miniviewCombatMode = Settings.MiniviewInCombatMode;

	private MiniviewNonCombatMode _miniviewNonCombatMode = Settings.MiniviewNotInCombatMode;

	private bool _miniviewLockRotation = Settings.MiniviewLockRotation;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (Settings.EdgePanMode == _edgePanMode && Settings.EdgePanSpeed.Equals(_edgePanSpeed) && Settings.KeyboardPanSpeed.Equals(_keyPanSpeed) && Settings.KeyboardZoomSpeed.Equals(_keyZoomSpeed) && !(Settings.KeyboardRotSpeed != _keyRotSpeed) && Settings.EnableMouseWheelZoom == _enableMouseWheelZoom && Settings.MouseWheelZoomSpeed.Equals(_wheelZoomSpeed) && Settings.InvertMouseWheelZoom == _invertWheelZoom && Settings.MouseWheelZoomAtCursor == _wheelZoomAtCursor && Settings.RestoreZoomOnToolboxExit == _restoreZoom && Settings.ZoomOutOnFtl == _zoomOutOnFtl && Settings.DirectControlViewFollowsCursor == _directControlViewFollowsCursor && Settings.DirectControlAutoZoomView == _directControlAutoZoom && Settings.DirectControlAutoRotateView == _directControlAutoRotate && Settings.DirectControlLockCameraToShip == _directControlLockCameraToShip && Settings.AutoTrackOnScreenShips == _autoTrack && Settings.StickyFocus == _stickyFocus && Settings.ShowMidpointFocusWidget == _showMidpointFocusWidget && Settings.RotateMinimap == _rotateMinimap && Settings.MiniviewInCombatMode == _miniviewCombatMode && Settings.MiniviewNotInCombatMode == _miniviewNonCombatMode)
		{
			return Settings.MiniviewLockRotation != _miniviewLockRotation;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.EdgePanMode = _edgePanMode;
		Settings.EdgePanSpeed = _edgePanSpeed;
		Settings.KeyboardPanSpeed = _keyPanSpeed;
		Settings.KeyboardZoomSpeed = _keyZoomSpeed;
		Settings.KeyboardRotSpeed = _keyRotSpeed;
		Settings.EnableMouseWheelZoom = _enableMouseWheelZoom;
		Settings.MouseWheelZoomSpeed = _wheelZoomSpeed;
		Settings.InvertMouseWheelZoom = _invertWheelZoom;
		Settings.MouseWheelZoomAtCursor = _wheelZoomAtCursor;
		Settings.RestoreZoomOnToolboxExit = _restoreZoom;
		Settings.ZoomOutOnFtl = _zoomOutOnFtl;
		Settings.DirectControlViewFollowsCursor = _directControlViewFollowsCursor;
		Settings.DirectControlAutoZoomView = _directControlAutoZoom;
		Settings.DirectControlAutoRotateView = _directControlAutoRotate;
		Settings.DirectControlLockCameraToShip = _directControlLockCameraToShip;
		Settings.AutoTrackOnScreenShips = _autoTrack;
		Settings.StickyFocus = _stickyFocus;
		Settings.ShowMidpointFocusWidget = _showMidpointFocusWidget;
		Settings.RotateMinimap = _rotateMinimap;
		Settings.MiniviewInCombatMode = _miniviewCombatMode;
		Settings.MiniviewNotInCombatMode = _miniviewNonCombatMode;
		Settings.MiniviewLockRotation = _miniviewLockRotation;
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		LayoutBox panBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Camera/PanLbl"));
		DropList edgePanMode = new DropList();
		edgePanMode.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/EdgePanTip");
		DataBinder<SelectableButton, EdgePanMode> edgePanModeBinding = edgePanMode.ListBox.Children.BindToData(SELECTABLE_EDGE_PAN_MODES, (EdgePanMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case EdgePanMode.None:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/EdgePanNone");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/EdgePanNoneTip");
				break;
			case EdgePanMode.Analog:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/EdgePanAnalog");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/EdgePanAnalogTip");
				break;
			case EdgePanMode.EightWay:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/EdgePanEightWay");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/EdgePanEightWayTip");
				break;
			}
			return listItem;
		});
		edgePanMode.SelectedWidget = (edgePanModeBinding.HasWidgetForData(_edgePanMode) ? edgePanModeBinding.GetWidgetForData(Settings.EdgePanMode) : edgePanModeBinding.GetWidgetForData(EdgePanMode.Analog));
		panBox.AddChild(UITools.WrapInLabeledBox(edgePanMode, Strings.KeyString("Settings/Camera/EdgePan"), 40f));
		edgePanMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_edgePanMode = edgePanModeBinding.GetDataForWidget(edgePanMode.SelectedWidget);
		};
		ScrollBar edgePanSpeed = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		edgePanSpeed.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/EdgePanSpeedTip");
		edgePanSpeed.MinValue = 10f;
		edgePanSpeed.MaxValue = 100f;
		edgePanSpeed.Value = _edgePanSpeed;
		SimpleBox edgePanSpeedBox = UITools.WrapInLabeledBox(edgePanSpeed, Strings.KeyString("Settings/Camera/EdgePanSpeed"));
		panBox.AddChild(edgePanSpeedBox);
		edgePanSpeedBox.SelfActive = edgePanModeBinding.GetDataForWidget(edgePanMode.SelectedWidget) != EdgePanMode.None;
		edgePanMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			edgePanSpeedBox.SelfActive = edgePanModeBinding.GetDataForWidget(edgePanMode.SelectedWidget) != EdgePanMode.None;
		};
		edgePanSpeed.ValueChanged += delegate
		{
			_edgePanSpeed = edgePanSpeed.Value;
		};
		ScrollBar keyPanSpeed = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		keyPanSpeed.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/KeyPanSpeedTip");
		keyPanSpeed.MinValue = 10f;
		keyPanSpeed.MaxValue = 100f;
		keyPanSpeed.Value = _keyPanSpeed;
		panBox.AddChild(UITools.WrapInLabeledBox(keyPanSpeed, Strings.KeyString("Settings/Camera/KeyPanSpeed")));
		keyPanSpeed.ValueChanged += delegate
		{
			_keyPanSpeed = keyPanSpeed.Value;
		};
		ScrollBar keyRotSpeed = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		keyRotSpeed.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/KeyRotSpeedTip");
		keyRotSpeed.MinValue = Angle.FromDegrees(10f);
		keyRotSpeed.MaxValue = Angle.FromDegrees(360f);
		keyRotSpeed.Value = _keyRotSpeed;
		panBox.AddChild(UITools.WrapInLabeledBox(keyRotSpeed, Strings.KeyString("Settings/Camera/KeyRotSpeed")));
		keyRotSpeed.ValueChanged += delegate
		{
			_keyRotSpeed = keyRotSpeed.Value;
		};
		LayoutBox zoomBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Camera/ZoomLbl"));
		ScrollBar keyZoomSpeed = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		keyZoomSpeed.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/KeyZoomSpeedTip");
		keyZoomSpeed.MinValue = 1.44f;
		keyZoomSpeed.MaxValue = 100f;
		keyZoomSpeed.Value = _keyZoomSpeed;
		zoomBox.AddChild(UITools.WrapInLabeledBox(keyZoomSpeed, Strings.KeyString("Settings/Camera/KeyZoomSpeed")));
		keyZoomSpeed.ValueChanged += delegate
		{
			_keyZoomSpeed = keyZoomSpeed.Value;
		};
		ToggleButton enableWheelZoom = new ToggleButton(ToggleButton.Style.Check);
		enableWheelZoom.TextProvider = Strings.KeyString("Settings/Camera/EnableMouseWheelZoom");
		enableWheelZoom.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/EnableMouseWheelZoomTip");
		enableWheelZoom.Height = 32f;
		enableWheelZoom.IsSelected = _enableMouseWheelZoom;
		zoomBox.AddChild(enableWheelZoom);
		enableWheelZoom.SelectionChanged += delegate
		{
			_enableMouseWheelZoom = enableWheelZoom.IsSelected;
		};
		ScrollBar wheelZoomSpeed = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		wheelZoomSpeed.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/WheelZoomSpeedTip");
		wheelZoomSpeed.MinValue = 1.03f;
		wheelZoomSpeed.MaxValue = 1.25f;
		wheelZoomSpeed.Value = _wheelZoomSpeed;
		SimpleBox wheelZoomSpeedBox = UITools.WrapInLabeledBox(wheelZoomSpeed, Strings.KeyString("Settings/Camera/WheelZoomSpeed"));
		zoomBox.AddChild(wheelZoomSpeedBox);
		wheelZoomSpeedBox.SelfActive = enableWheelZoom.IsSelected;
		enableWheelZoom.SelectionChanged += delegate
		{
			wheelZoomSpeedBox.SelfActive = enableWheelZoom.IsSelected;
		};
		wheelZoomSpeed.ValueChanged += delegate
		{
			_wheelZoomSpeed = wheelZoomSpeed.Value;
		};
		ToggleButton invertWheelZoom = new ToggleButton(ToggleButton.Style.Check);
		invertWheelZoom.TextProvider = Strings.KeyString("Settings/Camera/InvertWheelZoom");
		invertWheelZoom.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/InvertWheelZoomTip");
		invertWheelZoom.Height = 32f;
		invertWheelZoom.IsSelected = _invertWheelZoom;
		invertWheelZoom.SelfActive = enableWheelZoom.IsSelected;
		enableWheelZoom.SelectionChanged += delegate
		{
			invertWheelZoom.SelfActive = enableWheelZoom.IsSelected;
		};
		zoomBox.AddChild(invertWheelZoom);
		invertWheelZoom.SelectionChanged += delegate
		{
			_invertWheelZoom = invertWheelZoom.IsSelected;
		};
		ToggleButton wheelZoomAtCursor = new ToggleButton(ToggleButton.Style.Check);
		wheelZoomAtCursor.TextProvider = Strings.KeyString("Settings/Camera/WheelZoomAtCursor");
		wheelZoomAtCursor.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/WheelZoomAtCursorTip");
		wheelZoomAtCursor.Height = 32f;
		wheelZoomAtCursor.IsSelected = _wheelZoomAtCursor;
		wheelZoomAtCursor.SelfActive = enableWheelZoom.IsSelected;
		enableWheelZoom.SelectionChanged += delegate
		{
			wheelZoomAtCursor.SelfActive = enableWheelZoom.IsSelected;
		};
		zoomBox.AddChild(wheelZoomAtCursor);
		wheelZoomAtCursor.SelectionChanged += delegate
		{
			_wheelZoomAtCursor = wheelZoomAtCursor.IsSelected;
		};
		ToggleButton restoreZoom = new ToggleButton(ToggleButton.Style.Check);
		restoreZoom.TextProvider = Strings.KeyString("Settings/Camera/RestoreZoomOnToolboxExit");
		restoreZoom.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/RestoreZoomOnToolboxExitTip");
		restoreZoom.Height = 32f;
		restoreZoom.IsSelected = _restoreZoom;
		zoomBox.AddChild(restoreZoom);
		restoreZoom.SelectionChanged += delegate
		{
			_restoreZoom = restoreZoom.IsSelected;
		};
		ToggleButton zoomOutOnFtl = new ToggleButton(ToggleButton.Style.Check);
		zoomOutOnFtl.TextProvider = Strings.KeyString("Settings/Camera/ZoomOutOnFtl");
		zoomOutOnFtl.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/ZoomOutOnFtlTip");
		zoomOutOnFtl.Height = 32f;
		zoomOutOnFtl.IsSelected = _zoomOutOnFtl;
		zoomBox.AddChild(zoomOutOnFtl);
		zoomOutOnFtl.SelectionChanged += delegate
		{
			_zoomOutOnFtl = zoomOutOnFtl.IsSelected;
		};
		LayoutBox focusBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Camera/FocusLbl"));
		ToggleButton autoTrack = new ToggleButton(ToggleButton.Style.Check);
		autoTrack.TextProvider = Strings.KeyString("Settings/Camera/AutoTrack");
		autoTrack.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/AutoTrackTip");
		autoTrack.Height = 32f;
		autoTrack.IsSelected = _autoTrack;
		focusBox.AddChild(autoTrack);
		autoTrack.SelectionChanged += delegate
		{
			_autoTrack = autoTrack.IsSelected;
		};
		ToggleButton stickyFocus = new ToggleButton(ToggleButton.Style.Check);
		stickyFocus.TextProvider = Strings.KeyString("Settings/Camera/StickyFocus");
		stickyFocus.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/StickyFocusTip");
		stickyFocus.Height = 32f;
		stickyFocus.IsSelected = _stickyFocus;
		focusBox.AddChild(stickyFocus);
		stickyFocus.SelectionChanged += delegate
		{
			_stickyFocus = stickyFocus.IsSelected;
		};
		ToggleButton midpointFocus = new ToggleButton(ToggleButton.Style.Check);
		midpointFocus.TextProvider = Strings.KeyString("Settings/Camera/ShowMidpointFocusWidget");
		midpointFocus.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/ShowMidpointFocusWidgetTip");
		midpointFocus.Height = 32f;
		midpointFocus.IsSelected = _showMidpointFocusWidget;
		focusBox.AddChild(midpointFocus);
		midpointFocus.SelectionChanged += delegate
		{
			_showMidpointFocusWidget = midpointFocus.IsSelected;
		};
		LayoutBox dcmBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Camera/DirectControlLbl"));
		ToggleButton directControlLockCameraToShip = new ToggleButton(ToggleButton.Style.Check);
		directControlLockCameraToShip.TextProvider = Strings.KeyString("Settings/Camera/DirectControlLockCameraToShip");
		directControlLockCameraToShip.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/DirectControlLockCameraToShipTip");
		directControlLockCameraToShip.Height = 32f;
		directControlLockCameraToShip.IsSelected = _directControlLockCameraToShip;
		dcmBox.AddChild(directControlLockCameraToShip);
		directControlLockCameraToShip.SelectionChanged += delegate
		{
			_directControlLockCameraToShip = directControlLockCameraToShip.IsSelected;
		};
		ToggleButton followCursor = new ToggleButton(ToggleButton.Style.Check);
		followCursor.TextProvider = Strings.KeyString("Settings/Camera/DirectControlViewFollowsCursor");
		followCursor.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/DirectControlViewFollowsCursorTip");
		followCursor.Height = 32f;
		followCursor.IsSelected = _directControlViewFollowsCursor;
		followCursor.SelfActive = directControlLockCameraToShip.IsSelected;
		dcmBox.AddChild(followCursor);
		directControlLockCameraToShip.SelectionChanged += delegate
		{
			followCursor.SelfActive = directControlLockCameraToShip.IsSelected;
		};
		followCursor.SelectionChanged += delegate
		{
			_directControlViewFollowsCursor = followCursor.IsSelected;
		};
		ToggleButton autoZoom = new ToggleButton(ToggleButton.Style.Check);
		autoZoom.TextProvider = Strings.KeyString("Settings/Camera/DirectControlAutoZoom");
		autoZoom.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/DirectControlAutoZoomTip");
		autoZoom.Height = 32f;
		autoZoom.IsSelected = _directControlAutoZoom;
		autoZoom.SelfActive = directControlLockCameraToShip.IsSelected;
		dcmBox.AddChild(autoZoom);
		directControlLockCameraToShip.SelectionChanged += delegate
		{
			autoZoom.SelfActive = directControlLockCameraToShip.IsSelected;
		};
		autoZoom.SelectionChanged += delegate
		{
			_directControlAutoZoom = autoZoom.IsSelected;
		};
		ToggleButton autoRotate = new ToggleButton(ToggleButton.Style.Check);
		autoRotate.TextProvider = Strings.KeyString("Settings/Camera/DirectControlAutoRotate");
		autoRotate.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/DirectControlAutoRotateTip");
		autoRotate.Height = 32f;
		autoRotate.IsSelected = _directControlAutoRotate;
		autoRotate.SelfActive = directControlLockCameraToShip.IsSelected;
		dcmBox.AddChild(autoRotate);
		directControlLockCameraToShip.SelectionChanged += delegate
		{
			autoRotate.SelfActive = directControlLockCameraToShip.IsSelected;
		};
		autoRotate.SelectionChanged += delegate
		{
			_directControlAutoRotate = autoRotate.IsSelected;
		};
		LayoutBox minimapBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Camera/MinimapLbl"));
		ToggleButton rotateMinimap = new ToggleButton(ToggleButton.Style.Check);
		rotateMinimap.TextProvider = Strings.KeyString("Settings/Camera/RotateMinimap");
		rotateMinimap.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/RotateMinimapTip");
		rotateMinimap.Height = 32f;
		rotateMinimap.IsSelected = _rotateMinimap;
		minimapBox.AddChild(rotateMinimap);
		rotateMinimap.SelectionChanged += delegate
		{
			_rotateMinimap = rotateMinimap.IsSelected;
		};
		LayoutBox miniviewBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Camera/MiniviewLbl"));
		DropList miniviewCombatMode = new DropList();
		miniviewCombatMode.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatModeLblTip");
		DataBinder<SelectableButton, MiniviewCombatMode> miniviewCombatModeBinding = miniviewCombatMode.ListBox.Children.BindToData(SELECTABLE_MINIVIEW_COMBAT_MODES, (MiniviewCombatMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case MiniviewCombatMode.DontShow:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/DontShow");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/DontShowTip");
				break;
			case MiniviewCombatMode.ShowPlayer:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/ShowPlayer");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/ShowPlayerTip");
				break;
			case MiniviewCombatMode.ShowEnemy:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/ShowEnemy");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/ShowEnemyTip");
				break;
			case MiniviewCombatMode.Auto:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/Auto");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewCombatMode/AutoTip");
				break;
			default:
				throw new ArgumentOutOfRangeException("mode", mode, null);
			}
			return listItem;
		});
		miniviewCombatMode.SelectedWidget = (miniviewCombatModeBinding.HasWidgetForData(_miniviewCombatMode) ? miniviewCombatModeBinding.GetWidgetForData(_miniviewCombatMode) : miniviewCombatModeBinding.GetWidgetForData(MiniviewCombatMode.Auto));
		miniviewBox.AddChild(UITools.WrapInLabeledBox(miniviewCombatMode, Strings.KeyString("Settings/Camera/MiniviewCombatModeLbl"), 40f));
		miniviewCombatMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_miniviewCombatMode = miniviewCombatModeBinding.GetDataForWidget(miniviewCombatMode.SelectedWidget);
		};
		DropList miniviewNonCombatMode = new DropList();
		miniviewNonCombatMode.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewNonCombatModeLblTip");
		DataBinder<SelectableButton, MiniviewNonCombatMode> miniviewNonCombatModeBinding = miniviewNonCombatMode.ListBox.Children.BindToData(SELECTABLE_MINIVIEW_NON_COMBAT_MODES, (MiniviewNonCombatMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case MiniviewNonCombatMode.DontShow:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/MiniviewNonCombatMode/DontShow");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewNonCombatMode/DontShowTip");
				break;
			case MiniviewNonCombatMode.ShowPlayer:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/MiniviewNonCombatMode/ShowPlayer");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewNonCombatMode/ShowPlayerTip");
				break;
			case MiniviewNonCombatMode.Auto:
				listItem.TextProvider = Strings.KeyString("Settings/Camera/MiniviewNonCombatMode/Auto");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewNonCombatMode/AutoTip");
				break;
			default:
				throw new ArgumentOutOfRangeException("mode", mode, null);
			}
			return listItem;
		});
		miniviewNonCombatMode.SelectedWidget = (miniviewNonCombatModeBinding.HasWidgetForData(_miniviewNonCombatMode) ? miniviewNonCombatModeBinding.GetWidgetForData(_miniviewNonCombatMode) : miniviewNonCombatModeBinding.GetWidgetForData(MiniviewNonCombatMode.Auto));
		miniviewBox.AddChild(UITools.WrapInLabeledBox(miniviewNonCombatMode, Strings.KeyString("Settings/Camera/MiniviewNonCombatModeLbl"), 40f));
		miniviewNonCombatMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_miniviewNonCombatMode = miniviewNonCombatModeBinding.GetDataForWidget(miniviewNonCombatMode.SelectedWidget);
		};
		ToggleButton miniviewLockRotation = new ToggleButton(ToggleButton.Style.Check);
		miniviewLockRotation.TextProvider = Strings.KeyString("Settings/Camera/MiniviewLockRotation");
		miniviewLockRotation.ToolTips.TextProvider = Strings.KeyString("Settings/Camera/MiniviewLockRotationTip");
		miniviewLockRotation.Height = 32f;
		miniviewLockRotation.IsSelected = _miniviewLockRotation;
		miniviewBox.AddChild(miniviewLockRotation);
		miniviewLockRotation.SelectionChanged += delegate
		{
			_miniviewLockRotation = miniviewLockRotation.IsSelected;
		};
		WidgetRules.AddChildrenLocationTweens(page.Children);
		WidgetRules.AddChildrenLocationTweens(panBox.Children);
		WidgetRules.AddChildrenLocationTweens(zoomBox.Children);
		WidgetRules.AddChildrenLocationTweens(focusBox.Children);
		WidgetRules.AddChildrenLocationTweens(miniviewBox.Children);
	}
}

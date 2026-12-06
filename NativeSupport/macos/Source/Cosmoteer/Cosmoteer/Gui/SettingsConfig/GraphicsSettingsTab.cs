using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Backgrounds;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Toggles;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Windows;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains graphics settings.
/// </summary>
internal class GraphicsSettingsTab : SettingsTab
{
	private static readonly List<WindowMode> SELECTABLE_WINDOW_MODES = new List<WindowMode>
	{
		WindowMode.BorderlessFullScreen,
		WindowMode.ExclusiveFullScreen,
		WindowMode.ResizableWindow
	};

	private static readonly List<VSyncMode> SELECTABLE_VSYNC_MODES = new List<VSyncMode>
	{
		VSyncMode.Off,
		VSyncMode.OnDoubleBuffered,
		VSyncMode.OnTripleBuffered
	};

	private static readonly List<DpiScaleMode> SELECTABLE_DPI_MODES = new List<DpiScaleMode>
	{
		DpiScaleMode.Dpi100,
		DpiScaleMode.Dpi125,
		DpiScaleMode.Dpi150,
		DpiScaleMode.Dpi175,
		DpiScaleMode.Dpi200,
		DpiScaleMode.Dpi250,
		DpiScaleMode.Dpi300
	};

	private static readonly List<FpsTargetMode> SELECTABLE_TARGET_FPS_MODES = new List<FpsTargetMode>
	{
		FpsTargetMode.FpsTarget0,
		FpsTargetMode.FpsTarget30,
		FpsTargetMode.FpsTarget60
	};

	private static readonly List<float> SELECTABLE_RESOLUTION_SCALES = new List<float> { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 1.75f, 2f, 3f, 4f };

	private static readonly List<float> SELECTABLE_PLANET_RESOLUTION_SCALES = new List<float> { 0.5f, 1f, 2f };

	private static readonly List<GridRenderer.GridStyle> SELECTABLE_GRID_STYLES = new List<GridRenderer.GridStyle>
	{
		GridRenderer.GridStyle.Crosses,
		GridRenderer.GridStyle.Lines,
		GridRenderer.GridStyle.Off
	};

	private const float MIN_FPS_LIMIT = 30f;

	private const float DEFAULT_FPS_LIMIT = 100f;

	private const float MIN_FPS_LIMIT_UNFOCUSED = 10f;

	private const float DEFAULT_FPS_LIMIT_UNFOCUSED = 100f;

	private WindowMode _windowMode = App.Window.WindowMode;

	private int _monitorIndex = App.Window.MonitorIndex;

	private ScreenMode _fullscreenMode = App.Window.FullScreenMode;

	private VSyncMode _vsyncMode = App.Window.VSync;

	private DpiScaleMode _dpiScaleMode = Settings.DpiScaleMode;

	private bool _lockCursor = Settings.LockCursor;

	private FpsTargetMode _targetFps = Settings.TargetFps;

	private float _resScale = Settings.ResolutionScale;

	private float _planetResScale = Settings.PlanetResolutionScale;

	private bool _fpsLimitEnabled = App.Window.FpsLimit.HasValue;

	private float _fpsLimitValue = App.Window.FpsLimit ?? 100f;

	private bool _fpsLimitUnfocusedEnabled = App.Window.UnfocusedFpsLimit.HasValue;

	private float _fpsLimitUnfocusedValue = App.Window.UnfocusedFpsLimit ?? 100f;

	private bool _animateBackgrounds = Settings.AnimateBackgrounds;

	private bool _fancyLighting = Settings.FancyLighting;

	private bool _fancyParticles = Settings.FancyParticles;

	private bool _fancyNebulas = Settings.FancyNebulas;

	private bool _uncompressedTextures = Settings.UncompressedTextures;

	private GridRenderer.GridStyle _backgroundGridStyle = Settings.BackgroundGridStyle;

	private bool _screenShake = Settings.ScreenShake;

	private LanguageInfo _originalLang = Strings.CurrentLanguage;

	private bool _originalUIEffects = Settings.FancyUIEffects;

	private bool _originalUIAnimations = Settings.UIAnimations;

	private int _originalPostShader = Settings.PostShaderIndex;

	/// <summary>
	/// Gets whether any of the modified settings require the game to be restarted.
	/// </summary>
	public override bool RequiresRestart => _uncompressedTextures != Settings.UncompressedTextures;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (App.Window.WindowMode == _windowMode && App.Window.MonitorIndex == _monitorIndex && !(App.Window.FullScreenMode != _fullscreenMode) && App.Window.VSync == _vsyncMode && Settings.DpiScaleMode == _dpiScaleMode && Settings.LockCursor == _lockCursor && Settings.TargetFps == _targetFps && Settings.ResolutionScale.Equals(_resScale) && Settings.PlanetResolutionScale.Equals(_planetResScale) && App.Window.FpsLimit.Equals(_fpsLimitEnabled ? ((object)_fpsLimitValue) : null) && App.Window.UnfocusedFpsLimit.Equals(_fpsLimitUnfocusedEnabled ? ((object)_fpsLimitUnfocusedValue) : null) && Settings.AnimateBackgrounds == _animateBackgrounds && Settings.FancyLighting == _fancyLighting && Settings.FancyParticles == _fancyParticles && Settings.FancyNebulas == _fancyNebulas && Settings.UncompressedTextures == _uncompressedTextures && Settings.BackgroundGridStyle == _backgroundGridStyle && Settings.ScreenShake == _screenShake && _originalLang == Strings.CurrentLanguage && _originalUIEffects == Settings.FancyUIEffects && _originalUIAnimations == Settings.UIAnimations)
		{
			return _originalPostShader != Settings.PostShaderIndex;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		App.Window.ApplyDisplaySettings(_windowMode, _monitorIndex, _fullscreenMode, _vsyncMode);
		Settings.DpiScaleMode = _dpiScaleMode;
		Settings.LockCursor = _lockCursor;
		Settings.TargetFps = _targetFps;
		Settings.ResolutionScale = _resScale;
		Settings.PlanetResolutionScale = _planetResScale;
		App.Window.FpsLimit = (_fpsLimitEnabled ? new float?(_fpsLimitValue) : ((float?)null));
		App.Window.UnfocusedFpsLimit = (_fpsLimitUnfocusedEnabled ? new float?(_fpsLimitUnfocusedValue) : ((float?)null));
		Settings.AnimateBackgrounds = _animateBackgrounds;
		Settings.FancyLighting = _fancyLighting;
		Settings.FancyParticles = _fancyParticles;
		Settings.FancyNebulas = _fancyNebulas;
		Settings.UncompressedTextures = _uncompressedTextures;
		Settings.BackgroundGridStyle = _backgroundGridStyle;
		Settings.ScreenShake = _screenShake;
		_originalLang = Strings.CurrentLanguage;
		_originalUIEffects = Settings.FancyUIEffects;
		_originalUIAnimations = Settings.UIAnimations;
		_originalPostShader = Settings.PostShaderIndex;
	}

	/// <summary>
	/// Reverts an already-applied settings.
	/// </summary>
	public override void RevertSettings()
	{
		Strings.LoadLanguage(_originalLang);
		Settings.FancyUIEffects = _originalUIEffects;
		Settings.UIAnimations = _originalUIAnimations;
		Settings.PostShaderIndex = _originalPostShader;
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		LayoutBox displayBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Graphics/DisplayLbl"));
		DropList language = new DropList();
		language.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/LanguageTip");
		DataBinder<SelectableButton, LanguageInfo> languageBinding = language.ListBox.Children.BindToData(Strings.GetAvailableLanguages(), (LanguageInfo lang) => new ListItem
		{
			Text = lang.Name
		});
		language.SelectedWidget = languageBinding.GetWidgetForData(Strings.CurrentLanguage);
		displayBox.AddChild(UITools.WrapInLabeledBox(language, Strings.KeyString("Settings/Graphics/Language"), 40f));
		language.ListBox.SelectionManager.WidgetSelected += delegate
		{
			LanguageInfo dataForWidget = languageBinding.GetDataForWidget(language.SelectedWidget);
			Strings.LoadLanguage(dataForWidget);
		};
		DropList windowMode = new DropList();
		windowMode.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/WindowModeTip");
		DataBinder<SelectableButton, WindowMode> windowModeBinding = windowMode.ListBox.Children.BindToData(SELECTABLE_WINDOW_MODES, (WindowMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case WindowMode.ExclusiveFullScreen:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/ExclusiveFullScreen");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/ExclusiveFullScreenTip");
				break;
			case WindowMode.ResizableWindow:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/ResizableWindow");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/ResizableWindowTip");
				break;
			case WindowMode.BorderlessFullScreen:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/BorderlessFullScreen");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/BorderlessFullScreenTip");
				break;
			}
			return listItem;
		});
		windowMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_windowMode = windowModeBinding.GetDataForWidget(windowMode.SelectedWidget);
		};
		displayBox.AddChild(UITools.WrapInLabeledBox(windowMode, Strings.KeyString("Settings/Graphics/WindowMode"), 40f));
		DropList monitor = new DropList();
		monitor.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/MonitorTip");
		monitor.StateNormalTextRenderer.OversizeMode = OversizeMode.None;
		monitor.StateNormalTextRenderer.HAlignment = HAlignment.Left;
		monitor.StateNormalTextRenderer.Clip = true;
		monitor.StateHighlightedTextRenderer.OversizeMode = OversizeMode.None;
		monitor.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
		monitor.StateHighlightedTextRenderer.Clip = true;
		monitor.StatePressedTextRenderer.OversizeMode = OversizeMode.None;
		monitor.StatePressedTextRenderer.HAlignment = HAlignment.Left;
		monitor.StatePressedTextRenderer.Clip = true;
		monitor.StateDisabledTextRenderer.OversizeMode = OversizeMode.None;
		monitor.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
		monitor.StateDisabledTextRenderer.Clip = true;
		MonitorInfo[] availableMonitors = App.Window.GetAvailableMonitors();
		if (availableMonitors.Length > 0 && !availableMonitors.Any(m => m.MonitorIndex == _monitorIndex))
			_monitorIndex = availableMonitors[0].MonitorIndex;
		for (int num = 0; num < availableMonitors.Length; num++)
		{
			MonitorInfo mi = availableMonitors[num];
			ListItem li = new ListItem();
			li.Text = mi.ToString();
			monitor.AddChild(li);
			if (mi.MonitorIndex == _monitorIndex)
			{
				li.IsSelected = true;
			}
		}
		SimpleBox fullscreenMonitorBox = UITools.WrapInLabeledBox(monitor, Strings.KeyString("Settings/Graphics/Monitor"), 40f);
		displayBox.AddChild(fullscreenMonitorBox);
		ListDataSource<IntVector2> resolutions = new ListDataSource<IntVector2>((from sm in GetMonitorScreenModes(_monitorIndex)
			select sm.Resolution).Distinct());
		DropList fullscreenResolution = new DropList();
		fullscreenResolution.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/ResolutionTip");
		DataBinder<SelectableButton, IntVector2> fullscreenResolutionBinding = fullscreenResolution.ListBox.Children.BindToData((IDataSource<IntVector2>)resolutions, (DataBinder<SelectableButton, IntVector2>.WidgetCreator)((IntVector2 res) => new ListItem
		{
			TextProvider = Strings.KeyStringFmt("Settings/Graphics/ResolutionFmt", res.X, res.Y)
		}), (DataBinder<SelectableButton, IntVector2>.WidgetUpdater?)null);
		if (resolutions.Count > 0)
		{
			fullscreenResolution.SelectedWidget = (fullscreenResolutionBinding.HasWidgetForData(_fullscreenMode.Resolution) ? fullscreenResolutionBinding.GetWidgetForData(_fullscreenMode.Resolution) : fullscreenResolutionBinding.GetWidgetForData(resolutions.First()));
		}
		SimpleBox fullscreenResolutionBox = UITools.WrapInLabeledBox(fullscreenResolution, Strings.KeyString("Settings/Graphics/Resolution"), 40f);
		displayBox.AddChild(fullscreenResolutionBox);
		monitor.ListBox.SelectionManager.WidgetSelected += delegate
		{
			int selection = monitor.ListBox.Children.IndexOf(monitor.SelectedWidget);
			if ((uint)selection >= (uint)availableMonitors.Length)
				return;
			_monitorIndex = availableMonitors[selection].MonitorIndex;
			resolutions.Clear();
			resolutions.AddRange((from sm in GetMonitorScreenModes(_monitorIndex)
				select sm.Resolution).Distinct());
			fullscreenResolution.SelectedWidget = resolutions.Count == 0 ? null :
				fullscreenResolutionBinding.GetWidgetForData(resolutions.Contains(_fullscreenMode.Resolution) ? _fullscreenMode.Resolution : resolutions.First());
		};
		IntVector2 initialResolution = fullscreenResolution.SelectedWidget is { } selectedResolution
			? fullscreenResolutionBinding.GetDataForWidget(selectedResolution) : IntVector2.Zero;
		ListDataSource<int> refreshRates = new ListDataSource<int>(from sm in GetMonitorScreenModes(_monitorIndex)
			where sm.Resolution == initialResolution
			select sm.RefreshRate);
		DropList fullscreenRefreshRate = new DropList();
		fullscreenRefreshRate.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/RefreshRateTip");
		DataBinder<SelectableButton, int> fullscreenRefreshRateBinding = fullscreenRefreshRate.ListBox.Children.BindToData((IDataSource<int>)refreshRates, (DataBinder<SelectableButton, int>.WidgetCreator)((int rr) => new ListItem
		{
			TextProvider = Strings.KeyStringFmt("Settings/Graphics/RefreshRateFmt", rr)
		}), (DataBinder<SelectableButton, int>.WidgetUpdater?)null);
		if (refreshRates.Count > 0)
		{
			fullscreenRefreshRate.SelectedWidget = (fullscreenRefreshRateBinding.HasWidgetForData(_fullscreenMode.RefreshRate) ? fullscreenRefreshRateBinding.GetWidgetForData(_fullscreenMode.RefreshRate) : fullscreenRefreshRateBinding.GetWidgetForData(refreshRates.Last()));
		}
		SimpleBox fullscreenRefreshRateBox = UITools.WrapInLabeledBox(fullscreenRefreshRate, Strings.KeyString("Settings/Graphics/RefreshRate"), 40f);
		displayBox.AddChild(fullscreenRefreshRateBox);
		fullscreenRefreshRate.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_fullscreenMode.RefreshRate = fullscreenRefreshRateBinding.GetDataForWidget(fullscreenRefreshRate.SelectedWidget);
		};
		fullscreenResolution.ListBox.SelectionManager.WidgetSelected += delegate
		{
			if (fullscreenResolution.SelectedWidget is not { } widget)
				return;
			IntVector2 resolution = fullscreenResolutionBinding.GetDataForWidget(widget);
			_fullscreenMode.Resolution = resolution;
			refreshRates.Clear();
			refreshRates.AddRange(from sm in GetMonitorScreenModes(_monitorIndex)
				where sm.Resolution == resolution
				select sm.RefreshRate);
			fullscreenRefreshRate.SelectedWidget = refreshRates.Count == 0 ? null :
				fullscreenRefreshRateBinding.GetWidgetForData(refreshRates.Contains(_fullscreenMode.RefreshRate) ? _fullscreenMode.RefreshRate : refreshRates.Last());
		};
		DropList vSync = new DropList();
		vSync.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/VSyncTip");
		DataBinder<SelectableButton, VSyncMode> vSyncBinding = vSync.ListBox.Children.BindToData(SELECTABLE_VSYNC_MODES, (VSyncMode mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case VSyncMode.Off:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/VSyncOff");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/VSyncOffTip");
				break;
			case VSyncMode.OnDoubleBuffered:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/VSyncOn");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/VSyncOnTip");
				break;
			case VSyncMode.OnTripleBuffered:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/VSyncTriBuf");
				listItem.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/VSyncTriBufTip");
				break;
			}
			return listItem;
		});
		displayBox.AddChild(UITools.WrapInLabeledBox(vSync, Strings.KeyString("Settings/Graphics/VSync"), 40f));
		vSync.SelectedWidget = (vSyncBinding.HasWidgetForData(_vsyncMode) ? vSyncBinding.GetWidgetForData(_vsyncMode) : vSyncBinding.GetWidgetForData(VSyncMode.Off));
		vSync.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_vsyncMode = vSyncBinding.GetDataForWidget(vSync.SelectedWidget);
		};
		DropList dpiMode = new DropList();
		dpiMode.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/DpiScalingTip");
		DataBinder<SelectableButton, DpiScaleMode> dpiModeBinding = dpiMode.ListBox.Children.BindToData(SELECTABLE_DPI_MODES, (DpiScaleMode mode) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = Strings.KeyString($"Settings/Graphics/{mode}");
			listItem.ToolTips.InputDisabledTextProvider = Strings.KeyString("Settings/Graphics/DpiScaleDisabledTip");
			return listItem;
		});
		displayBox.AddChild(UITools.WrapInLabeledBox(dpiMode, Strings.KeyString("Settings/Graphics/DpiScaling"), 40f));
		bool isAutoSelectingDpiWidget = false;
		dpiMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			if (!isAutoSelectingDpiWidget)
			{
				_dpiScaleMode = dpiModeBinding.GetDataForWidget(dpiMode.SelectedWidget);
			}
		};
		ToggleButton lockCursor = new ToggleButton(ToggleButton.Style.Check);
		lockCursor.TextProvider = Strings.KeyString("Settings/Graphics/LockCursor");
		lockCursor.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/LockCursorTip");
		lockCursor.ToolTips.InputDisabledTextProvider = lockCursor.ToolTips.TextProvider;
		lockCursor.DeselectedDisabledNineSlice.CopySettingsFrom(lockCursor.SelectedDisabledNineSlice);
		lockCursor.Height = 32f;
		lockCursor.SelfInputActive = _windowMode != WindowMode.ExclusiveFullScreen;
		lockCursor.IsSelected = _lockCursor;
		displayBox.AddChild(lockCursor);
		lockCursor.SelectionChanged += delegate
		{
			_lockCursor = lockCursor.IsSelected;
		};
		windowMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			WindowMode dataForWidget = windowModeBinding.GetDataForWidget(windowMode.SelectedWidget);
			fullscreenResolutionBox.SelfActive = dataForWidget == WindowMode.ExclusiveFullScreen;
			fullscreenRefreshRateBox.SelfActive = dataForWidget == WindowMode.ExclusiveFullScreen;
			fullscreenMonitorBox.SelfActive = dataForWidget != WindowMode.ResizableWindow;
			lockCursor.SelfInputActive = dataForWidget != WindowMode.ExclusiveFullScreen;
		};
		windowMode.SelectedWidget = (windowModeBinding.HasWidgetForData(_windowMode) ? windowModeBinding.GetWidgetForData(_windowMode) : windowModeBinding.GetWidgetForData(WindowMode.ResizableWindow));
		_OnRefreshDpiScaling(null, null);
		LayoutBox perfBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Graphics/PerformanceLbl"));
		DropList targetFps = new DropList();
		targetFps.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/FpsTargetTip");
		DataBinder<SelectableButton, FpsTargetMode> targetFpsBinding = targetFps.ListBox.Children.BindToData(SELECTABLE_TARGET_FPS_MODES, (FpsTargetMode mode) => new ListItem
		{
			TextProvider = Strings.KeyString($"Settings/Graphics/{mode}")
		});
		perfBox.AddChild(UITools.WrapInLabeledBox(targetFps, Strings.KeyString("Settings/Graphics/FpsTarget")));
		targetFps.SelectedWidget = (targetFpsBinding.HasWidgetForData(_targetFps) ? targetFpsBinding.GetWidgetForData(_targetFps) : targetFpsBinding.GetWidgetForData(FpsTargetMode.FpsTarget30));
		targetFps.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_targetFps = targetFpsBinding.GetDataForWidget(targetFps.SelectedWidget);
		};
		Label targetFpsWarning = new Label();
		targetFpsWarning.TextProvider = Strings.KeyString("Settings/Graphics/FpsTargetWarning");
		targetFpsWarning.TextRenderer.XmlFormatting = true;
		targetFpsWarning.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		perfBox.AddChild(targetFpsWarning);
		vSync.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_RefreshTargetFpsWarning();
		};
		targetFps.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_RefreshTargetFpsWarning();
		};
		_RefreshTargetFpsWarning();
		DropList resScale = new DropList();
		resScale.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/ResolutionScaleTip");
		DataBinder<SelectableButton, float> resScaleBinding = resScale.ListBox.Children.BindToData(SELECTABLE_RESOLUTION_SCALES, (float scale) => new ListItem
		{
			TextProvider = Strings.KeyStringFmt("Settings/Graphics/ResolutionScaleFmt", scale * 100f)
		});
		perfBox.AddChild(UITools.WrapInLabeledBox(resScale, Strings.KeyString("Settings/Graphics/ResolutionScale")));
		resScale.SelectedWidget = (resScaleBinding.HasWidgetForData(_resScale) ? resScaleBinding.GetWidgetForData(_resScale) : null);
		resScale.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_resScale = resScaleBinding.GetDataForWidget(resScale.SelectedWidget);
		};
		DropList planetResScale = new DropList();
		planetResScale.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/PlanetResolutionScaleTip");
		DataBinder<SelectableButton, float> planetResScaleBinding = planetResScale.ListBox.Children.BindToData(SELECTABLE_PLANET_RESOLUTION_SCALES, (float scale) => new ListItem
		{
			TextProvider = Strings.KeyStringFmt("Settings/Graphics/ResolutionScaleFmt", scale * 100f)
		});
		perfBox.AddChild(UITools.WrapInLabeledBox(planetResScale, Strings.KeyString("Settings/Graphics/PlanetResolutionScale")));
		planetResScale.SelectedWidget = (planetResScaleBinding.HasWidgetForData(_planetResScale) ? planetResScaleBinding.GetWidgetForData(_planetResScale) : null);
		planetResScale.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_planetResScale = planetResScaleBinding.GetDataForWidget(planetResScale.SelectedWidget);
		};
		ToggleButton animateBackgrounds = new ToggleButton(ToggleButton.Style.Check);
		animateBackgrounds.TextProvider = Strings.KeyString("Settings/Graphics/AnimateBackgrounds");
		animateBackgrounds.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/AnimateBackgroundsTip");
		animateBackgrounds.Height = 32f;
		animateBackgrounds.IsSelected = _animateBackgrounds;
		perfBox.AddChild(animateBackgrounds);
		animateBackgrounds.SelectionChanged += delegate
		{
			_animateBackgrounds = animateBackgrounds.IsSelected;
		};
		ToggleButton fancyLighting = new ToggleButton(ToggleButton.Style.Check);
		fancyLighting.TextProvider = Strings.KeyString("Settings/Graphics/FancyLighting");
		fancyLighting.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/FancyLightingTip");
		fancyLighting.Height = 32f;
		fancyLighting.IsSelected = _fancyLighting;
		perfBox.AddChild(fancyLighting);
		fancyLighting.SelectionChanged += delegate
		{
			_fancyLighting = fancyLighting.IsSelected;
		};
		ToggleButton fancyParticles = new ToggleButton(ToggleButton.Style.Check);
		fancyParticles.TextProvider = Strings.KeyString("Settings/Graphics/FancyParticles");
		fancyParticles.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/FancyParticlesTip");
		fancyParticles.Height = 32f;
		fancyParticles.IsSelected = _fancyParticles;
		perfBox.AddChild(fancyParticles);
		fancyParticles.SelectionChanged += delegate
		{
			_fancyParticles = fancyParticles.IsSelected;
		};
		ToggleButton fancyUIEffects = new ToggleButton(ToggleButton.Style.Check);
		fancyUIEffects.TextProvider = Strings.KeyString("Settings/Graphics/FancyUIEffects");
		fancyUIEffects.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/FancyUIEffectsTip");
		fancyUIEffects.Height = 32f;
		fancyUIEffects.IsSelected = Settings.FancyUIEffects;
		perfBox.AddChild(fancyUIEffects);
		fancyUIEffects.SelectionChanged += delegate
		{
			Settings.FancyUIEffects = fancyUIEffects.IsSelected;
		};
		ToggleButton fancyNebulas = new ToggleButton(ToggleButton.Style.Check);
		fancyNebulas.TextProvider = Strings.KeyString("Settings/Graphics/FancyNebulas");
		fancyNebulas.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/FancyNebulasTip");
		fancyNebulas.Height = 32f;
		fancyNebulas.IsSelected = _fancyNebulas;
		perfBox.AddChild(fancyNebulas);
		fancyNebulas.SelectionChanged += delegate
		{
			_fancyNebulas = fancyNebulas.IsSelected;
		};
		ToggleButton uncompressedTextures = new ToggleButton(ToggleButton.Style.Check);
		uncompressedTextures.TextProvider = Strings.KeyString("Settings/Graphics/UncompressedTextures");
		uncompressedTextures.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/UncompressedTexturesTip");
		uncompressedTextures.Height = 32f;
		uncompressedTextures.IsSelected = _uncompressedTextures;
		perfBox.AddChild(uncompressedTextures);
		uncompressedTextures.SelectionChanged += delegate
		{
			_uncompressedTextures = uncompressedTextures.IsSelected;
		};
		ToggleButton limitFps = new ToggleButton(ToggleButton.Style.Check);
		limitFps.TextProvider = Strings.KeyString("Settings/Graphics/LimitFps");
		limitFps.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/LimitFpsTip");
		limitFps.Height = 32f;
		limitFps.IsSelected = _fpsLimitEnabled;
		perfBox.AddChild(limitFps);
		limitFps.SelectionChanged += delegate
		{
			_fpsLimitEnabled = limitFps.IsSelected;
		};
		LayoutBox fpsLimitBox = new LayoutBox();
		fpsLimitBox.Height = 28f;
		fpsLimitBox.NineSlice.Flags = NineSliceFlags.None;
		fpsLimitBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		fpsLimitBox.Children.BorderPadding = new Borders(32f, 0f, 0f, 0f);
		perfBox.AddChild(fpsLimitBox);
		limitFps.ComponentToggles[fpsLimitBox] = new SelectionStateToggle(limitFps.SelectionController, onWhenSelected: true);
		TextEditField limitFpsNumber = new TextEditField(TextEditField.Style.SingleLine);
		limitFpsNumber.Width = 50f;
		limitFpsNumber.Text = _fpsLimitValue.ToString();
		limitFpsNumber.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/LimitFpsNumberTip");
		limitFpsNumber.TextEditController.CharFilter = CharFilters.UnsignedDecimal;
		fpsLimitBox.AddChild(limitFpsNumber);
		limitFpsNumber.TextChanged += delegate
		{
			if (!float.TryParse(limitFpsNumber.Text, out var result))
			{
				result = 100f;
			}
			_fpsLimitValue = Mathx.Max(result, 30f);
		};
		limitFpsNumber.FocusController.Defocused += delegate
		{
			limitFpsNumber.Text = _fpsLimitValue.ToString();
		};
		Label limitFpsLbl = new Label();
		limitFpsLbl.TextProvider = Strings.KeyString("Settings/Graphics/LimitFpsNumber");
		limitFpsLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		fpsLimitBox.AddChild(limitFpsLbl);
		ToggleButton limitFpsUnfocused = new ToggleButton(ToggleButton.Style.Check);
		limitFpsUnfocused.TextProvider = Strings.KeyString("Settings/Graphics/LimitFpsUnfocused");
		limitFpsUnfocused.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/LimitFpsUnfocusedTip");
		limitFpsUnfocused.Height = 32f;
		limitFpsUnfocused.IsSelected = _fpsLimitUnfocusedEnabled;
		perfBox.AddChild(limitFpsUnfocused);
		limitFpsUnfocused.SelectionChanged += delegate
		{
			_fpsLimitUnfocusedEnabled = limitFpsUnfocused.IsSelected;
		};
		LayoutBox fpsLimitUnfocusedBox = new LayoutBox();
		fpsLimitUnfocusedBox.Height = 28f;
		fpsLimitUnfocusedBox.NineSlice.Flags = NineSliceFlags.None;
		fpsLimitUnfocusedBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		fpsLimitUnfocusedBox.Children.BorderPadding = new Borders(32f, 0f, 0f, 0f);
		perfBox.AddChild(fpsLimitUnfocusedBox);
		limitFpsUnfocused.ComponentToggles[fpsLimitUnfocusedBox] = new SelectionStateToggle(limitFpsUnfocused.SelectionController, onWhenSelected: true);
		TextEditField limitFpsUnfocusedNumber = new TextEditField(TextEditField.Style.SingleLine);
		limitFpsUnfocusedNumber.Width = 50f;
		limitFpsUnfocusedNumber.Text = _fpsLimitUnfocusedValue.ToString();
		limitFpsUnfocusedNumber.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/LimitFpsNumberTip");
		limitFpsUnfocusedNumber.TextEditController.CharFilter = CharFilters.UnsignedDecimal;
		fpsLimitUnfocusedBox.AddChild(limitFpsUnfocusedNumber);
		limitFpsUnfocusedNumber.TextChanged += delegate
		{
			if (!float.TryParse(limitFpsUnfocusedNumber.Text, out var result))
			{
				result = 100f;
			}
			_fpsLimitUnfocusedValue = Mathx.Max(result, 10f);
		};
		limitFpsUnfocusedNumber.FocusController.Defocused += delegate
		{
			limitFpsUnfocusedNumber.Text = _fpsLimitUnfocusedValue.ToString();
		};
		Label limitFpsUnfocusedLbl = new Label();
		limitFpsUnfocusedLbl.TextProvider = Strings.KeyString("Settings/Graphics/LimitFpsNumber");
		limitFpsUnfocusedLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		fpsLimitUnfocusedBox.AddChild(limitFpsUnfocusedLbl);
		LayoutBox prefsBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Graphics/PreferencesLbl"));
		ToggleButton screenShake = new ToggleButton(ToggleButton.Style.Check);
		screenShake.TextProvider = Strings.KeyString("Settings/Graphics/ScreenShake");
		screenShake.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/ScreenShakeTip");
		screenShake.Height = 32f;
		screenShake.IsSelected = _screenShake;
		prefsBox.AddChild(screenShake);
		screenShake.SelectionChanged += delegate
		{
			_screenShake = screenShake.IsSelected;
		};
		ToggleButton uiAnimations = new ToggleButton(ToggleButton.Style.Check);
		uiAnimations.TextProvider = Strings.KeyString("Settings/Graphics/UIAnimations");
		uiAnimations.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/UIAnimationsTip");
		uiAnimations.Height = 32f;
		uiAnimations.IsSelected = Settings.UIAnimations;
		prefsBox.AddChild(uiAnimations);
		uiAnimations.SelectionChanged += delegate
		{
			Settings.UIAnimations = uiAnimations.IsSelected;
		};
		DropList backgroundGridStyle = new DropList();
		backgroundGridStyle.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/BackgroundGridTip");
		DataBinder<SelectableButton, GridRenderer.GridStyle> backgroundGridStyleBinding = backgroundGridStyle.ListBox.Children.BindToData(SELECTABLE_GRID_STYLES, (GridRenderer.GridStyle mode) =>
		{
			ListItem listItem = new ListItem();
			switch (mode)
			{
			case GridRenderer.GridStyle.Crosses:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/BackgroundGridCrosses");
				break;
			case GridRenderer.GridStyle.Lines:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/BackgroundGridLines");
				break;
			case GridRenderer.GridStyle.Off:
				listItem.TextProvider = Strings.KeyString("Settings/Graphics/BackgroundGridOff");
				break;
			}
			return listItem;
		});
		prefsBox.AddChild(UITools.WrapInLabeledBox(backgroundGridStyle, Strings.KeyString("Settings/Graphics/BackgroundGrid"), 40f));
		backgroundGridStyle.SelectedWidget = (backgroundGridStyleBinding.HasWidgetForData(_backgroundGridStyle) ? backgroundGridStyleBinding.GetWidgetForData(_backgroundGridStyle) : backgroundGridStyleBinding.GetWidgetForData(GridRenderer.GridStyle.Crosses));
		backgroundGridStyle.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_backgroundGridStyle = backgroundGridStyleBinding.GetDataForWidget(backgroundGridStyle.SelectedWidget);
		};
		DropList postShader = new DropList();
		postShader.ToolTips.TextProvider = Strings.KeyString("Settings/Graphics/PostShaderTip");
		for (int i = 0; i < GameApp.Rules.PostShaders.Length; i++)
		{
			ListItem li2 = new ListItem();
			li2.TextProvider = GameApp.Rules.PostShaders[i].NameKey;
			postShader.AddChild(li2);
			if (i == Settings.PostShaderIndex)
			{
				li2.IsSelected = true;
			}
		}
		prefsBox.AddChild(UITools.WrapInLabeledBox(postShader, Strings.KeyString("Settings/Graphics/PostShader"), 30f));
		postShader.ListBox.SelectionManager.WidgetSelected += delegate
		{
			Settings.PostShaderIndex = postShader.ListBox.Children.IndexOf(postShader.ListBox.SelectedWidget);
		};
		windowMode.ListBox.SelectionManager.WidgetSelected += _OnRefreshDpiScaling;
		fullscreenResolution.ListBox.SelectionManager.WidgetSelected += _OnRefreshDpiScaling;
		monitor.ListBox.SelectionManager.WidgetSelected += _OnRefreshDpiScaling;
		WeakEventHandler.Subscribe<Window, EventArgs>(App.Window, "ResizedOrModeChanged", _OnRefreshDpiScaling);
		WidgetRules.AddChildrenLocationTweens(page.Children);
		WidgetRules.AddChildrenLocationTweens(displayBox.Children);
		WidgetRules.AddChildrenLocationTweens(perfBox.Children);
		WidgetRules.AddChildrenLocationTweens(prefsBox.Children);
		SelectableButton _GetSelectedDpiWidget()
		{
			SelectableButton ret = null;
			foreach (DpiScaleMode mode in SELECTABLE_DPI_MODES)
			{
				if (dpiModeBinding.TryGetWidgetForData(mode, out SelectableButton btn) && btn.SelfInputActive)
				{
					if (mode == _dpiScaleMode)
					{
						return btn;
					}
					ret = btn;
				}
			}
			return ret;
		}
		void _OnRefreshDpiScaling(object? sender, EventArgs? widgetEventArgs)
		{
			IntVector2 resolution = windowModeBinding.GetDataForWidget(windowMode.SelectedWidget) switch
			{
				WindowMode.FixedWindow or WindowMode.ResizableWindow => App.Window.Size,
				WindowMode.ExclusiveFullScreen when fullscreenResolution.SelectedWidget != null => fullscreenResolutionBinding.GetDataForWidget(fullscreenResolution.SelectedWidget),
				WindowMode.BorderlessFullScreen or WindowMode.ExclusiveFullScreen => GetMonitorDesktopResolution(_monitorIndex),
				_ => throw new ArgumentOutOfRangeException()
			};
			foreach (SelectableButton btn in dpiMode.ListBox.Children)
			{
				DpiScaleMode scaleMode = dpiModeBinding.GetDataForWidget(btn);
				btn.SelfInputActive = Settings.IsDpiScaleAllowedForResolution(scaleMode, resolution);
			}
			isAutoSelectingDpiWidget = true;
			dpiMode.SelectedWidget = _GetSelectedDpiWidget();
			isAutoSelectingDpiWidget = false;
		}
		void _RefreshTargetFpsWarning()
		{
			targetFpsWarning.SelfActive = _vsyncMode != VSyncMode.Off && _targetFps >= FpsTargetMode.FpsTarget60;
		}
	}

	private static int? GetAvailableMonitorIndex(int monitorIndex)
	{
		MonitorInfo[] monitors = App.Window.GetAvailableMonitors();
		if (monitors.Length == 0)
			return null;
		return monitors.Any(m => m.MonitorIndex == monitorIndex) ? monitorIndex : monitors[0].MonitorIndex;
	}

	private static IntVector2 GetMonitorDesktopResolution(int monitorIndex)
	{
		return GetAvailableMonitorIndex(monitorIndex) is int available
			? App.Window.GetMonitorDesktopResolution(available) : App.Window.Size;
	}

	/// <summary>
	/// Returns the screen modes for the selected monitor or the first available monitor after a disconnect.
	/// </summary>
	private static List<ScreenMode> GetMonitorScreenModes(int monitorIndex)
	{
		if (GetAvailableMonitorIndex(monitorIndex) is not int available)
			return new List<ScreenMode>();
		ScreenMode[] monitorScreenModes = App.Window.GetMonitorScreenModes(available);
		List<ScreenMode> ret = new List<ScreenMode>(monitorScreenModes);
		ret.RemoveAll((ScreenMode res) => res.Width < App.Window.MinWholeWindowSize.X || res.Height < App.Window.MinWholeWindowSize.Y);
		ret.Sort((ScreenMode other, ScreenMode screenMode) => screenMode.CompareTo(other));
		if (ret.Count == 0)
		{
			Logger.Log("No screen modes above minimum resolution. Available modes: ");
			for (int num = 0; num < monitorScreenModes.Length; num++)
			{
				ScreenMode sm = monitorScreenModes[num];
				Logger.Log("\t" + sm);
			}
		}
		return ret;
	}
}

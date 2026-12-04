using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Logging;
using Halfling.Windows;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Allows the user to adjust various game settings.
/// </summary>
internal class SettingsDialog : DialogBase
{
	private const int DEFAULT_WIDTH = 700;

	private const int DEFAULT_HEIGHT = 600;

	private readonly GameRoot? _game;

	private readonly WindowBox _window;

	private readonly TabBox _tabBox;

	private readonly List<SettingsTab> _settingsGroups = new List<SettingsTab>();

	private readonly Button _applyBtn;

	private SettingsTab? _activeTab;

	/// <summary>
	/// Creates a new SettingsDialog.
	/// </summary>
	/// <param name="game">The currently-active game instance, if any.</param>
	public SettingsDialog(GameRoot? game)
	{
		_game = game;
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		_window = new WindowBox();
		_window.Size = new IntVector2(700, 600);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = Strings.KeyString("Settings/DialogName");
		_window.AutoClose = false;
		_window.CloseButton.Clicked += OnCancelClicked;
		_window.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_window.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		AddChild(_window);
		_tabBox = new TabBox();
		_tabBox.NineSlice.Flags = NineSliceFlags.None;
		_tabBox.AnchorRect = AnchorPresets.Fill;
		_tabBox.TabsListBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		_tabBox.TabsListBox.DockMode = DockMode.Left;
		_tabBox.TabsListBox.Width = 200f;
		_tabBox.TabsListBox.NineSlice.Flags = NineSliceFlags.Right;
		_tabBox.TabsListBox.Children.BorderPadding = new Borders(10f);
		_tabBox.TabsListBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_window.AddChild(_tabBox);
		SettingsTab curGameTab = game?.Mode.GetCurrentGameSettingsTab();
		if (curGameTab != null)
		{
			AddSettingsGroup(_tabBox, Strings.KeyString("Settings/CurrentGame/TabName"), curGameTab);
		}
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Graphics/TabName"), new GraphicsSettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Audio/TabName"), new AudioSettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Gameplay/TabName"), new GameplaySettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Camera/TabName"), new CameraSettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Designer/TabName"), new DesignerSettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Saves/TabName"), new SavesSettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Accessibility/TabName"), new AccessibilitySettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Controls/TabName"), new ControlBindingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/GifRecorder/TabName"), new RecorderSettingsTab());
		AddSettingsGroup(_tabBox, Strings.KeyString("Settings/Misc/TabName"), new MiscSettings());
		SimpleBox bottomBox = new SimpleBox();
		bottomBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 60f;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top;
		bottomBox.Children.BorderPadding = new Borders(10f);
		_tabBox.DockedChildren.Insert(0, bottomBox);
		Button okayBtn = new Button(WidgetRules.Instance.OkayButton);
		okayBtn.PercentileRect = new Rect(0f, 0f, 25f, 100f);
		okayBtn.Right = -5f;
		okayBtn.TextProvider = Strings.KeyString("Misc/Okay");
		okayBtn.Hotkey = Inputs.General.Confirm;
		okayBtn.Clicked += OnOkayClicked;
		bottomBox.AddChild(okayBtn);
		Button cancelBtn = new Button();
		cancelBtn.PercentileRect = new Rect(25f, 0f, 25f, 100f);
		cancelBtn.Left = 5f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		bottomBox.AddChild(cancelBtn);
		_applyBtn = new Button();
		_applyBtn.PercentileRect = new Rect(75f, 0f, 25f, 100f);
		_applyBtn.Left = 5f;
		_applyBtn.TextProvider = Strings.KeyString("Misc/Apply");
		_applyBtn.SelfInputActive = false;
		_applyBtn.Clicked += OnApplyClicked;
		bottomBox.AddChild(_applyBtn);
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
		BeforeFrameInput += OnBeforeInput;
		WeakEventHandler.Subscribe<Window, EventArgs>(App.Window, "ResizedOrModeChanged", OnScreenResized);
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
	}

	/// <summary>
	/// Called when the window has been resized.
	/// </summary>
	private void OnScreenResized(object? sender, EventArgs e)
	{
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
	}

	/// <summary>
	/// Called every frame before user input is handled.
	/// </summary>
	private void OnBeforeInput(object? sender, EventArgs e)
	{
		if (_activeTab != null && _activeTab.HasChanges())
		{
			_applyBtn.SelfInputActive = true;
		}
	}

	/// <summary>
	/// Adds the specified SettingsTab as a tab page.
	/// </summary>
	private void AddSettingsGroup(TabBox tabBox, ITextProvider tabText, SettingsTab tab)
	{
		ScrollBox tabPage = tabBox.AddTab(tabText, out ListItem tabButton, WidgetRules.Instance.LeftTabButton, WidgetRules.Instance.VerticalTabPageBox);
		tabButton.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		tabButton.AutoSize.AutoWidthMode = AutoSizeMode.Disable;
		tabButton.AutoSize.HeightPadding = 8f;
		tabButton.StateNormalTextRenderer.Padding = new Borders(10f, 0f, 10f, 0f);
		tabButton.StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
		tabButton.StateHighlightedTextRenderer.Padding = new Borders(10f, 0f, 10f, 0f);
		tabButton.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
		tabButton.StatePressedTextRenderer.Padding = new Borders(10f, 0f, 10f, 0f);
		tabButton.StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
		tabButton.StateDisabledTextRenderer.Padding = new Borders(10f, 0f, 10f, 0f);
		tabButton.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
		tabButton.SelectedTextRenderer.Padding = new Borders(10f, 0f, 10f, 0f);
		tabButton.SelectedTextRenderer.OversizeMode = OversizeMode.Wrap;
		tabPage.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		tabPage.DockedChildren.RemainderPadding = new Borders(8f);
		tabPage.Children.WidgetPadding = new Vector2(10f, 10f);
		tabPage.Children.ClipPadding = new Borders(-10f);
		tabPage.Children.BorderPadding = new Borders(10f);
		tabPage.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		tabPage.Activated += delegate
		{
			_activeTab = tab;
		};
		tabPage.RenderingActivated += delegate
		{
			if (tabPage.SelfActive)
			{
				tab.CreateSettingsGui(tabPage);
				App.Clock.ResetThisFrameElapsedTime();
			}
		};
		tabPage.RenderingDeactivated += delegate
		{
			tabPage.Children.Clear();
			App.Clock.ResetThisFrameElapsedTime();
		};
		_settingsGroups.Add(tab);
	}

	/// <summary>
	/// Called when the okay button is clicked.
	/// </summary>
	private async void OnOkayClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
		await ApplySettings();
	}

	/// <summary>
	/// Called when the cancel button is clicked.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		foreach (SettingsTab group in _settingsGroups)
		{
			group.RevertSettings();
		}
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the apply button is clicked.
	/// </summary>
	private async void OnApplyClicked(object? sender, EventArgs e)
	{
		_applyBtn.SelfInputActive = false;
		if (await ApplySettings())
		{
			int selectedIndex = _tabBox.TabsListBox.Children.IndexOf(_tabBox.TabsListBox.SelectedWidget);
			App.Director.PopState(this);
			SettingsDialog newDialog = new SettingsDialog(_game);
			newDialog._tabBox.TabsListBox.SelectedWidget = newDialog._tabBox.TabsListBox.Children[selectedIndex];
			App.Director.PushState(newDialog);
		}
	}

	/// <summary>
	/// Applies the current settings.
	/// </summary>
	/// <returns>True if this dialog should be reloaded.</returns>
	private async Task<bool> ApplySettings()
	{
		DisplayRevertDialog.Settings oldDisplaySettings = DisplayRevertDialog.Settings.FromCurrent();
		bool requiresRestart = _settingsGroups.Any((SettingsTab sg) => sg.RequiresRestart);
		foreach (SettingsTab group in _settingsGroups)
		{
			group.ApplySettings();
		}
		Logger.Log("Settings changed:");
		Settings.WriteSettingsToLog("\t");
		bool needsReload = false;
		if (oldDisplaySettings.DiffersFromCurrent())
		{
			DisplayRevertDialog drd = new DisplayRevertDialog(oldDisplaySettings);
			await App.Director.PushState(drd);
			needsReload = drd.WasReverted;
		}
		GameApp.Instance.SaveSettings();
		if (requiresRestart && await TwoButtonDialog.Show(Strings.GetText("Settings/RestartRequired"), Strings.GetText("Settings/RestartNow"), Strings.GetText("Settings/RestartLater")) == TwoButtonDialog.DialogResponse.Option1)
		{
			GameApp.RestartApp();
		}
		return needsReload;
	}
}

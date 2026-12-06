using System;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Logging;
using Halfling.Windows;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Automatically reverts the display settings after a certain amount of time.
/// </summary>
internal class DisplayRevertDialog : DialogBase
{
	/// <summary>
	/// Stores settings as of a particular point in time.
	/// </summary>
	public class Settings
	{
		public readonly WindowMode WindowMode;

		public readonly bool PreferBorderlessWindowToggle;

		public readonly ScreenMode FullScreenMode;

		public readonly int MonitorIndex;

		public readonly VSyncMode VSync;

		public readonly DpiScaleMode DpiScaleMode;

		/// <summary>
		/// Private constructor to enforce using of FromCurrent() method.
		/// </summary>
		private Settings()
		{
			WindowMode = App.Window.WindowMode;
			PreferBorderlessWindowToggle = Cosmoteer.Settings.PreferBorderlessWindowToggle;
			FullScreenMode = App.Window.FullScreenMode;
			MonitorIndex = App.Window.MonitorIndex;
			VSync = App.Window.VSync;
			DpiScaleMode = Cosmoteer.Settings.DpiScaleMode;
		}

		/// <summary>
		/// Returns whether these settings differ from the current settings.
		/// </summary>
		public bool DiffersFromCurrent()
		{
			if (WindowMode == App.Window.WindowMode && PreferBorderlessWindowToggle == Cosmoteer.Settings.PreferBorderlessWindowToggle && !(FullScreenMode != App.Window.FullScreenMode) && MonitorIndex == App.Window.MonitorIndex && VSync == App.Window.VSync)
			{
				return DpiScaleMode != Cosmoteer.Settings.DpiScaleMode;
			}
			return true;
		}

		/// <summary>
		/// Applies these settings to the current settings.
		/// </summary>
		public void Apply()
		{
			Cosmoteer.Settings.PreferBorderlessWindowToggle = PreferBorderlessWindowToggle;
			App.Window.ApplyDisplaySettings(WindowMode, MonitorIndex, FullScreenMode, VSync);
			Cosmoteer.Settings.DpiScaleMode = DpiScaleMode;
		}

		/// <summary>
		/// Creates a new Settings object from the current display settings.
		/// </summary>
		public static Settings FromCurrent()
		{
			return new Settings();
		}
	}

	private const float REVERT_SECONDS = 15f;

	private readonly Settings _revertTo;

	private readonly Label _timeRemainingLbl;

	private float _timeRemaining = 15f;

	/// <summary>
	/// Gets whether the display settings were reverted.
	/// </summary>
	public bool WasReverted { get; private set; }

	/// <summary>
	/// Creates a new DisplayRevertDialog that reverts the display settings after a certain amount of time.
	/// </summary>
	public DisplayRevertDialog(Settings revertTo)
	{
		if (revertTo == null)
		{
			throw new ArgumentNullException("revertTo");
		}
		_revertTo = revertTo;
		LayoutBox outerBox = new LayoutBox();
		outerBox.AnchorRect = AnchorPresets.Center;
		outerBox.X = -200f;
		outerBox.Width = 400f;
		outerBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		outerBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		outerBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		outerBox.DockedChildren.BorderPadding = new Borders(10f, 10f, 10f, 10f);
		outerBox.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		AddChild(outerBox);
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.Height = 50f;
		buttonsBox.DockMode = DockMode.Bottom;
		buttonsBox.NineSlice.SelfActive = false;
		outerBox.DockedChildren.Add(buttonsBox);
		Button keepBtn = new Button(WidgetRules.Instance.OkayButton)
		{
			PercentileRect = new Rect(0f, 0f, 49f, 100f),
			TextProvider = Strings.KeyString("Settings/KeepSettings"),
			Hotkey = Inputs.General.Confirm
		};
		buttonsBox.AddChild(keepBtn);
		keepBtn.Clicked += OnKeep;
		Button revertBtn = new Button
		{
			PercentileRect = new Rect(51f, 0f, 49f, 100f),
			TextProvider = Strings.KeyString("Settings/RevertSettings"),
			Hotkey = Inputs.General.Cancel
		};
		buttonsBox.AddChild(revertBtn);
		revertBtn.Clicked += OnRevert;
		Label msgLbl = new Label();
		msgLbl.TextProvider = Strings.KeyString("Settings/SettingsChanged");
		msgLbl.DockMode = DockMode.Top;
		msgLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		outerBox.DockedChildren.Add(msgLbl);
		_timeRemainingLbl = new Label();
		_timeRemainingLbl.DockMode = DockMode.Top;
		_timeRemainingLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_timeRemainingLbl.Text = Mathx.Ceiling(_timeRemaining).ToString();
		_timeRemainingLbl.TextRenderer.FontSize = 32;
		_timeRemainingLbl.TextRenderer.Padding = new Borders(0f, 20f, 0f, 20f);
		outerBox.DockedChildren.Add(_timeRemainingLbl);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(outerBox);
	}

	/// <summary>
	/// Draws the GUI to the screen.
	/// </summary>
	public override void Draw()
	{
		if (App.Director.PeekState() == this)
		{
			_timeRemaining -= App.Clock.DeltaTime;
			_timeRemainingLbl.Text = Mathx.Ceiling(_timeRemaining).ToString();
			if (_timeRemaining <= 0f)
			{
				OnRevert(null, null);
			}
		}
		base.Draw();
	}

	/// <summary>
	/// Called when the new settings should be kept.
	/// </summary>
	private void OnKeep(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the new settings should be reverted.
	/// </summary>
	private void OnRevert(object? sender, EventArgs? e)
	{
		_revertTo.Apply();
		Logger.Log("Settings reverted.");
		WasReverted = true;
		App.Director.PopState(this);
	}
}

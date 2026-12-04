using Cosmoteer.Game.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Toggles;
using Halfling.Input;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains settings for the GIF recorder.
/// </summary>
internal class RecorderSettingsTab : SettingsTab
{
	private bool _enable = Settings.EnableGifRecorder;

	private int _seconds = Settings.GifRecorderSeconds;

	private int _framerate = Settings.GifRecorderFramerate;

	private int _resolution = Settings.GifRecorderResolution;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (Settings.EnableGifRecorder == _enable && Settings.GifRecorderSeconds == _seconds && Settings.GifRecorderFramerate == _framerate)
		{
			return Settings.GifRecorderResolution != _resolution;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.EnableGifRecorder = _enable;
		Settings.GifRecorderSeconds = _seconds;
		Settings.GifRecorderFramerate = _framerate;
		Settings.GifRecorderResolution = _resolution;
	}

	/// <summary>
	/// Creates the GUI for this settings group.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		Label infoLbl = new Label();
		infoLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		infoLbl.TextProvider = Strings.KeyString("Settings/GifRecorder/Info");
		infoLbl.TextRenderer.XmlFormatting = true;
		infoLbl.TextRenderer.HAlignment = HAlignment.Left;
		page.AddChild(infoLbl);
		ToggleButton enable = new ToggleButton(ToggleButton.Style.Check);
		enable.TextProvider = Strings.KeyString("Settings/GifRecorder/Enable");
		enable.ToolTips.TextProvider = Strings.KeyString("Settings/GifRecorder/EnableTip");
		enable.Height = 32f;
		enable.IsSelected = _enable;
		page.AddChild(enable);
		enable.SelectionChanged += delegate
		{
			_enable = enable.IsSelected;
		};
		LayoutBox secondsBox = new LayoutBox();
		secondsBox.Height = 28f;
		secondsBox.NineSlice.Flags = NineSliceFlags.None;
		secondsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		page.AddChild(secondsBox);
		secondsBox.ComponentToggles[secondsBox] = new SelectionStateToggle(enable.SelectionController, onWhenSelected: true);
		Label secondsLbl1 = new Label();
		secondsLbl1.TextProvider = Strings.KeyString("Settings/GifRecorder/RecordSeconds1");
		secondsLbl1.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		secondsBox.AddChild(secondsLbl1);
		TextEditField seconds = new TextEditField(TextEditField.Style.SingleLine);
		seconds.Width = 50f;
		seconds.Text = _seconds.ToString();
		seconds.ToolTips.TextProvider = Strings.KeyString("Settings/GifRecorder/RecordSecondsTip");
		seconds.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		secondsBox.AddChild(seconds);
		seconds.TextChanged += delegate
		{
			int.TryParse(seconds.Text, out var result);
			_seconds = Mathx.Clamp(result, 5, 30);
		};
		seconds.FocusController.Defocused += delegate
		{
			seconds.Text = _seconds.ToString();
		};
		Label secondsLbl2 = new Label();
		secondsLbl2.TextProvider = Strings.KeyString("Settings/GifRecorder/RecordSeconds2");
		secondsLbl2.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		secondsBox.AddChild(secondsLbl2);
		LayoutBox framerateBox = new LayoutBox();
		framerateBox.Height = 28f;
		framerateBox.NineSlice.Flags = NineSliceFlags.None;
		framerateBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		page.AddChild(framerateBox);
		framerateBox.ComponentToggles[framerateBox] = new SelectionStateToggle(enable.SelectionController, onWhenSelected: true);
		Label framerateLbl1 = new Label();
		framerateLbl1.TextProvider = Strings.KeyString("Settings/GifRecorder/Framerate1");
		framerateLbl1.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		framerateBox.AddChild(framerateLbl1);
		TextEditField framerate = new TextEditField(TextEditField.Style.SingleLine);
		framerate.Width = 50f;
		framerate.Text = _framerate.ToString();
		framerate.ToolTips.TextProvider = Strings.KeyString("Settings/GifRecorder/FramerateTip");
		framerate.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		framerateBox.AddChild(framerate);
		framerate.TextChanged += delegate
		{
			int.TryParse(framerate.Text, out var result);
			_framerate = Mathx.Clamp(result, 10, 60);
		};
		framerate.FocusController.Defocused += delegate
		{
			framerate.Text = _framerate.ToString();
		};
		Label framerateLbl2 = new Label();
		framerateLbl2.TextProvider = Strings.KeyString("Settings/GifRecorder/Framerate2");
		framerateLbl2.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		framerateBox.AddChild(framerateLbl2);
		LayoutBox resolutionBox = new LayoutBox();
		resolutionBox.Height = 28f;
		resolutionBox.NineSlice.Flags = NineSliceFlags.None;
		resolutionBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		page.AddChild(resolutionBox);
		resolutionBox.ComponentToggles[resolutionBox] = new SelectionStateToggle(enable.SelectionController, onWhenSelected: true);
		Label resolutionLbl1 = new Label();
		resolutionLbl1.TextProvider = Strings.KeyString("Settings/GifRecorder/Resolution1");
		resolutionLbl1.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		resolutionBox.AddChild(resolutionLbl1);
		TextEditField resolution = new TextEditField(TextEditField.Style.SingleLine);
		resolution.Width = 50f;
		resolution.Text = _resolution.ToString();
		resolution.ToolTips.TextProvider = Strings.KeyString("Settings/GifRecorder/ResolutionTip");
		resolution.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		resolutionBox.AddChild(resolution);
		resolution.TextChanged += delegate
		{
			int.TryParse(resolution.Text, out var result);
			_resolution = Mathx.Clamp(result, 160, 640);
		};
		resolution.FocusController.Defocused += delegate
		{
			resolution.Text = _resolution.ToString();
		};
		Label resolutionLbl2 = new Label();
		resolutionLbl2.TextProvider = Strings.KeyStringFmt("Settings/GifRecorder/Resolution2Fmt", _GetVerticalRes());
		resolutionLbl2.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		resolutionBox.AddChild(resolutionLbl2);
		resolution.TextChanged += delegate
		{
			resolutionLbl2.TextProvider = Strings.KeyStringFmt("Settings/GifRecorder/Resolution2Fmt", _GetVerticalRes());
		};
		Label vramLbl = new Label();
		vramLbl.Height = 28f;
		vramLbl.TextRenderer.XmlFormatting = true;
		vramLbl.TextRenderer.HAlignment = HAlignment.Left;
		page.AddChild(vramLbl);
		vramLbl.ComponentToggles[vramLbl] = new SelectionStateToggle(enable.SelectionController, onWhenSelected: true);
		vramLbl.BeforeInputWhileActive(delegate
		{
			int num = _resolution * _GetVerticalRes() * _framerate * _seconds * 4;
			num += App.Window.Size.X * App.Window.Size.Y * 4;
			vramLbl.Text = Strings.FormatText("Settings/GifRecorder/VramFmt", num.ToFileSize());
		});
		int _GetVerticalRes()
		{
			return (int)Mathx.Ceiling((float)_resolution * ((float)App.Window.Size.Y / (float)App.Window.Size.X));
		}
	}
}

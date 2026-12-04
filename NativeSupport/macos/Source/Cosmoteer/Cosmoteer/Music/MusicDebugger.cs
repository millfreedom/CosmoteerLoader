using System;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.ObjectText;

namespace Cosmoteer.Music;

/// <summary>
/// Displays debug information about the music.
/// </summary>
internal class MusicDebugger : QuickWindowBox
{
	private readonly MusicStream _stream;

	/// <summary>
	/// Creates a MusicDebugger for the specified MusicStream.
	/// </summary>
	public MusicDebugger(MusicStream stream)
		: base(null)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		_stream = stream;
		TitleText = "Music Debugger";
		Location = new Vector2(100f, 100f);
		Size = new Vector2(550f, 500f);
		Children.BorderPadding = new Borders(5f, 0f, 5f, 0f);
		Button reloadBtn = new Button();
		reloadBtn.DockMode = DockMode.Left;
		reloadBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		reloadBtn.Text = " Reload ";
		reloadBtn.StateNormalNineSlice.Flags = NineSliceFlags.Center;
		reloadBtn.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
		reloadBtn.StatePressedNineSlice.Flags = NineSliceFlags.Center;
		reloadBtn.StateDisabledNineSlice.Flags = NineSliceFlags.Center;
		reloadBtn.Clicked += OnReloadClicked;
		TitleBox.DockedChildren.Add(reloadBtn);
		QuickWidgetManager quickWidgetManager = QuickWidgetManager;
		quickWidgetManager.Callback = (QuickGuiCallback)Delegate.Combine(quickWidgetManager.Callback, new QuickGuiCallback(OnQuickGui));
	}

	/// <summary>
	/// Called every frame to regenerate the gui.
	/// </summary>
	private void OnQuickGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_stream.Parameters.DoDebuggerGui(gui);
		gui.MenuSeparator();
		_stream.DoDebuggerGui(gui);
	}

	/// <summary>
	/// Called when the user clicks to reload the music.
	/// </summary>
	private void OnReloadClicked(object? sender, EventArgs e)
	{
		try
		{
			IOTNode node = new OTFile().FindAtPath(GameApp.Rules.Music.DeserializePath);
			GameApp.Rules.Music = App.ObjectTextSerializer.Read<MusicRules>(node);
		}
		catch (Exception ex)
		{
			OneButtonDialog.Show(StringTools.EscapeForXml(ex.GetBaseException().Message));
			return;
		}
		_stream.Reload(GameApp.Rules.Music.RootTrack);
	}
}

using System;
using Cosmoteer.Game;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// A container that displays match results to the player.
/// </summary>
internal class MatchResultsDialog : DialogBase
{
	/// <summary>
	/// Gets the box to which the match results should be added.
	/// </summary>
	public LayoutBox Box { get; }

	/// <summary>
	/// Creates a new MatchResultsDialog.
	/// </summary>
	public MatchResultsDialog(GameRoot Game)
	{
		Box = new LayoutBox();
		Box.AnchorRect = AnchorPresets.Center;
		Box.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		Box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		Box.AutoSize.Bounds = Game.Gui.ScaledBoundsProvider;
		Box.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		Box.DockedChildren.BorderPadding = new Borders(20f);
		Box.Children.BorderPadding = new Borders(0f, 0f, 0f, 20f);
		AddChild(Box);
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.NineSlice.Flags = NineSliceFlags.None;
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 32f;
		Box.DockedChildren.Add(bottomBox);
		Button closeBtn = new Button();
		closeBtn.TextProvider = Strings.KeyString("Misc/Close");
		closeBtn.AnchorRect = new Rect(0.5f, 0f, 0f, 1f);
		closeBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		closeBtn.AutoSize.WidthPadding = 40f;
		closeBtn.AutoSize.Anchor = new Vector2(0.5f, 0f);
		closeBtn.Hotkey = Inputs.General.Cancel;
		closeBtn.Clicked += OnCloseClicked;
		bottomBox.AddChild(closeBtn);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(Box);
	}

	/// <summary>
	/// Called when the close button is clicked.
	/// </summary>
	private void OnCloseClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}
}

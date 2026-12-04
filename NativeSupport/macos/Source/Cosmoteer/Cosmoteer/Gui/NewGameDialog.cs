using System;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;

namespace Cosmoteer.Gui;

/// <summary>
/// Allows the player to select a single-player game mode for a new game.
/// </summary>
internal class NewGameDialog : DialogBase
{
	/// <summary>
	/// Invoked when the player has chosen to start a new game.
	/// Will be call after this dialog is popped and before the new game is pushed.
	/// </summary>
	public event EventHandler<EventArgs>? StartingNewGame;

	/// <summary>
	/// Creates a new NewGameDialog.
	/// </summary>
	public NewGameDialog(bool showFakeBackground)
	{
		NewGameDialog newGameDialog = this;
		LayoutBox box = new LayoutBox();
		box.AnchorRect = AnchorPresets.Center;
		box.Left = -275f;
		box.Right = 275f;
		box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.AutoSize.Anchor = new Vector2(0.5f);
		box.Children.BorderPadding = new Borders(20f);
		box.Children.WidgetPadding = new Vector2(20f);
		box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		AddChild(box);
		Label selectModeLbl = new Label();
		selectModeLbl.TextProvider = Strings.KeyString("NewGame/SelectMode");
		selectModeLbl.TextRenderer.FontSize = 28;
		selectModeLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.AddChild(selectModeLbl);
		foreach (SPModes.ModeInfo modeInfo in SPModes.ModesInOrder)
		{
			ImageButton modeBtn = new ImageButton(modeInfo.Metadata.GetLargeIcon(modeInfo.ConfigGuiType));
			modeBtn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			modeBtn.AutoSize.MinHeight = 100f;
			modeBtn.TextProvider = modeInfo.Metadata.NameKey;
			modeBtn.StateNormalTextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			modeBtn.StateNormalTextRenderer.FontSize = 32;
			modeBtn.StateNormalTextRenderer.HAlignment = HAlignment.Left;
			modeBtn.StateNormalTextRenderer.VAlignment = VAlignment.Top;
			modeBtn.StateNormalTextRenderer.Padding = new Borders(0f, 5f, 10f, 10f);
			modeBtn.StateHighlightedTextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			modeBtn.StateHighlightedTextRenderer.FontSize = 32;
			modeBtn.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
			modeBtn.StateHighlightedTextRenderer.VAlignment = VAlignment.Top;
			modeBtn.StateHighlightedTextRenderer.Padding = new Borders(0f, 5f, 10f, 10f);
			modeBtn.StatePressedTextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			modeBtn.StatePressedTextRenderer.FontSize = 32;
			modeBtn.StatePressedTextRenderer.HAlignment = HAlignment.Left;
			modeBtn.StatePressedTextRenderer.VAlignment = VAlignment.Top;
			modeBtn.StatePressedTextRenderer.Padding = new Borders(0f, 5f, 10f, 10f);
			modeBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			modeBtn.StateDisabledTextRenderer.FontSize = 32;
			modeBtn.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
			modeBtn.StateDisabledTextRenderer.VAlignment = VAlignment.Top;
			modeBtn.StateDisabledTextRenderer.Padding = new Borders(0f, 5f, 10f, 10f);
			modeBtn.ImageRectController.InnerRectMode = InnerRectMode.Left;
			modeBtn.ImageRectController.InnerRectSize = new Vector2(98f, 98f);
			box.AddChild(modeBtn);
			WidgetTextRenderer desc = new WidgetTextRenderer(modeBtn.StateNormalTextRenderer.RectProvider);
			desc.CopySettingsFrom(Label.Default.TextRenderer);
			desc.TextProvider = modeInfo.Metadata.DescriptionKey;
			desc.Padding = new Borders(2f, 45f, 10f, 10f);
			desc.HAlignment = HAlignment.Left;
			desc.VAlignment = VAlignment.Top;
			desc.OversizeMode = OversizeMode.Wrap;
			modeBtn.Components.Add(desc);
			modeBtn.ImageRectController.RemainderContentsDesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, modeBtn.ImageRectController.RemainderContentsDesiredSizeProvider, desc);
			modeBtn.Clicked += delegate
			{
				App.Director.PopState(newGameDialog);
				NewGameConfigDialog newGameConfigDialog = new NewGameConfigDialog(newGameDialog, modeInfo, showFakeBackground);
				newGameConfigDialog.StartingNewGame += delegate
				{
					newGameDialog.StartingNewGame?.Invoke(newGameDialog, EventArgs.Empty);
				};
				App.Director.PushState(newGameConfigDialog);
			};
		}
		box.AddChild(new MenuSeparator());
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.NineSlice.Flags = NineSliceFlags.None;
		bottomBox.Height = 50f;
		bottomBox.Children.ClipChildren = false;
		box.AddChild(bottomBox);
		Button cancelBtn = new Button();
		cancelBtn.PercentileRect = new Rect(35f, 0f, 30f, 100f);
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCancelClicked;
		bottomBox.AddChild(cancelBtn);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(box);
	}

	/// <summary>
	/// Called when the player chooses to cancel and return to where the came.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}
}

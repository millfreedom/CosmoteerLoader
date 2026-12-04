using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI.CommsModules;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// A tab of the CommWindow that allows the player to exchange dialogue with the NPC.
/// </summary>
internal class CommDialogueTab
{
	private AIDialogueModule.DialogueExchange? _currentDialogue;

	private readonly Label _mainLabel;

	private readonly Image _mainIcon;

	private readonly CommWindow _window;

	private readonly LayoutBox<ImageButton, Widget> _dialogueButtonsBox;

	/// <summary>
	/// Gets the CommsGuiRules.
	/// </summary>
	public CommsGuiRules Rules => GameApp.Rules.CareerMode.Gui.Comms;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the ship calling, always the player atm.
	/// </summary>
	public Ship Caller { get; }

	/// <summary>
	/// Gets the ship being called.
	/// </summary>
	public Ship Callee { get; }

	/// <summary>
	/// Creates a new CommDialoguesTab.
	/// </summary>
	public CommDialogueTab(ScrollBox pageBox, GameRoot game, Ship caller, Ship callee, CommWindow window)
	{
		if (pageBox == null)
		{
			throw new ArgumentNullException("pageBox");
		}
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		if (callee.AI == null)
		{
			throw new ArgumentException("The callee ship does not have an AI attached to it.", "callee");
		}
		Game = game;
		Caller = caller;
		Callee = callee;
		_window = window;
		if (Settings.PauseOnOpenDialogueWithEnemy && Game.Sim.Mode.AreEnemies(caller.Metadata.PlayerIndex, callee.Metadata.PlayerIndex))
		{
			Game.NetManager.EnqueueInput(new MPSetPausedInput(paused: true));
		}
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		pageBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		pageBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterMiddleByColumn;
		pageBox.Children.BorderPadding = new Borders(100f);
		pageBox.Children.WidgetPadding = new Vector2(20f);
		LayoutBox mainLabelBox = new LayoutBox();
		mainLabelBox.NineSlice.Flags = NineSliceFlags.None;
		mainLabelBox.PercentileWidth = 100f;
		mainLabelBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		mainLabelBox.DockedChildren.ClipChildren = false;
		mainLabelBox.Children.ClipChildren = false;
		mainLabelBox.Children.BorderPadding = new Borders(10f, 0f, 0f, 0f);
		pageBox.Children.Add(mainLabelBox);
		_mainIcon = new Image(Rules.DefaultDialogueLineIcon);
		_mainIcon.DockMode = DockMode.Left;
		_mainIcon.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_mainIcon.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_mainIcon.Sprite.RectProvider = new InnerRectProvider(_mainIcon)
		{
			InnerRectSize = Rules.DefaultDialogueLineIcon.Size,
			InnerRectMode = InnerRectMode.TopLeft
		};
		mainLabelBox.DockedChildren.Add(_mainIcon);
		_mainLabel = new Label();
		_mainLabel.NineSlice.Flags = NineSliceFlags.None;
		_mainLabel.PercentileWidth = 100f;
		_mainLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_mainLabel.TextRenderer.XmlFormatting = true;
		_mainLabel.TextRenderer.FontSize = 24;
		_mainLabel.TextRenderer.HAlignment = HAlignment.Left;
		mainLabelBox.Children.Add(_mainLabel);
		_dialogueButtonsBox = new LayoutBox<ImageButton, Widget>();
		_dialogueButtonsBox.NineSlice.Flags = NineSliceFlags.None;
		_dialogueButtonsBox.PercentileWidth = 100f;
		_dialogueButtonsBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_dialogueButtonsBox.Children.BorderPadding = new Borders(50f, 0f, 0f, 0f);
		_dialogueButtonsBox.Children.WidgetPadding = new Vector2(20f);
		_dialogueButtonsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_dialogueButtonsBox.Children.ClipChildren = false;
		pageBox.Children.Add(_dialogueButtonsBox);
		pageBox.BeforeInputWhileActive(OnUpdatingUIState);
		OnUpdatingUIState(null, EventArgs.Empty);
	}

	/// <summary>
	/// Called every frame to update the state of this CommHireTab.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		_currentDialogue = Callee.AI?.GetDialogueExchange(Caller);
		if (_currentDialogue == null)
		{
			_window.SelfActive = false;
			return;
		}
		_mainLabel.Text = _currentDialogue.PrimaryDialogue;
		_mainIcon.Sprite.CopySpriteFrom(_currentDialogue.OverridePrimaryDialogueIcon ?? Rules.DefaultDialogueLineIcon);
		int count = 0;
		foreach (AIDialogueModule.DialogueButton buttonInfo in _currentDialogue.Buttons)
		{
			ImageButton btn;
			if (_dialogueButtonsBox.Children.Count <= count)
			{
				btn = new ImageButton();
				btn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
				btn.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				btn.AutoSize.MinHeight = 60f;
				btn.StateNormalTextRenderer.XmlFormatting = true;
				btn.StateNormalTextRenderer.FontSize = 20;
				btn.StateNormalTextRenderer.HAlignment = HAlignment.Left;
				btn.StateNormalTextRenderer.Padding = new Borders(10f);
				btn.StateHighlightedTextRenderer.XmlFormatting = true;
				btn.StateHighlightedTextRenderer.FontSize = 20;
				btn.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
				btn.StateHighlightedTextRenderer.Padding = new Borders(10f);
				btn.StatePressedTextRenderer.XmlFormatting = true;
				btn.StatePressedTextRenderer.FontSize = 20;
				btn.StatePressedTextRenderer.HAlignment = HAlignment.Left;
				btn.StatePressedTextRenderer.Padding = new Borders(10f);
				btn.StateDisabledTextRenderer.XmlFormatting = true;
				btn.StateDisabledTextRenderer.FontSize = 20;
				btn.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
				btn.StateDisabledTextRenderer.Padding = new Borders(10f);
				btn.ImageRectController.InnerRectMode = InnerRectMode.Left;
				btn.ImageRectController.BorderPadding = new Borders(10f);
				int index = count;
				btn.Clicked += (object? _, EventArgs _) =>
				{
					ButtonPressed(index);
				};
				_dialogueButtonsBox.Children.Add(btn);
			}
			else
			{
				btn = _dialogueButtonsBox.Children[count];
			}
			btn.Text = buttonInfo.Text;
			btn.ToolTips.Text = buttonInfo.Tooltip;
			btn.ImageSprite.CopySpriteFrom(buttonInfo.OverrideIcon ?? Rules.DefaultDialogueLineIcon);
			btn.ImageRectController.InnerRectSize = btn.ImageSprite.DesiredSize;
			btn.SelfInputActive = buttonInfo.SelfInputActive;
			count++;
		}
		while (_dialogueButtonsBox.Children.Count > count)
		{
			_dialogueButtonsBox.Children.RemoveAt(_dialogueButtonsBox.Children.Count - 1);
		}
	}

	private void ButtonPressed(int buttonIndex)
	{
		_currentDialogue.Buttons[buttonIndex].OnClick?.Invoke(null, EventArgs.Empty);
		if (_currentDialogue.Buttons[buttonIndex].CloseOnClick)
		{
			_window.SelfActive = false;
		}
	}
}

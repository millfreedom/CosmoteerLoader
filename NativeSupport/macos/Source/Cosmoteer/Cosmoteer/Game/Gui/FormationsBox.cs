using System;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Formations;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Allows the player to choose or create formations.
/// </summary>
internal class FormationsBox : LayoutBox
{
	private readonly GameRoot _game;

	/// <summary>
	/// Creates a new FormationsBox.
	/// </summary>
	public FormationsBox(GameRoot game, GameGui gameGui)
	{
		FormationsBox formationsBox = this;
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		_game = game;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.Bounds = App.Window;
		Children.LayoutAlgorithm = LayoutAlgorithms.TileBottomLeftHorizontal;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		ToolTipDisplay = gameGui.ToolTipAbove;
		Image popoutConnector = new Image(WidgetRules.Instance.PopoutConnector);
		Components.Add(new WidgetSingleChild<Image>(this, popoutConnector));
		for (int i = 0; i < GameApp.Rules.Formations.Length; i++)
		{
			BuiltInFormation formation = GameApp.Rules.Formations[i];
			ImageButton btn = new ImageButton(formation.Icon);
			btn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			btn.Size = new Vector2(50f, 50f);
			int index = i;
			btn.ToolTips.TextProvider = new ReloadableFuncString(() =>
			{
				CustomInput customInput = ((index < Inputs.Formations.MakeFormation.Length) ? Inputs.Formations.MakeFormation[index] : null);
				return (customInput != null) ? Strings.FormatText("Formations/NameHotkeyTipFmt", formation.NameKey, customInput) : Strings.FormatText("Formations/NameTipFmt", formation.NameKey);
			});
			AddChild(btn);
			btn.Clicked += delegate
			{
				CollisionAvoidanceFlags desiredCollisionAvoidanceFlags = Command.GetDesiredCollisionAvoidanceFlags();
				MPInput input = formation.MakeFormationInput(formationsBox._game.Sim.PlayerInput.SelectedCommandExecutableShips, desiredCollisionAvoidanceFlags, playSound: true);
				formationsBox._game.NetManager.EnqueueInput(input);
			};
		}
		ImageButton cancelBtn = new ImageButton(gameGui.Rules.CancelFormationIcon);
		cancelBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		cancelBtn.Size = new Vector2(50f, 50f);
		cancelBtn.ToolTips.TextProvider = Strings.KeyString("Formations/CancelTip");
		cancelBtn.Clicked += OnCancelClicked;
		cancelBtn.BeforeInputWhileActive(delegate
		{
			cancelBtn.SelfInputActive = formationsBox._game.Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CurDisplayedCommand is FollowCommand followCommand && followCommand.IsFormation);
			cancelBtn.ImageSprite.Shader = (cancelBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		});
		AddChild(cancelBtn);
		ToggleButton expandBtn = new ToggleButton(WidgetRules.Instance.HorizontalExpanderButton);
		expandBtn.Size = new Vector2(32f, 50f);
		expandBtn.ToolTips.TextProvider = Strings.KeyString("Formations/CustomFormationsTip");
		AddChild(expandBtn);
		LayoutBox expandBox = new LayoutBox();
		expandBox.NineSlice.Flags = NineSliceFlags.None;
		expandBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		expandBox.Height = 70f;
		expandBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		expandBox.Children.WidgetPadding = new Vector2(10f, 10f);
		expandBox.Children.ClipChildren = false;
		expandBox.ComponentToggles[expandBox] = new SelectionStateToggle(expandBtn.SelectionController, onWhenSelected: true);
		AddChild(expandBox);
		for (int i2 = 0; i2 < GameApp.Rules.CustomFormations.Length; i2++)
		{
			int index2 = i2;
			CustomFormationSlotRules formation2 = GameApp.Rules.CustomFormations[i2];
			SimpleBox formationBox = new SimpleBox();
			formationBox.NineSlice.Flags = NineSliceFlags.None;
			formationBox.Size = new Vector2(50f, 70f);
			formationBox.Children.ClipChildren = false;
			expandBox.AddChild(formationBox);
			Button btn2 = new Button(WidgetRules.Instance.SquareButton);
			btn2.Rect = new Rect(0f, 20f, 50f, 50f);
			btn2.TextProvider = formation2.LetterKey;
			btn2.StateNormalTextRenderer.FontSize = 32;
			btn2.StateHighlightedTextRenderer.FontSize = 32;
			btn2.StatePressedTextRenderer.FontSize = 32;
			btn2.StateDisabledTextRenderer.FontSize = 32;
			btn2.ToolTips.TextProvider = new ReloadableFuncString(() =>
			{
				int num = index2 + GameApp.Rules.Formations.Length;
				CustomInputInfo customInputInfo = ((num < Inputs.Formations.MakeFormation.Length) ? (Inputs.Formations.MakeFormation[num].Primary ?? Inputs.Formations.MakeFormation[num].Secondary) : null);
				return (customInputInfo != null) ? Strings.FormatText("Formations/NameHotkeyTipFmt", formation2.NameKey, customInputInfo) : Strings.FormatText("Formations/NameTipFmt", formation2.NameKey);
			});
			btn2.ToolTips.InputDisabledTextProvider = btn2.ToolTips.TextProvider;
			formationBox.AddChild(btn2);
			btn2.Clicked += delegate
			{
				CustomFormation customFormation = formationsBox._game.LocalPlayerMemory.CustomFormations[index2];
				CollisionAvoidanceFlags desiredCollisionAvoidanceFlags = Command.GetDesiredCollisionAvoidanceFlags();
				MPInput input = customFormation.MakeFormationInput(formationsBox._game.Sim.PlayerInput.SelectedCommandExecutableShips, desiredCollisionAvoidanceFlags, playSound: true);
				formationsBox._game.NetManager.EnqueueInput(input);
			};
			Button saveBtn = new Button();
			saveBtn.Rect = new Rect(0f, 0f, 50f, 20f);
			saveBtn.TextProvider = Strings.KeyString("Formations/Save");
			saveBtn.ToolTips.TextProvider = Strings.KeyString("Formations/SaveTip");
			saveBtn.StateNormalTextRenderer.FontSize = 12;
			saveBtn.StateHighlightedTextRenderer.FontSize = 12;
			saveBtn.StatePressedTextRenderer.FontSize = 12;
			saveBtn.StateDisabledTextRenderer.FontSize = 12;
			formationBox.AddChild(saveBtn);
			saveBtn.Clicked += delegate
			{
				MPEnqueueCommandsInput mPEnqueueCommandsInput = new MPEnqueueCommandsInput(append: false, playLocalSound: false);
				foreach (FollowCommand current in FollowCommand.CreateAdHocFormationCommands(formationsBox._game.Sim.PlayerInput.SelectedCommandExecutableShips, isTentative: false, checkDistance: false, useShipDest: true))
				{
					mPEnqueueCommandsInput.Commands.Add(current);
				}
				formationsBox._game.NetManager.EnqueueInput(mPEnqueueCommandsInput);
				CustomFormation customFormation = CustomFormation.CreateFrom(formationsBox._game.Sim.PlayerInput.SelectedCommandExecutableShips);
				if (customFormation != null)
				{
					formationsBox._game.LocalPlayerMemory.CustomFormations.Add(index2, customFormation);
				}
			};
			Button deleteBtn = new Button();
			deleteBtn.Rect = new Rect(0f, 0f, 50f, 20f);
			deleteBtn.TextProvider = Strings.KeyString("Formations/Delete");
			deleteBtn.ToolTips.TextProvider = Strings.KeyString("Formations/DeleteTip");
			deleteBtn.StateNormalTextRenderer.FontSize = 12;
			deleteBtn.StateHighlightedTextRenderer.FontSize = 12;
			deleteBtn.StatePressedTextRenderer.FontSize = 12;
			deleteBtn.StateDisabledTextRenderer.FontSize = 12;
			formationBox.AddChild(deleteBtn);
			deleteBtn.Clicked += delegate
			{
				formationsBox._game.LocalPlayerMemory.CustomFormations.Remove(index2);
			};
			this.BeforeInputWhileActive(delegate
			{
				bool flag = formationsBox._game.LocalPlayerMemory.CustomFormations.ContainsKey(index2);
				btn2.SelfInputActive = flag;
				saveBtn.SelfActive = !flag;
				deleteBtn.SelfActive = flag;
			});
		}
		RenderSettings.TransformAnchor = new Vector2(0f, 1f);
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
			widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Called when the formation cancel button is clicked.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		MPMultiInput mpClearInput = new MPMultiInput();
		MPEnqueueCommandsInput mpEnqueueInput = new MPEnqueueCommandsInput(append: true, playLocalSound: false);
		foreach (Ship ship in _game.Sim.PlayerInput.SelectedShips)
		{
			mpClearInput.SubInputs.Add(MPRemoveCommandInput.ClearCommands(ship, autoCancelSalvageJobs: true));
			if (ship.Commands.CurDisplayedCommand is FollowCommand { IsFormation: not false } fc)
			{
				Ship leadShip = fc.GetLeadShipDisplayed();
				if (leadShip.Commands.CurDisplayedCommand is AttackCommand atkCmd && atkCmd.IsValid() && atkCmd.Target.CanBeAttackedBy(ship))
				{
					AttackCommand newCmd = new AttackCommand(ship, ship.Commands.AllocLocalCommandID(), atkCmd.Target, fc.CollisionAvoidanceFlags, isTentative: false, isConfirmed: false, rotationOnly: false, fc.WaitForCrew);
					mpEnqueueInput.Commands.Add(newCmd);
					continue;
				}
				using (TempList<(Vector2, Direction, Time, Color)> dests = TempList<(Vector2, Direction, Time, Color)>.Alloc())
				{
					fc.GetWorldDestinations(dests, ship.WorldCenter);
					if (dests.Count > 0)
					{
						for (int i = 0; i < dests.Count; i++)
						{
							Vector2 loc = dests[i].Item1;
							MoveCommand newCmd2 = new MoveCommand(ship, ship.Commands.AllocLocalCommandID(), loc, null, fc.CollisionAvoidanceFlags, isTentative: false, forceDestinationRotation: false, fc.WaitForCrew);
							mpEnqueueInput.Commands.Add(newCmd2);
						}
					}
				}
				continue;
			}
			foreach (Command cmd in ship.Commands.DisplayedCommands)
			{
				mpEnqueueInput.Commands.Add(cmd.Clone(cmd.Ship.Commands.AllocLocalCommandID()));
			}
		}
		_game.NetManager.EnqueueInput(mpClearInput);
		if (Settings.EnableArrivalMatching)
		{
			mpEnqueueInput.MatchArrivalTimes();
		}
		_game.NetManager.EnqueueInput(mpEnqueueInput);
	}
}

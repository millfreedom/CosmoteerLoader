using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// Allows the local player to purchase tech offerings or stash them for a later round.
/// </summary>
internal class BuildBattleTechButton : SimpleBox
{
	public BuildBattleTechButton(ID<BuildBattleTechRules>? techID, BuildBattleGameModeManager modeManager, int playerIndex, bool isStash)
	{
		SelfActive = true;
		Size = new Vector2(92f, 92f);
		BuildBattleTechRules tech;
		WidgetTextRenderer costText;
		if (techID.HasValue)
		{
			NineSlice.Flags = NineSliceFlags.None;
			tech = modeManager.Rules.TechsByID[techID.Value];
			ImageButton btn = new ImageButton(tech.Icon);
			btn.ImageRectController.InnerRectMode = InnerRectMode.Fill;
			btn.ImageRectController.BorderPadding = new Borders(12f, 12f, 12f, 12f);
			btn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			btn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			btn.SelfActive = true;
			btn.SelfInputActivated += delegate
			{
				btn.ImageSprite.Shader = tech.Icon.Shader;
			};
			btn.SelfInputDeactivated += delegate
			{
				btn.ImageSprite.Shader = WidgetRules.Instance.GrayscaleIconShader;
			};
			AddChild(btn);
			if (tech.SecondaryIcon != null)
			{
				WidgetSingleSprite secondaryIcon = new WidgetSingleSprite(btn.ImageSprite.RectProvider, tech.SecondaryIcon);
				secondaryIcon.ScaleMode = SpriteScaleMode.None;
				btn.Components.Add(secondaryIcon);
				btn.SelfInputActivated += delegate
				{
					secondaryIcon.Shader = tech.SecondaryIcon.Shader;
				};
				btn.SelfInputDeactivated += delegate
				{
					secondaryIcon.Shader = WidgetRules.Instance.GrayscaleIconShader;
				};
			}
			btn.Clicked += delegate
			{
				modeManager.Game.NetManager.EnqueueInput(new BuildBattleGameModeManager.MPUnlockTechInput(tech.ID));
				App.Audio.Play(modeManager.Game.Rules.GameGui.BlueprintUnlockedSound, AudioGroups.Interface);
			};
			WidgetTextRenderer nameText = new WidgetTextRenderer(btn.StateNormalNineSlice);
			nameText.CopySettingsFrom(WidgetRules.Instance.Label.TextRenderer);
			nameText.TextProvider = tech.NameKey;
			nameText.HAlignment = HAlignment.Left;
			nameText.VAlignment = VAlignment.Bottom;
			nameText.FontSize = 12;
			nameText.Font = WidgetRules.Instance.ShadowFont;
			nameText.Padding = new Borders(1f, 0f, 0f, 0f);
			nameText.OversizeMode = OversizeMode.Wrap;
			btn.Components.Add(nameText);
			costText = new WidgetTextRenderer(btn.StateNormalNineSlice);
			costText.CopySettingsFrom(WidgetRules.Instance.Label.TextRenderer);
			costText.XmlFormatting = true;
			costText.HAlignment = HAlignment.Left;
			costText.VAlignment = VAlignment.Top;
			costText.FontSize = 12;
			costText.Font = WidgetRules.Instance.ShadowFont;
			costText.Padding = new Borders(1f, 0f, 0f, 0f);
			btn.Components.Add(costText);
			ImageButton refundBtn = new ImageButton(modeManager.Rules.RefundIcon);
			refundBtn.AnchorRect = AnchorPresets.TopRight;
			refundBtn.Rect = new Rect(-26f, 2f, 24f, 24f);
			refundBtn.ToolTips.TextProvider = Strings.KeyString("BuildBattleMode/RefundTip");
			refundBtn.SelfActive = false;
			AddChild(refundBtn);
			refundBtn.Clicked += delegate
			{
				if (modeManager.CanRefundTech(tech.ID, playerIndex, flashAndSoundOnError: true))
				{
					modeManager.Game.NetManager.EnqueueInput(new BuildBattleGameModeManager.MPRefundTechInput(tech.ID));
				}
			};
			if (!isStash)
			{
				ImageButton saveToStashBtn = new ImageButton(modeManager.Rules.SendToStashIcon);
				saveToStashBtn.AnchorRect = AnchorPresets.TopRight;
				saveToStashBtn.Rect = new Rect(-26f, 2f, 24f, 24f);
				saveToStashBtn.ToolTips.TextProvider = Strings.KeyString("BuildBattleMode/SaveToStashTip");
				saveToStashBtn.SelfActive = false;
				saveToStashBtn.SelfInputActivated += delegate
				{
					saveToStashBtn.ImageSprite.Shader = GameApp.Rules.Menus.LockIcon.Shader;
				};
				saveToStashBtn.SelfInputDeactivated += delegate
				{
					saveToStashBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
				};
				saveToStashBtn.Clicked += delegate
				{
					modeManager.Game.NetManager.EnqueueInput(new BuildBattleGameModeManager.MPStashTechInput(tech.ID));
				};
				AddChild(saveToStashBtn);
				btn.BeforeInputWhileActive(delegate
				{
					bool flag = modeManager.PlayerUnlockedTechs.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> value) && value.Contains(tech.ID);
					bool flag2 = false;
					bool flag3 = false;
					if (!modeManager.PlayersStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> value2) || (modeManager.PlayersUnlockedStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> value3) && value3 == value2))
					{
						flag2 = true;
					}
					ID<BuildBattleTechRules> value4 = value2;
					ID<BuildBattleTechRules>? iD = techID;
					if (value4 == iD)
					{
						flag3 = true;
					}
					refundBtn.SelfActive = flag && !flag3;
					saveToStashBtn.SelfActive = !flag | flag3;
					saveToStashBtn.SelfInputActive = flag2 && !flag && !flag3;
					_UpdateCost(flag, out var canAfford);
					btn.SelfInputActive = canAfford && !flag && !flag3;
				});
			}
			else
			{
				ImageButton unstashBtn = new ImageButton(GameApp.Rules.Menus.ExitIcon);
				unstashBtn.AnchorRect = AnchorPresets.TopRight;
				unstashBtn.Rect = new Rect(-26f, 2f, 24f, 24f);
				unstashBtn.ToolTips.TextProvider = Strings.KeyString("BuildBattleMode/UnstashTip");
				unstashBtn.SelfActive = false;
				unstashBtn.Clicked += delegate
				{
					modeManager.Game.NetManager.EnqueueInput(new BuildBattleGameModeManager.MPUnStashTechInput(tech.ID));
				};
				AddChild(unstashBtn);
				btn.BeforeInputWhileActive(delegate
				{
					bool flag = modeManager.PlayerUnlockedTechs.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> value) && value.Contains(tech.ID);
					refundBtn.SelfActive = flag;
					unstashBtn.SelfActive = !flag;
					_UpdateCost(flag, out var canAfford);
					btn.SelfInputActive = canAfford && !flag;
				});
			}
		}
		else
		{
			Image stashImage = new Image(modeManager.Rules.StashIcon);
			stashImage.AnchorRect = AnchorPresets.Fill;
			stashImage.Sprite.ScaleMode = SpriteScaleMode.None;
			AddChild(stashImage);
		}
		void _UpdateCost(bool isUnlocked, out bool canAfford)
		{
			int cost = tech.Cost;
			int unlockedTechsCount = (isUnlocked ? (modeManager.PlayerUnlockedTechsThisRound[playerIndex].Count - 1) : modeManager.PlayerUnlockedTechsThisRound[playerIndex].Count);
			int additionalCost = unlockedTechsCount * modeManager.Init.AdditionalUnlockCost;
			int totalCost = cost + additionalCost;
			canAfford = totalCost <= 0 || totalCost <= modeManager.Game.LocalPlayerSpendableMoney;
			if (!isUnlocked)
			{
				costText.Text = Strings.FormatText("BuildBattleMode/BuyTechFmt", totalCost.ToXmlCostString(canAfford));
			}
			else
			{
				totalCost = -totalCost;
				costText.Text = Strings.FormatText("BuildBattleMode/BuyTechFmt", totalCost.ToXmlCostString());
			}
		}
	}
}

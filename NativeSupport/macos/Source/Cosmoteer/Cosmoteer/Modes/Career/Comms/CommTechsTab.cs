using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.TechTree;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// A tab of the CommWindow that allows the player to purchase part techs.
/// </summary>
internal class CommTechsTab
{
	/// <summary>
	/// Purchases a part tech.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "BuyTech")]
	public class MPBuyTechInput : MPInput
	{
		/// <summary>
		/// Gets the part tech being purchased.
		/// </summary>
		[Serialize]
		public ID<TechRules> TechID { get; private set; }

		/// <summary>
		/// Gets the ship from which the tech will be purchased.
		/// </summary>
		[Serialize]
		public Ship? FromShip { get; private set; }

		/// <summary>
		/// Creates a new MPBuyTechInput.
		/// </summary>
		public MPBuyTechInput(ID<TechRules> techID, Ship fromShip)
		{
			TechID = techID;
			FromShip = fromShip;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (!GameApp.Rules.CareerMode.TechsByID.TryGetValue(TechID, out TechRules tech) || FromShip == null || !FromShip.IsWithinSightOfPlayer(playerIndex))
			{
				return;
			}
			TechManager playerTechs = ((CareerGameModeManager)game.Mode).Techs;
			if (!playerTechs.IsTechUnlocked(TechID) && playerTechs.HasPrerequisites(tech))
			{
				int cost = GetTechCost(game, tech, FromShip);
				PlayerState playerState = game.GetPlayerState(playerIndex, deterministic: true);
				if (cost <= 0 || playerState.Money >= cost)
				{
					playerTechs.UnlockTech(TechID);
					playerState.Money -= cost;
				}
			}
		}
	}

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the TechManager.
	/// </summary>
	public TechManager Techs => ((CareerGameModeManager)Game.Mode).Techs;

	/// <summary>
	/// Gets the NPC ship receiving the call.
	/// </summary>
	public Ship Callee { get; }

	/// <summary>
	/// Creates a new CommTechsTab.
	/// </summary>
	public CommTechsTab(ScrollBox pageBox, GameRoot game, Ship callee)
	{
		CommTechsTab commTechsTab = this;
		if (pageBox == null)
		{
			throw new ArgumentNullException("pageBox");
		}
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		Game = game;
		Callee = callee;
		pageBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		pageBox.Children.BorderPadding = new Borders(10f);
		pageBox.Children.WidgetPadding = new Vector2(10f);
		pageBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
		Label info = new Label();
		info.TextProvider = Strings.KeyString("CommWindow/TechsInfo");
		info.TextRenderer.XmlFormatting = true;
		info.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		info.AutoSize.HeightPadding = 20f;
		pageBox.AddChild(info);
		TabBox groupTabs = new TabBox();
		groupTabs.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		groupTabs.NineSlice.Flags = NineSliceFlags.None;
		groupTabs.TabsListBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterTopWrap;
		groupTabs.Children.ClipChildren = false;
		pageBox.AddChild(groupTabs);
		Dictionary<ID<EditorGroupRules>, ScrollBox> tabBoxes = new Dictionary<ID<EditorGroupRules>, ScrollBox>();
		TechRules[] techs = GameApp.Rules.CareerMode.Techs;
		foreach (TechRules tech in techs)
		{
			if (Techs.IsTechUnlocked(tech.ID))
			{
				continue;
			}
			foreach (ID<EditorGroupRules> editorGroup in tech.EditorGroups)
			{
				ScrollBox tabBox = _GetEditorTabBox(editorGroup);
				LayoutBox box = new LayoutBox();
				box.AutoSize.MinHeight = 112f;
				box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				box.DockedChildren.BorderPadding = new Borders(10f);
				box.DockedChildren.RemainderPadding = new Borders(10f, 0f, 10f, 0f);
				box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				box.Children.WidgetPadding = new Vector2(10f);
				tabBox.AddChild(box);
				Image icon = new Image(tech.Icon);
				icon.Sprite.ScaleMode = SpriteScaleMode.None;
				icon.DockMode = DockMode.Left;
				icon.Width = box.AutoSize.MinScreenHeight - 20f - 2f;
				icon.ToolTips.TextProvider = GetTooltip(tech);
				icon.ToolTipDisplay = game.Gui.ToolTipLeft;
				box.DockedChildren.Add(icon);
				WidgetSingleSprite secondaryIcon = null;
				if (tech.SecondaryIcon != null)
				{
					secondaryIcon = new WidgetSingleSprite(icon.Sprite.RectProvider, tech.SecondaryIcon);
					secondaryIcon.ScaleMode = SpriteScaleMode.None;
					icon.Components.Add(secondaryIcon);
				}
				Label name = new Label();
				name.TextProvider = tech.NameKey;
				name.TextRenderer.FontSize = 20;
				name.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
				name.TextRenderer.HAlignment = HAlignment.Left;
				name.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				box.AddChild(name);
				Label desc = new Label();
				desc.TextProvider = tech.DescriptionKey;
				desc.TextRenderer.HAlignment = HAlignment.Left;
				desc.TextRenderer.XmlFormatting = true;
				desc.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				box.AddChild(desc);
				Label prereqs = null;
				if (!tech.NotInDemo)
				{
					if (tech.Prerequisites != null)
					{
						prereqs = new Label();
						prereqs.Text = _GetPrerequisitesText();
						prereqs.TextRenderer.HAlignment = HAlignment.Left;
						prereqs.TextRenderer.XmlFormatting = true;
						prereqs.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
						box.AddChild(prereqs);
					}
				}
				else
				{
					Label notInDemo = new Label();
					notInDemo.TextProvider = Strings.KeyString("Wishlist/NotInDemo");
					notInDemo.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
					notInDemo.TextRenderer.HAlignment = HAlignment.Left;
					notInDemo.TextRenderer.XmlFormatting = true;
					notInDemo.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
					box.AddChild(notInDemo);
				}
				SimpleBox rightBox = new SimpleBox();
				rightBox.DockMode = DockMode.Right;
				rightBox.NineSlice.Flags = NineSliceFlags.None;
				rightBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				rightBox.Children.ClipChildren = false;
				box.DockedChildren.Add(rightBox);
				Button buy = new Button();
				buy.AnchorRect = new Rect(0f, 0.5f, 0f, 0f);
				buy.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				buy.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				buy.AutoSize.WidthPadding = 20f;
				buy.AutoSize.HeightPadding = 20f;
				buy.AutoSize.Anchor = new Vector2(0f, 0.5f);
				buy.StateNormalTextRenderer.XmlFormatting = true;
				buy.StateHighlightedTextRenderer.XmlFormatting = true;
				buy.StatePressedTextRenderer.XmlFormatting = true;
				buy.StateDisabledTextRenderer.XmlFormatting = true;
				rightBox.AddChild(buy);
				buy.Clicked += delegate
				{
					if (!tech.NotInDemo)
					{
						commTechsTab.Game.NetManager.EnqueueInput(new MPBuyTechInput(tech.ID, commTechsTab.Callee));
						App.Audio.Play(commTechsTab.Game.Rules.GameGui.BlueprintUnlockedSound, AudioGroups.Interface);
					}
					else
					{
						WishlistDialog.ShowFeatureMissing();
					}
				};
				box.BeforeInputWhileActive(delegate
				{
					if (commTechsTab.Techs.IsTechUnlocked(tech.ID))
					{
						box.SelfActive = false;
						box.RenderingDeactivated += delegate
						{
							tabBox.Children.Remove(box);
						};
					}
					else
					{
						bool flag = !tech.NotInDemo && commTechsTab.Techs.HasPrerequisites(tech);
						icon.Sprite.Shader = ((!flag) ? WidgetRules.Instance.GrayscaleIconShader : tech.Icon?.Shader);
						WidgetSingleSprite widgetSingleSprite = secondaryIcon;
						if (widgetSingleSprite != null)
						{
							widgetSingleSprite.Shader = ((!flag) ? WidgetRules.Instance.GrayscaleIconShader : tech.SecondaryIcon?.Shader);
						}
						name.TextRenderer.Color = (flag ? WidgetRules.Instance.GoodTextColor : Color.Gray);
						desc.TextRenderer.Color = (flag ? Label.Default.TextRenderer.Color : Color.Gray);
						Label label = prereqs;
						if (label != null)
						{
							label.Text = _GetPrerequisitesText();
						}
						int techCost = GetTechCost(commTechsTab.Game, tech, commTechsTab.Callee);
						bool flag2 = techCost <= 0 || techCost <= game.LocalPlayerSpendableMoney;
						buy.Text = Strings.FormatText("CommWindow/BuyTechFmt", techCost.ToXmlCostString(flag2));
						buy.SelfInputActive = tech.NotInDemo || (flag2 & flag);
					}
				});
				WidgetRules.AddWidgetLocationTweens(box, 0.2f);
				box.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
				{
					if (Settings.UIAnimations)
					{
						widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
						widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(-10f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
					}
				})
				{
					InTime = 0.2f,
					OutTime = 0.2f,
					DontAnimateAtFull = true
				});
				ScrollBox _GetEditorTabBox(ID<EditorGroupRules> key)
				{
					if (tabBoxes.TryGetValue(key, out ScrollBox tabBox2))
					{
						return tabBox2;
					}
					EditorGroupRules egr = GameApp.Rules.Game.GameGui.Build.EditorGroups[key];
					ImageListItem tabButton = new ImageListItem(egr.Icon, null);
					tabButton.CopySettingsFrom(WidgetRules.Instance.TabButton);
					tabButton.ToolTips.TextProvider = egr.NameKey;
					tabButton.ToolTipDisplay = game.Gui.ToolTipAbove;
					tabButton.Size = new Vector2(50f, 50f);
					tabButton.AutoSize.AutoWidthMode = AutoSizeMode.Disable;
					tabButton.ImageRectController.InnerRectMode = InnerRectMode.Fill;
					tabButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					tabBox2 = new ScrollBox();
					tabBox2.CopySettingsFrom(TabBox.DefaultPageBox);
					tabBox2.NineSlice.Flags = NineSliceFlags.None;
					tabBox2.AnchorRect = AnchorPresets.Fill;
					tabBox2.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
					tabBox2.Children.BorderPadding = new Borders(0f, 15f, 0f, 0f);
					tabBox2.Children.WidgetPadding = new Vector2(10f);
					tabBox2.Children.ClipChildren = false;
					tabBox2.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
					tabBox2.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
					tabBox2.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
					groupTabs.AddTab(tabButton, tabBox2);
					tabBoxes.Add(key, tabBox2);
					return tabBox2;
				}
				string _GetPrerequisitesText()
				{
					StringBuilder sb;
					using (TempStringBuilder.Alloc(out sb))
					{
						foreach (ID<TechRules> id in tech.Prerequisites)
						{
							TechRules tr = GameApp.Rules.CareerMode.TechsByID[id];
							if (sb.Length > 0)
							{
								sb.Append(", ");
							}
							if (commTechsTab.Techs.IsTechUnlocked(id))
							{
								StringBuilder stringBuilder = sb;
								StringBuilder stringBuilder2 = stringBuilder;
								StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(13, 1, stringBuilder);
								handler.AppendLiteral("<gray>");
								handler.AppendFormatted(StringTools.EscapeForXml(tr.NameKey.Text));
								handler.AppendLiteral("</gray>");
								stringBuilder2.Append(ref handler);
							}
							else
							{
								StringBuilder stringBuilder = sb;
								StringBuilder stringBuilder3 = stringBuilder;
								StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder);
								handler.AppendLiteral("<bad>");
								handler.AppendFormatted(StringTools.EscapeForXml(tr.NameKey.Text));
								handler.AppendLiteral("</bad>");
								stringBuilder3.Append(ref handler);
							}
						}
						return Strings.FormatText("CommWindow/PrerequisitesFmt", sb);
					}
				}
			}
		}
	}

	/// <summary>
	/// Gets the stats for the specified part tech
	/// </summary>
	private static ITextProvider? GetTooltip(TechRules tech)
	{
		if (tech.PartsUnlocked != null)
		{
			foreach (ID<PartRules> part in tech.PartsUnlocked)
			{
				ShipRules[] ships = GameApp.Rules.Ships;
				foreach (ShipRules sr in ships)
				{
					if (sr.PartsByID.TryGetValue(part, out PartRules pr))
					{
						return pr.DescriptionlessToolTipText;
					}
				}
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the cost to purchase the specified blueprint tech from the specified ship.
	/// </summary>
	private static int GetTechCost(GameRoot game, TechRules tech, Ship callee)
	{
		if (game.Sim.Mode.AllowFreeBuild)
		{
			return 0;
		}
		float factor = 1f;
		FactionRules faction = FactionRules.GetFaction(callee.Metadata.PlayerIndex);
		if (faction != null)
		{
			factor *= ((CareerGameModeManager)game.Mode).GetCurrentReputationTitle(faction.ID).TechBuyCostFactor;
		}
		return (int)Mathx.Round((float)tech.Cost * factor);
	}
}

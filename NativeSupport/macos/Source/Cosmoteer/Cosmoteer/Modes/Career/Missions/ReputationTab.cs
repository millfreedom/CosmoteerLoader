using System;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// A tab of the CareerLogWindow that displays the player's fame and faction reputations.
/// </summary>
internal class ReputationTab
{
	/// <summary>
	/// Displays one of the player's reputation scores.
	/// </summary>
	private class ReputationBox : LayoutBox
	{
		private readonly Func<int> _getReputation;

		private readonly Milestone[] _milestones;

		private readonly Label _amount;

		private readonly Label _title;

		private readonly ProgressBar? _progressBarPositive;

		private readonly ProgressBar? _progressBarNegative;

		private readonly WidgetChildren<Image> _milestoneEmptyDots;

		private readonly WidgetChildren<Image>? _milestonePositiveDots;

		private readonly WidgetChildren<Image>? _milestoneNegativeDots;

		private readonly int _firstPositiveMilestone = int.MaxValue;

		private readonly bool _amountColorOverridden;

		/// <summary>
		/// Creates a new ReputationBox.
		/// </summary>
		public ReputationBox(GameRoot game, ISprite icon, ITextProvider name, Func<int> getReputation, Milestone[] milestones, ProgressBar? overrideProgressBar = null, Image? overrideMilestoneDot = null, Color? overrideAmountColor = null)
		{
			Color? overrideAmountColor2 = overrideAmountColor;
			_getReputation = getReputation;
			_milestones = milestones;
			_amountColorOverridden = overrideAmountColor2.HasValue;
			Height = 64f;
			NineSlice.Flags = NineSliceFlags.None;
			Image img = new Image(icon);
			img.Width = Height;
			img.DockMode = DockMode.Left;
			img.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			DockedChildren.Add(img);
			Label nameLbl = new Label();
			nameLbl.TextProvider = name;
			nameLbl.AnchorRect = AnchorPresets.TopStretch;
			nameLbl.Bottom = 32f;
			nameLbl.Left = 10f;
			nameLbl.TextRenderer.HAlignment = HAlignment.Left;
			nameLbl.TextRenderer.VAlignment = VAlignment.Bottom;
			AddChild(nameLbl);
			_amount = new Label();
			_amount.AnchorRect = AnchorPresets.TopStretch;
			_amount.Bottom = 32f;
			_amount.TextRenderer.Font = WidgetRules.Instance.GlowFont;
			_amount.TextRenderer.FontSize = 20;
			_amount.TextRenderer.FontStyle = FontStyle.Bold;
			_amount.TextRenderer.HAlignment = HAlignment.Center;
			_amount.TextRenderer.VAlignment = VAlignment.Bottom;
			_amount.TextRenderer.Color = overrideAmountColor2 ?? WidgetRules.Instance.GoodTextColor;
			AddChild(_amount);
			_title = new Label();
			_title.AnchorRect = AnchorPresets.TopStretch;
			_title.Bottom = 32f;
			_title.Right = -10f;
			_title.TextRenderer.HAlignment = HAlignment.Right;
			_title.TextRenderer.VAlignment = VAlignment.Bottom;
			_title.TextRenderer.Color = Color.Gray;
			AddChild(_title);
			bool hasPositive = milestones[^1].Reputation > 0;
			bool hasNegative = milestones[0].Reputation < 0;
			float zeroT = GetNormalizedProgress(0, out ITextProvider _);
			if (hasPositive)
			{
				_progressBarPositive = new ProgressBar(overrideProgressBar ?? WidgetRules.Instance.ThinProgressBarGood);
				_progressBarPositive.AnchorRect = Rect.FromEdges(zeroT, 1f, 1f, 1f);
				_progressBarPositive.Rect = Rect.FromEdges(hasNegative ? (-16) : 0, -32f, 0f, 0f);
				_progressBarPositive.EmptyValue = zeroT;
				_progressBarPositive.FullValue = 1f;
				AddChild(_progressBarPositive);
			}
			if (hasNegative)
			{
				_progressBarNegative = new ProgressBar(overrideProgressBar ?? WidgetRules.Instance.ThinProgressBarBad);
				_progressBarNegative.AnchorRect = Rect.FromEdges(0f, 1f, zeroT, 1f);
				_progressBarNegative.Rect = Rect.FromEdges(0f, -32f, hasPositive ? 16 : 0, 0f);
				_progressBarNegative.EmptyValue = zeroT;
				_progressBarNegative.FullValue = 0f;
				_progressBarNegative.Fill.HorizontalFillMode = HorizontalFillMode.RightToLeft;
				AddChild(_progressBarNegative);
			}
			Widget progressDots = new Widget
			{
				AnchorRect = AnchorPresets.BottomStretch,
				Top = -32f,
				ToolTipDisplay = game.Gui.ToolTipBelow
			};
			AddChild(progressDots);
			_milestoneEmptyDots = new WidgetChildren<Image>(progressDots);
			_milestoneEmptyDots.ClipChildren = false;
			_milestoneEmptyDots.BorderPadding = new Borders(0f, 0f, 32f, 0f);
			progressDots.Components.Add(_milestoneEmptyDots);
			for (int i = 0; i < milestones.Length; i++)
			{
				Image dot = new Image(WidgetRules.Instance.ProgressDotEmpty);
				dot.AnchorRect = new Rect(milestones[i].NormalizedPos, 0f, 0f, 0f);
				dot.ToolTips.TextProvider = _GetDotTooltip(in milestones[i]);
				_milestoneEmptyDots.Add(dot);
			}
			if (hasPositive)
			{
				_milestonePositiveDots = new WidgetChildren<Image>(progressDots);
				_milestonePositiveDots.ClipChildren = false;
				_milestonePositiveDots.BorderPadding = new Borders(0f, 0f, 32f, 0f);
				progressDots.Components.Add(_milestonePositiveDots);
				for (int j = 0; j < milestones.Length; j++)
				{
					if (milestones[j].Reputation >= 0)
					{
						Image dot2 = new Image(overrideMilestoneDot ?? WidgetRules.Instance.ProgressDotGood);
						dot2.AnchorRect = new Rect(milestones[j].NormalizedPos, 0f, 0f, 0f);
						dot2.ToolTips.TextProvider = _GetDotTooltip(in milestones[j]);
						_milestonePositiveDots.Add(dot2);
						_firstPositiveMilestone = Mathx.Min(_firstPositiveMilestone, j);
					}
				}
			}
			if (hasNegative)
			{
				_milestoneNegativeDots = new WidgetChildren<Image>(progressDots);
				_milestoneNegativeDots.ClipChildren = false;
				_milestoneNegativeDots.BorderPadding = new Borders(0f, 0f, 32f, 0f);
				progressDots.Components.Add(_milestoneNegativeDots);
				for (int k = 0; k < milestones.Length; k++)
				{
					if (milestones[k].Reputation <= 0)
					{
						Image dot3 = new Image(overrideMilestoneDot ?? WidgetRules.Instance.ProgressDotBad);
						dot3.AnchorRect = new Rect(milestones[k].NormalizedPos, 0f, 0f, 0f);
						dot3.ToolTips.TextProvider = _GetDotTooltip(in milestones[k]);
						_milestoneNegativeDots.Add(dot3);
					}
				}
			}
			this.BeforeDrawWhileActive(OnUpdateState);
			ITextProvider _GetDotTooltip(in Milestone m)
			{
				Color c = overrideAmountColor2 ?? ((m.Reputation >= 0) ? WidgetRules.Instance.GoodTextColor : WidgetRules.Instance.BadTextColor);
				return Strings.KeyStringFmt("ReputationLog/MilestoneFmt", c.FormatWithXml(m.Reputation.ToString("N0")), m.Name, m.Tooltip);
			}
		}

		/// <summary>
		/// Called every frame to update the state of this ReputationBox.
		/// </summary>
		private void OnUpdateState(object? sender, EventArgs e)
		{
			int rep = _getReputation();
			_amount.Text = rep.ToString("N0");
			if (!_amountColorOverridden)
			{
				_amount.TextRenderer.Color = ((rep >= 0) ? WidgetRules.Instance.GoodTextColor : WidgetRules.Instance.BadTextColor);
			}
			float progressT = GetNormalizedProgress(rep, out ITextProvider title);
			_title.TextProvider = title;
			if (rep >= 0)
			{
				for (int i = 0; i < _milestoneEmptyDots.Count; i++)
				{
					int r = _milestones[i].Reputation;
					_milestoneEmptyDots[i].SelfActive = r < 0 || r > rep;
				}
				if (_milestonePositiveDots != null)
				{
					for (int j = 0; j < _milestonePositiveDots.Count; j++)
					{
						int r2 = _milestones[j + _firstPositiveMilestone].Reputation;
						_milestonePositiveDots[j].SelfActive = rep >= r2;
					}
				}
				if (_milestoneNegativeDots != null)
				{
					for (int k = 0; k < _milestoneNegativeDots.Count; k++)
					{
						_milestoneNegativeDots[k].SelfActive = false;
					}
				}
				if (_progressBarPositive != null)
				{
					_progressBarPositive.ProgressNineSlice.SelfActive = true;
					_progressBarPositive.Value = progressT;
				}
				if (_progressBarNegative != null)
				{
					_progressBarNegative.ProgressNineSlice.SelfActive = false;
				}
				return;
			}
			for (int l = 0; l < _milestoneEmptyDots.Count; l++)
			{
				int r3 = _milestones[l].Reputation;
				_milestoneEmptyDots[l].SelfActive = r3 > 0 || r3 < rep;
			}
			if (_milestonePositiveDots != null)
			{
				for (int m = 0; m < _milestonePositiveDots.Count; m++)
				{
					_milestonePositiveDots[m].SelfActive = false;
				}
			}
			if (_milestoneNegativeDots != null)
			{
				for (int n = 0; n < _milestoneNegativeDots.Count; n++)
				{
					int r4 = _milestones[n].Reputation;
					_milestoneNegativeDots[n].SelfActive = rep <= r4;
				}
			}
			if (_progressBarPositive != null)
			{
				_progressBarPositive.ProgressNineSlice.SelfActive = false;
			}
			if (_progressBarNegative != null)
			{
				_progressBarNegative.ProgressNineSlice.SelfActive = true;
				_progressBarNegative.Value = progressT;
			}
		}

		/// <summary>
		/// Returns the normalized progress given the specified reputation.
		/// </summary>
		private float GetNormalizedProgress(int rep, out ITextProvider? title)
		{
			if ((rep >= 0) ? (rep < _milestones[0].Reputation) : (rep <= _milestones[0].Reputation))
			{
				title = _milestones[0].Name;
				return _milestones[0].NormalizedPos;
			}
			for (int i = 1; i < _milestones.Length; i++)
			{
				if ((rep >= 0) ? (rep < _milestones[i].Reputation) : (rep <= _milestones[i].Reputation))
				{
					title = _milestones[(rep >= 0) ? (i - 1) : i].Name;
					float t = Mathx.InverseLerp(_milestones[i - 1].Reputation, _milestones[i].Reputation, rep);
					return Mathx.Lerp(_milestones[i - 1].NormalizedPos, _milestones[i].NormalizedPos, t);
				}
			}
			title = _milestones[^1].Name;
			return _milestones[^1].NormalizedPos;
		}
	}

	/// <summary>
	/// Stores information about a milestone that should be rendered on the progress bar.
	/// </summary>
	private record struct Milestone(int Reputation, float NormalizedPos, ITextProvider? Name = null, ITextProvider? Tooltip = null);

	/// <summary>
	/// Gets the MissionsGuiRules.
	/// </summary>
	public MissionsGuiRules Rules => GameMode.Rules.Gui.Missions;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the CareerGameModeManager.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Creates the ReputationTab.
	/// </summary>
	public ReputationTab(ScrollBox pageBox, GameRoot game)
	{
		if (pageBox == null)
		{
			throw new ArgumentNullException("pageBox");
		}
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		pageBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		pageBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		pageBox.Children.BorderPadding = new Borders(10f);
		pageBox.Children.WidgetPadding = new Vector2(10f);
		CareerGameModeManager gameMode = (CareerGameModeManager)game.Mode;
		FameTitleRules[] fameTitles = GameMode.Rules.FameTitles;
		Milestone[] fameMilestones = new Milestone[fameTitles.Length];
		for (int i = 0; i < fameMilestones.Length; i++)
		{
			FameTitleRules ftr = fameTitles[i];
			fameMilestones[i] = new Milestone(ftr.Fame, (float)i / (float)(fameMilestones.Length - 1), ftr.NameKey, new ReloadableFuncString(() => Strings.FormatText("ReputationLog/MaxCrewFmt", gameMode.GetMaxCrew(ftr.Fame, considerFreeBuild: false))));
		}
		pageBox.AddChild(new ReputationBox(game, Rules.ReputationIcon, Strings.KeyString("ReputationLog/Fame"), () => GameMode.PlayerFame, fameMilestones, WidgetRules.Instance.ThinProgressBarFame, WidgetRules.Instance.ProgressDotFame, WidgetRules.Instance.FameTextColor));
		pageBox.AddChild(new MenuSeparator
		{
			Height = 3f
		});
		ReputationTitleRules[] repTitles = GameMode.Rules.ReputationTitles;
		Milestone[] repMilestones = new Milestone[repTitles.Length];
		for (int i2 = 0; i2 < repMilestones.Length; i2++)
		{
			ReputationTitleRules rtr = repTitles[i2];
			repMilestones[i2] = new Milestone((rtr.Reputation >= 0) ? rtr.Reputation : Mathx.Min(repTitles[i2 + 1].Reputation - 1, 0), (float)i2 / (float)(repMilestones.Length - 1), rtr.NameKey, rtr.TipKey);
		}
		FactionRules[] factions = GameApp.Rules.Factions;
		foreach (FactionRules fr in factions)
		{
			pageBox.AddChild(new ReputationBox(game, fr.Icon, fr.NameKey, () => GameMode.GetFactionReputation(fr.ID), repMilestones));
		}
	}
}

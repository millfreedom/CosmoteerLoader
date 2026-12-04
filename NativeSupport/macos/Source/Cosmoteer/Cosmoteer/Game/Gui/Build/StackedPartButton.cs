using System;
using Cosmoteer.Gui;
using Cosmoteer.Gui.ToolTips;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Animation;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Text;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui.Build;

internal class StackedPartButton : ImageButton
{
	public class StackTweenInfluencer(Time startTime, float tweenLeftFrom, Time tweenLeftDuration, float tweenRightTo, Time tweenRightDuration) : IAnimInfluencer
	{
		public bool ForceWidgetRendering => true;

		public bool AddPropertyValues(IAnimatorPropertyValues values)
		{
			Time curTime = App.Clock.Time;
			Time transitionTime = startTime + tweenLeftDuration;
			Time endTime = transitionTime + tweenRightDuration;
			if (curTime < transitionTime)
			{
				float t = Mathx.InverseLerp(startTime, transitionTime, curTime);
				float offset = tweenLeftFrom * (1f - t) - tweenRightTo;
				values.AddValue(AnimProps.XOffset, offset, 1f);
				return true;
			}
			if (curTime < endTime)
			{
				float t2 = Mathx.InverseLerp(transitionTime, endTime, curTime);
				values.AddValue(AnimProps.XOffset, 0f - tweenRightTo, 1f - t2);
				return true;
			}
			return false;
		}
	}

	private readonly WidgetTextRenderer _costText;

	private readonly WidgetTextRenderer? _commandPointText;

	private readonly int _netCommandPoints;

	private readonly WidgetMultiToolTipSource _multiToolTipSource;

	public BuildToolbox Toolbox { get; }

	public PartRules Part { get; }

	public StackedPartButton(ImageListItem? copySettingsFrom, GameGui gui, BuildToolbox toolbox, PartRules part, Vector2 baseSize, int extraStackHeight, int stackHorizontalSpacing, bool allowFavorite, int? favGroup = null)
		: base(part.EditorIcon)
	{
		Toolbox = toolbox;
		Part = part;
		if (copySettingsFrom != null)
		{
			CopySettingsFrom(copySettingsFrom);
			ImageSprite.CopySpriteFrom(part.EditorIcon);
		}
		TextProvider = part.IconNameKey ?? part.NameKey;
		Size = baseSize;
		ToolTips.TextProvider = part.ToolTipText;
		_multiToolTipSource = new WidgetMultiToolTipSource(ToolTips)
		{
			SecondaryTextProvider = part.GetSecondaryTooltipText()
		};
		ToolTips.ToolTipSourceOverride = _multiToolTipSource;
		ClickController.ClickMode = ClickMode.OnPress;
		ClickController.HotkeyMode = ClickMode.OnPress;
		_costText = new WidgetTextRenderer(StateNormalNineSlice);
		_costText.CopySettingsFrom(WidgetRules.Instance.Label.TextRenderer);
		_costText.XmlFormatting = true;
		_costText.HAlignment = HAlignment.Left;
		_costText.VAlignment = VAlignment.Top;
		_costText.FontSize = 12;
		_costText.Font = WidgetRules.Instance.ShadowFont;
		_costText.Padding = new Borders(1f, 0f, 0f, 0f);
		Components.Add(_costText);
		_netCommandPoints = Part.CommandPointsProvided - Part.CommandPointsUsed;
		_commandPointText = BuildCommandPointText();
		this.BeforeDrawWhileActive(RefreshAppearanceBeforeDraw);
		Activated += RefreshAppearanceBeforeDraw;
		if (!part.NotInDemo)
		{
			CreateStackedSlices(extraStackHeight, stackHorizontalSpacing);
		}
		else
		{
			TextProvider = Strings.KeyString("Wishlist/NotInDemo");
			StateNormalTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			StateNormalTextRenderer.HAlignment = HAlignment.Center;
			StateHighlightedTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
			StatePressedTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			StatePressedTextRenderer.HAlignment = HAlignment.Center;
			StateDisabledTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			StateDisabledTextRenderer.HAlignment = HAlignment.Center;
			StateNormalNineSlice.CopySettingsFrom(StateDisabledNineSlice);
			ClickController.ClickMode = ClickMode.OnRelease;
			ClickController.HotkeyMode = ClickMode.OnRelease;
			Clicked += delegate
			{
				WishlistDialog.ShowFeatureMissing();
			};
			_costText.SelfActive = false;
			WidgetTextRenderer? commandPointText = _commandPointText;
			if (commandPointText != null)
			{
				commandPointText.SelfActive = false;
			}
		}
		if (allowFavorite)
		{
			BuildToolbox.ConfigurePartForFavoriting(gui, part, this, favGroup, isStackedPart: true);
		}
	}

	private void CreateStackedSlices(int count, int spacing)
	{
		int extraWidth = count * spacing;
		Width += extraWidth;
		for (int i = 0; i < count; i++)
		{
			int offset = (i + 1) * spacing;
			_CloneNineSlice(StateNormalNineSlice);
			_CloneNineSlice(StateHighlightedNineSlice);
			_CloneNineSlice(StatePressedNineSlice);
			_CloneNineSlice(StateDisabledNineSlice);
			void _CloneNineSlice(WidgetNineSlice cloned)
			{
				WidgetNineSlice nineSlice = new WidgetNineSlice(this);
				nineSlice.CopySettingsFrom(cloned);
				nineSlice.Bleed -= new Borders(0f, 0f, extraWidth - offset, 0f);
				Components.Insert(0, nineSlice);
				ComponentToggles[nineSlice] = ComponentToggles[cloned];
			}
		}
		Borders borderOffset = new Borders(0f, 0f, extraWidth, 0f);
		StateDisabledNineSlice.Bleed -= borderOffset;
		StateNormalNineSlice.Bleed -= borderOffset;
		StateHighlightedNineSlice.Bleed -= borderOffset;
		StatePressedNineSlice.Bleed -= borderOffset;
	}

	private WidgetTextRenderer? BuildCommandPointText()
	{
		if (_netCommandPoints == 0)
		{
			return null;
		}
		WidgetTextRenderer text = new WidgetTextRenderer(StateNormalNineSlice);
		text.CopySettingsFrom(WidgetRules.Instance.Label.TextRenderer);
		text.TextProvider = ((_netCommandPoints > 0) ? Strings.KeyStringFmt("BuildBox/CommandPointsProvidedFmt", _netCommandPoints.ToShortValueString()) : Strings.KeyStringFmt("BuildBox/CommandPointsUsedFmt", (-_netCommandPoints).ToShortValueString()));
		if (_netCommandPoints > 0)
		{
			text.Color = WidgetRules.Instance.GoodTextColor;
		}
		text.XmlFormatting = true;
		text.HAlignment = HAlignment.Right;
		text.VAlignment = VAlignment.Top;
		text.FontSize = 12;
		text.Font = WidgetRules.Instance.ShadowFont;
		text.Padding = new Borders(0f, 0f, 1f, 0f);
		Components.Add(text);
		return text;
	}

	public void CopySettingsFrom(ImageListItem other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		DoCopySettingsFrom(base.CopySettingsFrom, other, () =>
		{
			ImageRectController.CopySettingsFrom(other.ImageRectController);
			ImageSprite.CopySettingsFrom(other.ImageSprite);
		});
	}

	private void RefreshAppearanceBeforeDraw(object? _, EventArgs? __)
	{
		_costText.Text = Toolbox.GetItemCostText(Part.Cost, Part.Resources, out var _);
		bool hasCommandPoints = !Toolbox.HasInsufficientCommandPoints(_netCommandPoints);
		SelfInputActive = !Toolbox.Game.Mode.IsPartLocked(Part, hasExisting: false, isRepair: false, out ITextProvider lockedTooltip) || Part.NotInDemo;
		ToolTips.InputDisabledTextProvider = lockedTooltip;
		_multiToolTipSource.SecondaryTextOverride = (SelfInputActive ? null : string.Empty);
		ImageSprite.Shader = ((SelfInputActive && !Part.NotInDemo) ? null : WidgetRules.Instance.GrayscaleIconShader);
		_costText.SelfActive = !Part.NotInDemo && SelfInputActive;
		if (_commandPointText != null)
		{
			_commandPointText.SelfActive = !Part.NotInDemo && SelfInputActive;
			if (_netCommandPoints < 0)
			{
				_commandPointText.Color = (hasCommandPoints ? WidgetRules.Instance.Label.TextRenderer.Color : WidgetRules.Instance.BadTextColor);
			}
		}
	}
}

using System;
using Cosmoteer.Game;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Displays the player's list of active and completed missions.
/// </summary>
internal class CareerLogWindow : WindowBox
{
	/// <summary>
	/// Gets the MissionsGuiRules.
	/// </summary>
	public MissionsGuiRules Rules => GameApp.Rules.CareerMode.Gui.Missions;

	/// <summary>
	/// Creates the CareerLogWindow for the specified game.
	/// </summary>
	public CareerLogWindow(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		TitleTextProvider = Strings.KeyString("CareerLog/Title");
		TitleLabel.TextRenderer.HAlignment = HAlignment.Left;
		TitleLabel.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
		Size = new Vector2(720f, 600f);
		ResizeController.MinSize = new Vector2(720f, 400f);
		Children.ClipPadding = new Borders(0f, -34f, 0f, 0f);
		TabBox tabs = new TabBox();
		tabs.AnchorRect = AnchorPresets.Fill;
		tabs.NineSlice.Flags = NineSliceFlags.None;
		tabs.InputBlockMode = InputBlockMode.Auto;
		tabs.TabsListBox.NineSlice.RectProvider = new OffsetRectProvider(tabs.TabsListBox.NineSlice.RectProvider, 0f, 34f);
		tabs.TabsListBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		tabs.TabsListBox.AutoSize.HeightPadding = 34f;
		tabs.TabsListBox.Children.ClipPadding = new Borders(0f, -34f, 0f, 0f);
		tabs.TabsListBox.Children.BorderPadding = new Borders(5f);
		tabs.TabsListBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterTop;
		tabs.TabsListBox.InputBlockMode = InputBlockMode.Auto;
		AddChild(tabs);
		_AddTab(Rules.LogIcon, Strings.KeyString("MissionLog/TabName"), (ScrollBox pageBox) =>
		{
			new MissionLogTab(pageBox, game);
		});
		_AddTab(Rules.ReputationIcon, Strings.KeyString("ReputationLog/TabName"), (ScrollBox pageBox) =>
		{
			new ReputationTab(pageBox, game);
		});
		Parented += OnParented;
		Unparenting += OnUnparenting;
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
		void _AddTab(ISprite icon, ITextProvider tooltip, Action<ScrollBox> pageBoxFactory)
		{
			ImageListItem tabButton = new ImageListItem(icon, null);
			tabButton.CopySettingsFrom(WidgetRules.Instance.TabButton);
			tabButton.ToolTips.TextProvider = tooltip;
			tabButton.ToolTipDisplay = game.Gui.ToolTipAbove;
			tabButton.Size = new Vector2(50f, 50f);
			tabButton.AutoSize.AutoWidthMode = AutoSizeMode.Disable;
			tabButton.ImageRectController.InnerRectMode = InnerRectMode.Fill;
			tabButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			ScrollBox pageBox = new ScrollBox(TabBox.DefaultPageBox);
			pageBox.NineSlice.Flags = NineSliceFlags.None;
			pageBox.AnchorRect = AnchorPresets.Fill;
			tabs.AddTab(tabButton, pageBox);
			if (pageBox.SelfActive)
			{
				_OnPlaceholderBoxActivated(null, null);
			}
			else
			{
				pageBox.SelfActivated += _OnPlaceholderBoxActivated;
			}
			void _OnPlaceholderBoxActivated(object? sender, EventArgs? e)
			{
				pageBoxFactory(pageBox);
				pageBox.SelfActivated -= _OnPlaceholderBoxActivated;
				game.Gui.AddOneTimePreDrawCallback((IGuiRoot r) =>
				{
					App.Clock.ResetThisFrameElapsedTime();
				}, int.MaxValue);
			}
		}
	}

	/// <summary>
	/// Called when this window is parented.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		ScreenRect = Rect.CenteredOn(Parent.RectProvider.ScreenRect.Size / 2f, Size);
		BoundsProvider = Parent.RectProvider;
	}

	/// <summary>
	/// Called when this window is unparented.
	/// </summary>
	private void OnUnparenting(object? sender, ParentEventArgs e)
	{
		BoundsProvider = null;
	}
}

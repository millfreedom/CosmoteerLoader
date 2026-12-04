using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Simulation.Doodads;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// The toolbox that contains all of the doodads that the player can add to the game.
/// </summary>
internal class DoodadsToolbox : WindowBox
{
	/// <summary>
	/// Creates the DoodadsToolbox.
	/// </summary>
	public DoodadsToolbox(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		TitleTextProvider = Strings.KeyString("CreativeMode/Doodads");
		BoundsProvider = game.Gui.RootWidget;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		Dictionary<KeyString, LayoutBox> categories = new Dictionary<KeyString, LayoutBox>();
		DoodadRules[] doodads = GameApp.Rules.Doodads;
		foreach (DoodadRules doodad in doodads)
		{
			if (!doodad.HideInCreativeMode)
			{
				ImageListItem ili = new ImageListItem(doodad.Icon, WidgetRules.Instance.IconItem);
				ili.ToolTips.TextProvider = doodad.DescriptionKey;
				ili.StateNormalNineSlice.Flags = NineSliceFlags.All;
				ili.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
				ili.StatePressedNineSlice.Flags = NineSliceFlags.All;
				ili.StateDisabledNineSlice.Flags = NineSliceFlags.All;
				ili.SelectedNineSlice.Flags = NineSliceFlags.All;
				ili.Size = new IntVector2(66, 66);
				ili.ImageRectController.InnerRectMode = InnerRectMode.Fill;
				ili.SelectionController.SelectionManager = game.Gui.StateSelectionManager;
				ili.SelectionController.DeselectWhenDeactivated = true;
				ili.SelectionController.EnableDeselect = true;
				ili.ClickController.ClickMode = ClickMode.OnPress;
				doodad.ConfigureAltClick(game, ili);
				_GetCategoryBox(doodad.CategoryKey).AddChild(ili);
				ISelectionState selState = doodad.CreateSpawnerSelectionState(game);
				game.Gui.SelectionStates.Add(ili, selState);
			}
			LayoutBox _GetCategoryBox(KeyString categoryKey)
			{
				if (categories.TryGetValue(categoryKey, out LayoutBox box))
				{
					return box;
				}
				LayoutBox wrapBox = new LayoutBox();
				wrapBox.NineSlice.Flags = NineSliceFlags.None;
				wrapBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				wrapBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
				wrapBox.Children.WidgetPadding = new Vector2(10f, 10f);
				AddChild(wrapBox);
				ToggleButton btn = new ToggleButton(ToggleButton.Style.Expander)
				{
					TextProvider = categoryKey,
					IsSelected = false
				};
				wrapBox.AddChild(btn);
				box = new LayoutBox(WidgetRules.Instance.CategoryBox);
				box.NineSlice.Flags = NineSliceFlags.None;
				box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				box.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
				box.Children.WidgetPadding = new Vector2(10f, 10f);
				wrapBox.AddChild(box);
				btn.ComponentToggles[box] = new SelectionStateToggle(btn.SelectionController, onWhenSelected: true);
				categories.Add(categoryKey, box);
				return box;
			}
		}
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddChildrenLocationTweens(Children);
		WidgetRules.AddBlur(this);
		game.MapShown += OnCloseClicked;
	}
}

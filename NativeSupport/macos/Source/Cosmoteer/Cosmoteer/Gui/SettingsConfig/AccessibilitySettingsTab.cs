using System;
using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Localization;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains accessibility settings.
/// </summary>
internal class AccessibilitySettingsTab : SettingsTab
{
	/// <summary>
	/// Stores information needed to allow the player to edit a particular color.
	/// </summary>
	private class ColorType
	{
		public readonly ITextProvider Name;

		public readonly Func<Color> GetColor;

		public readonly Action<Color?> SetColor;

		public ColorType(ITextProvider name, Func<Color> getColor, Action<Color?> setColor)
		{
			Name = name;
			GetColor = getColor;
			SetColor = setColor;
		}
	}

	/// <summary>
	/// A widget that allows the player to choose which color type is being edited.
	/// </summary>
	private class ColorTypeWidget : ToggleButton
	{
		public ColorType ColorType { get; }

		public WidgetSingleSprite Sprite { get; }

		public ColorTypeWidget(ColorType colorType)
			: base(Style.Radio)
		{
			if (colorType == null)
			{
				throw new ArgumentNullException("colorType");
			}
			ColorType = colorType;
			Height = 64f;
			InnerRectProvider spriteRectProvider = new InnerRectProvider(ToggleRectController.RemainderRectProvider)
			{
				InnerRectSize = new Vector2(64f, 64f),
				InnerRectMode = InnerRectMode.Left
			};
			Sprite = new WidgetSingleSprite(spriteRectProvider, GameApp.Rules.Menus.ShipColorSprite);
			Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			Components.Add(Sprite);
			StateNormalTextRenderer.RectProvider = spriteRectProvider.RemainderRectProvider;
			StateHighlightedTextRenderer.RectProvider = spriteRectProvider.RemainderRectProvider;
			StatePressedTextRenderer.RectProvider = spriteRectProvider.RemainderRectProvider;
			StateDisabledTextRenderer.RectProvider = spriteRectProvider.RemainderRectProvider;
		}
	}

	private Color? _playerColor = Settings.PlayerColor;

	private Color? _enemyColor = Settings.EnemyColor;

	private Color? _allyColor = Settings.AllyColor;

	private Color? _neutralColor = Settings.NeutralColor;

	private bool _dontDimBackgrounds = Settings.DontDimDialogBackgrounds;

	private bool _dontFlickerBlueprints = Settings.DontFlickerBlueprints;

	private bool _dontFlashRedprints = Settings.DontFlashRedprints;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		Color? playerColor = Settings.PlayerColor;
		Color? playerColor2 = _playerColor;
		if (playerColor.HasValue == playerColor2.HasValue && (!playerColor.HasValue || !(playerColor.GetValueOrDefault() != playerColor2.GetValueOrDefault())))
		{
			playerColor2 = Settings.EnemyColor;
			playerColor = _enemyColor;
			if (playerColor2.HasValue == playerColor.HasValue && (!playerColor2.HasValue || !(playerColor2.GetValueOrDefault() != playerColor.GetValueOrDefault())))
			{
				playerColor = Settings.AllyColor;
				playerColor2 = _allyColor;
				if (playerColor.HasValue == playerColor2.HasValue && (!playerColor.HasValue || !(playerColor.GetValueOrDefault() != playerColor2.GetValueOrDefault())))
				{
					playerColor2 = Settings.NeutralColor;
					playerColor = _neutralColor;
					if (playerColor2.HasValue == playerColor.HasValue && (!playerColor2.HasValue || !(playerColor2.GetValueOrDefault() != playerColor.GetValueOrDefault())) && Settings.DontDimDialogBackgrounds == _dontDimBackgrounds && Settings.DontFlickerBlueprints == _dontFlickerBlueprints)
					{
						return Settings.DontFlashRedprints != _dontFlashRedprints;
					}
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.PlayerColor = _playerColor;
		Settings.EnemyColor = _enemyColor;
		Settings.AllyColor = _allyColor;
		Settings.NeutralColor = _neutralColor;
		Settings.DontDimDialogBackgrounds = _dontDimBackgrounds;
		Settings.DontFlickerBlueprints = _dontFlickerBlueprints;
		Settings.DontFlashRedprints = _dontFlashRedprints;
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		LayoutBox colorBlindBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Accessibility/ColorBlindLbl"));
		Label lbl = new Label();
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		lbl.TextProvider = Strings.KeyString("Settings/Accessibility/Description");
		lbl.TextRenderer.FontSize = 14;
		lbl.TextRenderer.HAlignment = HAlignment.Left;
		colorBlindBox.AddChild(lbl);
		DropList presets = new DropList();
		presets.ToolTips.TextProvider = Strings.KeyString("Settings/Accessibility/PresetTip");
		DataBinder<SelectableButton, ColorblindPreset> presetsBinding = presets.ListBox.Children.BindToData(GameApp.Rules.Game.GameGui.Colors.ColorblindPresets, (ColorblindPreset preset) => new ListItem
		{
			TextProvider = preset.NameKey
		});
		colorBlindBox.AddChild(UITools.WrapInLabeledBox(presets, Strings.KeyString("Settings/Accessibility/Preset"), 40f));
		LayoutBox box = new LayoutBox();
		box.NineSlice.Flags = NineSliceFlags.None;
		box.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		box.DockedChildren.BorderPadding = new Borders(10f, 10f, 10f, 0f);
		colorBlindBox.AddChild(box);
		ListBox<ColorTypeWidget> colorsBox = new ListBox<ColorTypeWidget>();
		colorsBox.Width = 200f;
		colorsBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		colorsBox.NineSlice.Flags = NineSliceFlags.None;
		colorsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		colorsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		colorsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		colorsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		box.AddChild(colorsBox);
		ColorPicker colorPicker = new ColorPicker(null, Color.White);
		colorPicker.NineSlice.Flags = NineSliceFlags.None;
		colorPicker.PercentileRect = new Rect(0f, 0f, 100f, 0f);
		colorPicker.Left = 210f;
		colorPicker.Height = 200f;
		box.AddChild(colorPicker);
		colorPicker.ColorChanged += delegate
		{
			ColorTypeWidget selectedWidget = colorsBox.SelectedWidget;
			selectedWidget.Sprite.VertexColor = colorPicker.Color;
			selectedWidget.ColorType.SetColor(colorPicker.Color);
			_RefreshColors();
		};
		foreach (ColorType ct in GetColorTypes())
		{
			ColorTypeWidget ctw = new ColorTypeWidget(ct);
			ctw.TextProvider = ct.Name;
			ctw.Sprite.VertexColor = ct.GetColor();
			colorsBox.AddChild(ctw);
			ctw.Selected += delegate
			{
				colorPicker.Color = ct.GetColor();
			};
		}
		colorsBox.Children[0].IsSelected = true;
		presets.ListBox.SelectionManager.WidgetSelected += delegate
		{
			ColorblindPreset dataForWidget = presetsBinding.GetDataForWidget(presets.SelectedWidget);
			_playerColor = dataForWidget.PlayerColor;
			_enemyColor = dataForWidget.EnemyColor;
			_allyColor = dataForWidget.AllyColor;
			_neutralColor = dataForWidget.NeutralColor;
			_RefreshColors();
		};
		_RefreshColors();
		LayoutBox photosensitiveBox = SettingsTab.CreateCategoryBox(page, Strings.KeyString("Settings/Accessibility/PhotosensitiveLbl"));
		ToggleButton dontDimBackgrounds = new ToggleButton(ToggleButton.Style.Check);
		dontDimBackgrounds.TextProvider = Strings.KeyString("Settings/Accessibility/DontDimBackgrounds");
		dontDimBackgrounds.ToolTips.TextProvider = Strings.KeyString("Settings/Accessibility/DontDimBackgroundsTip");
		dontDimBackgrounds.Height = 32f;
		dontDimBackgrounds.IsSelected = _dontDimBackgrounds;
		photosensitiveBox.AddChild(dontDimBackgrounds);
		dontDimBackgrounds.SelectionChanged += delegate
		{
			_dontDimBackgrounds = dontDimBackgrounds.IsSelected;
		};
		ToggleButton dontFlickerBlueprints = new ToggleButton(ToggleButton.Style.Check);
		dontFlickerBlueprints.TextProvider = Strings.KeyString("Settings/Accessibility/DontFlickerBlueprints");
		dontFlickerBlueprints.ToolTips.TextProvider = Strings.KeyString("Settings/Accessibility/DontFlickerBlueprintsTip");
		dontFlickerBlueprints.Height = 32f;
		dontFlickerBlueprints.IsSelected = _dontFlickerBlueprints;
		photosensitiveBox.AddChild(dontFlickerBlueprints);
		dontFlickerBlueprints.SelectionChanged += delegate
		{
			_dontFlickerBlueprints = dontFlickerBlueprints.IsSelected;
		};
		ToggleButton dontFlashRedprints = new ToggleButton(ToggleButton.Style.Check);
		dontFlashRedprints.TextProvider = Strings.KeyString("Settings/Accessibility/DontFlashRedprints");
		dontFlashRedprints.ToolTips.TextProvider = Strings.KeyString("Settings/Accessibility/DontFlashRedprintsTip");
		dontFlashRedprints.Height = 32f;
		dontFlashRedprints.IsSelected = _dontFlashRedprints;
		photosensitiveBox.AddChild(dontFlashRedprints);
		dontFlashRedprints.SelectionChanged += delegate
		{
			_dontFlashRedprints = dontFlashRedprints.IsSelected;
		};
		WidgetRules.AddChildrenLocationTweens(page.Children);
		void _RefreshColors()
		{
			ColorblindPreset curPreset = GetMatchingColorblindPreset();
			if (presetsBinding.HasWidgetForData(curPreset))
			{
				presets.SelectedWidget = presetsBinding.GetWidgetForData(curPreset);
			}
			else
			{
				presets.SelectedWidget = null;
				presets.TextProvider = Strings.KeyString("Settings/Accessibility/CustomPreset");
			}
			foreach (ColorTypeWidget ctw2 in colorsBox.Children)
			{
				ctw2.Sprite.VertexColor = ctw2.ColorType.GetColor();
			}
			colorPicker.Color = colorsBox.SelectedWidget.ColorType.GetColor();
		}
	}

	/// <summary>
	/// Returns the different colors that can be modified by the player.
	/// </summary>
	private IEnumerable<ColorType> GetColorTypes()
	{
		return new ColorType[4]
		{
			new ColorType(Strings.KeyString("Settings/Accessibility/Friendly"), () => _playerColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultPlayerColor, (Color? c) =>
			{
				_playerColor = c;
			}),
			new ColorType(Strings.KeyString("Settings/Accessibility/Enemy"), () => _enemyColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultEnemyColor, (Color? c) =>
			{
				_enemyColor = c;
			}),
			new ColorType(Strings.KeyString("Settings/Accessibility/Ally"), () => _allyColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultAllyColor, (Color? c) =>
			{
				_allyColor = c;
			}),
			new ColorType(Strings.KeyString("Settings/Accessibility/Neutral"), () => _neutralColor ?? GameApp.Rules.Game.GameGui.Colors.DefaultNeutralColor, (Color? c) =>
			{
				_neutralColor = c;
			})
		};
	}

	/// <summary>
	/// Returns the ColorblindPreset that matches the current color selection, or null if none matches.
	/// </summary>
	private ColorblindPreset? GetMatchingColorblindPreset()
	{
		ColorblindPreset[] colorblindPresets = GameApp.Rules.Game.GameGui.Colors.ColorblindPresets;
		foreach (ColorblindPreset preset in colorblindPresets)
		{
			Color c = preset.PlayerColor;
			Color? playerColor = _playerColor;
			if (!playerColor.HasValue || !(c == playerColor.GetValueOrDefault()))
			{
				continue;
			}
			c = preset.EnemyColor;
			playerColor = _enemyColor;
			if (!playerColor.HasValue || !(c == playerColor.GetValueOrDefault()))
			{
				continue;
			}
			c = preset.AllyColor;
			playerColor = _allyColor;
			if (playerColor.HasValue && c == playerColor.GetValueOrDefault())
			{
				c = preset.NeutralColor;
				playerColor = _neutralColor;
				if (playerColor.HasValue && c == playerColor.GetValueOrDefault())
				{
					return preset;
				}
			}
		}
		return null;
	}
}

using System;
using System.Globalization;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Blueprints;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Displays a ship stat as an icon and text value pair.
/// </summary>
internal class IconTextStatWidget : LayoutBox, IShipStatWidget
{
	private readonly Label _valueLabel;

	private readonly SimpleToggle _activeToggle = new SimpleToggle(isOn: true);

	public IconTextStatWidgetRules Rules { get; }

	Widget IShipStatWidget.StatWidget => this;

	public Func<float, string>? DefaultValueFormatter { get; set; }

	public IconTextStatWidget(IconTextStatWidgetRules rules, ICommonStatGuiDefaults? defaults, IToggle? requiredToggle)
	{
		Rules = rules;
		NineSlice.Flags = NineSliceFlags.None;
		Height = 32f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		AutoSize.MinWidth = rules.MinWidth;
		AutoSize.MinHeight = rules.MinHeight;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchRightToLeft;
		if (Rules.NumberFormat != null)
		{
			DefaultValueFormatter = (float v) => v.ToString(Rules.NumberFormat);
		}
		IToggle toggle;
		if (requiredToggle == null)
		{
			IToggle activeToggle = _activeToggle;
			toggle = activeToggle;
		}
		else
		{
			IToggle activeToggle = new AndToggle(_activeToggle, requiredToggle);
			toggle = activeToggle;
		}
		IToggle selfToggle = toggle;
		ComponentToggles[this] = selfToggle;
		Label label = new Label(rules.CustomValueLabel ?? defaults?.ValueLabel ?? WidgetRules.Instance.Label);
		label.DockMode = DockMode.Right;
		label.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		label.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		label.AutoSize.MinHeight = rules.MinHeight;
		label.TextRenderer.XmlFormatting = true;
		_valueLabel = label;
		Children.Add(_valueLabel);
		Image image = new Image(Rules.Icon);
		image.Width = 32f;
		image.DockMode = DockMode.Right;
		image.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		image.AutoSize.DesiredSizeProvider = _valueLabel.TextRenderer;
		image.AutoSize.MinHeight = rules.MinHeight;
		Image icon = image;
		icon.LocalRectSizeChanged += (object? sender, RectEventArgs args) =>
		{
			float num = (float)icon.Sprite.Texture.ActualSize.X / (float)icon.Sprite.Texture.ActualSize.Y;
			Image image2 = icon;
			Rect localRect = icon.LocalRect;
			localRect.Width = icon.LocalRect.Height * num;
			image2.LocalRect = localRect;
		};
		Children.Add(icon);
	}

	public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
	{
		float value = partsManager.GetStatTotal(Rules.StatMode, Rules.Stat);
		bool isRelevant = value != 0f;
		if (!isRelevant & autoHide)
		{
			_activeToggle.IsOn = false;
			return false;
		}
		if (Rules.CustomValueTextKey != null)
		{
			_valueLabel.Text = Strings.FormatText(Rules.CustomValueTextKey, value);
		}
		else
		{
			_valueLabel.Text = DefaultValueFormatter?.Invoke(value) ?? value.ToString(CultureInfo.CurrentCulture);
		}
		ToolTips.Text = ((Rules.CustomTooltipTextKey != null) ? Strings.FormatText(Rules.CustomTooltipTextKey, value) : Strings.FormatText("BuildBox/StatBarTipFmt", Rules.NameKey.Text));
		_activeToggle.IsOn = true;
		return isRelevant;
	}
}

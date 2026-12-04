using Cosmoteer.Ships.Blueprints;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Game.Gui.Build.Stats;

/// <summary>
/// Lays out child <see cref="T:Cosmoteer.Game.Gui.Build.Stats.IShipStatWidget" /> objects horizontally, inline.
/// </summary>
internal class InlineContainerStatWidget : LayoutBox, IShipStatWidget
{
	private readonly IShipStatWidget[] _statWidgets;

	private readonly SimpleToggle _activeToggle = new SimpleToggle(isOn: true);

	public InlineContainerStatWidgetRules Rules { get; }

	Widget IShipStatWidget.StatWidget => this;

	public InlineContainerStatWidget(InlineContainerStatWidgetRules rules, object? defaults, IToggle? requiredToggle)
	{
		Rules = rules;
		NineSlice.Flags = NineSliceFlags.None;
		ToolTips.SelfActive = false;
		AutoSize.AutoWidthMode = AutoSizeMode.CalculateOnly;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchRightToLeft;
		Children.WidgetPadding = new Vector2(rules.Padding, 0f);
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
		_statWidgets = new IShipStatWidget[Rules.StatWidgets.Length];
		for (int i = _statWidgets.Length - 1; i >= 0; i--)
		{
			IShipStatWidget statGui = Rules.StatWidgets[i].CreateGui(defaults, null);
			_statWidgets[i] = statGui;
			statGui.StatWidget.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			AddChild(statGui.StatWidget);
		}
	}

	public bool Update(BlueprintPartsManager partsManager, ShipStatGuiData data, bool autoHide)
	{
		bool anyRelevant = false;
		IShipStatWidget[] statWidgets = _statWidgets;
		foreach (IShipStatWidget statGui in statWidgets)
		{
			anyRelevant |= statGui.Update(partsManager, data, autoHide: false);
		}
		_activeToggle.IsOn = anyRelevant || !autoHide;
		return anyRelevant;
	}
}

using Cosmoteer.Gui;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Game.Gui.Developer.PartNetworks;

internal class PartNetworkDeveloperToolbox : WindowBox, IDeveloperToolbox
{
	private readonly LayoutBox _toolButtonContainer;

	private readonly SelectionManager _toolSelectionManager;

	public GameRoot Game { get; }

	public GameGui GameGui { get; }

	public PartNetworkDeveloperToolbox(GameRoot game, GameGui gameGui)
		: base(WidgetRules.Instance.WindowBox)
	{
		Game = game;
		GameGui = gameGui;
		TitleText = "Part Network Tools";
		Height = 500f;
		Width = 300f;
		ResizeController.MinSize = new Vector2(200f, 400f);
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		SelfActive = false;
		_toolButtonContainer = new LayoutBox();
		_toolButtonContainer.DockMode = DockMode.Top;
		_toolButtonContainer.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_toolButtonContainer.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_toolButtonContainer.Children.BorderPadding = new Borders(10f);
		_toolButtonContainer.Children.WidgetPadding = new Vector2(10f, 10f);
		DockedChildren.Add(_toolButtonContainer);
		_toolSelectionManager = new SelectionManager();
		_toolSelectionManager.MinSelected = 0;
		_toolSelectionManager.MaxSelected = 1;
		_toolSelectionManager.MaxSelectedMode = MaxSelectedMode.DeselectPrevious;
		AddTool("Subnetwork Overlay", new SubnetworkOverlayTool(game, this));
	}

	private void AddTool(string toolName, Widget widget)
	{
		ListItem btn = new ListItem();
		btn.Size = new Vector2(100f, 50f);
		btn.Text = toolName;
		btn.StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
		btn.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
		btn.StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
		btn.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
		btn.SelectedTextRenderer.OversizeMode = OversizeMode.Wrap;
		btn.StateNormalTextRenderer.HAlignment = HAlignment.Center;
		btn.StateNormalTextRenderer.VAlignment = VAlignment.Center;
		btn.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
		btn.StateHighlightedTextRenderer.VAlignment = VAlignment.Center;
		btn.StatePressedTextRenderer.HAlignment = HAlignment.Center;
		btn.StatePressedTextRenderer.VAlignment = VAlignment.Center;
		btn.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
		btn.StateDisabledTextRenderer.VAlignment = VAlignment.Center;
		btn.SelectedTextRenderer.HAlignment = HAlignment.Center;
		btn.SelectedTextRenderer.VAlignment = VAlignment.Center;
		btn.SelectionController.EnableDeselect = true;
		btn.SelectionController.DeselectWhenDeactivated = true;
		btn.SelectionController.SelectionManager = _toolSelectionManager;
		widget.SelfActive = false;
		AddChild(widget);
		btn.ComponentToggles[widget] = new SelectionStateToggle(btn.SelectionController, onWhenSelected: true);
		_toolButtonContainer.AddChild(btn);
	}
}

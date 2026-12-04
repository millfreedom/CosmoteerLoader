using System;
using Cosmoteer.Gui;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Selection;

namespace Cosmoteer.Game.Gui.Developer.Statuses;

internal class StatusDeveloperToolbox : LayoutBox, IDeveloperToolbox
{
	public class StatusListItem : SimpleBox, ISelectableWidget
	{
		private readonly ListItem _item;

		private readonly Label _layer;

		public StatusType StatusType { get; }

		public bool IsSelected
		{
			set
			{
				_item.IsSelected = value;
			}
		}

		ISelectionManager? ISelectableWidget.SelectionManager
		{
			set
			{
				_item.SelectionController.SelectionManager = value;
			}
		}

		public event EventHandler<EventArgs> DoubleClicked
		{
			add
			{
				_item.DoubleClicked += value;
			}
			remove
			{
				_item.DoubleClicked -= value;
			}
		}

		public StatusListItem(StatusType statusType)
		{
			StatusType = statusType;
			_item = new ListItem();
			_item.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_item.Text = StatusType.ID.ToString();
			_item.Components.Remove(_item.SelectionController);
			Components.Add(_item.SelectionController);
			AddChild(_item);
			_layer = new Label();
			_layer.AnchorRect = AnchorPresets.RightStretch;
			_layer.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_layer.AutoSize.Anchor = new Vector2(1f, 0f);
			_layer.Text = StatusType.Layer.ToString();
			AddChild(_layer);
		}
	}

	private WindowBox _toolboxWindow;

	private LayoutBox _toolButtonContainer;

	public GameRoot Game { get; }

	public GameGui GameGui { get; }

	public ListBox<StatusListItem> StatusList { get; }

	public StatusDeveloperToolbox(GameRoot game, GameGui gameGui)
	{
		ArgumentNullException.ThrowIfNull(game, "game");
		ArgumentNullException.ThrowIfNull(gameGui, "gameGui");
		Game = game;
		GameGui = gameGui;
		AnchorRect = AnchorPresets.Fill;
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Auto;
		SelfActive = false;
		_toolboxWindow = new WindowBox(WidgetRules.Instance.WindowBox);
		_toolboxWindow.TitleText = "Status Developer Tools";
		_toolboxWindow.Height = 500f;
		_toolboxWindow.Width = 300f;
		_toolboxWindow.ResizeController.MinSize = new Vector2(200f, 400f);
		_toolboxWindow.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_toolboxWindow.AutoClose = false;
		_toolboxWindow.CloseButton.Clicked += OnCloseClicked;
		AddChild(_toolboxWindow);
		_toolButtonContainer = new LayoutBox();
		_toolButtonContainer.DockMode = DockMode.Top;
		_toolButtonContainer.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_toolButtonContainer.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_toolButtonContainer.Children.BorderPadding = new Borders(10f);
		_toolButtonContainer.Children.WidgetPadding = new Vector2(10f, 10f);
		_toolboxWindow.DockedChildren.Add(_toolButtonContainer);
		StatusList = new ListBox<StatusListItem>(WidgetRules.Instance.ListBox);
		StatusList.DockMode = DockMode.Top;
		StatusList.Height = 200f;
		StatusList.SelectionManager.MaxSelectedMode = MaxSelectedMode.DeselectPrevious;
		StatusList.SelfActive = false;
		_toolboxWindow.DockedChildren.Add(StatusList);
		foreach (StatusType statusType in GameApp.Rules.Statuses)
		{
			StatusListItem btn = new StatusListItem(statusType)
			{
				Height = 20f
			};
			StatusList.AddChild(btn);
		}
		AddTool("Apply Status", new ApplyStatusTool(game, this));
		AddTool("Apply Value Modification", new ApplyStatusValueModificationTool(game, this));
	}

	private void AddTool(string toolName, IStatusDeveloperTool tool)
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
		if (tool.ToolSettings != null)
		{
			tool.ToolSettings.SelfActive = false;
			_toolboxWindow.AddChild(tool.ToolSettings);
			btn.Selected += _OnSelected;
			btn.Deselected += _OnDeselected;
		}
		btn.SelectionController.SelectionManager = GameGui.StateSelectionManager;
		GameGui.SelectionStates.Add(btn, tool.ToolState);
		_toolButtonContainer.AddChild(btn);
		void _OnDeselected(object? sender, EventArgs e)
		{
			tool.ToolSettings.SelfActive = false;
			StatusList.SelfActive = false;
		}
		void _OnSelected(object? sender, EventArgs e)
		{
			tool.ToolSettings.SelfActive = true;
		}
	}

	private void OnCloseClicked(object? sender, EventArgs e)
	{
		SelfActive = false;
	}
}

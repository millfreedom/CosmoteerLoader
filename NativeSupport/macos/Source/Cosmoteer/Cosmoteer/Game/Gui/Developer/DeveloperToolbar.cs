using System;
using System.Collections.Generic;
using Cosmoteer.Game.Gui.Developer.PartNetworks;
using Cosmoteer.Game.Gui.Developer.Statuses;
using Cosmoteer.Gui;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Triggers.TweenTriggers;

namespace Cosmoteer.Game.Gui.Developer;

internal class DeveloperToolbar : LayoutBox
{
	private readonly SelectionManager _toolboxSelectionManager;

	private readonly List<IDeveloperToolbox> _toolboxes = new List<IDeveloperToolbox>();

	private readonly ScrollBox _toolList;

	private readonly ToggledImageButton _expandDrawerButton;

	public GameRoot Game { get; }

	public DeveloperToolbarRules Rules => Game.Rules.GameGui.DeveloperToolbar;

	public DeveloperToolbar(GameRoot game, GameGui gameGui)
	{
		ArgumentNullException.ThrowIfNull(game, "game");
		ArgumentNullException.ThrowIfNull(gameGui, "gameGui");
		Game = game;
		_toolboxSelectionManager = new SelectionManager
		{
			MinSelected = 0,
			MaxSelected = 1,
			MaxSelectedMode = MaxSelectedMode.DeselectPrevious
		};
		AnchorRect = AnchorPresets.Fill;
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Auto;
		SelfActive = false;
		SelfActivated += OnSelfActivated;
		LayoutBox toolListContainer = new LayoutBox();
		toolListContainer.AnchorRect = AnchorPresets.RightCenter;
		toolListContainer.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		toolListContainer.AutoSize.Anchor = new Vector2(1f, 0.5f);
		toolListContainer.Height = 250f;
		toolListContainer.Location = new Vector2(0f, -125f);
		toolListContainer.NineSlice.Flags = NineSliceFlags.None;
		gameGui.IndicatorBlockers.Add(toolListContainer);
		AddChild(toolListContainer);
		_expandDrawerButton = new ToggledImageButton(Rules.ToolbarIcon, WidgetRules.Instance.ToggledImageButton);
		_expandDrawerButton.ToolTips.Text = "Developer Tools";
		_expandDrawerButton.AnchorRect = AnchorPresets.LeftCenter;
		_expandDrawerButton.Width = 20f;
		_expandDrawerButton.Height = 50f;
		_expandDrawerButton.Location = new Vector2(0f, -25f);
		_expandDrawerButton.SelectionController.EnableDeselect = true;
		_expandDrawerButton.Selected += (object? _, EventArgs _) =>
		{
			_toolList.SelfActive = true;
		};
		_expandDrawerButton.Deselected += (object? _, EventArgs _) =>
		{
			_toolList.SelfActive = false;
		};
		toolListContainer.AddChild(_expandDrawerButton);
		_toolList = new ScrollBox();
		_toolList.AnchorRect = AnchorPresets.LeftStretch;
		_toolList.Width = 200f;
		_toolList.Location = new Vector2(_expandDrawerButton.Width, 0f);
		_toolList.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_toolList.Children.BorderPadding = new Borders(10f);
		_toolList.Children.WidgetPadding = new Vector2(5f);
		_toolList.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_toolList.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_toolList.SelfActive = false;
		_toolList.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(_toolList.Width, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			_expandDrawerButton.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(_toolList.Width, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		toolListContainer.AddChild(_toolList);
		ListItem statusButton = new ListItem(WidgetRules.Instance.ListItem);
		statusButton.Height = 25f;
		statusButton.Text = "Status Toolbox";
		statusButton.ToolTips.Text = "Status Tools";
		StatusDeveloperToolbox statusToolbox = new StatusDeveloperToolbox(game, gameGui);
		AddToolbox(gameGui, statusButton, statusToolbox);
		ListItem networkButton = new ListItem(WidgetRules.Instance.ListItem);
		networkButton.Height = 25f;
		networkButton.Text = "Part Network Toolbox";
		networkButton.ToolTips.Text = "Part Network Tools";
		PartNetworkDeveloperToolbox networkToolbox = new PartNetworkDeveloperToolbox(game, gameGui);
		AddToolbox(gameGui, networkButton, networkToolbox);
	}

	public void AddToolbox<T>(GameGui gui, SelectableButton button, T toolbox) where T : Widget, IDeveloperToolbox
	{
		ArgumentNullException.ThrowIfNull(gui, "gui");
		ArgumentNullException.ThrowIfNull(button, "button");
		ArgumentNullException.ThrowIfNull(toolbox, "toolbox");
		button.SelectionController.EnableDeselect = true;
		button.SelectionController.SelectionManager = _toolboxSelectionManager;
		button.Selected += delegate
		{
			toolbox.SelfActive = true;
		};
		button.Deselected += delegate
		{
			_TryCloseToolbox();
		};
		_toolList.AddChild(button);
		toolbox.SelfActivated += delegate
		{
			button.IsSelected = true;
		};
		toolbox.SelfDeactivated += delegate
		{
			button.IsSelected = false;
		};
		AddChild(toolbox);
		_toolboxes.Add(toolbox);
		async void _TryCloseToolbox()
		{
			if (await toolbox.RequestClose())
			{
				toolbox.SelfActive = false;
			}
			else
			{
				toolbox.SelfActive = false;
				button.IsSelected = true;
			}
		}
	}

	public bool CloseOpenToolboxes(bool force = false)
	{
		if (force)
		{
			bool anyClosed = false;
			{
				foreach (IDeveloperToolbox toolbox in _toolboxes)
				{
					if (toolbox.SelfActive)
					{
						anyClosed = true;
						toolbox.SelfActive = false;
					}
				}
				return anyClosed;
			}
		}
		if (_toolboxSelectionManager.SelectedCount > 0)
		{
			_toolboxSelectionManager.ClearSelected();
			return true;
		}
		return false;
	}

	private void OnSelfActivated(object? sender, EventArgs e)
	{
		_expandDrawerButton.IsSelected = true;
	}
}

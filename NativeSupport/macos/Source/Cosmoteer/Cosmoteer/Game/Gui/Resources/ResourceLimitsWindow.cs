using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Toggles;
using Halfling.Input;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// Allows the player to set a limit for each resource type on the ship.
/// </summary>
internal class ResourceLimitsWindow : WindowBox
{
	/// <summary>
	/// Allows the limit of a single type of resource to be modified.
	/// </summary>
	private class ResourceLimitWidget : LayoutBox
	{
		private readonly ResourceLimitsWindow _window;

		private readonly TextEditField _limitField;

		private readonly WidgetTextRenderer _capacity;

		private readonly WidgetTextRenderer _limitStar;

		private readonly ImageButton _clearLimitBtn;

		private readonly TextEditField _desiredField;

		private readonly WidgetTextRenderer _designated;

		private readonly ImageButton _clearDesiredBtn;

		private readonly Label _countLbl;

		/// <summary>
		/// Gets the type of resource that this widget limits.
		/// </summary>
		public ID<ResourceRules> ResourceType { get; }

		/// <summary>
		/// Creates a new ResourceLimitsWidget.
		/// </summary>
		public ResourceLimitWidget(ResourceLimitsWindow window, ResourceRules rr)
		{
			if (window == null)
			{
				throw new ArgumentNullException("window");
			}
			if (rr == null)
			{
				throw new ArgumentNullException("rr");
			}
			_window = window;
			ResourceType = rr.ID;
			NineSlice.Flags = NineSliceFlags.None;
			Height = 28f;
			Children.ClipChildren = false;
			DockedChildren.ClipChildren = false;
			DockedChildren.RemainderPadding = new Borders(5f, 0f, 5f, 0f);
			Label name = new Label();
			name.TextProvider = rr.GetPluralNameKey();
			name.AnchorRect = AnchorPresets.Fill;
			name.TextRenderer.HAlignment = HAlignment.Left;
			AddChild(name);
			Image icon = new Image(rr.Icon)
			{
				DockMode = DockMode.Left,
				Width = Height
			};
			DockedChildren.Add(icon);
			_clearLimitBtn = new ImageButton(WindowBox.Default.CloseButton);
			_clearLimitBtn.Width = Height;
			_clearLimitBtn.DockMode = DockMode.Right;
			_clearLimitBtn.InputActivated += delegate
			{
				_clearLimitBtn.ImageSprite.Shader = WindowBox.Default.CloseButton.ImageSprite.Shader;
			};
			_clearLimitBtn.InputDeactivated += delegate
			{
				_clearLimitBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
			};
			_clearLimitBtn.Clicked += OnClearLimitClicked;
			DockedChildren.Add(_clearLimitBtn);
			_limitField = new TextEditField(TextEditField.Style.SingleLine);
			_limitField.Width = 80f;
			_limitField.DockMode = DockMode.Right;
			_limitField.TextEditController.CharFilter = CharFilters.UnsignedInteger;
			_limitField.StateEnabledTextRenderer.HAlignment = HAlignment.Right;
			_limitField.StateEnabledTextRenderer.Color = WidgetRules.Instance.LimitedTextColor;
			_limitField.StateEnabledTextRenderer.Padding += new Borders(0f, 0f, 8f, 0f);
			_limitField.BlockOtherInputWhileFocused = true;
			_limitField.ToolTips.TextProvider = Strings.KeyString("ResourceLimits/LimitTip");
			_limitField.TextChanged += OnLimitTextChanged;
			DockedChildren.Add(_limitField);
			_limitStar = new WidgetTextRenderer(_limitField.StateEnabledTextRenderer.RectProvider);
			_limitStar.CopySettingsFrom(TextEditField.DefaultSingleLine.StateEnabledTextRenderer);
			_limitStar.Text = "*";
			_limitStar.Color = WidgetRules.Instance.LimitedTextColor;
			_limitStar.HAlignment = HAlignment.Right;
			_limitField.Components.Add(_limitStar);
			_capacity = new WidgetTextRenderer(_limitField.StateEnabledTextRenderer.RectProvider);
			_capacity.CopySettingsFrom(_limitField.StateEnabledTextRenderer);
			_capacity.Color = new Color(0f, 0f, 0f, 0.25f);
			_limitField.Components.Add(_capacity);
			_limitField.ComponentToggles[_capacity] = new FocusStateToggle(_limitField.FocusController, onWhenFocused: false);
			Widget spacer = new Widget
			{
				Width = 10f,
				DockMode = DockMode.Right
			};
			DockedChildren.Add(spacer);
			_clearDesiredBtn = new ImageButton(WindowBox.Default.CloseButton);
			_clearDesiredBtn.Width = Height;
			_clearDesiredBtn.DockMode = DockMode.Right;
			_clearDesiredBtn.InputActivated += delegate
			{
				_clearDesiredBtn.ImageSprite.Shader = WindowBox.Default.CloseButton.ImageSprite.Shader;
			};
			_clearDesiredBtn.InputDeactivated += delegate
			{
				_clearDesiredBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
			};
			_clearDesiredBtn.Clicked += OnClearDesiredClicked;
			DockedChildren.Add(_clearDesiredBtn);
			_desiredField = new TextEditField(TextEditField.Style.SingleLine);
			_desiredField.Width = 80f;
			_desiredField.DockMode = DockMode.Right;
			_desiredField.TextEditController.CharFilter = CharFilters.UnsignedInteger;
			_desiredField.StateEnabledTextRenderer.HAlignment = HAlignment.Right;
			_desiredField.StateEnabledTextRenderer.Padding += new Borders(0f, 0f, 8f, 0f);
			_desiredField.BlockOtherInputWhileFocused = true;
			_desiredField.ToolTips.TextProvider = Strings.KeyString("ResourceLimits/DesiredTip");
			_desiredField.TextChanged += OnDesiredTextChanged;
			DockedChildren.Add(_desiredField);
			_designated = new WidgetTextRenderer(_desiredField.StateEnabledTextRenderer.RectProvider);
			_designated.CopySettingsFrom(_desiredField.StateEnabledTextRenderer);
			_designated.Color = new Color(0f, 0f, 0f, 0.25f);
			_desiredField.Components.Add(_designated);
			_desiredField.ComponentToggles[_designated] = new FocusStateToggle(_desiredField.FocusController, onWhenFocused: false);
			_countLbl = new Label();
			_countLbl.Width = 80f;
			_countLbl.DockMode = DockMode.Right;
			_countLbl.TextRenderer.HAlignment = HAlignment.Right;
			_countLbl.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			_countLbl.TextRenderer.Padding = new Borders(0f, 0f, 15f, 0f);
			_countLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			DockedChildren.Add(_countLbl);
			ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ContextMenu contextMenu = new ContextMenu();
				MenuItem setDesiredToStored = contextMenu.AddItem("", null, OnSetDesiredToStoredClicked);
				MenuItem setDesiredToDesignated = contextMenu.AddItem("", null, OnSetDesiredToDesignatedClicked);
				MenuItem setLimitToStored = contextMenu.AddItem("", null, OnSetLimitToStoredClicked);
				MenuItem setLimitToDesignated = contextMenu.AddItem("", null, OnSetLimitToDesignatedClicked);
				contextMenu.BeforeDrawWhileActive(delegate
				{
					Ship singleSelectedShip = _window.Sim.PlayerInput.GetSingleSelectedShip();
					if (singleSelectedShip != null)
					{
						int resourceTotal = singleSelectedShip.Resources.GetResourceTotal(ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: false, MPValueType.Displayed);
						setDesiredToStored.Text = Strings.FormatText("ResourceLimits/SetDesiredToStoredFmt", resourceTotal);
						setLimitToStored.Text = Strings.FormatText("ResourceLimits/SetLimitToStoredFmt", resourceTotal);
						int capacityTotal = singleSelectedShip.Resources.GetCapacityTotal(ResourceType, includeImplicit: false, includeUntyped: false, applyResourceLimit: false, null, MPValueType.Displayed);
						setDesiredToDesignated.Text = Strings.FormatText("ResourceLimits/SetDesiredToDesignatedFmt", capacityTotal);
						setLimitToDesignated.Text = Strings.FormatText("ResourceLimits/SetLimitToDesignatedFmt", capacityTotal);
					}
				});
				contextMenu.ShowNearCursor(Root);
			}, WidgetRules.Instance.RightClickCursor);
		}

		/// <summary>
		/// Updates the state of this widget.
		/// </summary>
		public void Update(Ship ship)
		{
			int limit = ship.Metadata.GetResourceLimit(ResourceType, MPValueType.Displayed);
			limit = Mathx.Max(limit, 0);
			if (limit != int.MaxValue)
			{
				if (!_limitField.FocusController.IsFocused)
				{
					_limitField.Text = limit.ToString();
				}
				_clearLimitBtn.SelfInputActive = true;
				_limitStar.SelfActive = true;
				_capacity.Text = "";
			}
			else
			{
				if (!_limitField.FocusController.IsFocused)
				{
					_limitField.Text = "";
				}
				_clearLimitBtn.SelfInputActive = false;
				_limitStar.SelfActive = false;
				int capacity = ship.Resources.GetCapacityTotal(ResourceType, includeImplicit: true, includeUntyped: true, applyResourceLimit: false, null, MPValueType.Displayed);
				_capacity.Text = capacity.ToString();
			}
			if (_limitField.FocusController.IsFocused)
			{
				IInputFilter oldFilter = App.Input.InputFilter;
				App.Input.InputFilter = null;
				bool defocus = Inputs.General.Confirm.WasPressed;
				App.Input.InputFilter = oldFilter;
				if (defocus)
				{
					_limitField.FocusController.RelinquishFocus();
				}
			}
			int desire = ship.Metadata.GetResourceDesire(ResourceType, MPValueType.Displayed);
			desire = Mathx.Max(desire, 0);
			if (desire != 0)
			{
				if (!_desiredField.FocusController.IsFocused)
				{
					_desiredField.Text = desire.ToString();
				}
				_clearDesiredBtn.SelfInputActive = true;
				_designated.Text = "";
			}
			else
			{
				if (!_desiredField.FocusController.IsFocused)
				{
					_desiredField.Text = "";
				}
				_clearDesiredBtn.SelfInputActive = false;
				int designated = ship.Resources.GetDesired(ResourceType, MPValueType.Displayed);
				_designated.Text = designated.ToString();
			}
			if (_desiredField.FocusController.IsFocused)
			{
				IInputFilter oldFilter2 = App.Input.InputFilter;
				App.Input.InputFilter = null;
				bool defocus2 = Inputs.General.Confirm.WasPressed;
				App.Input.InputFilter = oldFilter2;
				if (defocus2)
				{
					_desiredField.FocusController.RelinquishFocus();
				}
			}
			int count = ship.Resources.GetResourceTotal(ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: false, MPValueType.Displayed);
			_countLbl.Text = count.ToString("N0");
		}

		/// <summary>
		/// Called when the limit text has been changed.
		/// </summary>
		private void OnLimitTextChanged(object? sender, ValueChangedEventArgs<string> e)
		{
			if (!_limitField.FocusController.IsFocused)
			{
				return;
			}
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				if (!int.TryParse(_limitField.Text, out var limit))
				{
					limit = int.MaxValue;
				}
				limit = Mathx.Max(limit, 0);
				_window.Game.NetManager.EnqueueInput(new MPSetResourceLimitInput(ship, ResourceType, limit));
			}
		}

		/// <summary>
		/// Called when the desired text has been changed.
		/// </summary>
		private void OnDesiredTextChanged(object? sender, ValueChangedEventArgs<string> e)
		{
			if (!_desiredField.FocusController.IsFocused)
			{
				return;
			}
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				if (!int.TryParse(_desiredField.Text, out var desire))
				{
					desire = 0;
				}
				desire = Mathx.Max(desire, 0);
				_window.Game.NetManager.EnqueueInput(new MPSetResourceDesireInput(ship, ResourceType, desire));
			}
		}

		/// <summary>
		/// Called when the player clicks to clear the resource limit.
		/// </summary>
		private void OnClearLimitClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				_window.Game.NetManager.EnqueueInput(new MPSetResourceLimitInput(ship, ResourceType, int.MaxValue));
			}
		}

		/// <summary>
		/// Called when the player clicks to clear the resource desire.
		/// </summary>
		private void OnClearDesiredClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				_window.Game.NetManager.EnqueueInput(new MPSetResourceDesireInput(ship, ResourceType, 0));
			}
		}

		/// <summary>
		/// Called when the player clicks to set the resource limit to the current count being stored.
		/// </summary>
		private void OnSetLimitToStoredClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				int stored = ship.Resources.GetResourceTotal(ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: false, MPValueType.Displayed);
				_window.Game.NetManager.EnqueueInput(new MPSetResourceLimitInput(ship, ResourceType, stored));
			}
		}

		/// <summary>
		/// Called when the player clicks to set the resource limit to the current designated capacity.
		/// </summary>
		private void OnSetLimitToDesignatedClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				int designated = ship.Resources.GetCapacityTotal(ResourceType, includeImplicit: false, includeUntyped: false, applyResourceLimit: false, null, MPValueType.Displayed);
				_window.Game.NetManager.EnqueueInput(new MPSetResourceLimitInput(ship, ResourceType, designated));
			}
		}

		/// <summary>
		/// Called when the player clicks to set the resource desire to the current count being stored.
		/// </summary>
		private void OnSetDesiredToStoredClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				int stored = ship.Resources.GetResourceTotal(ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: false, MPValueType.Displayed);
				_window.Game.NetManager.EnqueueInput(new MPSetResourceDesireInput(ship, ResourceType, stored));
			}
		}

		/// <summary>
		/// Called when the player clicks to set the resource desire to the current designated capacity.
		/// </summary>
		private void OnSetDesiredToDesignatedClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				int designated = ship.Resources.GetCapacityTotal(ResourceType, includeImplicit: false, includeUntyped: false, applyResourceLimit: false, null, MPValueType.Displayed);
				_window.Game.NetManager.EnqueueInput(new MPSetResourceDesireInput(ship, ResourceType, designated));
			}
		}
	}

	/// <summary>
	/// Sets the resource limit for a specific resource type.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetResourceLimit")]
	public class MPSetResourceLimitInput : MPInput
	{
		/// <summary>
		/// Gets the ship whose limit is being set.
		/// </summary>
		[Serialize]
		public Ship? Ship { get; private set; }

		/// <summary>
		/// Gets the type of resource whose limit is being set.
		/// </summary>
		[Serialize]
		public ID<ResourceRules> ResourceType { get; private set; }

		/// <summary>
		/// Gets the new limit for the resource. If none, int.MaxValue will be used.
		/// </summary>
		[Serialize]
		public int Limit { get; private set; }

		/// <summary>
		/// Creates a new MPSetResourceLimitInput.
		/// </summary>
		public MPSetResourceLimitInput(Ship ship, ID<ResourceRules> resourceType, int limit)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			Ship = ship;
			ResourceType = resourceType;
			Limit = limit;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			Ship.Metadata.SetResourceLimit(ResourceType, Limit, confirmed: false);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Ship != null && Ship.ExistsInSim(game.Sim) && Ship.Commands.IsCommandableBy(playerIndex))
			{
				Ship.Metadata.SetResourceLimit(ResourceType, Limit, confirmed: true);
			}
		}
	}

	/// <summary>
	/// Sets the resource desire for a specific resource type.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetResourceDesire")]
	public class MPSetResourceDesireInput : MPInput
	{
		/// <summary>
		/// Gets the ship whose desire is being set.
		/// </summary>
		[Serialize]
		public Ship? Ship { get; private set; }

		/// <summary>
		/// Gets the type of resource whose desire is being set.
		/// </summary>
		[Serialize]
		public ID<ResourceRules> ResourceType { get; private set; }

		/// <summary>
		/// Gets the new desire for the resource. If none, 0 will be used.
		/// </summary>
		[Serialize]
		public int Desire { get; private set; }

		/// <summary>
		/// Creates a new MPSetResourceDesireInput.
		/// </summary>
		public MPSetResourceDesireInput(Ship ship, ID<ResourceRules> resourceType, int desire)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			Ship = ship;
			ResourceType = resourceType;
			Desire = desire;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			Ship.Metadata.SetResourceDesire(ResourceType, Desire, confirmed: false);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Ship != null && Ship.ExistsInSim(game.Sim) && Ship.Commands.IsCommandableBy(playerIndex))
			{
				Ship.Metadata.SetResourceDesire(ResourceType, Desire, confirmed: true);
			}
		}
	}

	private readonly List<ResourceLimitWidget> _widgets = new List<ResourceLimitWidget>();

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Creates the ResourceLimitsWindow.
	/// </summary>
	public ResourceLimitsWindow(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		TitleTextProvider = Strings.KeyString("ResourceLimits/Title");
		Size = new Vector2(550f, 450f);
		ResizeController.MinSize = Size;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(5f);
		LayoutBox headerBox = new LayoutBox();
		headerBox.NineSlice.Flags = NineSliceFlags.None;
		headerBox.Height = 28f;
		headerBox.DockedChildren.BorderPadding = new Borders(0f, 0f, 28f, 0f);
		headerBox.DockedChildren.RemainderPadding = new Borders(5f, 0f, 5f, 0f);
		AddChild(headerBox);
		Label headerLimitLbl = new Label();
		headerLimitLbl.Width = 80f;
		headerLimitLbl.DockMode = DockMode.Right;
		headerLimitLbl.TextProvider = Strings.KeyString("ResourceLimits/HeaderLimit");
		headerLimitLbl.TextRenderer.Color = Color.Gray;
		headerLimitLbl.TextRenderer.HAlignment = HAlignment.Right;
		headerLimitLbl.ToolTips.TextProvider = Strings.KeyString("ResourceLimits/LimitTip");
		headerBox.DockedChildren.Add(headerLimitLbl);
		Widget headerSpacer = new Widget
		{
			Width = 38f,
			DockMode = DockMode.Right
		};
		headerBox.DockedChildren.Add(headerSpacer);
		Label headerDesiredLbl = new Label();
		headerDesiredLbl.Width = 80f;
		headerDesiredLbl.DockMode = DockMode.Right;
		headerDesiredLbl.TextProvider = Strings.KeyString("ResourceLimits/HeaderDesired");
		headerDesiredLbl.TextRenderer.Color = Color.Gray;
		headerDesiredLbl.TextRenderer.HAlignment = HAlignment.Right;
		headerDesiredLbl.ToolTips.TextProvider = Strings.KeyString("ResourceLimits/DesiredTip");
		headerBox.DockedChildren.Add(headerDesiredLbl);
		Label headerCountLbl = new Label();
		headerCountLbl.AnchorRect = AnchorPresets.Fill;
		headerCountLbl.TextProvider = Strings.KeyString("ResourceLimits/HeaderCount");
		headerCountLbl.TextRenderer.Color = Color.Gray;
		headerCountLbl.TextRenderer.HAlignment = HAlignment.Right;
		headerCountLbl.TextRenderer.Padding = new Borders(0f, 0f, 10f, 0f);
		headerBox.AddChild(headerCountLbl);
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (rr.IsStackable)
			{
				ResourceLimitWidget rlw = new ResourceLimitWidget(this, rr);
				AddChild(rlw);
				_widgets.Add(rlw);
			}
		}
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown);
		menu.DockMode = DockMode.Right;
		menu.AddItem(Strings.KeyString("ResourceLimits/RemoveAllDesires"), null, OnRemoveAllDesiresClicked);
		menu.AddItem(Strings.KeyString("ResourceLimits/RemoveAllLimits"), null, OnRemoveAllLimitsClicked);
		TitleBox.DockedChildren.Add(menu);
		Parented += OnParented;
		Unparenting += OnUnparenting;
		this.BeforeInputWhileActive(OnUpdatingUIState);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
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

	/// <summary>
	/// Called every frame while active to update the state of this UI.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			SelfActive = false;
			return;
		}
		for (int i = 0; i < _widgets.Count; i++)
		{
			_widgets[i].Update(ship);
		}
	}

	/// <summary>
	/// Called when the player clicks to remove all resource limits.
	/// </summary>
	private void OnRemoveAllLimitsClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		foreach (ResourceLimitWidget w in _widgets)
		{
			Game.NetManager.EnqueueInput(new MPSetResourceLimitInput(ship, w.ResourceType, int.MaxValue));
		}
	}

	/// <summary>
	/// Called when the player clicks to remove all resource desires.
	/// </summary>
	private void OnRemoveAllDesiresClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		foreach (ResourceLimitWidget w in _widgets)
		{
			Game.NetManager.EnqueueInput(new MPSetResourceDesireInput(ship, w.ResourceType, 0));
		}
	}
}

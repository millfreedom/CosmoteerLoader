using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Crew;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.DragAndDrop;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Layout;
using Halfling.Gui.Triggers;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// The toolbox that allows the player to customize crew priorities and assignments.
/// </summary>
internal class CrewToolbox : LayoutBox, IShipToolbox
{
	/// <summary>
	/// The button that allows a specific role to be selected and edited.
	/// </summary>
	private class RoleButton : SimpleBox
	{
		private readonly CrewToolbox _toolbox;

		private readonly ImageListItem _btn;

		private readonly Label _crewCount;

		private readonly Image _dragWidget;

		private RoleEditWindow? _editWindow;

		/// <summary>
		/// Gets the role represented by this button.
		/// </summary>
		public Role Role { get; }

		/// <summary>
		/// Creates a new RoleButton for the specified role.
		/// </summary>
		public RoleButton(CrewToolbox toolbox, Role role, int crewCount)
		{
			RoleButton roleButton = this;
			if (role == null)
			{
				throw new ArgumentNullException("role");
			}
			_toolbox = toolbox;
			Role = role;
			Size = new Vector2(96f, 112f);
			NineSlice.Flags = NineSliceFlags.None;
			ToolTips.TextProvider = Strings.KeyString("CrewBox/RoleTip");
			_crewCount = new Label();
			_crewCount.AnchorRect = AnchorPresets.Fill;
			_crewCount.Rect = Rect.FromEdges(5f, 5f, -7f, -5f);
			_crewCount.TextRenderer.HAlignment = HAlignment.Right;
			_crewCount.TextRenderer.VAlignment = VAlignment.Top;
			_crewCount.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			_crewCount.TextRenderer.FontSize = 12;
			AddChild(_crewCount);
			_btn = new ImageListItem(GameApp.Rules.Game.GameGui.Crew.RoleSprite, WidgetRules.Instance.ToolButton);
			_btn.StateNormalNineSlice.Flags = NineSliceFlags.All;
			_btn.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
			_btn.StatePressedNineSlice.Flags = NineSliceFlags.All;
			_btn.StateDisabledNineSlice.Flags = NineSliceFlags.All;
			_btn.SelectedNineSlice.Flags = NineSliceFlags.All;
			_btn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_btn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_btn.StateNormalTextRenderer.FontSize = 12;
			_btn.StateNormalTextRenderer.HAlignment = HAlignment.Center;
			_btn.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
			_btn.StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
			_btn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_btn.StateHighlightedTextRenderer.FontSize = 12;
			_btn.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
			_btn.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
			_btn.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
			_btn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_btn.StatePressedTextRenderer.FontSize = 12;
			_btn.StatePressedTextRenderer.HAlignment = HAlignment.Center;
			_btn.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
			_btn.StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
			_btn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_btn.StateDisabledTextRenderer.FontSize = 12;
			_btn.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
			_btn.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
			_btn.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
			_btn.SelectedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_btn.SelectedTextRenderer.FontSize = 12;
			_btn.SelectedTextRenderer.HAlignment = HAlignment.Center;
			_btn.SelectedTextRenderer.VAlignment = VAlignment.Bottom;
			_btn.SelectedTextRenderer.OversizeMode = OversizeMode.Wrap;
			_btn.ImageSprite.ScaleMode = SpriteScaleMode.None;
			_btn.SelectionController.EnableDeselect = true;
			_btn.SelectionController.DeselectWhenDeactivated = true;
			AddChild(_btn);
			MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonUp);
			menu.Location = new Vector2(5f, 5f);
			menu.MenuBoxRectController.SourceCorner = Corner.TopLeft;
			menu.MenuBoxRectController.TargetCorner = Corner.BottomLeft;
			ComponentToggles[ToolTips] = new SelfActiveStateToggle(menu.MenuBox, onWhenActive: false);
			ComponentToggles[menu] = new SelfInputActiveStateToggle(this, onWhenActive: true);
			AddChild(menu);
			menu.AddItem(Strings.KeyString("CrewBox/EditRole"), null, OnEditRoleClicked);
			menu.AddItem(Strings.KeyString("CrewBox/Copy"), null, OnCopyRoleClicked);
			MenuSubCategory paste = menu.AddSubCategory(Strings.KeyString("CrewBox/Paste"));
			paste.AddItem(Strings.KeyString("CrewBox/PasteRole"), null, OnPasteRoleClicked);
			paste.AddItem(Strings.KeyString("CrewBox/PasteInfo"), null, OnPasteInfoClicked);
			paste.AddItem(Strings.KeyString("CrewBox/PastePriorities"), null, OnPastePrioritiesClicked);
			MenuItem pasteInsertBefore = paste.AddItem(Strings.KeyString("CrewBox/PasteInsertBefore"), null, OnPasteInsertNewBeforeClicked);
			pasteInsertBefore.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewBox/AddRoleDisabledTip");
			MenuItem pasteInsertAfter = paste.AddItem(Strings.KeyString("CrewBox/PasteInsertAfter"), null, OnPasteInsertNewAfterClicked);
			pasteInsertAfter.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewBox/AddRoleDisabledTip");
			MenuItem duplicate = menu.AddItem(Strings.KeyString("CrewBox/Duplicate"), null, OnDuplicateRoleClicked);
			duplicate.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewBox/AddRoleDisabledTip");
			MenuItem delete = menu.AddItem(Strings.KeyString("CrewBox/DeleteRole"), null, OnDeleteRoleClicked);
			delete.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewBox/CantDeleteRoleTip");
			menu.BeforeInputWhileActive(delegate
			{
				paste.SelfInputActive = CopiedRole != null;
				pasteInsertBefore.SelfInputActive = roleButton._toolbox._ship != null && roleButton._toolbox._ship.Roles.Count < 50;
				pasteInsertAfter.SelfInputActive = roleButton._toolbox._ship != null && roleButton._toolbox._ship.Roles.Count < 50;
				duplicate.SelfInputActive = roleButton._toolbox._ship != null && roleButton._toolbox._ship.Roles.Count < 50;
				delete.SelfInputActive = roleButton._toolbox._ship != null && roleButton._toolbox._ship.Roles.Count > 1;
			});
			WidgetDragAndDropSource dragSource = new WidgetDragAndDropSource(Role);
			_dragWidget = new Image(_btn.ImageSprite);
			_dragWidget.Size = _dragWidget.Sprite.DesiredSize;
			dragSource.DragWidget = _dragWidget;
			Components.Add(dragSource);
			ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				menu.FocusController.RequestFocus();
			}, WidgetRules.Instance.RightClickCursor);
			Deactivated += OnDeactivated;
			WidgetRules.AddWidgetLocationTweens(this, 0.2f);
			Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(0f, 100f), () => 1f - weightFunc(), forceWidgetRendering: true));
			})
			{
				InTime = 0.2f,
				OutTime = 0.2f,
				DontAnimateAtFull = true
			});
			Update(crewCount);
			Parented += OnParented;
			Unparenting += OnUnparenting;
			MouseEntered += OnMouseEntered;
			MouseLeft += OnMouseLeft;
		}

		/// <summary>
		/// Updates the state of this RoleButton to match its role.
		/// </summary>
		public void Update(int crewCount)
		{
			_btn.Text = Role.Name;
			_btn.ImageSprite.VertexColor = Role.Color.Displayed;
			_dragWidget.Sprite.VertexColor = Role.Color.Displayed;
			_crewCount.Text = crewCount.ToString();
		}

		/// <summary>
		/// Opens the role editor window for this role.
		/// </summary>
		public void OpenRoleEditor()
		{
			if (_toolbox._ship == null)
			{
				return;
			}
			if (_editWindow == null)
			{
				RoleEditWindow editWindow = new RoleEditWindow(_toolbox.Game, _toolbox._ship, Role);
				_toolbox.Game.Gui.RootWidget.AddChild(editWindow);
				editWindow.SelfDeactivated += delegate
				{
					_editWindow = null;
				};
				editWindow.SelfRenderingDeactivated += delegate
				{
					_toolbox.Game.Gui.RootWidget.Children.Remove(editWindow);
				};
				_editWindow = editWindow;
			}
			else
			{
				_toolbox.Game.Gui.RootWidget.Children.RaiseToFront(_editWindow);
			}
		}

		/// <summary>
		/// Called when the player clicks to edit a role.
		/// </summary>
		private void OnEditRoleClicked(object? sender, EventArgs e)
		{
			OpenRoleEditor();
		}

		/// <summary>
		/// Called when the player clicks to copy the role.
		/// </summary>
		private void OnCopyRoleClicked(object? sender, EventArgs e)
		{
			CopiedRole = Role.Clone();
		}

		/// <summary>
		/// Called when the player clicks to paste the copied role's info and priorities into this role.
		/// </summary>
		private void OnPasteRoleClicked(object? sender, EventArgs e)
		{
			if (_toolbox._ship != null && CopiedRole != null)
			{
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_toolbox._ship))
				{
					rui.CopyBasicInfo(CopiedRole, Role);
					rui.CopyPriorities(CopiedRole, Role);
					_toolbox._ship.RoleHistory.RegisterUpdate(rui);
					_toolbox.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					_toolbox._ship.Metadata.HasUnsavedChanges = true;
				}
			}
		}

		/// <summary>
		/// Called when the player clicks to paste the copied role's basic info into this role.
		/// </summary>
		private void OnPasteInfoClicked(object? sender, EventArgs e)
		{
			if (_toolbox._ship != null && CopiedRole != null)
			{
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_toolbox._ship))
				{
					rui.CopyBasicInfo(CopiedRole, Role);
					_toolbox._ship.RoleHistory.RegisterUpdate(rui);
					_toolbox.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					_toolbox._ship.Metadata.HasUnsavedChanges = true;
				}
			}
		}

		/// <summary>
		/// Called when the player clicks to paste the copied role's priorities into this role.
		/// </summary>
		private void OnPastePrioritiesClicked(object? sender, EventArgs e)
		{
			if (_toolbox._ship != null && CopiedRole != null)
			{
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_toolbox._ship))
				{
					rui.CopyPriorities(CopiedRole, Role);
					_toolbox._ship.RoleHistory.RegisterUpdate(rui);
					_toolbox.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					_toolbox._ship.Metadata.HasUnsavedChanges = true;
				}
			}
		}

		/// <summary>
		/// Called when the player clicks to paste a new role inserted before this one.
		/// </summary>
		private void OnPasteInsertNewBeforeClicked(object? sender, EventArgs e)
		{
			if (_toolbox._ship != null && CopiedRole != null)
			{
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_toolbox._ship))
				{
					int index = _toolbox._ship.Roles.IndexOf(Role);
					rui.AddRole(CopiedRole, App.Rand, index);
					_toolbox._ship.RoleHistory.RegisterUpdate(rui);
					_toolbox.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					_toolbox._ship.Metadata.HasUnsavedChanges = true;
				}
			}
		}

		/// <summary>
		/// Called when the player clicks to paste a new role inserted after this one.
		/// </summary>
		private void OnPasteInsertNewAfterClicked(object? sender, EventArgs e)
		{
			if (_toolbox._ship != null && CopiedRole != null)
			{
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_toolbox._ship))
				{
					int index = _toolbox._ship.Roles.IndexOf(Role) + 1;
					rui.AddRole(CopiedRole, App.Rand, index);
					_toolbox._ship.RoleHistory.RegisterUpdate(rui);
					_toolbox.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					_toolbox._ship.Metadata.HasUnsavedChanges = true;
				}
			}
		}

		/// <summary>
		/// Called when the player clicks to duplicate this role.
		/// </summary>
		private void OnDuplicateRoleClicked(object? sender, EventArgs e)
		{
			if (_toolbox._ship != null)
			{
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_toolbox._ship))
				{
					int index = _toolbox._ship.Roles.IndexOf(Role) + 1;
					rui.AddRole(Role, App.Rand, index);
					_toolbox._ship.RoleHistory.RegisterUpdate(rui);
					_toolbox.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					_toolbox._ship.Metadata.HasUnsavedChanges = true;
				}
			}
		}

		/// <summary>
		/// Called when the player clicks to delete a role.
		/// </summary>
		private void OnDeleteRoleClicked(object? sender, EventArgs e)
		{
			if (_toolbox._ship != null)
			{
				using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_toolbox._ship))
				{
					rui.RemoveRole(Role);
					_toolbox._ship.RoleHistory.RegisterUpdate(rui);
					_toolbox.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
					_toolbox._ship.Metadata.HasUnsavedChanges = true;
				}
			}
		}

		/// <summary>
		/// Called when this RoleButton is deactivated.
		/// </summary>
		private void OnDeactivated(object? sender, EventArgs e)
		{
			if (_editWindow != null)
			{
				_editWindow.SelfActive = false;
			}
		}

		/// <summary>
		/// Called after this widget has been parented.
		/// </summary>
		private void OnParented(object? sender, ParentEventArgs e)
		{
			_toolbox.Game.Gui.SelectionStates.Add(_btn, new SetCrewRoleState(_toolbox.Game, Role));
			_btn.SelectionController.SelectionManager = _toolbox.Game.Gui.StateSelectionManager;
		}

		/// <summary>
		/// Called after this widget has been unparented.
		/// </summary>
		private void OnUnparenting(object? sender, ParentEventArgs e)
		{
			_toolbox.Game.Gui.SelectionStates.Remove(_btn);
			_btn.SelectionController.SelectionManager = null;
		}

		/// <summary>
		/// Called when the mouse cursor enters the bounds of this resource button.
		/// </summary>
		private void OnMouseEntered(object? sender, EventArgs e)
		{
			_toolbox.HoveredRole = Role;
		}

		/// <summary>
		/// Called when the mouse cursor leaves the bounds of this resource button.
		/// </summary>
		private void OnMouseLeft(object? sender, EventArgs e)
		{
			if (_toolbox.HoveredRole == Role)
			{
				_toolbox.HoveredRole = null;
			}
		}
	}

	public static Role? CopiedRole;

	public static readonly List<Role> CopiedRoles = new List<Role>();

	public static bool WasInTargetMode;

	private readonly ImageButton _undoBtn;

	private readonly ImageButton _redoBtn;

	private readonly MenuSubCategory _pasteRoles;

	private readonly MenuSubCategory _loadDefaultRoles;

	private readonly WidgetTextRenderer _rosterCount;

	private readonly ImageListItem _selectCrewBtn;

	private readonly SelectCrewState _selectCrewState;

	private readonly ToggledImageButton _targetToolBtn;

	private readonly LayoutBox _contextBox;

	private readonly ScrollBox _rolesBox;

	private readonly Dictionary<Role, RoleButton> _roleButtons = new Dictionary<Role, RoleButton>();

	private readonly Button _addRoleBtn;

	private RosterWindow? _rosterWindow;

	private ToggledImageButton _mirrorBtn;

	private readonly CenterlineAdjuster _centerlineX;

	private readonly CenterlineAdjuster _centerlineY;

	private readonly CenterlineAdjuster _centerlineNESW;

	private readonly CenterlineAdjuster _centerlineNWSE;

	private bool _wasInDirectControlMode;

	private Direction _prevCameraTargetRot;

	private float _prevCameraTargetZoom;

	private bool _firstActiveFrame;

	private Ship? _ship;

	private Ship? _overlayShip;

	/// <summary>
	/// Gets the GameRoot that owns this toolbox.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this toolbox.
	/// </summary>
	public CrewGuiRules Rules => Game.Rules.GameGui.Crew;

	/// <summary>
	/// Gets the primary widget that should be used for determining placement of the tool buttons.
	/// </summary>
	public Widget PrimaryWidget { get; }

	/// <summary>
	/// Gets or sets whether the crew selection state is currently active.
	/// </summary>
	public bool IsSelectCrewStateActive
	{
		get
		{
			return _selectCrewBtn.IsSelected;
		}
		set
		{
			_selectCrewBtn.IsSelected = value;
		}
	}

	/// <summary>
	/// Gets whether the UI is currently in squad targeting mode.
	/// </summary>
	public bool IsInTargetMode => _targetToolBtn.IsSelected;

	/// <summary>
	/// Gets the role that is currently being hovered over with the mouse cursor, if any.
	/// </summary>
	public Role? HoveredRole { get; private set; }

	/// <summary>
	/// Creates the crew toolbox.
	/// </summary>
	public CrewToolbox(GameRoot game, GameGui gameGui)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		Game = game;
		AnchorRect = AnchorPresets.Fill;
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Auto;
		SelfActive = false;
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(0f, 50f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		Triggers.Add(new WidgetActivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.OpenCrewMenuSound, AudioGroups.Interface);
		}));
		Triggers.Add(new WidgetDeactivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.CloseNonCommsMenuSound, AudioGroups.Interface);
		}));
		ToolTipDisplay = gameGui.ToolTipAbove;
		WindowBox windowBox = new WindowBox(WidgetRules.Instance.FixedWindowBox);
		windowBox.TitleTextProvider = Strings.KeyString("CrewBox/Title");
		windowBox.TitleLabel.TextRenderer.HAlignment = HAlignment.Left;
		windowBox.TitleLabel.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
		windowBox.Height = 168f;
		windowBox.DockMode = DockMode.Bottom;
		windowBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		windowBox.ResizeController.SelfActive = false;
		windowBox.DragController.SelfActive = false;
		windowBox.TitleBox.DockedChildren.BorderPadding = new Borders(2f, 0f, 2f, 0f);
		windowBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		windowBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		windowBox.HorizontalScrollBar.SelfActive = false;
		windowBox.VerticalScrollBar.SelfActive = false;
		windowBox.RaiseController.SelfActive = false;
		windowBox.AutoClose = false;
		windowBox.CloseButton.Clicked += OnCloseClicked;
		windowBox.CloseButton.Hotkey = Inputs.Crew.OpenClose;
		DockedChildren.Add(windowBox);
		gameGui.IndicatorBlockers.Add(windowBox);
		PrimaryWidget = windowBox;
		_contextBox = new LayoutBox();
		_contextBox.AnchorRect = AnchorPresets.BottomStretch;
		_contextBox.Top = -60f;
		_contextBox.NineSlice.Flags = NineSliceFlags.None;
		_contextBox.InputBlockMode = InputBlockMode.Auto;
		_contextBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterBottom;
		_contextBox.Children.BorderPadding = new Borders(0f, 0f, 0f, 10f);
		_contextBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_contextBox.Children.ClipChildren = false;
		_contextBox.DockedChildren.ClipChildren = false;
		_contextBox.DockedChildren.CullChildren = false;
		AddChild(_contextBox);
		_undoBtn = new ImageButton(WidgetRules.Instance.UndoButton);
		_undoBtn.DockMode = DockMode.Left;
		_undoBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/UndoTip");
		_undoBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewBox/NothingToUndo");
		_undoBtn.Clicked += OnUndoClicked;
		_undoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		_undoBtn.InputActivated += delegate
		{
			_undoBtn.ImageSprite.Shader = null;
		};
		_undoBtn.InputDeactivated += delegate
		{
			_undoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		windowBox.TitleBox.DockedChildren.Add(_undoBtn);
		_redoBtn = new ImageButton(WidgetRules.Instance.RedoButton);
		_redoBtn.DockMode = DockMode.Left;
		_redoBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/RedoTip");
		_redoBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewBox/NothingToRedo");
		_redoBtn.Clicked += OnRedoClicked;
		_redoBtn.InputActivated += delegate
		{
			_redoBtn.ImageSprite.Shader = null;
		};
		_redoBtn.InputDeactivated += delegate
		{
			_redoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		windowBox.TitleBox.DockedChildren.Add(_redoBtn);
		LayoutBox rosterBox = new LayoutBox();
		rosterBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		rosterBox.DockMode = DockMode.Left;
		rosterBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		rosterBox.NineSlice.Flags = NineSliceFlags.Right;
		rosterBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		rosterBox.Children.BorderPadding = new Borders(10f);
		windowBox.DockedChildren.Add(rosterBox);
		ImageButton rosterBtn = new ImageButton(Rules.RosterIcon);
		rosterBtn.TextProvider = Strings.KeyString("CrewBox/Roster");
		rosterBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/RosterTip");
		rosterBtn.Width = 100f;
		rosterBtn.Hotkey = Inputs.Crew.Roster;
		rosterBtn.StateNormalTextRenderer.VAlignment = VAlignment.Top;
		rosterBtn.StateHighlightedTextRenderer.VAlignment = VAlignment.Top;
		rosterBtn.StatePressedTextRenderer.VAlignment = VAlignment.Top;
		rosterBtn.StateDisabledTextRenderer.VAlignment = VAlignment.Top;
		rosterBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		rosterBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		rosterBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		rosterBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		rosterBtn.Clicked += OnRosterClicked;
		rosterBox.AddChild(rosterBtn);
		_rosterCount = new WidgetTextRenderer(rosterBtn.StateNormalTextRenderer.RectProvider);
		_rosterCount.CopySettingsFrom(rosterBtn.StateNormalTextRenderer);
		_rosterCount.FontSize = 20;
		_rosterCount.VAlignment = VAlignment.Bottom;
		_rosterCount.XmlFormatting = true;
		_rosterCount.Color = WidgetRules.Instance.GoodTextColor;
		_rosterCount.Padding = new Borders(3f);
		rosterBtn.Components.Insert(rosterBtn.Components.IndexOf(rosterBtn.StateNormalTextRenderer), _rosterCount);
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		buttonsBox.DockMode = DockMode.Left;
		buttonsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		buttonsBox.NineSlice.Flags = NineSliceFlags.Right;
		buttonsBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopRightHorizontal, wrap: false, 2);
		buttonsBox.Children.BorderPadding = new Borders(10f);
		buttonsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		windowBox.DockedChildren.Add(buttonsBox);
		_selectCrewBtn = new ImageListItem(Rules.SelectCrewIcon, WidgetRules.Instance.ToolButton);
		_selectCrewBtn.Size = new Vector2(50f, 50f);
		_selectCrewBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/SelectCrewTip");
		_selectCrewBtn.Hotkey = Inputs.Resources.GrabTool;
		_selectCrewBtn.SelectionController.EnableDeselect = true;
		_selectCrewBtn.SelectionController.DeselectWhenDeactivated = true;
		_selectCrewBtn.SelfInputActivated += delegate
		{
			_selectCrewBtn.ImageSprite.Shader = null;
		};
		_selectCrewBtn.SelfInputDeactivated += delegate
		{
			_selectCrewBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		buttonsBox.AddChild(_selectCrewBtn);
		_selectCrewBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		gameGui.SelectionStates.Add(_selectCrewBtn, _selectCrewState = new SelectCrewState(game));
		StaticWidget placeholder = new StaticWidget();
		placeholder.NineSlice.Flags = NineSliceFlags.None;
		placeholder.Size = new Vector2(50f, 50f);
		buttonsBox.AddChild(placeholder);
		_targetToolBtn = new ToggledImageButton(Rules.TargetToolOffIcon, WidgetRules.Instance.FlatSwitchButton);
		_targetToolBtn.Size = new Vector2(50f, 50f);
		_targetToolBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/TargetToolTip");
		_targetToolBtn.Hotkey = Inputs.Crew.TargetTool;
		_targetToolBtn.SelectionController.EnableDeselect = true;
		buttonsBox.AddChild(_targetToolBtn);
		_targetToolBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_targetToolBtn.Selected += delegate
		{
			_targetToolBtn.ImageSprite.CopySpriteFrom(Rules.TargetToolOnIcon);
		};
		_targetToolBtn.Deselected += delegate
		{
			_targetToolBtn.ImageSprite.CopySpriteFrom(Rules.TargetToolOffIcon);
		};
		gameGui.SelectionStates.Add(_targetToolBtn, new TargetSquadsState(game, this));
		AddMirrorModeButton(buttonsBox);
		_rolesBox = new ScrollBox();
		_rolesBox.NineSlice.Flags = NineSliceFlags.None;
		_rolesBox.AnchorRect = AnchorPresets.Fill;
		_rolesBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_rolesBox.Children.BorderPadding = new Borders(10f);
		_rolesBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_rolesBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_rolesBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_rolesBox.VerticalScrollBar.IncrementAmount = 122f;
		_rolesBox.VerticalScrollBar.PageSize = 122f;
		_rolesBox.ScrollWheelController.IncrementAmount = -122f;
		WidgetDragAndDropTarget dragTarget = new WidgetDragAndDropTarget();
		dragTarget.DropCondition = (Widget source, object? _) => source is RoleButton;
		dragTarget.ReceivedDrop += OnRoleMoved;
		_rolesBox.Components.Add(dragTarget);
		WidgetDelegatedRenderer dragLineRenderer = new WidgetDelegatedRenderer(OnRenderDragLine, _rolesBox);
		_rolesBox.ComponentToggles[dragLineRenderer] = new DragAndDropStateToggle(dragTarget, DragAndDropState.Hovering);
		_rolesBox.Components.Add(dragLineRenderer);
		windowBox.AddChild(_rolesBox);
		_addRoleBtn = new Button(WidgetRules.Instance.FlatButton);
		_addRoleBtn.Size = new Vector2(96f, 112f);
		_addRoleBtn.TextProvider = Strings.KeyString("CrewBox/AddRole");
		_addRoleBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/AddRoleTip");
		_addRoleBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("CrewBox/AddRoleDisabledTip");
		WidgetTextRenderer plusTR = new WidgetTextRenderer(_addRoleBtn.StateNormalTextRenderer.RectProvider);
		plusTR.CopySettingsFrom(_addRoleBtn.StateNormalTextRenderer);
		plusTR.Text = "+";
		plusTR.FontSize = 48;
		plusTR.HAlignment = HAlignment.Center;
		plusTR.VAlignment = VAlignment.Center;
		_addRoleBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_addRoleBtn.StateNormalTextRenderer.FontSize = 12;
		_addRoleBtn.StateNormalTextRenderer.HAlignment = HAlignment.Center;
		_addRoleBtn.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
		_addRoleBtn.StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
		_addRoleBtn.StateNormalTextRenderer.Padding = new Borders(3f);
		_addRoleBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_addRoleBtn.StateHighlightedTextRenderer.FontSize = 12;
		_addRoleBtn.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
		_addRoleBtn.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
		_addRoleBtn.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
		_addRoleBtn.StateHighlightedTextRenderer.Padding = new Borders(3f);
		_addRoleBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_addRoleBtn.StatePressedTextRenderer.FontSize = 12;
		_addRoleBtn.StatePressedTextRenderer.HAlignment = HAlignment.Center;
		_addRoleBtn.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
		_addRoleBtn.StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
		_addRoleBtn.StatePressedTextRenderer.Padding = new Borders(3f);
		_addRoleBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_addRoleBtn.StateDisabledTextRenderer.FontSize = 12;
		_addRoleBtn.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
		_addRoleBtn.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
		_addRoleBtn.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
		_addRoleBtn.StateDisabledTextRenderer.Padding = new Borders(3f);
		_addRoleBtn.Components.Insert(_addRoleBtn.Components.IndexOf(_addRoleBtn.StateNormalTextRenderer), plusTR);
		_addRoleBtn.Clicked += OnAddRoleClicked;
		WidgetRules.AddWidgetLocationTweens(_addRoleBtn, 0.2f);
		_rolesBox.AddChild(_addRoleBtn);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuUp);
		windowBox.TitleBox.DockedChildren.Add(menu);
		MenuItem save = menu.AddItem(Strings.KeyString("Hud/SaveShip"), null, OnSaveClicked);
		save.ToolTips.TextProvider = Strings.KeyString("Hud/SaveShipTip");
		MenuSubCategory load = menu.AddSubCategory(Strings.KeyString("CrewBox/LoadRoles"));
		load.ToolTips.TextProvider = Strings.KeyString("CrewBox/LoadRolesTip");
		load.AddItem(Strings.KeyString("CrewBox/PasteRolesAdd"), null, OnLoadAddClicked);
		load.AddItem(Strings.KeyString("CrewBox/PasteRolesReplace"), null, OnLoadReplaceClicked);
		menu.AddSeparator();
		MenuItem addCrew = menu.AddItem(Strings.KeyString("CrewBox/AddCrew"), null, OnAddCrewClicked);
		menu.MenuBox.Activated += delegate
		{
			addCrew.SelfActive = _ship != null && Sim.Mode.AllowAddCrew(_ship, automatic: false);
			if (addCrew.SelfActive)
			{
				addCrew.SelfInputActive = _ship.Crew.RemainingCrewCapacity > 0 && _ship.IsConstructionLegal;
			}
		};
		MenuItem removeSelected = menu.AddItem(Strings.KeyString("CrewBox/RemoveSelected"), null, OnRemoveSelectedClicked);
		menu.MenuBox.Activated += delegate
		{
			removeSelected.SelfActive = _ship != null && Sim.Mode.AllowRemoveCrew(_ship, automatic: false, out var _);
			if (removeSelected.SelfActive)
			{
				removeSelected.SelfInputActive = _selectCrewState.SelectedCrew.Count > 0 && _ship.IsConstructionLegal;
			}
		};
		MenuItem transferCrew = menu.AddItem(Strings.KeyString("ResourcesBox/TransferCrewOrResources"), null, OnTransferCrewClicked);
		transferCrew.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/TransferCrewOrResourcesTip");
		menu.MenuBox.Activated += delegate
		{
			transferCrew.SelfInputActive = CrewAndResourceTransferWindow.HasValidShips(Sim);
		};
		menu.AddSeparator();
		menu.AddItem(Strings.KeyString("CrewBox/CopyRoles"), null, OnCopyRolesClicked);
		_pasteRoles = menu.AddSubCategory(Strings.KeyString("CrewBox/PasteRoles"));
		_pasteRoles.AddItem(Strings.KeyString("CrewBox/PasteRolesAdd"), null, OnPasteRolesAddClicked);
		_pasteRoles.AddItem(Strings.KeyString("CrewBox/PasteRolesReplace"), null, OnPasteRolesReplaceClicked);
		menu.AddSeparator();
		MenuItem saveDefaultRoles = menu.AddItem(Strings.KeyString("CrewBox/SaveDefaultRoles"), null, OnSaveDefaultRolesClicked);
		saveDefaultRoles.ToolTips.TextProvider = Strings.KeyString("CrewBox/SaveDefaultRolesTip");
		_loadDefaultRoles = menu.AddSubCategory(Strings.KeyString("CrewBox/LoadDefaultRoles"));
		_loadDefaultRoles.AddItem(Strings.KeyString("CrewBox/PasteRolesAdd"), null, OnLoadDefaultRolesAddClicked);
		_loadDefaultRoles.AddItem(Strings.KeyString("CrewBox/PasteRolesReplace"), null, OnLoadDefaultRolesReplaceClicked);
		menu.AddSeparator();
		MenuToggleItem showPaths = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CrewBox/ShowCrewPaths"), Settings.ShowCrewPaths);
		showPaths.ToolTips.TextProvider = Strings.KeyString("CrewBox/ShowCrewPathsTip");
		showPaths.SelectionChanged += delegate
		{
			Settings.ShowCrewPaths = showPaths.IsSelected;
		};
		showPaths.ComponentToggles[showPaths] = new SelectionStateToggle(_selectCrewBtn.SelectionController, onWhenSelected: true);
		MenuToggleItem showHomes = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CrewBox/ShowCrewHomes"), Settings.ShowCrewHomes);
		showHomes.ToolTips.TextProvider = Strings.KeyString("CrewBox/ShowCrewHomesTip");
		showHomes.SelectionChanged += delegate
		{
			Settings.ShowCrewHomes = showHomes.IsSelected;
		};
		showHomes.ComponentToggles[showHomes] = new SelectionStateToggle(_selectCrewBtn.SelectionController, onWhenSelected: true);
		MenuToggleItem showUnselectedCrewAssignment = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("CrewBox/ShowUnselectedCrewAssignment"), Settings.ShowUnselectedCrewAssignment);
		showUnselectedCrewAssignment.ToolTips.TextProvider = Strings.KeyString("CrewBox/ShowUnselectedCrewAssignmentTip");
		showUnselectedCrewAssignment.SelectionChanged += delegate
		{
			Settings.ShowUnselectedCrewAssignment = showUnselectedCrewAssignment.IsSelected;
		};
		showUnselectedCrewAssignment.ComponentToggles[showUnselectedCrewAssignment] = new SelectionStateToggle(_targetToolBtn.SelectionController, onWhenSelected: true);
		MenuItem clearSquadTargets = menu.AddItem(Strings.KeyString("CrewBox/ClearAllSquadTargets"), null, OnClearSquadTargetsClicked);
		clearSquadTargets.ToolTips.TextProvider = Strings.KeyString("CrewBox/ClearAllSquadTargetsTip");
		clearSquadTargets.ComponentToggles[clearSquadTargets] = new SelectionStateToggle(_targetToolBtn.SelectionController, onWhenSelected: true);
		_centerlineX = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildX, () => _ship);
		_centerlineX.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineX.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineX);
		_centerlineY = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildY, () => _ship);
		_centerlineY.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineY.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineY);
		_centerlineNESW = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildNESW, () => _ship);
		_centerlineNESW.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNESW.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNESW);
		_centerlineNWSE = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildNWSE, () => _ship);
		_centerlineNWSE.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNWSE.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNWSE);
		WidgetRules.AddBlur(windowBox);
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
		RenderingActivated += OnRenderingActivated;
		RenderingDeactivated += OnRenderingDeactivated;
		this.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Adjusts the GUI-relative viewing rect to take this toolbox into consideration.
	/// </summary>
	public void AdjustViewingRect(ref Rect viewRect)
	{
		viewRect.Bottom = PrimaryWidget.ScreenRect.Top;
	}

	/// <summary>
	/// Either adds to or replaces the roles in a ship with those loaded from another ship.
	/// </summary>
	public static void LoadRolesFromShip(Ship prototype, Ship intoShip, bool replaceExisting)
	{
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(intoShip);
		rui.AddRoles(prototype.Roles, App.Rand, replaceExisting);
		intoShip.RoleHistory.RegisterUpdate(rui);
		intoShip.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
		intoShip.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Adds the mirror mode toggle button to the specified box.
	/// </summary>
	[MemberNotNull("_mirrorBtn")]
	private void AddMirrorModeButton(LayoutBox box)
	{
		_mirrorBtn = new ToggledImageButton(Rules.MirrorOffSprite, WidgetRules.Instance.FlatSwitchButton);
		_mirrorBtn.Size = new Vector2(50f, 50f);
		_mirrorBtn.ToolTips.TextProvider = Strings.KeyString("CrewBox/MirrorToggleTip");
		_mirrorBtn.Hotkey = Inputs.Design.ToggleMirrorMode;
		_mirrorBtn.SelectionController.EnableSelect = true;
		_mirrorBtn.SelectionController.EnableDeselect = true;
		box.AddChild(_mirrorBtn);
		_mirrorBtn.SelfInputActivated += delegate
		{
			_mirrorBtn.ImageSprite.Shader = null;
		};
		_mirrorBtn.SelfInputDeactivated += delegate
		{
			_mirrorBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		_mirrorBtn.Activated += delegate
		{
			_mirrorBtn.IsSelected = _ship?.Metadata.BuildMirrorEnabled ?? false;
		};
		_mirrorBtn.Selected += delegate
		{
			if (_ship != null)
			{
				_ship.Metadata.BuildMirrorEnabled = true;
			}
			_mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOnSprite);
		};
		_mirrorBtn.Deselected += delegate
		{
			if (_ship != null)
			{
				_ship.Metadata.BuildMirrorEnabled = false;
			}
			_mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOffSprite);
		};
		_mirrorBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			ContextMenu contextMenu = new ContextMenu();
			SelectionManager selectionManager = new SelectionManager();
			foreach (MirrorAxis axis in Enum.GetValues(typeof(MirrorAxis)))
			{
				MenuToggleItem menuToggleItem = contextMenu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("MirrorAxis/" + axis));
				menuToggleItem.SelectionController.SelectionManager = selectionManager;
				Ship? ship = _ship;
				menuToggleItem.IsSelected = ship != null && ship.Metadata.BuildMirrorAxis == axis;
				menuToggleItem.Selected += delegate
				{
					if (_ship != null)
					{
						_ship.Metadata.BuildMirrorAxis = axis;
					}
				};
			}
			contextMenu.AddSeparator();
			MenuItem menuItem = contextMenu.AddItem(Strings.KeyString("CrewBox/ResetMirrorLines"));
			menuItem.ToolTips.TextProvider = Strings.KeyString("CrewBox/ResetMirrorLinesTip");
			menuItem.SelfInputActive = _ship != null && (_ship.Metadata.BuildCenterlineX.HasValue || _ship.Metadata.BuildCenterlineY.HasValue || _ship.Metadata.BuildCenterlineNESW.HasValue || _ship.Metadata.BuildCenterlineNWSE.HasValue);
			menuItem.Clicked += delegate
			{
				if (_ship != null)
				{
					_ship.Metadata.BuildCenterlineX = null;
					_ship.Metadata.BuildCenterlineY = null;
					_ship.Metadata.BuildCenterlineNESW = null;
					_ship.Metadata.BuildCenterlineNWSE = null;
				}
			};
			contextMenu.ShowNear(Root, _mirrorBtn.ScreenRect, Corner.TopLeft, Corner.BottomLeft);
		}, WidgetRules.Instance.RightClickCursor);
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (Sim.PlayerInput.GetSingleSelectedShip() != _ship)
		{
			OnCloseClicked(null, null);
			return;
		}
		if (!_ship.Commands.IsCommandableByLocalPlayer || (!_ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && !_ship.IsConstructionLegal))
		{
			OnCloseClicked(null, null);
			return;
		}
		if (Game.Gui.StateSelectionManager.SelectedCount == 0)
		{
			_selectCrewBtn.IsSelected = true;
		}
		_undoBtn.SelfActive = true;
		_undoBtn.SelfInputActive = _ship.RoleHistory.HasUndo;
		if (_undoBtn.SelfInputActive && Inputs.Design.Undo.WasPressed)
		{
			OnUndoClicked(null, null);
		}
		_redoBtn.SelfActive = true;
		_redoBtn.SelfInputActive = _ship.RoleHistory.HasRedo;
		if (_redoBtn.SelfInputActive && Inputs.Design.Redo.WasPressed)
		{
			OnRedoClicked(null, null);
		}
		_pasteRoles.SelfInputActive = CopiedRoles.Count > 0;
		MenuSubCategory loadDefaultRoles = _loadDefaultRoles;
		List<Role> defaultRoles = Settings.DefaultRoles;
		loadDefaultRoles.SelfInputActive = defaultRoles != null && defaultRoles.Count > 0;
		_rosterCount.Text = $"{_ship.Crew.Assigned.Count}\n<gray><s12>/{_ship.Crew.TotalCrewCapacity}</s12></gray>";
		_rosterCount.Color = ((_ship.Crew.Assigned.Count <= _ship.Crew.TotalCrewCapacity) ? WidgetRules.Instance.GoodTextColor : WidgetRules.Instance.BadTextColor);
		ISelectionState curState = Game.Gui.GetSelectionState();
		bool allowMirror = curState is SetCrewRoleState || curState is TargetSquadsState;
		_mirrorBtn.SelfInputActive = allowMirror;
		_centerlineX.SelfActive = allowMirror && _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.Vertical) != 0;
		_centerlineY.SelfActive = allowMirror && _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.Horizontal) != 0;
		_centerlineNESW.SelfActive = allowMirror && _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNESW) != 0;
		_centerlineNWSE.SelfActive = allowMirror && _ship.Metadata.BuildMirrorEnabled && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNWSE) != 0;
		_selectCrewBtn.SelfInputActive = !_targetToolBtn.IsSelected;
		_addRoleBtn.SelfActive = !_targetToolBtn.IsSelected;
		foreach (RoleButton rb in _roleButtons.Values)
		{
			rb.SelfInputActive = !_targetToolBtn.IsSelected;
		}
		using TempList<Widget> stateBtns = TempList<Widget>.Alloc();
		if (Game.Gui.GetSelectionState() is BaseCrewState state)
		{
			state.GetContextButtons(stateBtns);
		}
		using (List<Widget>.Enumerator enumerator2 = stateBtns.GetEnumerator())
		{
			Widget nextStateBtn = (enumerator2.MoveNext() ? enumerator2.Current : null);
			for (int i = 0; i < _contextBox.Children.Count; i++)
			{
				Widget child = _contextBox.Children[i];
				if (child == nextStateBtn)
				{
					nextStateBtn = (enumerator2.MoveNext() ? enumerator2.Current : null);
					continue;
				}
				Game.Gui.IndicatorBlockers.Remove(child);
				_contextBox.Children.RemoveAt(i);
				i--;
			}
			while (nextStateBtn != null)
			{
				_contextBox.AddChild(nextStateBtn);
				Game.Gui.IndicatorBlockers.Add(nextStateBtn);
				nextStateBtn = (enumerator2.MoveNext() ? enumerator2.Current : null);
			}
		}
		UpdateRoles();
	}

	/// <summary>
	/// Updates the role buttons.
	/// </summary>
	private void UpdateRoles()
	{
		_addRoleBtn.SelfInputActive = _ship.Roles.Count < 50;
		using TempList<Role> toRemove = TempList<Role>.Alloc();
		foreach (Role role in _roleButtons.Keys)
		{
			if (_ship.Roles.GetRoleByID(role.ID) != role)
			{
				toRemove.Add(role);
			}
		}
		foreach (Role role2 in toRemove)
		{
			RoleButton rb = _roleButtons[role2];
			_roleButtons.Remove(role2);
			rb.SelfRenderingDeactivated += delegate
			{
				_rolesBox.Children.Remove(rb);
			};
			rb.SelfActive = false;
		}
		using TempDictionary<Role, int> roleCounts = TempDictionary<Role, int>.Alloc();
		for (int i = 0; i < _ship.Crew.Assigned.Count; i++)
		{
			Role r = _ship.Crew.Assigned[i].Role;
			if (r != null)
			{
				roleCounts.AddCount(r, 1);
			}
		}
		for (int i2 = 0; i2 < _ship.Roles.Count; i2++)
		{
			Role role3 = _ship.Roles[i2];
			int crewCount = roleCounts.GetCount(role3);
			if (_roleButtons.TryGetValue(role3, out RoleButton rb2))
			{
				rb2.Update(crewCount);
				_rolesBox.Children.MoveChild(rb2, i2);
			}
			else
			{
				rb2 = new RoleButton(this, role3, crewCount);
				_rolesBox.Children.Insert(i2, rb2);
				_roleButtons.Add(role3, rb2);
			}
		}
	}

	/// <summary>
	/// Called when the build toolbox is activated.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		_ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (_ship == null)
		{
			SelfActive = false;
			return;
		}
		Game.Gui.ShipGui.OverrideShowShipInteriors = true;
		_wasInDirectControlMode = Game.Gui.ShipGui.ShipsCard.DirectControlEnabled;
		_prevCameraTargetRot = ((Sim.Camera.ViewController.FrameOfRotation != null) ? Direction.Zero : Sim.Camera.ViewController.FRTargetRotation);
		_prevCameraTargetZoom = Sim.Camera.ViewController.FRTargetZoomScale;
		Sim.Camera.ViewController.FRTargetZoomScale = Sim.Camera.ViewController.FRZoomScale;
		Root.AddOneTimePreDrawCallback(delegate
		{
			if (_ship != null)
			{
				float num = _ship.GetWorldBoundingRadius(1f) * 2f;
				if (Sim.Camera.ViewController.ZoomInToFit(new Vector2(num, num)) || !_ship.WorldBoundingCircle.Contains(Sim.Camera.WorldLocation))
				{
					Sim.Camera.ViewController.FocusOn(_ship, append: false, playSound: false, cancelOnArrival: true);
				}
				Sim.Camera.ViewController.SetFrameOfReference(new UnbreakableFrameOfReference(_ship));
				Sim.Camera.ViewController.SetFrameOfRotation(Settings.CrewAutoRotate ? new UnbreakableFrameOfRotation(_ship) : null, keepWorldRotation: true, Settings.CrewAutoRotate);
				if (Settings.CrewAutoRotate)
				{
					Sim.Camera.ViewController.FRTargetRotation = _ship.FlightDirection + Angle.Ninety;
				}
			}
		}, int.MaxValue);
		Sim.Overlays.DimBackground = true;
		Sim.Overlays.ShowShipGrid = true;
		_targetToolBtn.IsSelected = WasInTargetMode;
	}

	/// <summary>
	/// Called when the build toolbox is deactivated.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		WasInTargetMode = _targetToolBtn.IsSelected;
		_targetToolBtn.IsSelected = false;
		Game.Gui.ShipGui.OverrideShowShipInteriors = null;
		Game.Gui.ShipGui.ShipsCard.DirectControlEnabled = _wasInDirectControlMode;
		Sim.Camera.ViewController.SetFrameOfReference(Sim.Camera.ViewController.IsFocusedOn(_ship, only: true) ? _ship : null);
		Sim.Camera.ViewController.SetFrameOfRotation(null);
		if (Settings.CrewAutoRotate)
		{
			Sim.Camera.ViewController.FRTargetRotation = _prevCameraTargetRot;
		}
		if (Settings.RestoreZoomOnToolboxExit)
		{
			Sim.Camera.ViewController.FRTargetZoomScale = _prevCameraTargetZoom;
			Sim.Camera.ViewController.TempSuppressZoomAtCursor = true;
		}
		if (_rosterWindow != null)
		{
			_rosterWindow.SelfActive = false;
		}
		CrewEditWindow.CloseAll(Game);
		_centerlineX.SelfActive = false;
		_centerlineY.SelfActive = false;
		_centerlineNESW.SelfActive = false;
		_centerlineNWSE.SelfActive = false;
		Sim.Overlays.DimBackground = false;
		Sim.Overlays.ShowShipGrid = false;
		_ship = null;
	}

	/// <summary>
	/// Called when this toolbox starts rendering itself.
	/// </summary>
	private void OnRenderingActivated(object? sender, EventArgs e)
	{
		Sim.Overlays.DrawingCustomOverlays += OnDrawOverlays;
		_firstActiveFrame = true;
	}

	/// <summary>
	/// Called when this toolbox stops rendering itself.
	/// </summary>
	private void OnRenderingDeactivated(object? sender, EventArgs e)
	{
		Sim.Overlays.DrawingCustomOverlays -= OnDrawOverlays;
	}

	/// <summary>
	/// Called to render any custom ship overlays.
	/// </summary>
	private void OnDrawOverlays(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			_overlayShip = _ship;
		}
		if (_overlayShip == null || _overlayShip.Sim != Sim)
		{
			return;
		}
		bool highlightAllQuarters;
		if (_firstActiveFrame)
		{
			_firstActiveFrame = false;
		}
		else
		{
			if (Game.Gui.GetSelectionState() is TargetSquadsState)
			{
				return;
			}
			bool highlightCrew = Game.Gui.GetSelectionState() is SelectCrewState;
			highlightAllQuarters = Game.Gui.GetSelectionState() is SetCrewRoleState;
			using (App.Graphics.PushTransformMultiply(_overlayShip.WorldTransform))
			{
				RenderTarget highlightTarget = RenderTargetCache.AllocFullViewport(0.5f);
				highlightTarget.SampleMode = TextureSampleMode.Linear;
				using (App.Graphics.PushRenderTarget(highlightTarget))
				{
					App.Graphics.Clear(Rules.CrewHighlightDimColor * RenderSettings.ColorScale, 1f, 0);
					(Game.Gui.GetSelectionState() as SelectCrewState)?.DrawCrewUnderlays();
					if (highlightCrew)
					{
						App.Graphics.SetToMaterial(Rules.CrewHighlightSprite);
						foreach (CrewSoul c in _overlayShip.Crew.Assigned)
						{
							if (_ShowHighlight(c.Role))
							{
								App.Graphics.Draw<Quad>(new Quad(Rect.CenteredOn(c.Form.GetVisualLocationOnShip(_overlayShip), Rules.CrewHighlightSprite.Size), Rules.CrewHighlightSprite));
							}
							Ship curShip = c.CurrentShip;
							if (curShip != null && curShip != _ship)
							{
								Sim.Rendering.ForceShowRoofs[curShip] = false;
							}
						}
					}
					foreach (CrewSource source in CrewSource.GetAllOnShip(_overlayShip))
					{
						if (_ShowHighlight(source.Role))
						{
							Rules.PartHighlightNineSlice.Draw(source.Part.Rect, Color.White);
						}
					}
				}
				App.Graphics.SetToMaterial(highlightTarget);
				using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
				{
					App.Graphics.Draw<Quad>(new Quad(new Rect(0f, 0f, 1f, 1f)));
				}
				App.Graphics.SetToMaterial(null);
				RenderTargetCache.Release(highlightTarget);
			}
		}
		bool _ShowHighlight(Role? role)
		{
			if (!highlightAllQuarters && HoveredRole != null)
			{
				return HoveredRole == role;
			}
			return true;
		}
	}

	/// <summary>
	/// Called when the window box's close button is clicked.
	/// </summary>
	private void OnCloseClicked(object? sender, EventArgs? e)
	{
		SelfActive = false;
	}

	/// <summary>
	/// Called when the player has clicked to perform an undo.
	/// </summary>
	private void OnUndoClicked(object? sender, EventArgs? e)
	{
		if (_ship != null && _ship.RoleHistory.HasUndo && _ship.RoleHistory.LatestUndo.CanApply())
		{
			DoHistoryStep(_ship.RoleHistory.LatestUndo, _ship.RoleHistory.PerformUndo);
		}
	}

	/// <summary>
	/// Called when the player has clicked to perform a redo.
	/// </summary>
	private void OnRedoClicked(object? sender, EventArgs? e)
	{
		if (_ship != null && _ship.RoleHistory.HasRedo && _ship.RoleHistory.LatestRedo.CanApply())
		{
			DoHistoryStep(_ship.RoleHistory.LatestRedo, _ship.RoleHistory.PerformRedo);
		}
	}

	/// <summary>
	/// Performs a single history undo or redo step.
	/// </summary>
	private void DoHistoryStep(RoleUpdateInfo rui, Action performStep)
	{
		using (rui.Retain())
		{
			if (rui.SourceRoleChanges.Count > 0)
			{
				App.Audio.Play(Rules.SetCrewRoleSound, AudioGroups.Interface);
			}
			else if (rui.SourceTargetRemoves.Count > 0)
			{
				App.Audio.Play(Rules.RemoveSquadTargetSound, AudioGroups.Interface);
			}
			else if (rui.SourceTargetAdds.Count > 0)
			{
				App.Audio.Play(Rules.AddSquadTargetSound, AudioGroups.Interface);
			}
			else if (rui.ColorChanges.Count > 0)
			{
				App.Audio.Play(Rules.ChangeRoleColorSound, AudioGroups.Interface);
			}
			else
			{
				App.Audio.Play(Rules.RemoveSquadTargetSound, AudioGroups.Interface);
			}
			performStep();
			_targetToolBtn.IsSelected = rui.SourceTargetAdds.Count > 0 || rui.SourceTargetRemoves.Count > 0;
		}
	}

	/// <summary>
	/// Called when the player clicks to save the ship design.
	/// </summary>
	private void OnSaveClicked(object? sender, EventArgs e)
	{
		_ship?.ShowSaveDialog(renameShip: true);
	}

	/// <summary>
	/// Called when the player clicks to load the roles from a saved ship design, adding to the existing ones.
	/// </summary>
	private void OnLoadAddClicked(object? sender, EventArgs e)
	{
		OnLoadClicked(replaceExisting: false);
	}

	/// <summary>
	/// Called when the player clicks to load the roles from a saved ship design, replacing the existing ones.
	/// </summary>
	private void OnLoadReplaceClicked(object? sender, EventArgs e)
	{
		OnLoadClicked(replaceExisting: true);
	}

	/// <summary>
	/// Called when the player clicks to load the roles from a saved ship design.
	/// </summary>
	private async void OnLoadClicked(bool replaceExisting)
	{
		string filename = await ShipLibraryDialog.Show(ShipDialogMode.Load);
		if (filename == null || _ship?.Sim != Sim)
		{
			return;
		}
		using Ship prototype = Ship.TryLoad(filename, showErrorDialog: true, 0, blueprintsOnly: true);
		if (prototype != null && _ship != null)
		{
			LoadRolesFromShip(prototype, _ship, replaceExisting);
		}
	}

	/// <summary>
	/// Called when the player clicks to add crew to the ship.
	/// </summary>
	private void OnAddCrewClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			App.Director.PushState(new HireCrewDialog(Game, _ship));
		}
	}

	/// <summary>
	/// Called when the player clicks to remove all of the selected crew.
	/// </summary>
	private void OnRemoveSelectedClicked(object? sender, EventArgs e)
	{
		_selectCrewState.PromptToDeleteSelectedCrew();
	}

	/// <summary>
	/// Called when the player clicks to transfer crew between ships.
	/// </summary>
	private void OnTransferCrewClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			CrewAndResourceTransferWindow.OpenWindow(Game, _ship, null, _selectCrewState);
		}
	}

	/// <summary>
	/// Called when the player clicks to copy the ship's roles.
	/// </summary>
	private void OnCopyRolesClicked(object? sender, EventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		CopiedRoles.Clear();
		foreach (Role role in _ship.Roles)
		{
			CopiedRoles.Add(role.Clone());
		}
	}

	/// <summary>
	/// Called when the player clicks to paste the copied roles, adding to the existing ones.
	/// </summary>
	private void OnPasteRolesAddClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_ship))
			{
				rui.AddRoles(CopiedRoles, App.Rand, replaceExisting: false);
				_ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				_ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to paste the copied roles, replacing the existing ones.
	/// </summary>
	private void OnPasteRolesReplaceClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_ship))
			{
				rui.AddRoles(CopiedRoles, App.Rand, replaceExisting: true);
				_ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				_ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to save the current ship's roles as their default roles.
	/// </summary>
	private void OnSaveDefaultRolesClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			Settings.DefaultRoles = new List<Role>(_ship.Roles);
		}
	}

	/// <summary>
	/// Called when the player clicks to load their default roles, adding to the existing ones.
	/// </summary>
	private void OnLoadDefaultRolesAddClicked(object? sender, EventArgs e)
	{
		if (_ship != null && Settings.DefaultRoles != null)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_ship))
			{
				rui.AddRoles(Settings.DefaultRoles, App.Rand, replaceExisting: false);
				_ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				_ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to clear all squad assignments on the ship.
	/// </summary>
	private void OnClearSquadTargetsClicked(object? sender, EventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_ship);
		foreach (var (source, target) in _ship.Metadata.CrewSourceTargets)
		{
			rui.SourceTargetRemoves.Add(new SourceTargetChange(new PartInfo(source, _ship.Rules), new PartInfo(target, _ship.Rules)));
		}
		_ship.RoleHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
		App.Audio.Play(Rules.RemoveSquadTargetSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player clicks to load their default roles, replacing the existing ones.
	/// </summary>
	private void OnLoadDefaultRolesReplaceClicked(object? sender, EventArgs e)
	{
		if (_ship != null && Settings.DefaultRoles != null)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_ship))
			{
				rui.AddRoles(Settings.DefaultRoles, App.Rand, replaceExisting: true);
				_ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				_ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called when the add role button is clicked.
	/// </summary>
	private void OnAddRoleClicked(object? sender, EventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_ship))
		{
			rui.AddRole(Strings.GetText("Roles/NewRoleName"), GameApp.Rules.Roles.NewRoleColor, App.Rand);
			_ship.RoleHistory.RegisterUpdate(rui);
			MPUpdateRoleInput mpInput = new MPUpdateRoleInput(rui);
			mpInput.RolesUpdated += _OnExecuted;
			Game.NetManager.EnqueueInput(mpInput);
			_ship.Metadata.HasUnsavedChanges = true;
		}
		void _OnExecuted(object? s2, EventArgs e2)
		{
			MPUpdateRoleInput mpInput2 = (MPUpdateRoleInput)s2;
			if (IsActive && _ship == mpInput2.UpdateInfo.Ship)
			{
				UpdateRoles();
				Role role = _ship.Roles.GetRoleByID(mpInput2.UpdateInfo.RolesToAdd[0].Role.ID);
				if (role != null)
				{
					_roleButtons[role].OpenRoleEditor();
				}
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to toggle the roster window.
	/// </summary>
	private void OnRosterClicked(object? sender, EventArgs e)
	{
		if (_rosterWindow == null)
		{
			_rosterWindow = new RosterWindow(Game, _selectCrewState);
			Game.Gui.RootWidget.AddChild(_rosterWindow);
		}
		else
		{
			_rosterWindow.SelfActive = !_rosterWindow.SelfActive;
		}
	}

	/// <summary>
	/// Called when the player is dragging a role button and the position line should be rendered.
	/// </summary>
	private void OnRenderDragLine(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		int index = GetRoleDragIndex();
		Widget w = _rolesBox.Children[index];
		Rect r = w.ScreenRect;
		float x = r.Left - _rolesBox.Children.WidgetPadding.X / 2f;
		float y1 = r.Top;
		float y2 = r.Bottom;
		Rules.RoleDragLine.Draw(new Vector2(x, y1), new Vector2(x, y2), Color.White);
	}

	/// <summary>
	/// Called when the player drags and drops a role into a new position.
	/// </summary>
	private void OnRoleMoved(object? sender, DragAndDropEventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		Role role = (Role)e.Data;
		int curIndex = _ship.Roles.IndexOf(role);
		int newIndex = GetRoleDragIndex();
		if (newIndex > curIndex)
		{
			newIndex--;
		}
		if (newIndex == curIndex)
		{
			return;
		}
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(_ship);
		rui.MoveRole(role, newIndex);
		_ship.RoleHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
		_ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Returns the index to where the player is dragging a role.
	/// </summary>
	private int GetRoleDragIndex()
	{
		float closestDist = float.MaxValue;
		Widget closestWidget = null;
		int closestWidgetIndex = -1;
		for (int i = 0; i < _rolesBox.Children.Count; i++)
		{
			Widget w = _rolesBox.Children[i];
			float dist = w.ScreenRect.DistanceTo(Root.UIMouseLocation);
			if (dist < closestDist)
			{
				closestDist = dist;
				closestWidget = w;
				closestWidgetIndex = i;
			}
		}
		Rect r = closestWidget.ScreenRect;
		if (Root.UIMouseLocation.X < r.Center.X)
		{
			return closestWidgetIndex;
		}
		return Mathx.Min(closestWidgetIndex + 1, _rolesBox.Children.Count - 1);
	}
}

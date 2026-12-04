using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// Allows the properties of a crew role to be edited by the player.
/// </summary>
internal class RoleEditWindow : WindowBox
{
	/// <summary>
	/// A widget that allows a single priority category to be customized.
	/// </summary>
	private class JobPriorityWidget : LayoutBox
	{
		private readonly RoleEditWindow _window;

		private readonly PriorityInfo _info;

		private readonly ListItem[] _priorityBtns = new ListItem[11];

		/// <summary>
		/// Creates a new JobPriorityWidget for the specified PriorityInfo.
		/// </summary>
		public JobPriorityWidget(RoleEditWindow window, PriorityInfo info, ID<EditorGroupRules>? groupID)
		{
			JobPriorityWidget jobPriorityWidget = this;
			if (window == null)
			{
				throw new ArgumentNullException("window");
			}
			if (info == null)
			{
				throw new ArgumentNullException("info");
			}
			_window = window;
			_info = info;
			NineSlice.Flags = NineSliceFlags.None;
			Height = 28f;
			for (int i = 10; i >= 0; i--)
			{
				int priority = i;
				ListItem li = new ListItem(WidgetRules.Instance.ToolButton);
				li.Size = new Vector2(28f, 28f);
				li.DockMode = DockMode.Right;
				li.SelectionController.EnableSelect = false;
				li.SelectionController.EnableDeselect = false;
				li.StateNormalNineSlice.Flags = NineSliceFlags.None;
				li.StateNormalTextRenderer.HAlignment = HAlignment.Center;
				li.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
				li.StatePressedTextRenderer.HAlignment = HAlignment.Center;
				li.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
				li.SelectedTextRenderer.HAlignment = HAlignment.Center;
				if (priority != 0)
				{
					li.Text = priority.ToString();
					li.ToolTips.TextProvider = Strings.KeyString("RoleEditor/PriorityTip");
					Color color = Color.LerpHSVA(in WidgetRules.Instance.BadTextColor, in WidgetRules.Instance.GoodTextColor, (float)i / 10f);
					li.StateNormalTextRenderer.Color = color;
					li.StateHighlightedTextRenderer.Color = color;
					li.StatePressedTextRenderer.Color = color;
					li.SelectedTextRenderer.Color = color;
				}
				else
				{
					li.ToolTips.TextProvider = Strings.KeyString("RoleEditor/PriorityDisabledTip");
					WidgetSingleSprite sprite = new WidgetSingleSprite(li, GameApp.Rules.Game.GameGui.Crew.PriorityDisableSprite);
					li.SelfInputActivated += delegate
					{
						sprite.Shader = GameApp.Rules.Game.GameGui.Crew.PriorityDisableSprite.Shader;
					};
					li.SelfInputDeactivated += delegate
					{
						sprite.Shader = WidgetRules.Instance.GrayscaleIconShader;
					};
					li.Components.Add(sprite);
				}
				DockedChildren.Add(li);
				_priorityBtns[i] = li;
				li.Clicked += delegate
				{
					using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(jobPriorityWidget._window.Ship);
					roleUpdateInfo.SetPriority(jobPriorityWidget._window.Role, jobPriorityWidget._info.Key, priority);
					jobPriorityWidget._window.Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
					jobPriorityWidget._window.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
					jobPriorityWidget._window.Ship.Metadata.HasUnsavedChanges = true;
				};
				li.ConfigureAltClick(Inputs.General.UIAltClick, delegate
				{
					ContextMenu menu = new ContextMenu();
					WeakEventHandler.Subscribe<ListItem, EventArgs>(li, "Deactivated", delegate
					{
						menu.FocusController.RelinquishFocus();
					});
					int defaultPriority = jobPriorityWidget._window.Ship.Rules.DefaultPriorities[jobPriorityWidget._info.Key];
					menu.AddItem(Strings.KeyStringFmt("RoleEditor/RevertPriorityFmt", defaultPriority), null, delegate
					{
						using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(jobPriorityWidget._window.Ship);
						roleUpdateInfo.SetPriority(jobPriorityWidget._window.Role, jobPriorityWidget._info.Key, defaultPriority);
						jobPriorityWidget._window.Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
						jobPriorityWidget._window.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
						jobPriorityWidget._window.Ship.Metadata.HasUnsavedChanges = true;
					});
					menu.AddSeparator();
					menu.AddItem(Strings.KeyStringFmt("RoleEditor/SetAllPrioritiesFmt", priority), null, delegate
					{
						using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(jobPriorityWidget._window.Ship);
						foreach (PriorityKey current in jobPriorityWidget._window.Ship.Rules.DefaultPriorities.Keys)
						{
							roleUpdateInfo.SetPriority(jobPriorityWidget._window.Role, current, priority);
						}
						jobPriorityWidget._window.Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
						jobPriorityWidget._window.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
						jobPriorityWidget._window.Ship.Metadata.HasUnsavedChanges = true;
					});
					if (groupID.HasValue)
					{
						string text = GameApp.Rules.Game.GameGui.Build.EditorGroups[groupID.Value].NameKey.ToString();
						menu.AddItem(Strings.KeyStringFmt("RoleEditor/SetAllPrioritiesInGroupFmt", text, priority), null, delegate
						{
							using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(jobPriorityWidget._window.Ship);
							PartRules[] parts = jobPriorityWidget._window.Ship.Rules.Parts;
							foreach (PartRules partRules in parts)
							{
								if (_GroupMatches(partRules))
								{
									foreach (PriorityInfo current in partRules.PriorityInfos)
									{
										roleUpdateInfo.SetPriority(jobPriorityWidget._window.Role, current.Key, priority);
									}
								}
							}
							jobPriorityWidget._window.Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
							jobPriorityWidget._window.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
							jobPriorityWidget._window.Ship.Metadata.HasUnsavedChanges = true;
						});
					}
					menu.AddItem(Strings.KeyStringFmt("RoleEditor/SetAllTypePrioritiesOfTypeFmt", info.Name, priority), null, delegate
					{
						using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(jobPriorityWidget._window.Ship);
						PartRules[] parts = jobPriorityWidget._window.Ship.Rules.Parts;
						foreach (PartRules partRules in parts)
						{
							foreach (PriorityInfo current in partRules.PriorityInfos)
							{
								if (current.Name.ToString() == info.Name.ToString())
								{
									roleUpdateInfo.SetPriority(jobPriorityWidget._window.Role, current.Key, priority);
								}
							}
						}
						jobPriorityWidget._window.Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
						jobPriorityWidget._window.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
						jobPriorityWidget._window.Ship.Metadata.HasUnsavedChanges = true;
					});
					if (groupID.HasValue)
					{
						string text2 = GameApp.Rules.Game.GameGui.Build.EditorGroups[groupID.Value].NameKey.ToString();
						menu.AddItem(Strings.KeyStringFmt("RoleEditor/SetAllTypePrioritiesOfTypeInGroupFmt", info.Name, text2, priority), null, delegate
						{
							using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(jobPriorityWidget._window.Ship);
							PartRules[] parts = jobPriorityWidget._window.Ship.Rules.Parts;
							foreach (PartRules partRules in parts)
							{
								if (_GroupMatches(partRules))
								{
									foreach (PriorityInfo current in partRules.PriorityInfos)
									{
										if (current.Name.ToString() == info.Name.ToString())
										{
											roleUpdateInfo.SetPriority(jobPriorityWidget._window.Role, current.Key, priority);
										}
									}
								}
							}
							jobPriorityWidget._window.Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
							jobPriorityWidget._window.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
							jobPriorityWidget._window.Ship.Metadata.HasUnsavedChanges = true;
						});
					}
					menu.ShowNearCursor(jobPriorityWidget.Root);
				}, WidgetRules.Instance.RightClickCursor);
			}
			Label name = new Label();
			name.AnchorRect = AnchorPresets.Fill;
			name.TextProvider = info.Name;
			name.TextRenderer.FontSize = 14;
			name.TextRenderer.HAlignment = HAlignment.Left;
			name.TextRenderer.OversizeMode = OversizeMode.None;
			name.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
			name.TextRenderer.Clip = true;
			AddChild(name);
			WidgetRules.AddWidgetLocationTweens(this);
			this.BeforeInputWhileActive(OnUpdatePriorityState);
			bool _GroupMatches(PartRules part)
			{
				if (part.EditorGroups != null && part.EditorGroups.Contains(groupID.Value))
				{
					return true;
				}
				if (part.EditorParentParts != null)
				{
					EditorParentPart[] editorParentParts = part.EditorParentParts;
					for (int j = 0; j < editorParentParts.Length; j++)
					{
						EditorParentPart epp = editorParentParts[j];
						if (_GroupMatches(part.ShipRules.PartsByID[epp.Parent]))
						{
							return true;
						}
					}
				}
				return false;
			}
		}

		/// <summary>
		/// Called to update the state of this widget.
		/// </summary>
		private void OnUpdatePriorityState(object? sender, EventArgs e)
		{
			if (!_window.Role.Priorities.TryGetValue(_info.Key, out var priority))
			{
				priority = _info.DefaultPriority;
			}
			for (int i = 0; i < _priorityBtns.Length; i++)
			{
				ListItem li = _priorityBtns[i];
				li.SelfInputActive = true;
				li.IsSelected = priority == i;
			}
		}
	}

	/// <summary>
	/// A widget that allows a role's assignment priority to be customized.
	/// </summary>
	private class AssignmentPriorityWidget : LayoutBox
	{
		private readonly RoleEditWindow _window;

		private readonly ListItem[] _priorityBtns = new ListItem[10];

		/// <summary>
		/// Creates the AssignmentPriorityWidget for the specified window.
		/// </summary>
		public AssignmentPriorityWidget(RoleEditWindow window)
		{
			if (window == null)
			{
				throw new ArgumentNullException("window");
			}
			_window = window;
			NineSlice.Flags = NineSliceFlags.None;
			Height = 28f;
			for (int i = 1; i <= 10; i++)
			{
				int priority = i;
				ListItem li = new ListItem(WidgetRules.Instance.ToolButton);
				li.Size = new Vector2(28f, 28f);
				li.DockMode = DockMode.Left;
				li.SelectionController.EnableSelect = false;
				li.SelectionController.EnableDeselect = false;
				li.StateNormalNineSlice.Flags = NineSliceFlags.None;
				li.StateNormalTextRenderer.HAlignment = HAlignment.Center;
				li.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
				li.StatePressedTextRenderer.HAlignment = HAlignment.Center;
				li.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
				li.SelectedTextRenderer.HAlignment = HAlignment.Center;
				li.Text = priority.ToString();
				li.ToolTips.TextProvider = Strings.KeyString("RoleEditor/AssignmentPriorityTip");
				Color color = Color.LerpHSVA(in WidgetRules.Instance.BadTextColor, in WidgetRules.Instance.GoodTextColor, (float)i / 10f);
				li.StateNormalTextRenderer.Color = color;
				li.StateHighlightedTextRenderer.Color = color;
				li.StatePressedTextRenderer.Color = color;
				li.SelectedTextRenderer.Color = color;
				DockedChildren.Add(li);
				_priorityBtns[i - 1] = li;
				li.Clicked += delegate
				{
					using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(_window.Ship);
					roleUpdateInfo.SetAssignmentPriority(_window.Role, priority);
					_window.Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
					_window.Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
					_window.Ship.Metadata.HasUnsavedChanges = true;
				};
			}
			this.BeforeInputWhileActive(OnUpdatePriorityState);
		}

		/// <summary>
		/// Called to update the state of this widget.
		/// </summary>
		private void OnUpdatePriorityState(object? sender, EventArgs e)
		{
			int priority = _window.Role.AssignmentPriority;
			for (int i = 0; i < _priorityBtns.Length; i++)
			{
				ListItem li = _priorityBtns[i];
				li.SelfInputActive = true;
				li.IsSelected = priority == i + 1;
			}
		}
	}

	private static readonly Dictionary<int, Rect> s_windowLocations = new Dictionary<int, Rect>();

	private TextEditField _name;

	private AssignmentPriorityWidget _assignmentPriority;

	private ToggleButton _autoFill;

	private ColorPicker _color;

	private Image _colorSprite;

	private readonly MenuSubCategory _paste;

	/// <summary>
	/// Gets the ship whose role is being edited.
	/// </summary>
	public Ship Ship { get; }

	/// <summary>
	/// Gets the role being edited.
	/// </summary>
	public Role Role { get; }

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Creates a new RoleEditWindow to edit the specified role.
	/// </summary>
	public RoleEditWindow(GameRoot game, Ship ship, Role role)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (role == null)
		{
			throw new ArgumentNullException("role");
		}
		Game = game;
		Ship = ship;
		Role = role;
		TitleText = Strings.FormatText("RoleEditor/TitleFmt", role.Name);
		Size = new Vector2(550f, 500f);
		BoundsProvider = game.Gui.RootWidget;
		ResizeController.MinSize = Size;
		TabBox tabBox = new TabBox();
		tabBox.AnchorRect = AnchorPresets.Fill;
		tabBox.NineSlice.Flags = NineSliceFlags.None;
		tabBox.Children.BorderPadding = new Borders(0f);
		tabBox.TabsListBox.NineSlice.CopySettingsFrom(WidgetRules.Instance.HollowWidget.NineSlice);
		tabBox.TabsListBox.NineSlice.Flags = NineSliceFlags.Bottom;
		tabBox.TabsListBox.Children.BorderPadding = new Borders(10f);
		AddChild(tabBox);
		CreateInfoTab(tabBox);
		CreatePrioritiesTab(tabBox);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown)
		{
			DockMode = DockMode.Right
		};
		TitleBox.DockedChildren.Add(menu);
		menu.AddItem(Strings.KeyString("CrewBox/Copy"), null, OnCopyRoleClicked);
		_paste = menu.AddSubCategory(Strings.KeyString("CrewBox/Paste"));
		_paste.AddItem(Strings.KeyString("CrewBox/PasteRole"), null, OnPasteRoleClicked);
		_paste.AddItem(Strings.KeyString("CrewBox/PasteInfo"), null, OnPasteInfoClicked);
		_paste.AddItem(Strings.KeyString("CrewBox/PastePriorities"), null, OnPastePrioritiesClicked);
		menu.AddItem(Strings.KeyString("RoleEditor/RevertPriorities"), null, OnRevertToDefaultsClicked);
		Parented += OnParented;
		Unparenting += OnUnparenting;
		this.BeforeInputWhileActive(OnUpdateState);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Returns the string descriptor of this RoleEditorWindow.
	/// </summary>
	public override string ToString()
	{
		return "RoleEditWindow: " + Role.Name;
	}

	/// <summary>
	/// Creates the info tab and all of its widgets.
	/// </summary>
	[MemberNotNull(new string[] { "_name", "_assignmentPriority", "_autoFill", "_color", "_colorSprite" })]
	private void CreateInfoTab(TabBox tabBox)
	{
		ScrollBox box = tabBox.AddTab(Strings.KeyString("RoleEditor/Info"));
		box.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		box.Children.BorderPadding = new Borders(10f);
		box.Children.WidgetPadding = new Vector2(10f, 10f);
		box.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		box.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_name = new TextEditField(TextEditField.Style.SingleLine);
		_name.Text = Role.Name;
		_name.BlockOtherInputWhileFocused = true;
		_name.MaxTextLength = 25;
		_name.FocusController.Defocused += OnNameDefocused;
		box.AddChild(UITools.WrapInLabeledBox(_name, Strings.KeyString("RoleEditor/Name"), 40f, 26f));
		_name.ConfigureEnterDefocus();
		_assignmentPriority = new AssignmentPriorityWidget(this);
		box.AddChild(UITools.WrapInLabeledBox(_assignmentPriority, Strings.KeyString("RoleEditor/AssignmentPriority"), 40f, 28f));
		_autoFill = new ToggleButton(ToggleButton.Style.Check);
		_autoFill.TextProvider = Strings.KeyString("RoleEditor/AutoFillFromLower");
		_autoFill.ToolTips.TextProvider = Strings.KeyString("RoleEditor/AutoFillFromLowerTip");
		_autoFill.IsSelected = Role.AutoFillFromLower;
		_autoFill.SelectionController.EnableSelect = false;
		_autoFill.SelectionController.EnableDeselect = false;
		box.AddChild(_autoFill);
		_autoFill.Clicked += delegate
		{
			using RoleUpdateInfo roleUpdateInfo = RoleUpdateInfo.Alloc(Ship);
			roleUpdateInfo.SetAutoFillFromLower(Role, !_autoFill.IsSelected);
			Ship.RoleHistory.RegisterUpdate(roleUpdateInfo);
			Game.NetManager.EnqueueInput(new MPUpdateRoleInput(roleUpdateInfo));
			Ship.Metadata.HasUnsavedChanges = true;
		};
		_autoFill.BeforeInputWhileActive(delegate
		{
			_autoFill.IsSelected = Role.AutoFillFromLower;
		});
		_color = new ColorPicker(Game, Role.Color.Displayed);
		_color.NineSlice.Flags = NineSliceFlags.None;
		_color.SaturationRange = GameApp.Rules.Roles.RoleColorSRange;
		_color.ValueRange = GameApp.Rules.Roles.RoleColorVRange;
		_color.ColorChanged += OnColorChanged;
		_color.ColorChangeCommitted += OnColorChangeCommitted;
		SimpleBox colorBox = UITools.WrapInLabeledBox(_color, Strings.KeyString("RoleEditor/Color"), 40f, 175f);
		box.AddChild(colorBox);
		_colorSprite = new Image(GameApp.Rules.Game.GameGui.Crew.RoleSprite);
		_colorSprite.PercentileRect = new Rect(0f, 0f, 40f, 100f);
		_colorSprite.Sprite.VertexColor = Role.Color.Displayed;
		_colorSprite.Sprite.ScaleMode = SpriteScaleMode.None;
		colorBox.AddChild(_colorSprite);
	}

	/// <summary>
	/// Creates the priorities tab and all of its widgets.
	/// </summary>
	private void CreatePrioritiesTab(TabBox tabBox)
	{
		ScrollBox box = tabBox.AddTab(Strings.KeyString("RoleEditor/Priorities"), out ListItem tabButton);
		box.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		box.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		box.DockedChildren.ClipChildren = false;
		ListBox groupButtonsBox = new ListBox(WidgetRules.Instance.TabBox.TabsListBox);
		groupButtonsBox.DockMode = DockMode.Top;
		groupButtonsBox.Children.BorderPadding = new Borders(10f, 10f, 10f, 0f);
		box.DockedChildren.Add(groupButtonsBox);
		List<ID<EditorGroupRules>> groups = new List<ID<EditorGroupRules>>();
		PartRules[] parts = Ship.Rules.Parts;
		foreach (PartRules part in parts)
		{
			if (part.PriorityInfos.Count == 0 || part.EditorGroups == null)
			{
				continue;
			}
			ID<EditorGroupRules>[] editorGroups = part.EditorGroups;
			foreach (ID<EditorGroupRules> editorGroup in editorGroups)
			{
				if (!groups.Contains(editorGroup))
				{
					groups.Add(editorGroup);
				}
			}
		}
		foreach (ID<EditorGroupRules> groupID in groups)
		{
			_CreatePartGroup(groupID);
		}
		if (groups.Count > 0)
		{
			groupButtonsBox.Children[0].IsSelected = true;
		}
		else
		{
			tabButton.SelfActive = false;
		}
		void _AddPart(PartRules partRules, ScrollBox groupBox, ID<EditorGroupRules>? groupID2)
		{
			LayoutBox partBox = new LayoutBox();
			partBox.NineSlice.Flags = NineSliceFlags.None;
			partBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			partBox.AutoSize.MinHeight = 48f;
			partBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			partBox.Children.BorderPadding = new Borders(10f, 0f, 0f, 0f);
			groupBox.AddChild(partBox);
			SimpleBox iconBox = new SimpleBox();
			iconBox.NineSlice.Flags = NineSliceFlags.None;
			iconBox.DockMode = DockMode.Left;
			iconBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			partBox.DockedChildren.Add(iconBox);
			Image icon = new Image(partRules.JobsIcon ?? partRules.EditorIcon);
			icon.Size = new Vector2(50f, 50f);
			icon.Sprite.ScaleMode = SpriteScaleMode.ShrinkFitMaintainAspect;
			iconBox.AddChild(icon);
			Label partName = new Label();
			partName.Height = 28f;
			partName.TextProvider = partRules.JobsNameKey ?? partRules.NameKey;
			partName.TextRenderer.HAlignment = HAlignment.Left;
			partName.TextRenderer.FontStyle = FontStyle.Bold;
			partBox.AddChild(partName);
			foreach (PriorityInfo info in partRules.PriorityInfos)
			{
				partBox.AddChild(new JobPriorityWidget(this, info, groupID2));
			}
			foreach (PartRules childPart in partRules.EditorChildParts)
			{
				if (childPart.PriorityInfos.Count > 0)
				{
					_AddPart(childPart, groupBox, groupID2);
				}
			}
		}
		void _CreatePartGroup(ID<EditorGroupRules> iD)
		{
			EditorGroupRules groupRules = GameApp.Rules.Game.GameGui.Build.EditorGroups[iD];
			ImageListItem groupButton = new ImageListItem(groupRules.Icon, null);
			groupButton.CopySettingsFrom(WidgetRules.Instance.TabButton);
			groupButton.Size = new IntVector2(50, 50);
			groupButton.AutoSize.AutoWidthMode = AutoSizeMode.Disable;
			groupButton.ToolTips.TextProvider = new ReloadableFuncString(() => StringTools.EscapeForXml(groupRules.NameKey.ToString()));
			groupButton.ImageRectController.InnerRectMode = InnerRectMode.Fill;
			groupButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			groupButtonsBox.AddChild(groupButton);
			ScrollBox partsBox = new ScrollBox();
			partsBox.AnchorRect = AnchorPresets.Fill;
			partsBox.NineSlice.Flags = NineSliceFlags.None;
			partsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			partsBox.Children.WidgetPadding = new Vector2(10f, 10f);
			partsBox.Children.BorderPadding = new Borders(10f);
			partsBox.SelfActive = false;
			partsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
			partsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
			partsBox.VerticalScrollBar.SelfActive = true;
			box.AddChild(partsBox);
			groupButton.ComponentToggles[partsBox] = new SelectionStateToggle(groupButton.SelectionController, onWhenSelected: true);
			partsBox.Activated += delegate
			{
				if (partsBox.Children.Count <= 0)
				{
					PartRules[] parts2 = Ship.Rules.Parts;
					foreach (PartRules partRules in parts2)
					{
						if (partRules.PriorityInfos.Count != 0 && partRules.EditorGroups != null && partRules.EditorGroups.Contains(iD))
						{
							_AddPart(partRules, partsBox, iD);
						}
					}
					App.Clock.ResetThisFrameElapsedTime();
				}
			};
		}
	}

	/// <summary>
	/// Called every frame to update the state of this RoleEditWindow.
	/// </summary>
	private void OnUpdateState(object? sender, EventArgs e)
	{
		TitleText = Strings.FormatText("RoleEditor/TitleFmt", Role.Name);
		if (!_name.FocusController.IsFocused)
		{
			_name.Text = Role.Name;
		}
		_color.Color = Role.Color.Displayed;
		_colorSprite.Sprite.VertexColor = Role.Color.Displayed;
		_paste.SelfInputActive = CrewToolbox.CopiedRole != null;
	}

	/// <summary>
	/// Called when the name edit box is defocused.
	/// </summary>
	private void OnNameDefocused(object? sender, EventArgs e)
	{
		if (_name.Text != Role.Name && Ship.Roles.GetRoleByID(Role.ID) == Role)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(Ship))
			{
				rui.SetRoleName(Role, _name.Text);
				Ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				Ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called as the player is changing the role color.
	/// </summary>
	private void OnColorChanged(object? sender, ColorEventArgs e)
	{
		Role.Color = new MPValue<Color>(e.NewColor, Role.Color.Confirmed);
		Ship.Crew.RefreshCrewGraphicsWithRole(Role);
		CrewSource.RefreshSourceColorsWithRole(Ship, Role);
	}

	/// <summary>
	/// Called when the player finishes changing the role's color.
	/// </summary>
	private void OnColorChangeCommitted(object? sender, ColorEventArgs e)
	{
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(Ship);
		rui.SetRoleColor(Role, e.NewColor);
		Ship.RoleHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
		Ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(GameApp.Rules.Game.GameGui.Crew.ChangeRoleColorSound, AudioGroups.Effects);
	}

	/// <summary>
	/// Called when the player clicks to copy the role.
	/// </summary>
	private void OnCopyRoleClicked(object? sender, EventArgs e)
	{
		CrewToolbox.CopiedRole = Role.Clone();
	}

	/// <summary>
	/// Called when the player clicks to paste the copied role's info and priorities into this role.
	/// </summary>
	private void OnPasteRoleClicked(object? sender, EventArgs e)
	{
		if (CrewToolbox.CopiedRole != null)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(Ship))
			{
				rui.CopyBasicInfo(CrewToolbox.CopiedRole, Role);
				rui.CopyPriorities(CrewToolbox.CopiedRole, Role);
				Ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				Ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to paste the copied role's basic info into this role.
	/// </summary>
	private void OnPasteInfoClicked(object? sender, EventArgs e)
	{
		if (CrewToolbox.CopiedRole != null)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(Ship))
			{
				rui.CopyBasicInfo(CrewToolbox.CopiedRole, Role);
				Ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				Ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to paste the copied role's priorities into this role.
	/// </summary>
	private void OnPastePrioritiesClicked(object? sender, EventArgs e)
	{
		if (CrewToolbox.CopiedRole != null)
		{
			using (RoleUpdateInfo rui = RoleUpdateInfo.Alloc(Ship))
			{
				rui.CopyPriorities(CrewToolbox.CopiedRole, Role);
				Ship.RoleHistory.RegisterUpdate(rui);
				Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
				Ship.Metadata.HasUnsavedChanges = true;
			}
		}
	}

	/// <summary>
	/// Called to revert all of this role's priorities to their built-in defaults.
	/// </summary>
	private void OnRevertToDefaultsClicked(object? sender, EventArgs e)
	{
		using RoleUpdateInfo rui = RoleUpdateInfo.Alloc(Ship);
		rui.RevertPrioritiesToDefault(Role);
		Ship.RoleHistory.RegisterUpdate(rui);
		Game.NetManager.EnqueueInput(new MPUpdateRoleInput(rui));
		Ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Called when this window is parented.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		if (s_windowLocations.TryGetValue(Role.ID, out var screenRect))
		{
			ScreenRect = screenRect;
		}
		else
		{
			ScreenRect = Rect.CenteredOn(Parent.RectProvider.ScreenRect.Size / 2f, Size);
		}
		BoundsProvider = Parent.RectProvider;
	}

	/// <summary>
	/// Called when this window is unparented.
	/// </summary>
	private void OnUnparenting(object? sender, ParentEventArgs e)
	{
		s_windowLocations[Role.ID] = ScreenRect;
		BoundsProvider = null;
	}
}

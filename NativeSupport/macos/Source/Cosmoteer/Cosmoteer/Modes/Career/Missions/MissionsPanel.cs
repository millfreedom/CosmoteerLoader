using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Halfling;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// The base class for UI panels that display a list of missions and allow the player to select one to view its info.
/// </summary>
internal class MissionsPanel : LayoutBox, IEnumerable<MissionsPanel.MissionItem>, IEnumerable
{
	/// <summary>
	/// A delegate type that outputs category info for the specified mission.
	/// </summary>
	internal delegate void Categorizer(Mission m, out object key, out ITextProvider? name, out float sort);

	/// <summary>
	/// Represents a single mission that can be selected.
	/// </summary>
	public class MissionItem : SimpleBox, ISelectableWidget
	{
		private readonly ListItem _item;

		private readonly Label _timeDist;

		/// <summary>
		/// Gets the mission that this item represents.
		/// </summary>
		public Mission Mission { get; }

		/// <summary>
		/// Gets the category containing this MissionItem.
		/// </summary>
		public CategoryItem Category { get; }

		/// <summary>
		/// Gets or sets whether this item is selected.
		/// </summary>
		public bool IsSelected
		{
			set
			{
				_item.IsSelected = value;
			}
		}

		/// <summary>
		/// Sets the ISelectionManager object that is used to manage the selection state of the attached Widget.
		/// If null, then the selection state of the Widget will be managed by itself.
		/// </summary>
		ISelectionManager? ISelectableWidget.SelectionManager
		{
			set
			{
				_item.SelectionController.SelectionManager = value;
			}
		}

		/// <summary>
		/// Invoked when this button is double-clicked.
		/// This is a simple shortcut event for ClickController.DoubleClicked.
		/// </summary>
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

		/// <summary>
		/// Creates a new MissionItem for the specified mission.
		/// </summary>
		public MissionItem(Mission mission, CategoryItem category, bool indent, Color? textColor)
		{
			if (mission == null)
			{
				throw new ArgumentNullException("mission");
			}
			if (category == null)
			{
				throw new ArgumentNullException("category");
			}
			Mission = mission;
			Category = category;
			Height = ListItem.Default.Height;
			NineSlice.Flags = NineSliceFlags.None;
			_timeDist = new Label();
			_timeDist.AnchorRect = AnchorPresets.RightStretch;
			_timeDist.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_timeDist.AutoSize.Anchor = new Vector2(1f, 0f);
			_timeDist.TextRenderer.Color = Color.Gray;
			_timeDist.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_timeDist.TextRenderer.FontSize = 12;
			_timeDist.TextRenderer.HAlignment = HAlignment.Right;
			_timeDist.TextRenderer.Clip = true;
			_timeDist.TextRenderer.OversizeMode = OversizeMode.None;
			_timeDist.TextRenderer.Padding = new Borders(5f, 1f, 5f, 0f);
			AddChild(_timeDist);
			_item = new ListItem();
			_item.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_item.TextProvider = mission.NameAndInfo;
			_item.StateNormalNineSlice.Flags = NineSliceFlags.None;
			_item.StateDisabledNineSlice.Flags = NineSliceFlags.None;
			_item.StateNormalTextRenderer.Clip = true;
			_item.StateNormalTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.StateNormalTextRenderer.XmlFormatting = true;
			_item.StateNormalTextRenderer.Color = textColor ?? ListItem.Default.StateNormalTextRenderer.Color;
			_item.StateHighlightedTextRenderer.Clip = true;
			_item.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.StateHighlightedTextRenderer.XmlFormatting = true;
			_item.StateHighlightedTextRenderer.Color = textColor ?? ListItem.Default.StateHighlightedTextRenderer.Color;
			_item.StatePressedTextRenderer.Clip = true;
			_item.StatePressedTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.StatePressedTextRenderer.XmlFormatting = true;
			_item.StatePressedTextRenderer.Color = textColor ?? ListItem.Default.StatePressedTextRenderer.Color;
			_item.StateDisabledTextRenderer.Clip = true;
			_item.StateDisabledTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.StateDisabledTextRenderer.XmlFormatting = true;
			_item.SelectedTextRenderer.Clip = true;
			_item.SelectedTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.SelectedTextRenderer.XmlFormatting = true;
			_item.SelectedTextRenderer.Color = textColor ?? ListItem.Default.SelectedTextRenderer.Color;
			_item.Components.Remove(_item.SelectionController);
			Components.Add(_item.SelectionController);
			AddChild(_item);
			if (mission.Completion == CompletionState.Completed)
			{
				_MarkCompleted(null, null);
			}
			else
			{
				WeakEventHandler.Subscribe<Mission, EventArgs>(mission, "Completed", _MarkCompleted);
			}
			SimpleRectProvider textRectProvider = new SimpleRectProvider(_item.ScreenRect, _item);
			_timeDist.ScreenRectSizeChanged += _ResizeTextRect;
			_timeDist.SelfActivated += _ResizeTextRect;
			_timeDist.SelfDeactivated += _ResizeTextRect;
			_item.ScreenRectChanged += _ResizeTextRect;
			_item.StateNormalTextRenderer.RectProvider = textRectProvider;
			_item.StateHighlightedTextRenderer.RectProvider = textRectProvider;
			_item.StatePressedTextRenderer.RectProvider = textRectProvider;
			_item.StateDisabledTextRenderer.RectProvider = textRectProvider;
			_item.SelectedTextRenderer.RectProvider = textRectProvider;
			if (indent)
			{
				_item.StateNormalTextRenderer.Padding = new Borders(Height, 0f, 0f, 0f);
				_item.StateHighlightedTextRenderer.Padding = new Borders(Height, 0f, 0f, 0f);
				_item.StatePressedTextRenderer.Padding = new Borders(Height, 0f, 0f, 0f);
				_item.StateDisabledTextRenderer.Padding = new Borders(Height, 0f, 0f, 0f);
				_item.SelectedTextRenderer.Padding = new Borders(Height, 0f, 0f, 0f);
			}
			WidgetRules.AddWidgetLocationTweens(this, 0.2f);
			Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
			{
				if (Settings.UIAnimations)
				{
					widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
					widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(-10f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
				}
			})
			{
				InTime = 0.2f,
				OutTime = 0.2f,
				DontAnimateAtFull = true
			});
			RefreshDistance();
			this.BeforeInputWhileActive(delegate
			{
				RefreshDistance();
			});
			void _MarkCompleted(object? sender, EventArgs? eventArgs)
			{
				_item.StateNormalTextRenderer.Color = Color.Gray;
				_item.StateNormalTextRenderer.FontStyle |= FontStyle.Strikeout;
				_item.StateHighlightedTextRenderer.Color = Color.Gray;
				_item.StateHighlightedTextRenderer.FontStyle |= FontStyle.Strikeout;
				_item.StatePressedTextRenderer.Color = Color.Gray;
				_item.StatePressedTextRenderer.FontStyle |= FontStyle.Strikeout;
				_item.StateDisabledTextRenderer.FontStyle |= FontStyle.Strikeout;
				_item.SelectedTextRenderer.Color = Color.Gray;
				_item.SelectedTextRenderer.FontStyle |= FontStyle.Strikeout;
			}
			void _ResizeTextRect(object? sender, EventArgs e)
			{
				Rect r = _item.ScreenRect;
				if (_timeDist.SelfActive)
				{
					r.Right -= _timeDist.ScreenRect.Width;
				}
				textRectProvider.ScreenRect = r;
			}
		}

		/// <summary>
		/// Updates the distance displayed on this item.
		/// </summary>
		private void RefreshDistance()
		{
			string str = null;
			float dist = Mission.GetDistanceToClosestObjective();
			if (!float.IsInfinity(dist))
			{
				str += Strings.FormatText("MissionLog/DistanceFmt", dist / 1000f);
			}
			else
			{
				dist = Mission.GetDistanceToClosestObjectiveMapNode();
				if (!float.IsInfinity(dist))
				{
					str += Strings.FormatText("MissionLog/DistanceLYFmt", dist);
				}
			}
			Time? timeRemaining = Mission.GetTimeRemaining();
			if (timeRemaining.HasValue)
			{
				Time remaining = timeRemaining.GetValueOrDefault();
				if (str != null)
				{
					str += " | ";
				}
				TimeSpan ts = TimeSpan.FromSeconds(remaining);
				if (ts.Milliseconds > 0)
				{
					ts += TimeSpan.FromSeconds(1L);
				}
				int minutes = ts.Minutes;
				int seconds = ts.Seconds;
				str += Strings.FormatText("MissionLog/TimeRemainingFmt", minutes, seconds);
			}
			if (str != null)
			{
				_timeDist.SelfActive = true;
				_timeDist.Text = str;
			}
			else
			{
				_timeDist.SelfActive = false;
			}
		}
	}

	/// <summary>
	/// An expandable mission category.
	/// </summary>
	public class CategoryItem : LayoutBox<LayoutBox<MissionItem, Widget>, Widget>, IEnumerable<MissionItem>, IEnumerable
	{
		private readonly LayoutBox<MissionItem, Widget> _missions;

		private readonly ToggleButton? _toggle;

		/// <summary>
		/// Gets the key value that determines the type of mission shown in this category.
		/// </summary>
		public object Key { get; }

		/// <summary>
		/// Gets or sets the name displayed on this CategoryItem.
		/// </summary>
		public ITextProvider? CategoryName
		{
			get
			{
				return _toggle?.TextProvider;
			}
			set
			{
				if (_toggle != null)
				{
					_toggle.TextProvider = value;
				}
				else if (value != null)
				{
					throw new InvalidOperationException("Cannot set a CategoryItem's name when it was not originally given one.");
				}
			}
		}

		/// <summary>
		/// Gets the value used to determine the order of this category relative to the other categories.
		/// </summary>
		public float SortValue { get; set; }

		/// <summary>
		/// Sets the color to use for this category's text, or null to use the default color.
		/// </summary>
		public Color? TextColor
		{
			get;
			set
			{
				field = value;
				if (_toggle != null)
				{
					_toggle.StateNormalTextRenderer.Color = value ?? ToggleButton.DefaultExpander.StateNormalTextRenderer.Color;
					_toggle.StateHighlightedTextRenderer.Color = value ?? ToggleButton.DefaultExpander.StateHighlightedTextRenderer.Color;
					_toggle.StatePressedTextRenderer.Color = value ?? ToggleButton.DefaultExpander.StatePressedTextRenderer.Color;
				}
			}
		}

		/// <summary>
		/// Gets the number of missions in this category.
		/// </summary>
		public int MissionCount => Enumerable.Count(_missions.Children, (MissionItem w) => w.SelfActive);

		/// <summary>
		/// Creates a new CategoryItem.
		/// </summary>
		public CategoryItem(object key, ITextProvider? name, float sortValue, Color? textColor)
		{
			if (key == null)
			{
				throw new ArgumentNullException("key");
			}
			Key = key;
			SortValue = sortValue;
			NineSlice.Flags = NineSliceFlags.None;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_missions = new LayoutBox<MissionItem, Widget>();
			_missions.NineSlice.Flags = NineSliceFlags.None;
			_missions.AnchorRect = AnchorPresets.TopStretch;
			_missions.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_missions.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			AddChild(_missions);
			if (name != null)
			{
				_toggle = new ToggleButton(ToggleButton.Style.Expander);
				_toggle.TextProvider = name;
				_toggle.DockMode = DockMode.Top;
				_toggle.IsSelected = true;
				_toggle.StateNormalTextRenderer.XmlFormatting = true;
				_toggle.StateHighlightedTextRenderer.XmlFormatting = true;
				_toggle.StatePressedTextRenderer.XmlFormatting = true;
				_toggle.StateDisabledTextRenderer.XmlFormatting = true;
				DockedChildren.Add(_toggle);
				ComponentToggles[_missions] = new SelectionStateToggle(_toggle.SelectionController, onWhenSelected: true);
				_toggle.Deselected += delegate
				{
					foreach (MissionItem current in _missions.Children)
					{
						current.IsSelected = false;
					}
				};
			}
			TextColor = textColor;
			_missions.RenderSettings.TransformAnchor = new Vector2(0f, 0f);
			_missions.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
			{
				if (Settings.UIAnimations)
				{
					widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
					widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(1f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
				}
			})
			{
				InTime = 0.2f,
				OutTime = 0.2f,
				DontAnimateAtFull = true,
				StartAtFull = true
			});
			WidgetRules.AddWidgetLocationTweens(this, 0.2f);
			Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
			{
				if (Settings.UIAnimations)
				{
					widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
					widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(-10f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
				}
			})
			{
				InTime = 0.2f,
				OutTime = 0.2f,
				DontAnimateAtFull = true
			});
		}

		/// <summary>
		/// Adds the specified MissionItem to this category.
		/// </summary>
		public void AddMissionItem(MissionItem item, Comparison<Mission> comparer)
		{
			int index = _missions.Children.Count;
			while (index > 0 && comparer(_missions.Children[index - 1].Mission, item.Mission) > 0)
			{
				index--;
			}
			_missions.Children.Insert(index, item);
		}

		/// <summary>
		/// Removes the specified MissionItem from this category.
		/// </summary>
		public void RemoveMissionItem(MissionItem item)
		{
			_missions.Children.Remove(item);
		}

		/// <summary>
		/// Selects the mission that comes after the specified MissionItem, if any.
		/// </summary>
		public bool SelectNextMission(MissionItem item)
		{
			int i = _missions.Children.IndexOf(item) + 1;
			if (i < _missions.Children.Count)
			{
				_missions.Children[i].IsSelected = true;
				return true;
			}
			return false;
		}

		/// <summary>
		/// Sorts the missions using the specified comparer.
		/// </summary>
		public void SortMissions(Comparison<Mission> comparer)
		{
			_missions.Children.Sort((MissionItem m1, MissionItem m2) => comparer(m1.Mission, m2.Mission));
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the missions in this category.
		/// </summary>
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the missions in this category.
		/// </summary>
		public IEnumerator<MissionItem> GetEnumerator()
		{
			return _missions.Children.GetEnumerator();
		}
	}

	/// <summary>
	/// Displays information about a single mission including its name, description, objectives, and rewards.
	/// </summary>
	private class MissionInfoPanel : ScrollBox
	{
		private readonly Image _factionIcon;

		private readonly Label _name;

		private readonly Label _desc;

		private readonly LayoutBox<Label, Widget> _enemyFactionWarnings;

		private readonly Label _tier;

		private readonly Label _objectivesHeader;

		private readonly LayoutBox<Label, Widget> _objectiveDisplayLines;

		private readonly Label _rewardsHeader;

		private readonly LayoutBox<Label, Widget> _rewardDisplayLines;

		private readonly Label _locationHeader;

		private readonly Label _location;

		private readonly Label _distance;

		/// <summary>
		/// Gets or sets the mission displayed on this panel, or null if no mission should be displayed.
		/// </summary>
		public Mission? Mission
		{
			get;
			set
			{
				if (value != field)
				{
					if (field != null)
					{
						field.ObjectiveDisplayLinesChanged -= OnObjectiveDisplayLinesChanged;
					}
					field = value;
					Refresh();
					if (field != null)
					{
						field.ObjectiveDisplayLinesChanged += OnObjectiveDisplayLinesChanged;
					}
				}
			}
		}

		/// <summary>
		/// Creates a new MissionInfoPanel.
		/// </summary>
		public MissionInfoPanel(Mission? m = null)
		{
			ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
			ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
			Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			Children.BorderPadding = new Borders(10f);
			Children.WidgetPadding = new Vector2(5f);
			LayoutBox nameIconBox = new LayoutBox();
			nameIconBox.NineSlice.Flags = NineSliceFlags.None;
			nameIconBox.Children.ClipChildren = false;
			nameIconBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			nameIconBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AddChild(nameIconBox);
			_factionIcon = new Image();
			_factionIcon.DockMode = DockMode.Left;
			_factionIcon.Width = 56f;
			_factionIcon.Sprite.ScaleMode = SpriteScaleMode.FillMaintainAspect;
			_factionIcon.Sprite.Clipped = false;
			nameIconBox.DockedChildren.Add(_factionIcon);
			_name = new Label();
			_name.SelfActive = false;
			_name.TextRenderer.FontSize = 24;
			_name.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			_name.TextRenderer.HAlignment = HAlignment.Left;
			_name.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_name.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			nameIconBox.AddChild(_name);
			_desc = new Label();
			_desc.SelfActive = false;
			_desc.TextRenderer.HAlignment = HAlignment.Left;
			_desc.TextRenderer.OversizeMode = OversizeMode.Wrap;
			WidgetTextRenderer textRenderer = _desc.TextRenderer;
			textRenderer.Color *= new Color(1f, 1f, 1f, 0.85f);
			_desc.TextRenderer.FontStyle = FontStyle.Italic;
			_desc.TextRenderer.XmlFormatting = true;
			_desc.TextRenderer.Padding = new Borders(0f, 5f, 0f, 0f);
			_desc.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AddChild(_desc);
			_enemyFactionWarnings = new LayoutBox<Label, Widget>();
			_enemyFactionWarnings.SelfActive = false;
			_enemyFactionWarnings.NineSlice.Flags = NineSliceFlags.None;
			_enemyFactionWarnings.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_enemyFactionWarnings.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			_enemyFactionWarnings.Children.WidgetPadding = new Vector2(5f);
			AddChild(_enemyFactionWarnings);
			_tier = new Label();
			_tier.SelfActive = false;
			_tier.TextRenderer.HAlignment = HAlignment.Left;
			_tier.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_tier.TextRenderer.Padding = new Borders(0f, 5f, 0f, 5f);
			_tier.TextRenderer.XmlFormatting = true;
			_tier.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AddChild(_tier);
			_objectivesHeader = new Label();
			_objectivesHeader.SelfActive = false;
			_objectivesHeader.TextProvider = Strings.KeyString("MissionLog/Objectives");
			_objectivesHeader.TextRenderer.HAlignment = HAlignment.Left;
			_objectivesHeader.TextRenderer.FontStyle = FontStyle.Bold;
			_objectivesHeader.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_objectivesHeader.TextRenderer.Padding = new Borders(0f, 5f, 0f, 5f);
			_objectivesHeader.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AddChild(_objectivesHeader);
			_objectiveDisplayLines = new LayoutBox<Label, Widget>();
			_objectiveDisplayLines.SelfActive = false;
			_objectiveDisplayLines.NineSlice.Flags = NineSliceFlags.None;
			_objectiveDisplayLines.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_objectiveDisplayLines.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			_objectiveDisplayLines.Children.WidgetPadding = new Vector2(5f);
			AddChild(_objectiveDisplayLines);
			_rewardsHeader = new Label();
			_rewardsHeader.SelfActive = false;
			_rewardsHeader.TextProvider = Strings.KeyString("MissionLog/Rewards");
			_rewardsHeader.TextRenderer.HAlignment = HAlignment.Left;
			_rewardsHeader.TextRenderer.FontStyle = FontStyle.Bold;
			_rewardsHeader.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_rewardsHeader.TextRenderer.Padding = new Borders(0f, 5f, 0f, 5f);
			_rewardsHeader.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AddChild(_rewardsHeader);
			_rewardDisplayLines = new LayoutBox<Label, Widget>();
			_rewardDisplayLines.SelfActive = false;
			_rewardDisplayLines.NineSlice.Flags = NineSliceFlags.None;
			_rewardDisplayLines.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_rewardDisplayLines.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			_rewardDisplayLines.Children.WidgetPadding = new Vector2(5f);
			AddChild(_rewardDisplayLines);
			_locationHeader = new Label();
			_locationHeader.SelfActive = false;
			_locationHeader.TextProvider = Strings.KeyString("MissionLog/Location");
			_locationHeader.TextRenderer.HAlignment = HAlignment.Left;
			_locationHeader.TextRenderer.FontStyle = FontStyle.Bold;
			_locationHeader.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_locationHeader.TextRenderer.Padding = new Borders(0f, 5f, 0f, 5f);
			_locationHeader.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AddChild(_locationHeader);
			_location = new Label();
			_location.SelfActive = false;
			_location.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_location.TextRenderer.HAlignment = HAlignment.Left;
			_location.TextRenderer.VAlignment = VAlignment.Center;
			_location.TextRenderer.InternalLineAlignment = VAlignment.Center;
			_location.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_location.TextRenderer.Padding = new Borders(6f, 0f, 0f, 0f);
			_location.TextRenderer.XmlFormatting = true;
			_location.UserData = new Action<GameRoot>(OnLocationFocusClicked);
			AddFocusClick(_location);
			AddChild(_location);
			_distance = new Label();
			_distance.SelfActive = false;
			_distance.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_distance.TextRenderer.HAlignment = HAlignment.Left;
			_distance.TextRenderer.VAlignment = VAlignment.Center;
			_distance.TextRenderer.InternalLineAlignment = VAlignment.Center;
			_distance.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_distance.TextRenderer.Padding = new Borders(6f, 0f, 0f, 0f);
			_distance.TextRenderer.XmlFormatting = true;
			_distance.UserData = new Action<GameRoot>(OnDistanceFocusClicked);
			AddFocusClick(_distance);
			AddChild(_distance);
			this.BeforeDrawWhileActive(OnBeforeDraw);
		}

		/// <summary>
		/// Refreshes the displayed mission information.
		/// </summary>
		public void Refresh()
		{
			if (Mission != null)
			{
				Mission.RefreshObjectiveDisplayLines();
				ID<FactionRules>? faction = Mission.Faction;
				if (faction.HasValue)
				{
					ID<FactionRules> faction2 = faction.GetValueOrDefault();
					FactionRules fr = GameApp.Rules.GetFactionRules(faction2);
					_factionIcon.Sprite.CopySpriteFrom(fr.Icon);
					_factionIcon.ToolTips.TextProvider = fr.NameKey;
					_factionIcon.SelfActive = true;
					_name.AutoSize.MinHeight = _factionIcon.Width - 20f;
				}
				else
				{
					_factionIcon.SelfActive = false;
					_name.AutoSize.MinHeight = 0f;
				}
				_name.TextProvider = Mission.Name;
				_name.SelfActive = true;
				_desc.TextProvider = Mission.Description;
				_desc.SelfActive = _desc.TextProvider != null;
				using TempList<ID<FactionRules>> enemyFactions = TempList<ID<FactionRules>>.Alloc();
				Mission.GetEnemyFactions(Mission.Game.Sim, enemyFactions);
				_enemyFactionWarnings.Children.Clear();
				if (enemyFactions.Count > 0)
				{
					_enemyFactionWarnings.SelfActive = true;
					foreach (ID<FactionRules> ef in enemyFactions)
					{
						FactionRules fr2 = GameApp.Rules.GetFactionRules(ef);
						Label lbl = new Label();
						lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
						lbl.TextProvider = Strings.KeyStringFmt("MissionLog/EnemyFactionWarningFmt", fr2.NameKey);
						lbl.TextRenderer.HAlignment = HAlignment.Left;
						lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
						lbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
						lbl.TextRenderer.FontStyle = FontStyle.Italic;
						_enemyFactionWarnings.AddChild(lbl);
					}
				}
				else
				{
					_enemyFactionWarnings.SelfActive = false;
				}
				Range<int>? tierRange = Mission.GetTierRange(Mission.Game.Sim);
				if (tierRange.HasValue)
				{
					Range<int> tierRange2 = tierRange.GetValueOrDefault();
					_tier.SelfActive = true;
					_tier.TextProvider = Strings.KeyStringFmt("MissionLog/TierFmt", tierRange2.ToXmlTierString());
					_tier.SelfActive = true;
				}
				else
				{
					_tier.SelfActive = false;
					_tier.TextProvider = null;
				}
				OnObjectiveDisplayLinesChanged(Mission, EventArgs.Empty);
				_rewardDisplayLines.Children.Clear();
				using TempList<(ITextProvider, ITextProvider)> lines = TempList<(ITextProvider, ITextProvider)>.Alloc();
				Mission.GetRewardDisplayLines(lines);
				foreach (var item in lines)
				{
					ITextProvider text = item.Item1;
					ITextProvider tooltip = item.Item2;
					Label lbl2 = new Label();
					lbl2.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
					lbl2.TextProvider = text;
					lbl2.ToolTips.TextProvider = tooltip;
					lbl2.ToolTipDisplay = Mission.Game.Gui.ToolTipLeft;
					lbl2.TextRenderer.HAlignment = HAlignment.Left;
					lbl2.TextRenderer.VAlignment = VAlignment.Center;
					lbl2.TextRenderer.InternalLineAlignment = VAlignment.Center;
					lbl2.TextRenderer.XmlFormatting = true;
					lbl2.TextRenderer.OversizeMode = OversizeMode.Wrap;
					lbl2.TextRenderer.Padding = new Borders(6f, 0f, 0f, 0f);
					_rewardDisplayLines.AddChild(lbl2);
				}
				_rewardDisplayLines.SelfActive = lines.Count > 0;
				_rewardsHeader.SelfActive = _rewardDisplayLines.SelfActive;
				RefreshLocation();
				return;
			}
			_name.SelfActive = false;
			_name.TextProvider = null;
			_desc.SelfActive = false;
			_desc.TextProvider = null;
			_enemyFactionWarnings.Children.Clear();
			_enemyFactionWarnings.SelfActive = false;
			_tier.SelfActive = false;
			_objectivesHeader.SelfActive = false;
			_objectiveDisplayLines.Children.Clear();
			_objectiveDisplayLines.SelfActive = false;
			_rewardsHeader.SelfActive = false;
			_rewardDisplayLines.Children.Clear();
			_rewardDisplayLines.SelfActive = false;
			_locationHeader.SelfActive = false;
			_location.SelfActive = false;
			_distance.SelfActive = false;
		}

		/// <summary>
		/// Refreshes the displayed location information.
		/// </summary>
		private void RefreshLocation()
		{
			MapNode node = Mission.GetClosestObjectiveMapNode(out var _);
			if (node != null)
			{
				_locationHeader.SelfActive = true;
				_location.SelfActive = true;
				if (node == Mission.Game.CurrentMapNode)
				{
					_location.TextProvider = Strings.KeyStringFmt("MissionLog/StarSystemLocalIconFmt", StringTools.EscapeForXml(node.Name));
				}
				else
				{
					_location.TextProvider = Strings.KeyStringFmt("MissionLog/StarSystemRemoteIconFmt", StringTools.EscapeForXml(node.Name), Mission.Game.Map.Nodes.FindDistanceTo(node, requireJumpable: true));
				}
				float dist = Mission.GetDistanceToClosestObjective();
				if (!float.IsInfinity(dist))
				{
					_distance.SelfActive = true;
					_distance.Text = Strings.FormatText("MissionLog/DistanceIconFmt", dist / 1000f);
				}
				else
				{
					_distance.SelfActive = false;
				}
			}
			else
			{
				_locationHeader.SelfActive = false;
				_location.SelfActive = false;
				_distance.SelfActive = false;
			}
		}

		/// <summary>
		/// Called when a mission's objective display lines have been changed.
		/// </summary>
		private void OnObjectiveDisplayLinesChanged(object? sender, EventArgs e)
		{
			using (TempList<Objective.DisplayLine> lines = TempList<Objective.DisplayLine>.Alloc())
			{
				Mission.GetObjectiveDisplayLines(lines);
				for (int i = 0; i < Mathx.Min(_objectiveDisplayLines.Children.Count, lines.Count); i++)
				{
					_UpdateLine(_objectiveDisplayLines.Children[i], lines[i]);
				}
				for (int j = _objectiveDisplayLines.Children.Count; j < lines.Count; j++)
				{
					Objective.DisplayLine line = lines[j];
					Label lbl = new Label();
					lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
					lbl.TextRenderer.HAlignment = HAlignment.Left;
					lbl.TextRenderer.VAlignment = VAlignment.Center;
					lbl.TextRenderer.InternalLineAlignment = VAlignment.Center;
					lbl.TextRenderer.XmlFormatting = true;
					lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
					lbl.TextRenderer.Padding = new Borders(5f, 0f, 5f, 0f);
					AddFocusClick(lbl);
					_objectiveDisplayLines.AddChild(lbl);
					_UpdateLine(lbl, line);
				}
				for (int i2 = _objectiveDisplayLines.Children.Count - 1; i2 >= lines.Count; i2--)
				{
					_objectiveDisplayLines.Children.RemoveAt(i2);
				}
				_objectiveDisplayLines.SelfActive = _objectiveDisplayLines.Children.Count > 0;
				_objectivesHeader.SelfActive = _objectiveDisplayLines.SelfActive;
			}
			void _UpdateLine(Label label, Objective.DisplayLine displayLine)
			{
				label.TextProvider = displayLine.State switch
				{
					CompletionState.InProgress => (ITextProvider?)Strings.KeyStringFmt("Objectives/InProgressFmt", displayLine.Text), 
					CompletionState.Completed => Strings.KeyStringFmt("Objectives/CompletedFmt", displayLine.Text), 
					CompletionState.Failed => Strings.KeyStringFmt("Objectives/FailedFmt", displayLine.Text), 
					_ => throw new ArgumentOutOfRangeException("State", displayLine.State, null), 
				};
				label.CustomShapeFunc = (Widget widget, Vector2 loc) => widget.ScreenRect.Contains(in loc) && displayLine.State == CompletionState.InProgress && (displayLine.CanFocus?.Invoke(Mission.Game) ?? false);
				label.UserData = displayLine.OnFocused;
			}
		}

		/// <summary>
		/// Adds a focus-click feature to the specified label.
		/// </summary>
		private void AddFocusClick(Label lbl)
		{
			WidgetInputStateController isc = new WidgetInputStateController();
			lbl.Components.Add(isc);
			WidgetNineSlice highlightedNineSlice = new WidgetNineSlice(lbl);
			highlightedNineSlice.CopySettingsFrom(ListItem.Default.StateHighlightedNineSlice);
			lbl.ComponentToggles[highlightedNineSlice] = new InputStateToggle(isc, InputState.Highlighted);
			lbl.Components.Insert(0, highlightedNineSlice);
			WidgetNineSlice pressedNineSlice = new WidgetNineSlice(lbl);
			pressedNineSlice.CopySettingsFrom(ListItem.Default.StatePressedNineSlice);
			lbl.ComponentToggles[pressedNineSlice] = new InputStateToggle(isc, InputState.Pressed);
			lbl.Components.Insert(1, pressedNineSlice);
			lbl.ConfigureAltClick(Inputs.General.UIAnyClick, delegate
			{
				((Action<GameRoot>)lbl.UserData)?.Invoke(Mission.Game);
			}, GameApp.Rules.Simulation.SimGui.FocusModeCursor);
		}

		/// <summary>
		/// Called every frame while this panel is active.
		/// </summary>
		private void OnBeforeDraw(object? sender, EventArgs e)
		{
			if (Mission != null)
			{
				Mission.RefreshObjectiveDisplayLines();
				RefreshLocation();
			}
		}

		/// <summary>
		/// Called when the player focus-clicks the location label.
		/// </summary>
		private async void OnLocationFocusClicked(GameRoot game)
		{
			MapNode node = Mission.GetClosestObjectiveMapNode(out var _);
			if (node != null)
			{
				game.ShowMap = true;
				while (game.MapDisplayFactor < 1f)
				{
					await game.UntilInput();
				}
				App.Audio.Play(GameApp.Rules.CareerMode.Gui.Missions.GoToMissionSound, AudioGroups.Interface);
				game.Map.ViewController.FocusOn(node);
			}
		}

		/// <summary>
		/// Called when the player focus-clicks the distance label.
		/// </summary>
		private void OnDistanceFocusClicked(GameRoot game)
		{
			Objective o = Mission.GetClosestObjective(out var _);
			if (o == null)
			{
				return;
			}
			using TempList<Objective.DisplayLine> displayLines = TempList<Objective.DisplayLine>.Alloc();
			o.GetDisplayLines(displayLines, game, Mission.Completion);
			foreach (Objective.DisplayLine dl in displayLines)
			{
				if (dl.State == CompletionState.InProgress)
				{
					Func<GameRoot, bool>? canFocus = dl.CanFocus;
					if (canFocus != null && canFocus(game))
					{
						dl.OnFocused(game);
						break;
					}
				}
			}
		}
	}

	private static readonly object NONE_KEY = new object();

	private static readonly object UNKNOWN_KEY = new object();

	private static readonly object FACTION_NONE_KEY = new object();

	private readonly GameRoot _game;

	private readonly MissionList _missions;

	private readonly bool _indentNoneCategory;

	private readonly DropList _categoryMode;

	private readonly DropList _sortMode;

	private readonly ToggleButton? _localOnly;

	private readonly WindowBox<CategoryItem> _missionListBox;

	private readonly SelectionManager _missionsSelectionManager;

	private readonly Dictionary<Mission, MissionItem> _missionItems = new Dictionary<Mission, MissionItem>();

	private readonly Label _noMissionsLbl;

	private readonly MissionInfoPanel _missionInfo;

	private readonly Dictionary<MissionList, (object Key, ITextProvider? Name, float Sort, Color? Color)> _customMissionLists = new Dictionary<MissionList, (object, ITextProvider, float, Color?)>();

	private Categorizer _categorizer;

	private Comparison<Mission> _comparer;

	private int _playerFame;

	/// <summary>
	/// Invoked when a mission is selected.
	/// </summary>
	public EventHandler<Mission>? MissionSelected;

	/// <summary>
	/// Invoked when a mission is deselected.
	/// </summary>
	public EventHandler<Mission>? MissionDeselected;

	/// <summary>
	/// Invoked when a mission item has been created.
	/// </summary>
	public EventHandler<MissionItem>? MissionItemCreated;

	/// <summary>
	/// Gets the currently-selected MissionItem widget, or null if no mission is currently selected.
	/// </summary>
	public MissionItem? SelectedMissionItem => (MissionItem)_missionsSelectionManager.FirstOrDefault();

	/// <summary>
	/// Gets the currently-selected mission, or null if no mission is currently selected.
	/// </summary>
	public Mission? SelectedMission => SelectedMissionItem?.Mission;

	/// <summary>
	/// Creates a new MissionsPanel that displays the specified list of missions.
	/// </summary>
	public MissionsPanel(GameRoot game, MissionList missions, ITextProvider noMissionsText, bool indentNoneCategory, bool localOnlyToggle)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (missions == null)
		{
			throw new ArgumentNullException("missions");
		}
		if (noMissionsText == null)
		{
			throw new ArgumentNullException("noMissionsText");
		}
		_game = game;
		_indentNoneCategory = indentNoneCategory;
		_playerFame = ((CareerGameModeManager)game.Mode).PlayerFame;
		NineSlice.Flags = NineSliceFlags.None;
		SimpleBox topBar = new SimpleBox();
		topBar.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		topBar.Height = 38f;
		topBar.DockMode = DockMode.Top;
		topBar.Children.BorderPadding = new Borders(5f);
		DockedChildren.Add(topBar);
		_categoryMode = new DropList();
		_categoryMode.PercentileRect = new Rect(0f, 0f, 33f, 100f);
		_categoryMode.Right = -5f;
		_categoryMode.ToolTips.TextProvider = Strings.KeyString("MissionLog/CategorizeTip");
		_categoryMode.StateNormalTextRenderer.XmlFormatting = true;
		_categoryMode.StateHighlightedTextRenderer.XmlFormatting = true;
		_categoryMode.StatePressedTextRenderer.XmlFormatting = true;
		_categoryMode.StateDisabledTextRenderer.XmlFormatting = true;
		topBar.AddChild(_categoryMode);
		AddCategorizer(Strings.KeyString("MissionLog/CategorizeByMissionType"), CategorizeByMissionType);
		AddCategorizer(Strings.KeyString("MissionLog/CategorizeByFaction"), CategorizeByFaction);
		AddCategorizer(Strings.KeyString("MissionLog/CategorizeByLocation"), CategorizeByLocation);
		AddCategorizer(Strings.KeyString("MissionLog/CategorizeByNone"), CategorizeByNone);
		_categoryMode.ListBox.Children[0].IsSelected = true;
		_sortMode = new DropList();
		_sortMode.PercentileRect = new Rect(33f, 0f, 33f, 100f);
		_sortMode.Right = -5f;
		_sortMode.ToolTips.TextProvider = Strings.KeyString("MissionLog/SortTip");
		_sortMode.StateNormalTextRenderer.XmlFormatting = true;
		_sortMode.StateHighlightedTextRenderer.XmlFormatting = true;
		_sortMode.StatePressedTextRenderer.XmlFormatting = true;
		_sortMode.StateDisabledTextRenderer.XmlFormatting = true;
		topBar.AddChild(_sortMode);
		AddSort(Strings.KeyString("MissionLog/SortByNewest"), SortByNewest);
		AddSort(Strings.KeyString("MissionLog/SortByOldest"), SortByOldest);
		AddSort(Strings.KeyString("MissionLog/SortByTier"), SortByTier);
		AddSort(Strings.KeyString("MissionLog/SortByFaction"), SortByFaction);
		AddSort(Strings.KeyString("MissionLog/SortByDistance"), SortByClosest);
		AddSort(Strings.KeyString("MissionLog/SortByTimeRemaining"), SortByTimeRemaining);
		AddSort(Strings.KeyString("MissionLog/SortByMissionType"), SortByMissionType);
		AddSort(Strings.KeyString("MissionLog/SortByRewardMoney"), SortByRewardMoney);
		AddSort(Strings.KeyString("MissionLog/SortByRewardFame"), SortByRewardFame);
		AddSort(Strings.KeyString("MissionLog/SortByRewardReputation"), SortByRewardReputation);
		AddSort(Strings.KeyString("MissionLog/SortByName"), SortByName);
		_sortMode.ListBox.Children[0].IsSelected = true;
		if (localOnlyToggle)
		{
			_localOnly = new ToggleButton(ToggleButton.Style.Check);
			_localOnly.PercentileRect = new Rect(66f, 0f, 34f, 100f);
			_localOnly.TextProvider = Strings.KeyString("MissionLog/LocalOnly");
			_localOnly.ToolTips.TextProvider = Strings.KeyString("MissionLog/LocalOnlyTip");
			_localOnly.SelectionChanged += delegate
			{
				RecategorizeMissions();
			};
			topBar.AddChild(_localOnly);
		}
		_missions = missions;
		_missionListBox = new WindowBox<CategoryItem>();
		_missionListBox.CopySettingsFrom(WidgetRules.Instance.ListBox);
		_missionListBox.DockMode = DockMode.Left;
		_missionListBox.Width = 328f;
		_missionListBox.ResizeController.InnerRectProvider = new PaddedRectProvider(_missionListBox.ResizeController.InnerRectProvider, new Borders(0f, 0f, 5f, 0f));
		_missionListBox.ResizeController.MinSize = new Vector2(200f, 0f);
		_missionListBox.ResizeController.MaxSize = new Vector2(500f, float.MaxValue);
		_missionListBox.NineSlice.Flags = NineSliceFlags.Right | NineSliceFlags.Center;
		_missionListBox.TitleBox.SelfActive = false;
		_missionListBox.RaiseController.SelfActive = false;
		DockedChildren.Add(_missionListBox);
		_missionsSelectionManager = new SelectionManager();
		_missionsSelectionManager.MinSelected = 0;
		_missionsSelectionManager.WidgetSelected += OnMissionSelected;
		_missionsSelectionManager.WidgetDeselected += OnMissionDeselected;
		_noMissionsLbl = new Label();
		_noMissionsLbl.AnchorRect = AnchorPresets.Fill;
		_noMissionsLbl.TextProvider = noMissionsText;
		_missionListBox.Components.Add(new WidgetSingleChild<Label>(_missionListBox.Children.RectProvider, _noMissionsLbl));
		_missionInfo = new MissionInfoPanel();
		_missionInfo.AnchorRect = AnchorPresets.Fill;
		_missionInfo.NineSlice.Flags = NineSliceFlags.None;
		Children.Add(_missionInfo);
		WeakEventHandler.Subscribe<MissionList, Mission>(missions, "MissionAdded", OnMissionAdded);
		WeakEventHandler.Subscribe<MissionList, Mission>(missions, "MissionRemoved", OnMissionRemoved);
		foreach (Mission m in missions)
		{
			OnMissionAdded(missions, m);
		}
		WeakEventHandler.Subscribe<GameRoot, EventArgs>(game, "SwitchedSimulation", OnSwitchedSimulation);
		Activated += OnActivated;
		this.BeforeDrawWhileActive(OnBeforeDraw);
	}

	/// <summary>
	/// Adds a custom mission list that will always be displayed within the list of missions.
	/// </summary>
	public void AddCustomMissions(MissionList missions, object? key = null, ITextProvider? categoryName = null, float sort = float.MinValue, Color? color = null)
	{
		if (missions == null)
		{
			throw new ArgumentNullException("missions");
		}
		_customMissionLists.Add(missions, (key ?? missions, categoryName, sort, color));
		WeakEventHandler.Subscribe<MissionList, Mission>(missions, "MissionAdded", OnMissionAdded);
		WeakEventHandler.Subscribe<MissionList, Mission>(missions, "MissionRemoved", OnMissionRemoved);
		foreach (Mission m in missions)
		{
			OnMissionAdded(missions, m);
		}
	}

	/// <summary>
	/// Adds a custom mission categorizer that can be selected by the player.
	/// </summary>
	public void AddCustomCategorizer(ITextProvider name, Categorizer categorizer)
	{
		AddCategorizer(name, categorizer, _categoryMode.ListBox.Children.Count - 1);
	}

	/// <summary>
	/// Adds a custom mission sort that can be selected by the player.
	/// </summary>
	public void AddCustomSort(ITextProvider name, Comparison<Mission> comparer)
	{
		AddSort(name, comparer);
	}

	/// <summary>
	/// Should be called when the categorization and sorting of missions should be updated.
	/// </summary>
	public void RefreshOrganization()
	{
		RecategorizeMissions();
		ResortMissions();
		_missionInfo.Refresh();
	}

	/// <summary>
	/// Selects the mission that comes after the specified MissionItem, if any.
	/// </summary>
	public void SelectNextMission(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		MissionItem item = _missionItems[m];
		if (!item.Category.SelectNextMission(item))
		{
			int i = _missionListBox.Children.IndexOf(item.Category) + 1;
			if (i < _missionListBox.Children.Count)
			{
				_missionListBox.Children[i].SelectNextMission(item);
			}
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the MissionItem widgets in this panel.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the MissionItem widgets in this panel.
	/// </summary>
	public IEnumerator<MissionItem> GetEnumerator()
	{
		foreach (CategoryItem cat in _missionListBox.Children)
		{
			foreach (MissionItem item in cat)
			{
				yield return item;
			}
		}
	}

	/// <summary>
	/// Called when this widget is activated.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		RefreshOrganization();
		_playerFame = ((CareerGameModeManager)_game.Mode).PlayerFame;
	}

	/// <summary>
	/// Called every frame before the missions panel is rendered.
	/// </summary>
	private void OnBeforeDraw(object? sender, EventArgs e)
	{
		int curFame = ((CareerGameModeManager)_game.Mode).PlayerFame;
		if (curFame != _playerFame)
		{
			RefreshOrganization();
			_playerFame = curFame;
		}
	}

	/// <summary>
	/// Adds a new categorizer that can be selected by the player.
	/// </summary>
	private void AddCategorizer(ITextProvider name, Categorizer categorizer, int? index = null)
	{
		ListItem li = new ListItem();
		li.TextProvider = name;
		li.StateNormalTextRenderer.XmlFormatting = true;
		li.StateHighlightedTextRenderer.XmlFormatting = true;
		li.StatePressedTextRenderer.XmlFormatting = true;
		li.StateDisabledTextRenderer.XmlFormatting = true;
		li.SelectedTextRenderer.XmlFormatting = true;
		li.Selected += delegate
		{
			_categorizer = categorizer;
			if (_missions != null)
			{
				RecategorizeMissions();
			}
		};
		if (index.HasValue)
		{
			int i = index.GetValueOrDefault();
			_categoryMode.ListBox.Children.Insert(i, li);
		}
		else
		{
			_categoryMode.AddChild(li);
		}
	}

	/// <summary>
	/// Adds a new sort that can be selected by the player.
	/// </summary>
	private void AddSort(ITextProvider name, Comparison<Mission> comparer)
	{
		ListItem li = new ListItem();
		li.TextProvider = name;
		li.StateNormalTextRenderer.XmlFormatting = true;
		li.StateHighlightedTextRenderer.XmlFormatting = true;
		li.StatePressedTextRenderer.XmlFormatting = true;
		li.StateDisabledTextRenderer.XmlFormatting = true;
		li.SelectedTextRenderer.XmlFormatting = true;
		li.Selected += delegate
		{
			_comparer = comparer;
			if (_missions != null)
			{
				ResortMissions();
			}
		};
		_sortMode.AddChild(li);
	}

	/// <summary>
	/// Called when a mission is added to the player's list of active missions.
	/// </summary>
	private void OnMissionAdded(object? sender, Mission m)
	{
		ToggleButton localOnly = _localOnly;
		if ((localOnly == null || !localOnly.IsSelected || m.IsLocal) && CanAcceptMission(m))
		{
			MissionList list = (MissionList)sender;
			CategoryItem category = ((_customMissionLists.TryGetValue(list, out (object, ITextProvider, float, Color?) catInfo) && catInfo.Item2 != null) ? GetCategoryItem(catInfo.Item1, catInfo.Item2, catInfo.Item3, catInfo.Item4) : GetCategoryItem(m));
			MissionItem item = new MissionItem(m, category, category.Key != NONE_KEY || _indentNoneCategory, category.TextColor);
			((ISelectableWidget)item).SelectionManager = _missionsSelectionManager;
			category.AddMissionItem(item, _comparer);
			_missionItems.Add(m, item);
			MissionItemCreated?.Invoke(this, item);
			_noMissionsLbl.SelfActive = false;
		}
	}

	private bool CanAcceptMission(Mission m)
	{
		CareerGameModeManager mode = (CareerGameModeManager)_game.Mode;
		if (!mode.Missions.Contains(m))
		{
			return m.CanAccept(_game.Sim);
		}
		return true;
	}

	/// <summary>
	/// Called when a mission is removed from the player's list of active missions.
	/// </summary>
	private void OnMissionRemoved(object? sender, Mission m)
	{
		if (!_missionItems.TryGetValue(m, out MissionItem item))
		{
			return;
		}
		_missionsSelectionManager.DeselectWidget(item);
		((ISelectableWidget)item).SelectionManager = null;
		if (item.IsActive && item.Category.MissionCount > 1)
		{
			item.RenderingDeactivated += delegate
			{
				_RemoveItemFromCategory();
			};
			item.SelfActive = false;
		}
		else
		{
			_RemoveItemFromCategory();
		}
		_missionItems.Remove(m);
		if (_missionInfo.Mission == m)
		{
			_missionInfo.Mission = null;
		}
		_noMissionsLbl.SelfActive = _missionItems.Count == 0;
		void _RemoveItemFromCategory()
		{
			item.Category.RemoveMissionItem(item);
			if (item.Category.MissionCount == 0)
			{
				if (item.Category.IsActive)
				{
					item.Category.RenderingDeactivated += delegate
					{
						_missionListBox.Children.Remove(item.Category);
					};
					item.Category.SelfActive = false;
				}
				else
				{
					_missionListBox.Children.Remove(item.Category);
				}
			}
		}
	}

	/// <summary>
	/// Called when a mission has been selected.
	/// </summary>
	private void OnMissionSelected(object? sender, WidgetEventArgs e)
	{
		Mission m = ((MissionItem)e.Widget).Mission;
		_missionInfo.Mission = m;
		MissionSelected?.Invoke(this, m);
	}

	/// <summary>
	/// Called when a mission has been deselected.
	/// </summary>
	private void OnMissionDeselected(object? sender, WidgetEventArgs e)
	{
		Mission m = ((MissionItem)e.Widget).Mission;
		_missionInfo.Mission = null;
		MissionDeselected?.Invoke(this, m);
	}

	/// <summary>
	/// Called when the current simulation instance has been switched.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs e)
	{
		RefreshOrganization();
	}

	/// <summary>
	/// Returns the mission CategoryItem to use for the specified mission.
	/// </summary>
	private CategoryItem GetCategoryItem(object key, ITextProvider? name, float sort, Color? color)
	{
		foreach (CategoryItem existing in _missionListBox.Children)
		{
			if (existing.SelfActive && existing.Key == key)
			{
				existing.CategoryName = name;
				existing.SortValue = sort;
				existing.TextColor = color;
				return existing;
			}
		}
		CategoryItem item = new CategoryItem(key, name, sort, color);
		_missionListBox.Children.Insert(_GetInsertIndex(), item);
		return item;
		int _GetInsertIndex()
		{
			for (int i = 0; i < _missionListBox.Children.Count; i++)
			{
				if (sort < _missionListBox.Children[i].SortValue)
				{
					return i;
				}
			}
			return _missionListBox.Children.Count;
		}
	}

	/// <summary>
	/// Returns the mission CategoryItem to use for the specified mission.
	/// </summary>
	private CategoryItem GetCategoryItem(Mission m)
	{
		_categorizer(m, out var key, out var name, out var sort);
		return GetCategoryItem(key, name, sort, null);
	}

	/// <summary>
	/// Recategorizes all missions as necessary.
	/// </summary>
	private void RecategorizeMissions()
	{
		Mission selected = ((_missionsSelectionManager.SelectedCount > 0) ? ((MissionItem)_missionsSelectionManager[0]).Mission : null);
		foreach (Mission m in _missions)
		{
			_Recategorize(m, _missions);
		}
		foreach (MissionList list in _customMissionLists.Keys)
		{
			foreach (Mission m2 in list)
			{
				_Recategorize(m2, list);
			}
		}
		_missionListBox.Children.Sort((CategoryItem c1, CategoryItem c2) => c1.SortValue.CompareTo(c2.SortValue));
		if (selected != null && _missionItems.TryGetValue(selected, out MissionItem selectedItem))
		{
			selectedItem.IsSelected = true;
		}
		void _Recategorize(Mission mission, MissionList missionList)
		{
			if (_missionItems.TryGetValue(mission, out MissionItem item))
			{
				ToggleButton localOnly = _localOnly;
				if ((localOnly != null && localOnly.IsSelected && !mission.IsLocal) || !CanAcceptMission(mission))
				{
					OnMissionRemoved(missionList, mission);
				}
				else
				{
					object newKey;
					ITextProvider name;
					float sort;
					if (_customMissionLists.TryGetValue(missionList, out (object, ITextProvider, float, Color?) catInfo) && catInfo.Item2 != null)
					{
						(newKey, name, sort, _) = catInfo;
					}
					else
					{
						_categorizer(mission, out newKey, out name, out sort);
					}
					if (newKey != item.Category.Key)
					{
						OnMissionRemoved(missionList, mission);
						OnMissionAdded(missionList, mission);
					}
					else
					{
						item.Category.CategoryName = name;
						item.Category.SortValue = sort;
					}
				}
			}
			else
			{
				ToggleButton localOnly = _localOnly;
				if (localOnly == null || !localOnly.IsSelected || mission.IsLocal)
				{
					OnMissionAdded(missionList, mission);
				}
			}
		}
	}

	/// <summary>
	/// Resorts all missions as necessary.
	/// </summary>
	private void ResortMissions()
	{
		foreach (CategoryItem cat in _missionListBox.Children)
		{
			cat.SortMissions(_comparer);
		}
	}

	/// <summary>
	/// Categorizes missions by their category type.
	/// </summary>
	private static void CategorizeByMissionType(Mission m, out object key, out ITextProvider name, out float sort)
	{
		MissionCategory cat = (MissionCategory)(key = m.Metatype.Category);
		name = cat.NameKey;
		sort = cat.Sort;
	}

	/// <summary>
	/// Categorizes missions by their faction.
	/// </summary>
	private static void CategorizeByFaction(Mission m, out object key, out ITextProvider name, out float sort)
	{
		ID<FactionRules>? faction = m.Faction;
		if (faction.HasValue)
		{
			ID<FactionRules> faction2 = faction.GetValueOrDefault();
			FactionRules fr = (FactionRules)(key = GameApp.Rules.GetFactionRules(faction2));
			name = fr.NameKey;
			sort = GameApp.Rules.Factions.IndexOf(fr, null);
		}
		else
		{
			key = FACTION_NONE_KEY;
			name = Strings.KeyString("Factions/None");
			sort = 2.1474836E+09f;
		}
	}

	/// <summary>
	/// Categorizes missions by their star system.
	/// </summary>
	private static void CategorizeByLocation(Mission m, out object key, out ITextProvider name, out float sort)
	{
		MapNode node = m.GetClosestObjectiveMapNode(out sort);
		if (node != null)
		{
			key = node;
			if (node == m.Game.CurrentMapNode)
			{
				name = Strings.KeyStringFmt("MissionLog/StarSystemLocalFmt", StringTools.EscapeForXml(node.Name));
			}
			else
			{
				name = Strings.KeyStringFmt("MissionLog/StarSystemRemoteFmt", StringTools.EscapeForXml(node.Name), m.Game.Map.Nodes.FindDistanceTo(node, requireJumpable: true));
			}
		}
		else
		{
			key = UNKNOWN_KEY;
			name = Strings.KeyString("MissionLog/StarSystemNone");
			sort = float.PositiveInfinity;
		}
	}

	/// <summary>
	/// Categorizes missions into a single "all missions" category.
	/// </summary>
	private static void CategorizeByNone(Mission m, out object key, out ITextProvider? name, out float sort)
	{
		key = NONE_KEY;
		name = null;
		sort = 0f;
	}

	/// <summary>
	/// Sorts missions alphabetically by their names.
	/// </summary>
	private static int SortByName(Mission m1, Mission m2)
	{
		return string.Compare(m1.Name.ToString(), m2.Name.ToString(), StringComparison.CurrentCulture);
	}

	/// <summary>
	/// Sorts missions by newest-first.
	/// </summary>
	private static int SortByNewest(Mission m1, Mission m2)
	{
		int ret = m2.CreationTick.CompareTo(m1.CreationTick);
		if (ret != 0)
		{
			return ret;
		}
		return SortByTier(m1, m2);
	}

	/// <summary>
	/// Sorts missions by oldest-first.
	/// </summary>
	private static int SortByOldest(Mission m1, Mission m2)
	{
		int ret = m1.CreationTick.CompareTo(m2.CreationTick);
		if (ret != 0)
		{
			return ret;
		}
		return SortByTier(m2, m1);
	}

	/// <summary>
	/// Sorts mission by lowest-tier first.
	/// </summary>
	private static int SortByTier(Mission m1, Mission m2)
	{
		Range<int>? tierRange = m1.GetTierRange(m1.Game.Sim);
		if (tierRange.HasValue)
		{
			Range<int> t1 = tierRange.GetValueOrDefault();
			tierRange = m2.GetTierRange(m2.Game.Sim);
			if (tierRange.HasValue)
			{
				Range<int> t2 = tierRange.GetValueOrDefault();
				int ret = t1.Max.CompareTo(t2.Max);
				if (ret != 0)
				{
					return ret;
				}
				ret = t1.Min.CompareTo(t2.Min);
				if (ret != 0)
				{
					return ret;
				}
				return SortByClosest(m1, m2);
			}
			return -1;
		}
		if (m2.GetTierRange(m2.Game.Sim).HasValue)
		{
			return 1;
		}
		return 0;
	}

	/// <summary>
	/// Sorts mission by their faction.
	/// </summary>
	private static int SortByFaction(Mission m1, Mission m2)
	{
		return _GetFactionSort(m1).CompareTo(_GetFactionSort(m2));
		static int _GetFactionSort(Mission mission)
		{
			ID<FactionRules>? faction = mission.Faction;
			if (faction.HasValue)
			{
				ID<FactionRules> faction2 = faction.GetValueOrDefault();
				return GameApp.Rules.Factions.FindIndex((FactionRules fr) => fr.ID == faction2);
			}
			return int.MaxValue;
		}
	}

	/// <summary>
	/// Sorts missions by closest-first.
	/// </summary>
	private static int SortByClosest(Mission m1, Mission m2)
	{
		float m1LY = m1.GetDistanceToClosestObjectiveMapNode();
		float m2LY = m2.GetDistanceToClosestObjectiveMapNode();
		int ret = m1LY.CompareTo(m2LY);
		if (ret != 0)
		{
			return ret;
		}
		float m1Dist = m1.GetDistanceToClosestObjective();
		float m2Dist = m2.GetDistanceToClosestObjective();
		return m1Dist.CompareTo(m2Dist);
	}

	/// <summary>
	/// Sorts missions by the amount of time they have remaining.
	/// </summary>
	private static int SortByTimeRemaining(Mission m1, Mission m2)
	{
		Time m1Time = m1.GetTimeRemaining() ?? Time.MaxValue;
		Time m2Time = m2.GetTimeRemaining() ?? Time.MaxValue;
		return m1Time.CompareTo(m2Time);
	}

	/// <summary>
	/// Sorts missions by their category type.
	/// </summary>
	private static int SortByMissionType(Mission m1, Mission m2)
	{
		return m1.Metatype.Category.Sort.CompareTo(m2.Metatype.Category.Sort);
	}

	/// <summary>
	/// Sorts missions by their reward money.
	/// </summary>
	private static int SortByRewardMoney(Mission m1, Mission m2)
	{
		int m1Money = m1.GetRewardSortValue(Reward.SortValueType.Money);
		return m2.GetRewardSortValue(Reward.SortValueType.Money).CompareTo(m1Money);
	}

	/// <summary>
	/// Sorts missions by their reward fame.
	/// </summary>
	private static int SortByRewardFame(Mission m1, Mission m2)
	{
		int m1Fame = m1.GetRewardSortValue(Reward.SortValueType.Fame);
		return m2.GetRewardSortValue(Reward.SortValueType.Fame).CompareTo(m1Fame);
	}

	/// <summary>
	/// Sorts missions by their reward reputation.
	/// </summary>
	private static int SortByRewardReputation(Mission m1, Mission m2)
	{
		int m1Rep = m1.GetRewardSortValue(Reward.SortValueType.Reputation);
		return m2.GetRewardSortValue(Reward.SortValueType.Reputation).CompareTo(m1Rep);
	}
}

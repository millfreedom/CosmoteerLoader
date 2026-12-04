using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Pooling;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Displays the list of missions on the HUD that the player is currently watching.
/// </summary>
internal class MissionsHud : LayoutBox
{
	/// <summary>
	/// Displays a single mission on the HUD.
	/// </summary>
	private class MissionWidget : LayoutBox
	{
		private readonly GameRoot _game;

		private readonly Mission _mission;

		private readonly Image _trackedIcon;

		private readonly Label _distance;

		private readonly List<Label> _displayLines = new List<Label>();

		/// <summary>
		/// Sets the distance to display on this widget.
		/// </summary>
		public (float Dist1, float Dist2) Distance
		{
			set
			{
				if (!float.IsInfinity(value.Dist1))
				{
					_distance.Text = "  (" + Strings.FormatText("MissionLog/DistanceFmt", value.Dist1 / 1000f) + ")";
				}
				else if (!float.IsInfinity(value.Dist2))
				{
					_distance.Text = "  (" + Strings.FormatText("MissionLog/DistanceLYFmt", value.Dist2 / 1000f) + ")";
				}
				else
				{
					_distance.Text = "";
				}
			}
		}

		/// <summary>
		/// Creates a MissionWidget for the specified mission.
		/// </summary>
		public MissionWidget(GameRoot game, Mission mission)
		{
			if (game == null)
			{
				throw new ArgumentNullException("game");
			}
			if (mission == null)
			{
				throw new ArgumentNullException("mission");
			}
			_game = game;
			_mission = mission;
			NineSlice.Flags = NineSliceFlags.None;
			AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftVertical;
			InputBlockMode = InputBlockMode.Auto;
			LayoutBox nameBox = new LayoutBox();
			nameBox.NineSlice.Flags = NineSliceFlags.None;
			nameBox.Height = 24f;
			nameBox.ToolTips.TextProvider = mission.Description;
			nameBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			nameBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
			nameBox.ConfigureAltClick(Inputs.General.UIAltClick, OnNameRightClicked, WidgetRules.Instance.RightClickCursor);
			AddChild(nameBox);
			_trackedIcon = new Image(GameApp.Rules.CareerMode.Gui.Missions.TrackedIcon);
			_trackedIcon.Width = nameBox.Height;
			_trackedIcon.SelfActive = mission.IsTracked;
			nameBox.AddChild(_trackedIcon);
			Label name = new Label();
			name.TextProvider = mission.NameAndInfo;
			name.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			name.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			name.TextRenderer.FontStyle = FontStyle.Bold;
			name.TextRenderer.HAlignment = HAlignment.Left;
			name.TextRenderer.VAlignment = VAlignment.Center;
			name.TextRenderer.XmlFormatting = true;
			nameBox.AddChild(name);
			_distance = new Label();
			_distance.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_distance.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_distance.TextRenderer.FontSize = 14;
			_distance.TextRenderer.HAlignment = HAlignment.Left;
			_distance.TextRenderer.VAlignment = VAlignment.Center;
			_distance.TextRenderer.Color = Color.Gray;
			nameBox.AddChild(_distance);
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
			Activated += OnWidgetActivated;
			Deactivated += OnWidgetDeactivated;
		}

		/// <summary>
		/// Called when the player right-clicks on the mission name.
		/// </summary>
		private void OnNameRightClicked(object? sender, EventArgs e)
		{
			ContextMenu menu = new ContextMenu();
			if (_mission.IsTracked)
			{
				MenuItem untrackBtn = menu.AddItem(Strings.KeyString("MissionLog/Untrack"), null, delegate
				{
					((CareerGameModeManager)_game.Mode).Missions.UntrackMission(_mission);
				});
				untrackBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/UntrackTip");
			}
			else
			{
				MenuItem trackBtn = menu.AddItem(Strings.KeyString("MissionLog/Track"), null, delegate
				{
					((CareerGameModeManager)_game.Mode).Missions.TrackMission(_mission);
				});
				trackBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/TrackTip");
			}
			MenuItem abandonBtn = menu.AddItem(Strings.KeyString("MissionLog/Abandon"), null, async delegate
			{
				bool flag = Inputs.General.SuppressConfirmation;
				bool flag2 = flag;
				if (!flag2)
				{
					flag2 = await TwoButtonDialog.Show(Strings.GetText("MissionLog/ConfirmAbandon")) == TwoButtonDialog.DialogResponse.Option1;
				}
				if (flag2)
				{
					_game.NetManager.EnqueueInput(new MissionLogTab.MPAbandonMissionInput(_mission));
				}
			});
			abandonBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/AbandonTip");
			menu.ShowNearCursor(Root);
		}

		/// <summary>
		/// Called when this widget is activated.
		/// </summary>
		private void OnWidgetActivated(object? sender, EventArgs e)
		{
			_mission.ObjectiveDisplayLinesChanged += OnObjectiveDisplayLinesChanged;
			OnObjectiveDisplayLinesChanged(null, null);
			_mission.Tracked += OnMissionTracked;
			_mission.Untracked += OnMissionUntracked;
			if (_mission.IsTracked)
			{
				OnMissionTracked(null, EventArgs.Empty);
			}
			else
			{
				OnMissionUntracked(null, EventArgs.Empty);
			}
		}

		/// <summary>
		/// Called when this widget is deactivated.
		/// </summary>
		private void OnWidgetDeactivated(object? sender, EventArgs e)
		{
			_mission.ObjectiveDisplayLinesChanged -= OnObjectiveDisplayLinesChanged;
		}

		/// <summary>
		/// Called when the mission has become tracked.
		/// </summary>
		private void OnMissionTracked(object? sender, EventArgs e)
		{
			_trackedIcon.SelfActive = true;
		}

		/// <summary>
		/// Called when the mission has become untracked.
		/// </summary>
		private void OnMissionUntracked(object? sender, EventArgs e)
		{
			if (IsActive)
			{
				_trackedIcon.SelfActive = false;
			}
		}

		/// <summary>
		/// Called when the mission's display lines have changed.
		/// </summary>
		private void OnObjectiveDisplayLinesChanged(object? sender, EventArgs? e)
		{
			using (TempList<Objective.DisplayLine> lines = TempList<Objective.DisplayLine>.Alloc())
			{
				_mission.GetObjectiveDisplayLines(lines);
				for (int i = 0; i < Mathx.Min(_displayLines.Count, lines.Count); i++)
				{
					_UpdateLine(_displayLines[i], lines[i]);
				}
				for (int j = _displayLines.Count; j < lines.Count; j++)
				{
					Objective.DisplayLine line = lines[j];
					Label lbl = new Label();
					lbl.Height = 24f;
					lbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
					lbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
					lbl.TextRenderer.FontSize = 14;
					lbl.TextRenderer.HAlignment = HAlignment.Left;
					lbl.TextRenderer.VAlignment = VAlignment.Center;
					lbl.TextRenderer.InternalLineAlignment = VAlignment.Center;
					lbl.TextRenderer.XmlFormatting = true;
					lbl.TextRenderer.Padding = new Borders(5f, 0f, 5f, 0f);
					lbl.InputBlockMode = InputBlockMode.Always;
					AddChild(lbl);
					_displayLines.Add(lbl);
					_UpdateLine(lbl, line);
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
					WidgetRules.AddWidgetLocationTweens(lbl, 0.2f);
					lbl.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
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
					lbl.ConfigureAltClick(Inputs.General.UIEitherClick, delegate
					{
						((Action<GameRoot>)lbl.UserData)?.Invoke(_game);
					}, _game.Sim.Rules.SimGui.FocusModeCursor);
				}
				for (int i2 = _displayLines.Count - 1; i2 >= lines.Count; i2--)
				{
					Children.Remove(_displayLines[i2]);
					_displayLines.RemoveAt(i2);
				}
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
				label.CustomShapeFunc = (Widget widget, Vector2 loc) => widget.ScreenRect.Contains(in loc) && displayLine.State == CompletionState.InProgress && (displayLine.CanFocus?.Invoke(_mission.Game) ?? false);
				label.UserData = displayLine.OnFocused;
			}
		}
	}

	private readonly Dictionary<Mission, MissionWidget> _widgets = new Dictionary<Mission, MissionWidget>();

	private readonly ToggleButton _toggle;

	/// <summary>
	/// Gets the game that owns this MissionsHud.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the MissionsManager for the current game instance.
	/// </summary>
	public MissionManager Missions { get; }

	/// <summary>
	/// Creates the MissionsHud for the specified game.
	/// </summary>
	public MissionsHud(GameRoot game, MissionManager missions)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (missions == null)
		{
			throw new ArgumentNullException("missions");
		}
		Game = game;
		Missions = missions;
		NineSlice.Flags = NineSliceFlags.None;
		AnchorRect = AnchorPresets.TopStretch;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftVertical;
		Children.WidgetPadding = new Vector2(5f);
		InputBlockMode = InputBlockMode.Auto;
		LayoutBox topBar = new LayoutBox();
		topBar.NineSlice.Flags = NineSliceFlags.None;
		topBar.Height = 38f;
		topBar.DockMode = DockMode.Top;
		topBar.Children.BorderPadding = new Borders(0f, 7f, 0f, 0f);
		DockedChildren.Add(topBar);
		_toggle = new ToggleButton(ToggleButton.Style.Expander);
		_toggle.PercentileRect = new Rect(0f, 0f, 40f, 100f);
		_toggle.X = -6f;
		_toggle.TextProvider = Strings.KeyString("MissionLog/HUDToggle");
		_toggle.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_toggle.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_toggle.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_toggle.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_toggle.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_toggle.IsSelected = true;
		_toggle.SelfActive = Settings.ShowNearbyMissions && _widgets.Count > 0;
		_toggle.ConfigureAltClick(Inputs.General.UIAltClick, OnToggleRightClicked, WidgetRules.Instance.RightClickCursor);
		topBar.AddChild(_toggle);
		ComponentToggles[Children] = new SelectionStateToggle(_toggle.SelectionController, onWhenSelected: true);
		BeforeFrameDraw += OnUpdateUIState;
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(-10f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.15f,
			OutTime = 0.15f,
			DontAnimateAtFull = true
		});
	}

	/// <summary>
	/// Called every frame to update the state of this MissionsHud.
	/// </summary>
	private void OnUpdateUIState(object? sender, EventArgs e)
	{
		SelfActive = !Game.Gui.ShipGui.HasOpenFullScreenToolbox;
		if (!SelfActive)
		{
			return;
		}
		if (!Settings.ShowNearbyMissions || _widgets.Count == 0)
		{
			if (_toggle.SelfActive)
			{
				_toggle.SelfActive = false;
			}
		}
		else if (!_toggle.SelfActive)
		{
			_toggle.SelfActive = true;
		}
		using TempList<(Mission, bool, float, float)> sorted = TempList<(Mission, bool, float, float)>.Alloc();
		sorted.AddRange(Missions.Select((Mission mission) => (m: mission, mission.PrioritizeOnHud(), mission.GetDistanceToClosestObjective(), mission.GetDistanceToClosestObjectiveMapNode())));
		sorted.Sort(((Mission Mission, bool Priority, float Dist1, float Dist2) tuple2, (Mission Mission, bool Priority, float Dist1, float Dist2) tuple) =>
		{
			int num = tuple.Mission.IsTracked.CompareTo(tuple2.Mission.IsTracked);
			if (num != 0)
			{
				return num;
			}
			num = tuple.Priority.CompareTo(tuple2.Priority);
			if (num != 0)
			{
				return num;
			}
			num = tuple2.Dist1.CompareTo(tuple.Dist1);
			return (num != 0) ? num : tuple2.Dist2.CompareTo(tuple.Dist2);
		});
		int max = Mathx.Max(Settings.DisplayedMissions, Missions.TrackedMissions.Count);
		if (!Settings.ShowNearbyMissions)
		{
			max = 0;
		}
		if (sorted.Count > max)
		{
			sorted.RemoveRange(max, sorted.Count - max);
		}
		TempList<Mission> toRemove = null;
		foreach (Mission m in _widgets.Keys)
		{
			bool found = false;
			foreach (var item in sorted)
			{
				Mission m2 = item.Item1;
				if (m == m2)
				{
					found = true;
					break;
				}
			}
			if (!found)
			{
				if (toRemove == null)
				{
					toRemove = TempList<Mission>.Alloc();
				}
				toRemove.Add(m);
			}
		}
		if (toRemove != null)
		{
			foreach (Mission m3 in toRemove)
			{
				TryRemoveMission(m3);
			}
			toRemove.Dispose();
		}
		for (int i = 0; i < sorted.Count; i++)
		{
			Mission m4 = sorted[i].Item1;
			m4.RefreshObjectiveDisplayLines();
			if (_widgets.TryGetValue(m4, out MissionWidget widget))
			{
				Children.MoveChild(widget, i);
				widget.Distance = (Dist1: sorted[i].Item3, Dist2: sorted[i].Item4);
			}
			else
			{
				AddMission(m4, i, sorted[i].Item3, sorted[i].Item4);
			}
		}
	}

	/// <summary>
	/// Adds the specified mission to the list of missions on the hud.
	/// </summary>
	private void AddMission(Mission mission, int index, float dist1, float dist2)
	{
		MissionWidget mw = new MissionWidget(Game, mission);
		mw.Distance = (Dist1: dist1, Dist2: dist2);
		Children.Insert(index, mw);
		Game.Gui.IndicatorBlockers.Add(mw);
		_widgets.Add(mission, mw);
	}

	/// <summary>
	/// Removes the specified mission from the list of missions on the hud.
	/// </summary>
	private async void TryRemoveMission(Mission mission)
	{
		if (_widgets.Remove(mission, out MissionWidget mw))
		{
			await Game.UntilAfterDraw();
			mw.SelfActive = false;
			mw.RenderingDeactivated += delegate
			{
				Children.Remove(mw);
				Game.Gui.IndicatorBlockers.Remove(mw);
			};
		}
	}

	/// <summary>
	/// Called when the player right-clicks on the toggle button.
	/// </summary>
	private void OnToggleRightClicked(object? sender, EventArgs e)
	{
		ContextMenu showNearbyMissionsCount = new ContextMenu();
		for (int i = 1; i <= GameApp.Rules.CareerMode.Gui.Missions.MaxTrackedMissions; i++)
		{
			MenuToggleItem menuItem = showNearbyMissionsCount.AddToggleItem(ToggleButton.Style.Radio, Strings.FormatText("MissionLog/ShowMissions", i));
			if (i == Settings.DisplayedMissions)
			{
				menuItem.IsSelected = true;
			}
			menuItem.Height = 22f;
			int index = i;
			menuItem.Clicked += delegate
			{
				Settings.DisplayedMissions = index;
				_toggle.IsSelected = true;
			};
		}
		showNearbyMissionsCount.ShowNearCursor(Root);
	}
}

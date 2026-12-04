using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// Displayed after an NPC ship accepts a call/hail from a player ship.
/// Allows the player to communicate and trade with the ship.
/// </summary>
internal class CommWindow : WindowBox
{
	private static readonly ConditionalWeakTable<Ship, CommWindow> s_openWindows = new ConditionalWeakTable<Ship, CommWindow>();

	private TabBox _tabs;

	private ListItem? _dialogueTab;

	private ListItem? _missionsTab;

	private ListItem? _hireTab;

	private ListItem? _tradeTab;

	private ListItem? _techsTab;

	private SoundInstance? _tradingLoopSoundInstance;

	/// <summary>
	/// Gets the CommsGuiRules.
	/// </summary>
	public CommsGuiRules Rules => GameApp.Rules.CareerMode.Gui.Comms;

	/// <summary>
	/// Gets the player ship making the call.
	/// </summary>
	public Ship Caller { get; }

	/// <summary>
	/// Gets the NPC ship receiving the call.
	/// </summary>
	public Ship Callee { get; }

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the CareerSimModeManager.
	/// </summary>
	public CareerSimModeManager SimMode => (CareerSimModeManager)Sim.Mode;

	/// <summary>
	/// Creates a CommWindow that represents communications between the specified ships.
	/// </summary>
	public CommWindow(GameRoot game, Ship caller, Ship callee)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		if (callee.AI == null)
		{
			throw new ArgumentException("The callee ship does not have an AI attached to it.", "callee");
		}
		Game = game;
		Caller = caller;
		Callee = callee;
		TitleText = callee.Metadata.PlainShipName;
		TitleLabel.TextRenderer.HAlignment = HAlignment.Left;
		TitleLabel.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
		Size = new Vector2(720f, 600f);
		ResizeController.MinSize = new Vector2(720f, 400f);
		Children.ClipPadding = new Borders(0f, -34f, 0f, 0f);
		_tabs = new TabBox();
		_tabs.AnchorRect = AnchorPresets.Fill;
		_tabs.NineSlice.Flags = NineSliceFlags.None;
		_tabs.InputBlockMode = InputBlockMode.Auto;
		_tabs.TabsListBox.NineSlice.RectProvider = new OffsetRectProvider(_tabs.TabsListBox.NineSlice.RectProvider, 0f, 34f);
		_tabs.TabsListBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		_tabs.TabsListBox.AutoSize.HeightPadding = 34f;
		_tabs.TabsListBox.Children.ClipPadding = new Borders(0f, -34f, 0f, 0f);
		_tabs.TabsListBox.Children.BorderPadding = new Borders(5f);
		_tabs.TabsListBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterTop;
		_tabs.TabsListBox.InputBlockMode = InputBlockMode.Auto;
		AddChild(_tabs);
		Parented += OnParented;
		Unparenting += OnUnparenting;
		RenderingDeactivated += OnRenderingDeactivated;
		this.BeforeInputWhileActive(OnUpdatingUIState);
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
	}

	/// <summary>
	/// Returns whether there is a CommWindow already open for the specified callee ship.
	/// </summary>
	public static bool IsCommWindowOpen(Ship callee)
	{
		CommWindow value;
		return s_openWindows.TryGetValue(callee, out value);
	}

	/// <summary>
	/// Returns whether there are any CommWindows open for the specified game.
	/// </summary>
	public static bool IsCommWindowOpen(GameRoot game)
	{
		foreach (var (ship2, _) in (IEnumerable<KeyValuePair<Ship, CommWindow>>)s_openWindows)
		{
			if (ship2.Game == game)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called every frame to update the state of this window.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (!Caller.ExistsInSim(Sim) || !Callee.ExistsInSim(Sim) || !SimMode.WillShipAnswerCall(Caller, Callee))
		{
			SelfActive = false;
		}
		else if (!UpdateTabs())
		{
			SelfActive = false;
		}
		if (!SimMode.OpenComms.TryGetValue(Callee, out HashSet<Ship> callers) || !callers.Contains(Caller))
		{
			Game.NetManager.EnqueueInput(new MPOpenCommsInput(Caller, Callee));
		}
		Sim.Rendering.ForceShowRoofs[Callee] = false;
		if ((_missionsTab == null || !SelfActive) && _tradingLoopSoundInstance != null)
		{
			_tradingLoopSoundInstance.Stop();
			_tradingLoopSoundInstance = null;
		}
		else if (_missionsTab != null && SelfActive && _tradingLoopSoundInstance == null)
		{
			_tradingLoopSoundInstance = App.Audio.Play(Game.Rules.GameGui.AmbientTradeLoopSound, Root.DefaultAudioGroup, loop: true);
		}
	}

	/// <summary>
	/// For re building incorrect tabs, and closing if none are available.  Returns false if there are no tabs available.
	/// </summary>
	private bool UpdateTabs()
	{
		if (Callee.AI == null)
		{
			return false;
		}
		int tabCount = 0;
		_AddOrRemoveTab(ref _dialogueTab, Callee.AI.WillProvideDialogue(Caller), ref tabCount, Rules.DialogueTabIcon, Strings.KeyString("CommWindow/Dialogue"), (ScrollBox pageBox) =>
		{
			new CommDialogueTab(pageBox, Game, Caller, Callee, this);
		});
		_AddOrRemoveTab(ref _missionsTab, Callee.AI.WillProvideMissions(Caller), ref tabCount, Rules.MissionsTabIcon, Strings.KeyString("CommWindow/Missions"), (ScrollBox pageBox) =>
		{
			new CommMissionsTab(pageBox, Game, Caller, Callee);
		});
		_AddOrRemoveTab(ref _hireTab, Callee.AI.WillProvideCrew(Caller), ref tabCount, Rules.HireTabIcon, Strings.KeyString("CommWindow/HireCrew"), (ScrollBox pageBox) =>
		{
			new CommHireTab(pageBox, Game, Caller, Callee);
		});
		_AddOrRemoveTab(ref _tradeTab, Callee.AI.WillTradeWith(Caller), ref tabCount, Rules.TradeTabIcon, Strings.KeyString("CommWindow/Trade"), (ScrollBox pageBox) =>
		{
			new CommTradeTab(pageBox, Game, Caller, Callee);
		});
		_AddOrRemoveTab(ref _techsTab, Callee.AI.WillProvideTechs(Caller), ref tabCount, Rules.TechsTabIcon, Strings.KeyString("CommWindow/Techs"), (ScrollBox pageBox) =>
		{
			new CommTechsTab(pageBox, Game, Callee);
		});
		if (tabCount > 0)
		{
			if (_tabs.TabsListBox.SelectedWidget == null)
			{
				_tabs.TabsListBox.SelectedWidget = _tabs.TabsListBox.Children[0];
			}
			return true;
		}
		return false;
		void _AddOrRemoveTab(ref ListItem? dialogueTab, bool isWilling, ref int reference, ISprite? icon, ITextProvider tooltip, Action<ScrollBox> pageBoxFactory)
		{
			ScrollBox pageBox;
			if (isWilling)
			{
				if (dialogueTab == null)
				{
					ImageListItem tabButton = new ImageListItem(icon, null);
					tabButton.CopySettingsFrom(WidgetRules.Instance.TabButton);
					tabButton.ToolTips.TextProvider = tooltip;
					tabButton.ToolTipDisplay = Game.Gui.ToolTipAbove;
					tabButton.Size = new Vector2(50f, 50f);
					tabButton.AutoSize.AutoWidthMode = AutoSizeMode.Disable;
					tabButton.ImageRectController.InnerRectMode = InnerRectMode.Fill;
					tabButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					pageBox = new ScrollBox(TabBox.DefaultPageBox);
					pageBox.NineSlice.Flags = NineSliceFlags.None;
					pageBox.AnchorRect = AnchorPresets.Fill;
					_tabs.AddTab(tabButton, pageBox);
					if (pageBox.SelfActive)
					{
						_OnPlaceholderBoxActivated(null, null);
					}
					else
					{
						pageBox.SelfActivated += _OnPlaceholderBoxActivated;
					}
					dialogueTab = tabButton;
				}
				_tabs.TabsListBox.Children.MoveChild(dialogueTab, reference);
				reference++;
			}
			else if (dialogueTab != null)
			{
				_tabs.TabsListBox.Children.Remove(dialogueTab);
				dialogueTab = null;
			}
			void _OnPlaceholderBoxActivated(object? sender, EventArgs? e)
			{
				pageBoxFactory(pageBox);
				pageBox.SelfActivated -= _OnPlaceholderBoxActivated;
				Game.Gui.AddOneTimePreDrawCallback((IGuiRoot r) =>
				{
					App.Clock.ResetThisFrameElapsedTime();
				}, int.MaxValue);
			}
		}
	}

	/// <summary>
	/// Called when this window is parented.
	/// </summary>
	private void OnParented(object? sender, ParentEventArgs e)
	{
		ScreenRect = Rect.CenteredOn(Parent.RectProvider.ScreenRect.Size / 2f, Size);
		BoundsProvider = Parent.RectProvider;
		s_openWindows.Add(Callee, this);
		Game.MapShown += OnCloseClicked;
		Game.NetManager.EnqueueInput(new MPOpenCommsInput(Caller, Callee));
	}

	/// <summary>
	/// Called when this window is unparented.
	/// </summary>
	private void OnUnparenting(object? sender, ParentEventArgs e)
	{
		BoundsProvider = null;
		if (_tradingLoopSoundInstance != null)
		{
			_tradingLoopSoundInstance.Stop();
			_tradingLoopSoundInstance = null;
		}
		s_openWindows.Remove(Callee);
		Game.MapShown -= OnCloseClicked;
		Game.NetManager.EnqueueInput(new MPCloseCommsInput(Caller, Callee));
	}

	/// <summary>
	/// Called when rendering is deactivated.
	/// </summary>
	private void OnRenderingDeactivated(object? sender, EventArgs e)
	{
		this.Unparent();
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Triggers;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// The tool box that allows the player to hail other nearby ships.
/// </summary>
internal class CommsToolbox : WindowBox, IShipToolbox
{
	/// <summary>
	/// A widget that allows a ship to be hailed.
	/// </summary>
	private class CallShipItem : LayoutBox
	{
		private readonly CommsToolbox _toolbox;

		private readonly ImageButton _callBtn;

		private readonly ImageButton? _declineBtn;

		private readonly Label _name;

		private readonly Label _iff;

		private readonly Label _middleInfo;

		/// <summary>
		/// Gets the ship that this item calls.
		/// </summary>
		public Ship Ship { get; }

		/// <summary>
		/// Gets if this call ship item is representing someone who is hailing.
		/// </summary>
		public bool IsHailingPlayer { get; set; }

		/// <summary>
		/// Creates a new CallShipItem for the specified ship.
		/// </summary>
		public CallShipItem(CommsToolbox toolbox, Ship ship, bool isBeingHailedBy)
		{
			if (toolbox == null)
			{
				throw new ArgumentNullException("toolbox");
			}
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			_toolbox = toolbox;
			Ship = ship;
			IsHailingPlayer = isBeingHailedBy;
			Height = 40f;
			NineSlice.Flags = NineSliceFlags.None;
			DockedChildren.WidgetPadding = new Vector2(5f);
			ShipIconButton logo = new ShipIconButton(toolbox.Game, ship, () => toolbox.Game.Mode.GetShipIndicatorColor(ship, brightenNeutral: true), useShipLogoColorFactor: false);
			logo.Rect = new Rect(0f, 0f, Height, Height);
			logo.StateNormalNineSlice.Flags = NineSliceFlags.None;
			logo.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
			logo.StatePressedNineSlice.Flags = NineSliceFlags.None;
			logo.StateDisabledNineSlice.Flags = NineSliceFlags.None;
			logo.Clicked += OnLogoClicked;
			logo.ConfigureAltClick(Inputs.General.UIFocusClick, OnLogoClicked);
			AddChild(logo);
			_name = new Label();
			_name.TextRenderer.FontSize = 20;
			_name.TextRenderer.HAlignment = HAlignment.Left;
			_name.TextRenderer.VAlignment = VAlignment.Bottom;
			_name.TextRenderer.FontStyle = FontStyle.Bold;
			_name.TextRenderer.OversizeMode = OversizeMode.Ellipses;
			_name.AnchorRect = new Rect(0f, 0f, 1f, 0.5f);
			_name.Y = 1f;
			_name.Left = Height + 10f;
			_name.Right = -10f;
			AddChild(_name);
			_iff = new Label();
			_iff.TextRenderer.FontSize = 14;
			_iff.TextRenderer.HAlignment = HAlignment.Left;
			_iff.TextRenderer.VAlignment = VAlignment.Top;
			_iff.TextRenderer.XmlFormatting = true;
			_iff.TextRenderer.OversizeMode = OversizeMode.None;
			_iff.AnchorRect = new Rect(0f, 0.5f, 1f, 0.5f);
			_iff.Y = 1f;
			_iff.Left = Height + 10f;
			_iff.Right = -10f;
			AddChild(_iff);
			_middleInfo = new Label();
			_middleInfo.TextRenderer.FontSize = 14;
			_middleInfo.TextRenderer.HAlignment = HAlignment.Right;
			_middleInfo.TextRenderer.VAlignment = VAlignment.Top;
			_middleInfo.TextRenderer.OversizeMode = OversizeMode.None;
			_middleInfo.AnchorRect = new Rect(0f, 0.5f, 1f, 0.5f);
			_middleInfo.Y = 1f;
			_middleInfo.Left = Height + 10f;
			_middleInfo.Right = -10f;
			AddChild(_middleInfo);
			if (!isBeingHailedBy)
			{
				ImageButton callButton = new ImageButton(_toolbox.Rules.HailIcon);
				callButton.TextProvider = Strings.KeyString("CommsBox/Hail");
				callButton.DockMode = DockMode.Right;
				callButton.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				callButton.AutoSize.Anchor = new Vector2(1f, 0f);
				callButton.AutoSize.MinWidth = 100f;
				callButton.AutoSize.WidthPadding = 20f;
				callButton.ImageRectController.InnerRectSize = new Vector2(24f, 24f);
				callButton.ImageRectController.InnerRectMode = InnerRectMode.Left;
				callButton.ImageRectController.BorderPadding = new Borders(5f, 0f, 0f, 0f);
				callButton.ImageRectController.RemainderPadding = new Borders(-5f, 0f, 0f, 0f);
				callButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
				callButton.Clicked += OnCallClicked;
				callButton.MouseEntered += OnMouseOver;
				callButton.MouseStayed += OnMouseOver;
				DockedChildren.Add(callButton);
				_callBtn = callButton;
			}
			else
			{
				ImageButton declineButton = new ImageButton(_toolbox.Rules.DeclineHailIcon);
				declineButton.DockMode = DockMode.Right;
				declineButton.Left = 0f - Height;
				declineButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
				declineButton.Clicked += OnDeclineClicked;
				declineButton.MouseEntered += OnMouseOverDecline;
				declineButton.MouseStayed += OnMouseOverDecline;
				DockedChildren.Add(declineButton);
				_declineBtn = declineButton;
				ImageButton acceptButton = new ImageButton(_toolbox.Rules.AcceptHailIcon);
				acceptButton.TextProvider = Strings.KeyString("CommsBox/AcceptHail");
				acceptButton.DockMode = DockMode.Right;
				acceptButton.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				acceptButton.AutoSize.Anchor = new Vector2(1f, 0f);
				acceptButton.AutoSize.MinWidth = 100f;
				acceptButton.AutoSize.WidthPadding = 20f;
				acceptButton.Right = 0f - Height - 5f;
				acceptButton.ImageRectController.InnerRectSize = new Vector2(24f, 24f);
				acceptButton.ImageRectController.InnerRectMode = InnerRectMode.Left;
				acceptButton.ImageRectController.BorderPadding = new Borders(5f, 0f, 0f, 0f);
				acceptButton.ImageRectController.RemainderPadding = new Borders(-5f, 0f, 0f, 0f);
				acceptButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
				acceptButton.Clicked += OnAcceptClicked;
				acceptButton.MouseEntered += OnMouseOver;
				acceptButton.MouseStayed += OnMouseOver;
				DockedChildren.Add(acceptButton);
				_callBtn = acceptButton;
			}
			WidgetRules.AddWidgetLocationTweens(this, 0.2f);
		}

		/// <summary>
		/// Updates the state of this CallShipItem.
		/// </summary>
		public void Update()
		{
			_name.Text = Ship.Metadata.PlainShipName;
			if (IsHailingPlayer)
			{
				_iff.Text = Strings.GetText("CommsBox/IffTextHailing");
				Color buttonColor = Color.Lerp(in Color.White, new Color(1.8f, 1.8f, 1.8f, 1.8f), Mathx.Blink(App.Clock.Time, 0.5f, 0.5f));
				_callBtn.RenderSettings.ColorScale = buttonColor;
			}
			else
			{
				if (Ship.IsEnemiesWithLocalPlayer)
				{
					_iff.Text = Strings.GetText("CommsBox/IffEnemy");
				}
				else if (Ship.IsLocalPlayerShip)
				{
					_iff.Text = Strings.GetText("CommsBox/IffPlayer");
				}
				else if (Ship.IsAlliesWithLocalPlayer)
				{
					_iff.Text = Strings.GetText("CommsBox/IffAlly");
				}
				else
				{
					_iff.Text = Strings.GetText("CommsBox/IffNeutral");
				}
				Ship bestCallerShip = _toolbox.GetBestCallerShip(Ship);
				if (bestCallerShip != null)
				{
					float km = bestCallerShip.DetWorldBoundingCircle.DistanceTo(Ship.DetWorldBoundingCircle) / 1000f;
					_middleInfo.Text = Strings.FormatText("CommsBox/DistFmt", km);
				}
				else
				{
					_middleInfo.Text = "";
				}
				_callBtn.RenderSettings.ColorScale = Color.White;
			}
			_callBtn.SelfInputActive = _toolbox._isCalling == null && !CommWindow.IsCommWindowOpen(Ship);
			if (_declineBtn != null)
			{
				_declineBtn.SelfInputActive = !CommWindow.IsCommWindowOpen(Ship);
			}
		}

		/// <summary>
		/// Called when the call button is clicked.
		/// </summary>
		private void OnCallClicked(object? sender, EventArgs e)
		{
			_toolbox.DoShipCall(Ship);
		}

		/// <summary>
		/// Called when the accept button is clicked.
		/// </summary>
		private void OnAcceptClicked(object? sender, EventArgs e)
		{
			_toolbox.DoShipCall(Ship, skipHail: true);
			_toolbox.Game.NetManager.EnqueueInput(new MPRemoveHailerInput(Ship));
		}

		private void OnDeclineClicked(object? sender, EventArgs e)
		{
			App.Audio.Play(GameApp.Rules.CareerMode.Gui.Comms.HailFailedSound, AudioGroups.Interface);
			_toolbox.Game.NetManager.EnqueueInput(new MPRemoveHailerInput(Ship));
		}

		/// <summary>
		/// Called when the ship logo is clicked.
		/// </summary>
		private void OnLogoClicked(object? sender, EventArgs e)
		{
			Ship.Sim.Camera.ViewController.FocusOn(Ship, Inputs.Game.AppendSelection, playSound: true);
		}

		/// <summary>
		/// Called while the mouse is over the call or accept button.
		/// </summary>
		private void OnMouseOver(object? sender, EventArgs e)
		{
			_toolbox.OverrideTargetShip = Ship;
		}

		/// <summary>
		/// Called while the mouse is over the decline button.
		/// </summary>
		private void OnMouseOverDecline(object? sender, EventArgs e)
		{
			_toolbox.OverrideTargetShip = Ship;
			_toolbox.DecliningHail = true;
		}
	}

	/// <summary>
	/// Removed an ai hailer from the hailing dictionary
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "RemoveHailer")]
	public class MPRemoveHailerInput : MPInput
	{
		[Serialize]
		public Ship? Ship { get; private set; }

		public MPRemoveHailerInput(Ship ship)
		{
			Ship = ship;
		}

		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Ship != null)
			{
				((CareerSimModeManager)game.Sim.Mode).RemoveAIHailer(Ship, playerIndex);
			}
		}
	}

	private readonly Dictionary<Ship, CallShipItem> _shipItems = new Dictionary<Ship, CallShipItem>();

	private Ship? _isCalling;

	private readonly Label _noShipsLbl;

	private readonly ListItem _commsStateItem;

	private SoundInstance? _commsTargettingWaveSoundInstance;

	private SoundInstance? _commsEmptyWaveSoundInstance;

	/// <summary>
	/// Gets the CommsGuiRules.
	/// </summary>
	public CommsGuiRules Rules => GameApp.Rules.CareerMode.Gui.Comms;

	/// <summary>
	/// Gets the GameRoot that owns this RepairToolbox.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the CareerSimModeManager.
	/// </summary>
	public CareerSimModeManager SimMode => (CareerSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the primary widget that should be used for determining placement of the tool buttons.
	/// </summary>
	Widget IShipToolbox.PrimaryWidget => this;

	/// <summary>
	/// Gets whether the ship info card should be shown while this toolbox is visible.
	/// </summary>
	bool IShipToolbox.ShowShipCardWhenVisible => true;

	/// <summary>
	/// Gets or sets the ship to display as the comms target.
	/// This will get reset every frame.
	/// </summary>
	public Ship? OverrideTargetShip { get; set; }

	/// <summary>
	/// When the player is overing the decline hail button, reset every frame
	/// </summary>
	public bool DecliningHail { get; set; }

	/// <summary>
	/// Creates the CommsToolbox.
	/// </summary>
	public CommsToolbox(GameRoot game)
		: base(WidgetRules.Instance.FixedWindowBox)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		TitleTextProvider = Strings.KeyString("CommsBox/Title");
		AnchorRect = AnchorPresets.BottomLeft;
		X = 10f;
		Height = 214f;
		Y = -129f - Height;
		Width = 450f;
		ResizeController.SelfActive = false;
		DragController.SelfActive = false;
		ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		RaiseController.SelfActive = false;
		CloseButton.Hotkey = Inputs.Comms.OpenClose;
		SelfActive = false;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f);
		ChildMask.CopySettingsFrom(WidgetRules.Instance.MaskedLayoutBox.ChildMask);
		TitleBox.DockedChildren.BorderPadding = new Borders(2f, 0f, 2f, 0f);
		_noShipsLbl = new Label();
		_noShipsLbl.TextProvider = Strings.KeyString("CommsBox/NoShips");
		_noShipsLbl.AnchorRect = AnchorPresets.Fill;
		_noShipsLbl.SelfActive = false;
		DockedChildren.Add(_noShipsLbl);
		RenderSettings.TransformAnchor = new Vector2(0f, 1f);
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(1f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		_commsStateItem = new ListItem();
		_commsStateItem.SelectionController.SelectionManager = game.Gui.StateSelectionManager;
		game.Gui.SelectionStates[_commsStateItem] = new CommsState(this);
		Triggers.Add(new WidgetActivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.OpenCommsMenuSound, AudioGroups.Interface);
		}));
		Triggers.Add(new WidgetDeactivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.CloseCommsMenuSound, AudioGroups.Interface);
		}));
		WidgetRules.AddBlur(this);
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
		RenderingDeactivated += OnRenderingDeactivated;
	}

	/// <summary>
	/// Attempts to call/hail the specified ship.
	/// </summary>
	public async void DoShipCall(Ship callee, bool skipHail = false)
	{
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		Ship bestCallerShip = GetBestCallerShip(callee);
		if (_isCalling == null && !CommWindow.IsCommWindowOpen(callee))
		{
			_isCalling = callee;
			if (await SimMode.TryShipCall(bestCallerShip, callee, skipHail))
			{
				SelfActive = false;
			}
			_isCalling = null;
		}
	}

	/// <summary>
	/// Gets the best ship for the callee to call, from any of the selected ships.
	/// </summary>
	public Ship? GetBestCallerShip(Ship callee)
	{
		Ship bestCaller = Sim.PlayerInput.SelectedShips.Where((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer && SimMode.CanShipCallShip(s, callee)).MinBy((Ship s) => s.DetWorldBoundingCircle.DistanceSquaredTo(callee.DetWorldBoundingCircle));
		if (bestCaller == null && SimMode.IsShipHailingLocalPlayer(callee))
		{
			bestCaller = Sim.Ships.LocalPlayerShips.Where((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer && SimMode.CanShipCallShip(s, callee)).MinBy((Ship s) => s.DetWorldBoundingCircle.DistanceSquaredTo(callee.DetWorldBoundingCircle));
		}
		return bestCaller;
	}

	/// <summary>
	/// Gets a target ship under the mouse cursor, or the override
	/// </summary>
	public Ship? GetTargetShip()
	{
		if (OverrideTargetShip != null)
		{
			return OverrideTargetShip;
		}
		Ship ship = Game.Gui.GetMouseOverIndicatorShip();
		if (ship != null)
		{
			return ship;
		}
		return Sim.PlayerInput.GetShipUnderCursor();
	}

	/// <summary>
	/// Called when this toolbox is activated.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		_commsStateItem.IsSelected = true;
		OverrideTargetShip = null;
		BeforeFrameInput += OnUpdatingUIState;
		Sim.Overlays.DrawingCustomUnderlays += OnDrawUnderlays;
	}

	/// <summary>
	/// Called when this toolbox is deactivated.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		_commsStateItem.IsSelected = false;
		OverrideTargetShip = null;
		BeforeFrameInput -= OnUpdatingUIState;
		Sim.Overlays.DrawingCustomUnderlays -= OnDrawUnderlays;
		UpdateCommsWaveSound(null, immediate: true);
	}

	/// <summary>
	/// Called when rendering of this toolbox is deactivated.
	/// </summary>
	private void OnRenderingDeactivated(object? sender, EventArgs e)
	{
		Children.Clear();
		_shipItems.Clear();
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (!_commsStateItem.IsSelected || !Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer))
		{
			OnCloseClicked(null, null);
			return;
		}
		using TempList<Ship> callableShips = TempList<Ship>.Alloc();
		GetCallableShips(callableShips);
		callableShips.Sort((Ship s1, Ship s2) =>
		{
			bool value = SimMode.IsShipHailingLocalPlayer(s1);
			int num = SimMode.IsShipHailingLocalPlayer(s2).CompareTo(value);
			return (num != 0) ? num : s2.WorldBoundingRadius.CompareTo(s1.WorldBoundingRadius);
		});
		for (int i = Children.Count - 1; i >= 0; i--)
		{
			CallShipItem item = (CallShipItem)Children[i];
			if (!callableShips.Contains(item.Ship) || item.IsHailingPlayer != SimMode.IsShipHailingLocalPlayer(item.Ship))
			{
				Children.RemoveAt(i);
				_shipItems.Remove(item.Ship);
			}
		}
		foreach (Ship ship in callableShips)
		{
			if (!_shipItems.TryGetValue(ship, out CallShipItem item2))
			{
				item2 = new CallShipItem(this, ship, SimMode.IsShipHailingLocalPlayer(ship));
				AddChild(item2);
				_shipItems.Add(ship, item2);
			}
			item2.Update();
		}
		_noShipsLbl.SelfActive = Children.Count == 0;
		if (_isCalling != null)
		{
			OverrideTargetShip = _isCalling;
		}
	}

	/// <summary>
	/// Outputs all of the ships that can be called from the currently-selected ship.
	/// </summary>
	private void GetCallableShips(List<Ship> callableShips)
	{
		using TempHashSet<Ship> callableShipsHashset = TempHashSet<Ship>.Alloc();
		foreach (Ship ship in Sim.PlayerInput.SelectedShips.Where((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer))
		{
			Circle search = ship.Sensors.DetWorldCommsCircle;
			Sim.Ships.DetFindIntersectingWith(search, callableShipsHashset, approximate: false, false, (Ship callee) => SimMode.CanShipCallShip(ship, callee));
		}
		if (SimMode.ShipsHailingPlayer.TryGetValue(Game.LocalPlayerIndex, out List<(Ship, Time)> list))
		{
			foreach (var hailer in list)
			{
				if (hailer.Item1.ExistsInSim(Sim))
				{
					callableShipsHashset.Add(hailer.Item1);
				}
			}
		}
		callableShips.AddRange(callableShipsHashset);
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public void OnDrawUnderlays(object? sender, EventArgs e)
	{
		Ship target = GetTargetShip();
		if (SimMode.ShipsHailingPlayer.TryGetValue(Game.LocalPlayerIndex, out List<(Ship, Time)> list))
		{
			foreach (var item in list)
			{
				Ship hailer = item.Item1;
				Ship hailerCaller = GetBestCallerShip(hailer);
				if (hailerCaller != null)
				{
					IMaterial material = Rules.HailUnderlayUntargetedMaterial;
					if (hailer == target)
					{
						material = (DecliningHail ? Rules.HailUnderlayDecliningMaterial : Rules.HailUnderlayTargetedMaterial);
					}
					SimMode.DrawRadioUnderlay(hailer.WorldBoundingCircle, hailerCaller.WorldBoundingCircle, hailerCaller.WorldBoundingRadius, material);
				}
			}
		}
		if (Game.Gui.Reacted && OverrideTargetShip == null)
		{
			UpdateCommsWaveSound(null);
			return;
		}
		bool playTargettedWaveSound = false;
		if (target != null)
		{
			Ship targetCaller = GetBestCallerShip(target);
			if (targetCaller != null)
			{
				if (!SimMode.IsShipHailingLocalPlayer(target))
				{
					SimMode.DrawRadioUnderlay(targetCaller.WorldBoundingCircle, target.WorldBoundingCircle, target.WorldBoundingRadius, Rules.RadioUnderlayTargetedMaterial);
					playTargettedWaveSound = true;
				}
				goto IL_01cd;
			}
		}
		Ship closestShip = Sim.PlayerInput.SelectedShips.Where((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer).MinBy((Ship s) => s.WorldBoundingCircle.DistanceSquaredTo(Sim.WorldMouseLoc));
		if (closestShip != null)
		{
			SimMode.DrawRadioUnderlay(closestShip.WorldBoundingCircle, new Circle(Sim.WorldMouseLoc, closestShip.WorldBoundingCircle.Radius * 2f), 0f, Rules.RadioUnderlayUntargetedMaterial);
		}
		goto IL_01cd;
		IL_01cd:
		OverrideTargetShip = null;
		DecliningHail = false;
		UpdateCommsWaveSound(playTargettedWaveSound);
	}

	private void UpdateCommsWaveSound(bool? targettingCommsWave, bool immediate = false)
	{
		_AdjustSoundWave(ref _commsTargettingWaveSoundInstance, targettingCommsWave == true && _isCalling == null, immediate, Rules.LoopCommsWaveTargettingSound);
		_AdjustSoundWave(ref _commsEmptyWaveSoundInstance, targettingCommsWave == false && _isCalling == null, immediate, Rules.LoopCommsWaveEmptySound);
		void _AdjustSoundWave(ref SoundInstance? CommsWave, bool isOn, bool flag, ISoundEffect soundeffect)
		{
			if (isOn)
			{
				if (CommsWave == null)
				{
					CommsWave = App.Audio.Play(soundeffect, AudioGroups.Interface, loop: true);
				}
				else if (CommsWave.Volume < 1f)
				{
					CommsWave.Volume = 1f;
				}
			}
			else if (CommsWave != null)
			{
				float falloffAmount = (flag ? 10f : (App.Clock.DeltaTime / Rules.CommsWaveFalloffDuration));
				CommsWave.Volume = Math.Max(0f, CommsWave.Volume - falloffAmount);
				if (CommsWave.Volume <= 0f)
				{
					CommsWave.Stop();
					CommsWave = null;
				}
			}
		}
	}
}

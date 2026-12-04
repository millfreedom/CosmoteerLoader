using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.AI.CommsModules;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// A tab of the CommWindow that allows the player to hire crew from the ship.
/// </summary>
internal class CommHireTab
{
	/// <summary>
	/// Represents a single crew for hire.
	/// </summary>
	private class CrewItem : LayoutBox, IComparable<CrewItem>, IComparable
	{
		private readonly CommHireTab _tab;

		private readonly Label _name;

		private readonly Widget _icon;

		private readonly Button _hireBtn;

		private readonly Label _cost;

		private readonly Label _fame;

		/// <summary>
		/// Gets the CrewSoul that can be hired using this CrewItem.
		/// </summary>
		public CrewSoul Crew { get; }

		/// <summary>
		/// Creates a new CrewItem that can be used to hire the specified CrewSoul.
		/// </summary>
		public CrewItem(CommHireTab tab, CrewSoul crew)
		{
			if (tab == null)
			{
				throw new ArgumentNullException("tab");
			}
			if (crew == null)
			{
				throw new ArgumentNullException("crew");
			}
			_tab = tab;
			Crew = crew;
			Height = 32f;
			NineSlice.Flags = NineSliceFlags.None;
			DockedChildren.WidgetPadding = new Vector2(10f);
			DockedChildren.RemainderPadding = new Borders(10f, 0f, 10f, 0f);
			DockedChildren.ClipChildren = false;
			Children.ClipChildren = false;
			_name = new Label();
			_name.Text = crew.Name;
			_name.AnchorRect = AnchorPresets.Fill;
			_name.TextRenderer.FontSize = 20;
			_name.TextRenderer.HAlignment = HAlignment.Left;
			Children.Add(_name);
			_fame = new Label();
			_fame.DockMode = DockMode.Left;
			_fame.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_fame.TextRenderer.FontSize = 20;
			_fame.TextRenderer.HAlignment = HAlignment.Left;
			_fame.TextRenderer.XmlFormatting = true;
			DockedChildren.Add(_fame);
			_icon = new Widget();
			_icon.DockMode = DockMode.Left;
			_icon.Width = Height;
			_icon.Components.Add(new WidgetDelegatedRenderer(OnRenderIcon, _icon));
			DockedChildren.Add(_icon);
			_hireBtn = new Button();
			_hireBtn.TextProvider = Strings.KeyString("CommWindow/Hire");
			_hireBtn.DockMode = DockMode.Right;
			_hireBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_hireBtn.AutoSize.WidthPadding = 20f;
			_hireBtn.Clicked += OnHireClicked;
			DockedChildren.Add(_hireBtn);
			_cost = new Label();
			_cost.DockMode = DockMode.Right;
			_cost.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_cost.TextRenderer.FontSize = 20;
			_cost.TextRenderer.HAlignment = HAlignment.Right;
			_cost.TextRenderer.XmlFormatting = true;
			DockedChildren.Add(_cost);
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
		/// Updates the state of this CrewItem.
		/// </summary>
		public void Update(int? minFame, bool hasFame, int cost, bool allowDebt, bool isWithinDistance)
		{
			_fame.Text = minFame?.ToXmlFameString() ?? "<img name='fame' colored='true'/>";
			_fame.TextRenderer.Color = (hasFame ? WidgetRules.Instance.FameTextColor : WidgetRules.Instance.InsufficientFameTextColor);
			Color colorScale = (hasFame ? Color.White : new Color(1f, 1f, 1f, 0.5f));
			_name.Text = Crew.Name;
			_name.RenderSettings.ColorScale = colorScale;
			_icon.RenderSettings.ColorScale = colorScale;
			_cost.Text = cost.ToXmlCostString(_tab.Game);
			_cost.RenderSettings.ColorScale = colorScale;
			if (!isWithinDistance)
			{
				_hireBtn.SelfInputActive = false;
				_hireBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("CommWindow/ShipsTooFar");
			}
			else if (!hasFame)
			{
				_hireBtn.SelfInputActive = false;
				_hireBtn.ToolTips.Text = Strings.FormatText("CommWindow/InsufficientFame", minFame?.ToXmlFameString() ?? "<img name='fame' colored='true'/>");
			}
			else if (_tab.Caller.Crew.RemainingCrewCapacity <= 0)
			{
				_hireBtn.SelfInputActive = false;
				_hireBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("CommWindow/InsufficientBeds");
			}
			else if (!allowDebt && cost > _tab.Game.LocalPlayerSpendableMoney)
			{
				_hireBtn.SelfInputActive = false;
				_hireBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("CommWindow/InsufficientFunds");
			}
			else
			{
				_hireBtn.SelfInputActive = true;
			}
			_hireBtn.RenderSettings.ColorScale = colorScale;
		}

		/// <summary>
		/// Compares this CrewItem to the specified other CrewItem.
		/// </summary>
		public int CompareTo(CrewItem? other)
		{
			if (this == other)
			{
				return 0;
			}
			if (other == null)
			{
				return 1;
			}
			return Crew.UniqueID.CompareTo(other.Crew.UniqueID);
		}

		/// <summary>
		/// Compares this CrewItem to the specified other object.
		/// </summary>
		public int CompareTo(object? obj)
		{
			if (obj == null)
			{
				return 1;
			}
			if (this == obj)
			{
				return 0;
			}
			if (!(obj is CrewItem other))
			{
				throw new ArgumentException("Object must be of type CrewItem");
			}
			return CompareTo(other);
		}

		/// <summary>
		/// Called when the player clicks to hire this crew.
		/// </summary>
		private async void OnHireClicked(object? sender, EventArgs e)
		{
			if (Crew.HomeShip?.AI == null)
			{
				return;
			}
			CareerGameModeManager gameMode = (CareerGameModeManager)_tab.Game.Mode;
			int curCrew = gameMode.GetTotalPlayerCrew(_tab.Game.LocalPlayerIndex);
			int maxCrew = gameMode.GetCurrentMaxCrew();
			int cost = GetHireCost(_tab.Game, Crew, curCrew + 1, maxCrew);
			if (await _tab.Game.Gui.ValidateRehireDebt(cost, _tab.Caller))
			{
				List<(CrewSource, int)> sources = GetAvailableSources(_tab.Caller);
				CrewSource source = GetReachableCrewSource(sources, Crew);
				if (source == null)
				{
					_tab.Game.Gui.PlayErrorSound();
					OneButtonDialog.Show(Strings.GetText("CommWindow/NoPathToBed"));
				}
				else
				{
					_tab.Game.NetManager.EnqueueInput(new MPHireCrewInput(_tab.Callee, _tab.Caller, Crew, source));
				}
			}
		}

		/// <summary>
		/// Called when the crew icon should be rendered.
		/// </summary>
		private void OnRenderIcon(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			if (Crew.Form != null && Crew.Form.ExistsInScene(_tab.Sim))
			{
				Crew.Form.GetQuad(out var quad);
				Vector2 center = uiScreenRect.Center;
				quad.V1.Center = center;
				quad.V2.Center = center;
				quad.V3.Center = center;
				quad.V4.Center = center;
				quad.V1.FromOffset = Vector3.Zero;
				quad.V2.FromOffset = Vector3.Zero;
				quad.V3.FromOffset = Vector3.Zero;
				quad.V4.FromOffset = Vector3.Zero;
				quad.V1.VertexOffset = (uiScreenRect.TopRightCorner - center) * 1.75f;
				quad.V2.VertexOffset = (uiScreenRect.BottomRightCorner - center) * 1.75f;
				quad.V3.VertexOffset = (uiScreenRect.TopLeftCorner - center) * 1.75f;
				quad.V4.VertexOffset = (uiScreenRect.BottomLeftCorner - center) * 1.75f;
				App.Graphics.SetToMaterial(GameApp.Rules.Crew.ShipCrewAtlasMaterial);
				GraphicsManager graphics = App.Graphics;
				graphics.Color *= colorScale;
				App.Graphics.Draw(in quad);
			}
		}
	}

	/// <summary>
	/// Hires a number of crew from a ship that provides crew for hire.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "HireCrew")]
	public class MPHireCrewInput : MPInput
	{
		/// <summary>
		/// Gets the ship from which the crew will be hired.
		/// </summary>
		[Serialize]
		public Ship? FromShip { get; private set; }

		/// <summary>
		/// Gets the ship to which the crew will be assigned.
		/// </summary>
		[Serialize]
		public Ship? ToShip { get; private set; }

		/// <summary>
		/// Gets the list of crew to hire and their new sources.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<(CrewSoul? Crew, CrewSource? NewSource)> Crew { get; } = new List<(CrewSoul, CrewSource)>();

		/// <summary>
		/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
		/// </summary>
		public override bool IsEmpty => Crew.Count == 0;

		/// <summary>
		/// Creates a new MPHireCrewInput that hires the specified crew.
		/// </summary>
		public MPHireCrewInput(Ship fromShip, Ship toShip)
		{
			if (fromShip == null)
			{
				throw new ArgumentNullException("fromShip");
			}
			if (toShip == null)
			{
				throw new ArgumentNullException("toShip");
			}
			FromShip = fromShip;
			ToShip = toShip;
		}

		/// <summary>
		/// Creates a new MPHireCrewInput that hires the specified crew.
		/// </summary>
		public MPHireCrewInput(Ship fromShip, Ship toShip, CrewSoul crew, CrewSource source)
			: this(fromShip, toShip)
		{
			if (crew == null)
			{
				throw new ArgumentNullException("crew");
			}
			Crew.Add((crew, source));
		}

		/// <summary>
		/// Private constructor for deserialization.
		/// </summary>
		private MPHireCrewInput()
		{
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (FromShip?.AI == null || ToShip == null || ToShip.Crew.RemainingCrewCapacity < Crew.Count || FromShip.DetWorldBoundingCircle.DistanceTo(ToShip.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance)
			{
				return;
			}
			HashSet<CrewSoul> available = new HashSet<CrewSoul>();
			foreach (AICrewProviderModule crewProvider in FromShip.AI.CommsModules.OfType<AICrewProviderModule>())
			{
				available.AddRange(crewProvider.CrewForHire);
			}
			CareerGameModeManager gameMode = (CareerGameModeManager)game.Mode;
			int totalCost = 0;
			int existingCrew = gameMode.GetTotalPlayerCrew(playerIndex);
			int playerFame = gameMode.PlayerFame;
			int maxCrew = gameMode.GetCurrentMaxCrew();
			Dictionary<CrewSource, int> sourceCapacities = new Dictionary<CrewSource, int>();
			foreach (var (c, newSource) in Crew)
			{
				if (c == null || c.HomeShip != FromShip || !available.Contains(c) || newSource == null || newSource.Ship != ToShip || !c.HasPathTo(newSource))
				{
					return;
				}
				if (!sourceCapacities.TryGetValue(newSource, out var capacity))
				{
					capacity = newSource.RemainingCapacity;
				}
				if (capacity < 1)
				{
					return;
				}
				sourceCapacities[newSource] = capacity - 1;
				int? minFame = gameMode.GetFamePrereq(existingCrew + 1);
				if (!minFame.HasValue || minFame > playerFame)
				{
					return;
				}
				totalCost += GetHireCost(game, c, existingCrew + 1, maxCrew);
				existingCrew++;
			}
			if (totalCost > game.Mode.GetSpendableMoney(playerIndex) && (!game.Mode.AllowDebt || Crew.Count > ToShip.Crew.KilledCrew))
			{
				return;
			}
			game.GetPlayerState(playerIndex, deterministic: true).AddMoney(-totalCost);
			foreach (var (c2, newSource2) in Crew)
			{
				if (c2.Job is ResourceTransferJob rtj && c2.CarriedResource.Quantity > 0 && c2.CarriedResource.Type == rtj.ResourceType)
				{
					rtj.UnassignCrew(c2);
					rtj.Sink.ReceiveResources(c2.CarriedResource.Type, c2.CarriedResource.Quantity, isCrewDelivery: true, rtj.IsSticky, playSound: false);
					rtj.ResourcesRequested = new MPValue<int>(rtj.ResourcesRequested.Displayed - c2.CarriedResource.Quantity, rtj.ResourcesRequested.Confirmed - c2.CarriedResource.Quantity);
					c2.CarriedResource = CarriedResource.None;
				}
				c2.HomeShip.Crew.UnassignCrew(c2, killed: false);
				ToShip.Crew.AssignCrew(c2);
				newSource2.AssignCrew(c2);
				ToShip.Crew.KilledCrew--;
			}
		}
	}

	private readonly ScrollBox _pageBox;

	private readonly Dictionary<CrewSoul, CrewItem> _crewItemsBySoul = new Dictionary<CrewSoul, CrewItem>();

	private readonly Button _autoHireBtn;

	private readonly Label _tooFarLbl;

	private readonly Label _fameCountLbl;

	private readonly Label _crewLbl;

	private readonly Label _bedsLbl;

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
	/// Creates a new CommHireTab.
	/// </summary>
	public CommHireTab(ScrollBox pageBox, GameRoot game, Ship caller, Ship callee)
	{
		if (pageBox == null)
		{
			throw new ArgumentNullException("pageBox");
		}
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
		_pageBox = pageBox;
		Game = game;
		Caller = caller;
		Callee = callee;
		pageBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		pageBox.Children.BorderPadding = new Borders(10f);
		pageBox.Children.WidgetPadding = new Vector2(10f);
		pageBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
		LayoutBox topBox = new LayoutBox();
		topBox.Height = 86f;
		topBox.DockMode = DockMode.Top;
		topBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		topBox.DockedChildren.BorderPadding = new Borders(10f);
		topBox.DockedChildren.WidgetPadding = new Vector2(20f);
		pageBox.DockedChildren.Insert(0, topBox);
		_autoHireBtn = new Button();
		_autoHireBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_autoHireBtn.AutoSize.WidthPadding = 20f;
		_autoHireBtn.DockMode = DockMode.Right;
		_autoHireBtn.StateNormalTextRenderer.XmlFormatting = true;
		_autoHireBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_autoHireBtn.StatePressedTextRenderer.XmlFormatting = true;
		_autoHireBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_autoHireBtn.Clicked += OnAutoHireClicked;
		topBox.DockedChildren.Add(_autoHireBtn);
		_tooFarLbl = new Label();
		_tooFarLbl.SelfActive = false;
		_tooFarLbl.TextProvider = Strings.KeyString("CommWindow/ShipsTooFar");
		_tooFarLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		_tooFarLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_tooFarLbl.AutoSize.WidthPadding = 20f;
		_tooFarLbl.DockMode = DockMode.Right;
		topBox.DockedChildren.Add(_tooFarLbl);
		_fameCountLbl = new Label();
		_fameCountLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_fameCountLbl.DockMode = DockMode.Left;
		_fameCountLbl.TextRenderer.HAlignment = HAlignment.Left;
		_fameCountLbl.TextRenderer.XmlFormatting = true;
		topBox.DockedChildren.Add(_fameCountLbl);
		LayoutBox crewBedsBox = new LayoutBox();
		crewBedsBox.NineSlice.Flags = NineSliceFlags.None;
		crewBedsBox.DockMode = DockMode.Right;
		crewBedsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		crewBedsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		crewBedsBox.Children.WidgetPadding = new Vector2(5f);
		topBox.DockedChildren.Add(crewBedsBox);
		SimpleBox crewBedsLeftBox = new SimpleBox();
		crewBedsLeftBox.NineSlice.Flags = NineSliceFlags.None;
		crewBedsLeftBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		crewBedsBox.AddChild(crewBedsLeftBox);
		_crewLbl = new Label();
		_crewLbl.PercentileRect = new Rect(100f, 0f, 0f, 50f);
		_crewLbl.Bottom = -2f;
		_crewLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_crewLbl.AutoSize.Anchor = new Vector2(1f, 0f);
		_crewLbl.TextRenderer.FontSize = 20;
		_crewLbl.TextRenderer.HAlignment = HAlignment.Right;
		_crewLbl.TextRenderer.VAlignment = VAlignment.Bottom;
		_crewLbl.TextRenderer.InternalLineAlignment = VAlignment.Bottom;
		crewBedsLeftBox.AddChild(_crewLbl);
		_bedsLbl = new Label();
		_bedsLbl.PercentileRect = new Rect(100f, 50f, 0f, 50f);
		_bedsLbl.Top = 2f;
		_bedsLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_bedsLbl.AutoSize.Anchor = new Vector2(1f, 0f);
		_bedsLbl.TextRenderer.FontSize = 20;
		_bedsLbl.TextRenderer.HAlignment = HAlignment.Right;
		_bedsLbl.TextRenderer.VAlignment = VAlignment.Top;
		_bedsLbl.TextRenderer.InternalLineAlignment = VAlignment.Top;
		crewBedsLeftBox.AddChild(_bedsLbl);
		SimpleBox crewBedsRightBox = new SimpleBox();
		crewBedsRightBox.NineSlice.Flags = NineSliceFlags.None;
		crewBedsRightBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		crewBedsBox.AddChild(crewBedsRightBox);
		Label crewLbl = new Label();
		crewLbl.PercentileRect = new Rect(0f, 0f, 0f, 50f);
		crewLbl.Bottom = -2f;
		crewLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		crewLbl.TextProvider = Strings.KeyString("CommWindow/Crew");
		crewLbl.TextRenderer.Color = Color.Gray;
		crewLbl.TextRenderer.HAlignment = HAlignment.Left;
		crewLbl.TextRenderer.VAlignment = VAlignment.Bottom;
		crewLbl.TextRenderer.InternalLineAlignment = VAlignment.Bottom;
		crewBedsRightBox.AddChild(crewLbl);
		Label bedsLbl = new Label();
		bedsLbl.PercentileRect = new Rect(0f, 50f, 0f, 50f);
		bedsLbl.Top = 2f;
		bedsLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		bedsLbl.TextProvider = Strings.KeyString("CommWindow/Beds");
		bedsLbl.TextRenderer.Color = Color.Gray;
		bedsLbl.TextRenderer.HAlignment = HAlignment.Left;
		bedsLbl.TextRenderer.VAlignment = VAlignment.Top;
		bedsLbl.TextRenderer.InternalLineAlignment = VAlignment.Top;
		crewBedsRightBox.AddChild(bedsLbl);
		ShipIconButton callerLogo = new ShipIconButton(game, Caller, () => WidgetRules.Instance.Label.TextRenderer.Color);
		callerLogo.Width = 32f;
		callerLogo.InflateLogo = new Borders(3f);
		callerLogo.StateNormalNineSlice.Flags = NineSliceFlags.None;
		callerLogo.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
		callerLogo.StatePressedNineSlice.Flags = NineSliceFlags.None;
		callerLogo.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		callerLogo.SelfInputActive = false;
		crewBedsBox.AddChild(callerLogo);
		MenuSeparator separator = new MenuSeparator();
		separator.PercentileRect = new Rect(0f, 50f, 100f, 0f);
		separator.Top = -1f;
		separator.Bottom = 1f;
		separator.Right = 0f - callerLogo.Width - crewBedsBox.Children.WidgetPadding.X;
		separator.AutoSize.IgnoreForParentAutoSize = true;
		separator.IgnoreInLayout = true;
		crewBedsBox.AddChild(separator);
		pageBox.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Called every frame to update the state of this CommHireTab.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		using TempHashSet<CrewSoul> toRemove = TempHashSet<CrewSoul>.Alloc(_crewItemsBySoul.Keys);
		if (Callee.AI != null)
		{
			foreach (AICommsModule module in Callee.AI.CommsModules)
			{
				if (!(module is AICrewProviderModule crewModule))
				{
					continue;
				}
				foreach (CrewSoul crew in crewModule.CrewForHire)
				{
					ShipCrew shipCrew = crew.ShipCrew;
					if (shipCrew == null || shipCrew.HasAirlockAccess)
					{
						toRemove.Remove(crew);
						if (!_crewItemsBySoul.ContainsKey(crew))
						{
							CrewItem item = new CrewItem(this, crew);
							_pageBox.Children.Add(item);
							_crewItemsBySoul.Add(crew, item);
						}
					}
				}
			}
		}
		foreach (CrewSoul crew2 in toRemove)
		{
			_crewItemsBySoul.Remove(crew2, out CrewItem item2);
			item2.RenderingDeactivated += delegate
			{
				_pageBox.Children.Remove(item2);
			};
			item2.SelfActive = false;
		}
		_pageBox.Children.Sort();
		CareerGameModeManager gameMode = (CareerGameModeManager)Game.Mode;
		int curFame = gameMode.PlayerFame;
		int curCrew = gameMode.GetTotalPlayerCrew(Game.LocalPlayerIndex);
		int maxCrew = gameMode.GetCurrentMaxCrew();
		int remainingCapacity = Caller.Crew.RemainingCrewCapacity;
		int playerMoney = Game.LocalPlayerSpendableMoney;
		int autoHireCount = 0;
		int autoHireCost = 0;
		int hasFameCount = 0;
		int availableCrew = 0;
		int killed = (Game.Mode.AllowDebt ? Caller.Crew.KilledCrew : 0);
		bool hasKilled = killed > 0;
		int index = 0;
		bool isWithinDistance = Caller.DetWorldBoundingCircle.DistanceTo(Callee.DetWorldBoundingCircle) <= GameApp.Rules.Crew.LoseHomeShipWarningDistance;
		foreach (Widget widget in _pageBox.Children)
		{
			if (!(widget is CrewItem { SelfActive: not false } item3))
			{
				continue;
			}
			int? minFame = gameMode.GetFamePrereq(curCrew + index + 1);
			bool hasFame = minFame <= curFame;
			int individualCost = GetHireCost(Game, item3.Crew, curCrew + 1, maxCrew);
			item3.Update(minFame, hasFame, individualCost, hasKilled, isWithinDistance);
			if (isWithinDistance)
			{
				availableCrew++;
				if (hasFame)
				{
					hasFameCount++;
					int incrementalCost = GetHireCost(Game, item3.Crew, curCrew + index + 1, maxCrew);
					if (remainingCapacity > 0 && (playerMoney >= incrementalCost || killed > 0))
					{
						autoHireCount++;
						remainingCapacity--;
						killed--;
						playerMoney -= incrementalCost;
						autoHireCost += incrementalCost;
					}
				}
			}
			index++;
		}
		_autoHireBtn.SelfActive = isWithinDistance;
		_tooFarLbl.SelfActive = !isWithinDistance;
		if (_autoHireBtn.SelfActive)
		{
			if (autoHireCount <= 0)
			{
				_autoHireBtn.SelfInputActive = false;
				_autoHireBtn.Text = Strings.GetText("CommWindow/AutoHireNone");
			}
			else
			{
				_autoHireBtn.SelfInputActive = true;
				_autoHireBtn.Text = Strings.FormatText("CommWindow/AutoHireFmt", autoHireCount, autoHireCost.ToXmlCostString(Game));
			}
		}
		if (availableCrew == hasFameCount)
		{
			_fameCountLbl.Text = Strings.FormatText("CommWindow/CountFmt", curFame, hasFameCount, Callee.Metadata.XmlShipName);
		}
		else
		{
			_fameCountLbl.Text = Strings.FormatText("CommWindow/FameAndCountFmt", curFame, hasFameCount, Callee.Metadata.XmlShipName, gameMode.GetNextFamePrereq(curCrew + hasFameCount)?.ToString() ?? "<img name='fame' colored='true'/>");
		}
		_crewLbl.Text = Caller.Crew.Assigned.Count.ToString("n0");
		_bedsLbl.Text = Caller.Crew.TotalCrewCapacity.ToString("n0");
		_bedsLbl.TextRenderer.Color = ((Caller.Crew.RemainingCrewCapacity > 0) ? Label.Default.TextRenderer.Color : WidgetRules.Instance.BadTextColor);
	}

	/// <summary>
	/// Called when the player clicks to auto-hire as many crew as possible.
	/// </summary>
	private async void OnAutoHireClicked(object? sender, EventArgs e)
	{
		MPHireCrewInput mpInput = new MPHireCrewInput(Callee, Caller);
		CareerGameModeManager gameMode = (CareerGameModeManager)Game.Mode;
		int curCrew = gameMode.GetTotalPlayerCrew(Game.LocalPlayerIndex);
		int remainingCapacity = Caller.Crew.RemainingCrewCapacity;
		int playerMoney = Game.LocalPlayerSpendableMoney;
		int totalCost = 0;
		int playerFame = ((CareerGameModeManager)Game.Mode).PlayerFame;
		int maxCrew = gameMode.GetCurrentMaxCrew();
		int killed = (Game.Mode.AllowDebt ? Caller.Crew.KilledCrew : 0);
		List<(CrewSource, int)> sources = GetAvailableSources(Caller);
		for (int i = 0; i < _pageBox.Children.Count; i++)
		{
			CrewItem item = (CrewItem)_pageBox.Children[i];
			if (remainingCapacity <= 0 || item.Crew.HomeShip?.AI == null || !(playerFame >= gameMode.GetFamePrereq(curCrew + i + 1)))
			{
				continue;
			}
			int cost = GetHireCost(Game, item.Crew, curCrew + i + 1, maxCrew);
			if (playerMoney >= cost + totalCost || killed > 0)
			{
				CrewSource source = GetReachableCrewSource(sources, item.Crew);
				if (source == null)
				{
					Game.Gui.PlayErrorSound();
					OneButtonDialog.Show(Strings.GetText("CommWindow/NoPathToBed"));
					break;
				}
				mpInput.Crew.Add((item.Crew, source));
				remainingCapacity--;
				killed--;
				totalCost += cost;
			}
		}
		if (await Game.Gui.ValidateRehireDebt(totalCost, Caller))
		{
			Game.NetManager.EnqueueInput(mpInput);
		}
	}

	/// <summary>
	/// Returns the cost to hire the specified crew.
	/// </summary>
	private static int GetHireCost(GameRoot game, CrewSoul c, int totalCrew, int maxCrew)
	{
		foreach (AICommsModule module in c.HomeShip.AI.CommsModules)
		{
			if (module is AICrewProviderModule crewProvider && crewProvider.CrewForHire.Contains(c))
			{
				return crewProvider.GetHireCost(game, c.HomeShip, totalCrew, maxCrew);
			}
		}
		throw new InvalidOperationException("Cannot hire the specified crew.");
	}

	/// <summary>
	/// Returns all of the available crew sources on the specified ship, ordered by highest assignment priority first.
	/// </summary>
	private static List<(CrewSource Source, int Capacity)> GetAvailableSources(Ship ship)
	{
		List<(CrewSource, int)> ret = new List<(CrewSource, int)>();
		foreach (CrewSource source in CrewSource.GetAllOnShip(ship))
		{
			int capacity = source.RemainingCapacity;
			if (capacity > 0)
			{
				ret.Add((source, capacity));
			}
		}
		ret.Sort(((CrewSource Source, int Capacity) s1, (CrewSource Source, int Capacity) s2) => s2.Source.Role.AssignmentPriority.CompareTo(s1.Source.Role.AssignmentPriority));
		return ret;
	}

	/// <summary>
	/// Returns the crew source to which the specified crew should be assigned, or null if none can be reached.
	/// </summary>
	private static CrewSource? GetReachableCrewSource(List<(CrewSource Source, int Capacity)> allSources, CrewSoul c)
	{
		for (int i = 0; i < allSources.Count; i++)
		{
			var (source, capacity) = allSources[i];
			if (capacity > 0 && c.HasPathTo(source))
			{
				allSources[i] = (source, capacity - 1);
				return source;
			}
		}
		return null;
	}
}

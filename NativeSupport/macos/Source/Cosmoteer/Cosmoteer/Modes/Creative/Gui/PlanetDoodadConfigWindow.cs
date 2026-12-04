using System;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// Allows the player to configure the settings of a planet doodad.
/// </summary>
internal class PlanetDoodadConfigWindow : QuickWindowBox
{
	/// <summary>
	/// Sets the style of a planet doodad.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetPlanetDoodadStyle")]
	public class MPSetPlanetDoodadStyleInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the planet doodad whose style is being changed.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Gets the new style of the planet doodad.
		/// </summary>
		[Serialize]
		public ID<DoodadRules> Style { get; private set; }

		/// <summary>
		/// Creates a new MPSetPlanetDoodadStyleInput that sets the specified planet doodad's style to the specified value.
		/// </summary>
		public MPSetPlanetDoodadStyleInput(ObjectID doodadID, ID<DoodadRules> style)
		{
			DoodadID = doodadID;
			Style = style;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			if (game.Sim.Doodads[DoodadID] is PlanetDoodad planet)
			{
				planet.Style = new MPValue<ID<DoodadRules>>(Style, planet.Style.Confirmed);
			}
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is PlanetDoodad planet)
			{
				planet.Style = new MPValue<ID<DoodadRules>>(Style);
			}
		}
	}

	/// <summary>
	/// Sets the generation seed of a planet doodad.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetPlanetDoodadSeed")]
	public class MPSetPlanetDoodadSeedInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the planet doodad whose seed is being changed.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Gets the new seed of the planet doodad.
		/// </summary>
		[Serialize]
		public uint Seed { get; private set; }

		/// <summary>
		/// Creates a new MPSetPlanetDoodadSeedInput that sets the specified planet doodad's seed to the specified value.
		/// </summary>
		public MPSetPlanetDoodadSeedInput(ObjectID doodadID, uint seed)
		{
			DoodadID = doodadID;
			Seed = seed;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			if (game.Sim.Doodads[DoodadID] is PlanetDoodad planet)
			{
				planet.Seed = new MPValue<uint>(Seed, planet.Seed.Confirmed);
			}
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is PlanetDoodad planet)
			{
				planet.Seed = new MPValue<uint>(Seed);
			}
		}
	}

	/// <summary>
	/// Sets the distance of a planet doodad from the gameplay plane.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetPlanetDoodadDistance")]
	public class MPSetPlanetDoodadDistanceInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the planet doodad whose distance is being changed.
		/// </summary>
		[Serialize]
		public ObjectID DoodadID { get; private set; }

		/// <summary>
		/// Gets the new distance of the planet doodad.
		/// </summary>
		[Serialize]
		public float Distance { get; private set; }

		/// <summary>
		/// Creates a new MPSetPlanetDoodadDistanceInput that sets the specified planet doodad's distance to the specified value.
		/// </summary>
		public MPSetPlanetDoodadDistanceInput(ObjectID doodadID, float distance)
		{
			DoodadID = doodadID;
			Distance = distance;
		}

		/// <summary>
		/// Called immediately upon enqueuing an input to execute any local-side player feedback.
		/// </summary>
		public override void ExecuteLocalImmediate(GameRoot game)
		{
			if (game.Sim.Doodads[DoodadID] is PlanetDoodad planet)
			{
				planet.Distance = new MPValue<float>(Distance, planet.Distance.Confirmed);
			}
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (game.Sim.Doodads[DoodadID] is PlanetDoodad planet)
			{
				planet.Distance = new MPValue<float>(Distance);
			}
		}
	}

	private readonly GameRoot _game;

	private readonly PlanetDoodad _doodad;

	/// <summary>
	/// Creates a new PlanetDoodadConfigWindow for the specified PlanetDoodad.
	/// </summary>
	public PlanetDoodadConfigWindow(GameRoot game, PlanetDoodad doodad)
		: base(null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (doodad == null)
		{
			throw new ArgumentNullException("doodad");
		}
		_game = game;
		_doodad = doodad;
		CopySettingsFrom(WidgetRules.Instance.FixedWindowBox);
		TitleTextProvider = Strings.KeyString("CreativeMode/PlanetConfig/Title");
		Width = 400f;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		ResizeController.SelfActive = false;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		ChildMask.CopySettingsFrom(WidgetRules.Instance.MaskedLayoutBox.ChildMask);
		QuickWidgetManager.Callback = OnQuickGui;
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
		game.MapShown += OnCloseClicked;
	}

	/// <summary>
	/// Called to generate the user interface.
	/// </summary>
	private void OnQuickGui(QuickGui gui)
	{
		if (_doodad.Sim != _game.Sim)
		{
			SelfActive = false;
			return;
		}
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		using (gui.LayoutRegion(null, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.BorderPadding(10f, 0f, 0f, 0f)))
		{
			gui.Label(Strings.GetText("CreativeMode/PlanetConfig/Style"), QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.PercentileWidth(30f));
			using TempList<ID<DoodadRules>> styles = TempList<ID<DoodadRules>>.Alloc();
			using TempList<string> styleNames = TempList<string>.Alloc();
			foreach (PlanetDoodadRules pdr in GameApp.Rules.Doodads.OfType<PlanetDoodadRules>())
			{
				if (pdr.DescriptionKey == null)
				{
					throw new Exception($"Planet doodad '{pdr.ID}' does not have a {"DescriptionKey"}.");
				}
				styles.Add(pdr.ID);
				styleNames.Add(pdr.DescriptionKey.ToString());
			}
			int index = styles.IndexOf(_doodad.Style.Displayed);
			int newIndex = gui.DropList(styleNames, index, QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f));
			if (newIndex != index)
			{
				_game.NetManager.EnqueueInput(new MPSetPlanetDoodadStyleInput(_doodad.UniqueID, styles[newIndex]));
			}
		}
		using (gui.LayoutRegion(null, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.BorderPadding(10f, 0f, 10f, 0f)))
		{
			gui.Label(Strings.GetText("CreativeMode/PlanetConfig/Seed"), QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.PercentileWidth(30f));
			uint newSeed = gui.UInt32EditField(_doodad.Seed.Displayed, QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f), QuickWidgetModifiers.BlockOtherInputWhileFocused);
			if (gui.Button(Strings.GetText("CreativeMode/PlanetConfig/Random"), QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.AutoWidthPadding(10f)))
			{
				newSeed = App.Rand.UInt32();
			}
			if (newSeed != _doodad.Seed.Displayed)
			{
				_game.NetManager.EnqueueInput(new MPSetPlanetDoodadSeedInput(_doodad.UniqueID, newSeed));
			}
		}
		if (_doodad.Rules.DistanceRange.Min.Equals(_doodad.Rules.DistanceRange.Max))
		{
			return;
		}
		using (gui.LayoutRegion(null, QuickWidgetModifiers.Height(32f), QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.BorderPadding(10f, 0f, 0f, 0f)))
		{
			gui.Label(Strings.GetText("CreativeMode/PlanetConfig/Distance"), QuickWidgetModifiers.Dock(DockMode.Left), QuickWidgetModifiers.PercentileWidth(30f));
			float newDist = gui.HorizontalSlider(_doodad.Distance.Displayed, QuickWidgetModifiers.MinValue(_doodad.Rules.DistanceRange.Min), QuickWidgetModifiers.MaxValue(_doodad.Rules.DistanceRange.Max), QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f));
			if (!newDist.Equals(_doodad.Distance.Displayed))
			{
				_game.NetManager.EnqueueInput(new MPSetPlanetDoodadDistanceInput(_doodad.UniqueID, newDist));
			}
		}
	}
}

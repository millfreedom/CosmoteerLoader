using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Generators.Ships.Editor;

/// <summary>
/// An editor that allows a ShipGenerator to be edited.
/// </summary>
internal class ShipGeneratorEditor : QuickWindowBox
{
	private readonly ShipGenerator _generator;

	private readonly EditorFactory _editorFactory = new EditorFactory();

	private readonly FastRand _rand = new FastRand();

	private ulong _seed;

	private bool _incrementSeed = true;

	private bool _showGenerationSteps;

	private const float STEPS_PER_SECOND = 50f;

	/// <summary>
	/// Gets the GameRoot that owns this ShipGeneratorEditor.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Creates a new ShipGeneratorEditor.
	/// </summary>
	public ShipGeneratorEditor(GameRoot game, ShipGenerator generator, ITextProvider? titleText)
		: base(null)
	{
		ShipGeneratorEditor shipGeneratorEditor = this;
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (generator == null)
		{
			throw new ArgumentNullException("generator");
		}
		Game = game;
		_generator = generator;
		Size = new IntVector2(500, 500);
		TitleTextProvider = titleText;
		BoundsProvider = game.Gui.RootWidget;
		Button generateButton = new Button();
		generateButton.Text = " GENERATE! ";
		generateButton.DockMode = DockMode.Right;
		generateButton.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		generateButton.ToolTips.InputDisabledText = "Must select one or more ships to replace with a generated ship.";
		generateButton.Clicked += OnGenerateClicked;
		TitleBox.DockedChildren.Add(generateButton);
		generateButton.BeforeFrameInput += delegate
		{
			generateButton.SelfInputActive = shipGeneratorEditor.Sim.PlayerInput.SelectedShips.Count > 0;
		};
		MenuCategory optionsMenu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown)
		{
			DockMode = DockMode.Right
		};
		TitleBox.DockedChildren.Add(optionsMenu);
		optionsMenu.MenuBox.Components.Add(new QuickWidgetManager(OnOptionsMenuGui, optionsMenu.MenuBox));
		QuickWidgetManager quickWidgetManager = QuickWidgetManager;
		quickWidgetManager.Callback = (QuickGuiCallback)Delegate.Combine(quickWidgetManager.Callback, new QuickGuiCallback(OnEditorGui));
	}

	/// <summary>
	/// Called to generate the quick-mode GUI for the options menu.
	/// </summary>
	private void OnOptionsMenuGui(QuickGui gui)
	{
		gui.MenuToggleItem(ToggleButton.Style.Check, "Show Steps", ref _showGenerationSteps);
		gui.MenuToggleItem(ToggleButton.Style.Check, "Auto Increment Seed", ref _incrementSeed);
		using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(150f), QuickWidgetModifiers.MaxAutoWidth(150f)))
		{
			gui.Label(" Seed: ", QuickWidgetModifiers.PercentileWidth(40f), QuickWidgetModifiers.TextAlignLeft);
			gui.UInt64EditField(ref _seed, QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.PercentileWidth(60f));
		}
		gui.MenuSeparator();
		if (gui.MenuItem("Save"))
		{
			_generator.Save();
		}
	}

	/// <summary>
	/// Called to generate the quick-mode GUI for the ship generator.
	/// </summary>
	private void OnEditorGui(QuickGui gui)
	{
		using (DataStack.PushStackFrame(_generator.ShipRules))
		{
			gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			int? deleteIndex = null;
			(int, int)? swapIndices = null;
			for (int i = 0; i < _generator.Stages.Count; i++)
			{
				GeneratorStage stage = _generator.Stages[i];
				ContextMenuRef contextMenu = null;
				bool open;
				using (gui.ContextMenu(out contextMenu, out open))
				{
					if (open)
					{
						stage.IsEnabled = gui.MenuToggleItem(ToggleButton.Style.Check, "Enabled", stage.IsEnabled);
						gui.MenuSeparator();
						if (gui.MenuItem("Delete"))
						{
							deleteIndex = i;
						}
						if (i > 0 && gui.MenuItem("Move Up"))
						{
							swapIndices = (i, i - 1);
						}
						if (i < _generator.Stages.Count - 1 && gui.MenuItem("Move Down"))
						{
							swapIndices = (i, i + 1);
						}
					}
				}
				string pathRoot = stage.GetHashCode().ToString();
				QuickVar<bool> expanded = gui.GetVariable<bool>(pathRoot + ".expanded");
				using (gui.LayoutRegion(null, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.DisableAutoHeight))
				{
					string text = $"<b>{stage.Name}</b> <gray>({stage.GetType().Name})</gray>";
					gui.Label(text, QuickWidgetModifiers.PercentileRect(0f, 0f, 100f, 100f), QuickWidgetModifiers.XmlFormatting, QuickWidgetModifiers.TextAlignLeft, contextMenu, EditorHelpers.ContextMenuTooltip, stage.IsEnabled ? null : QuickWidgetModifiers.ColorScale(new Color(1f, 1f, 1f, 0.5f)));
					if (gui.Button(expanded ? "-" : "+", QuickWidgetModifiers.Width(28f), QuickWidgetModifiers.Dock(DockMode.Right)))
					{
						expanded.Value = !expanded;
					}
				}
				if ((bool)expanded)
				{
					using SerialState state = SerialState.BeginOperation();
					state.SetCustomObject(_generator);
					_editorFactory.OnEditorGui(gui, null, stage, pathRoot);
				}
				gui.HorizontalDivider();
			}
			using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f)))
			{
				List<Type> subclasses = new List<Type>(EditorHelpers.GetInstantiatableSubclassesOf(typeof(GeneratorStage)));
				List<string> subclassNames = new List<string>(subclasses.Select((Type subclass) => subclass.Name));
				QuickVar<string> selectedNewInstanceType = gui.GetVariable("newStageType", subclassNames[0]);
				int selectedIndex = ((selectedNewInstanceType.Value != null) ? subclassNames.IndexOf(selectedNewInstanceType.Value) : (-1));
				if (gui.Button(" New ", QuickWidgetModifiers.AutoWidth))
				{
					using SerialState state2 = SerialState.BeginOperation();
					state2.SetCustomObject(_generator);
					_generator.Stages.Add((GeneratorStage)EditorHelpers.CreateNewInstanceOf(subclasses[selectedIndex], returnNullOnFailure: false));
				}
				gui.DropList(subclassNames, ref selectedIndex, QuickWidgetModifiers.Width(300f));
				selectedNewInstanceType.Value = ((selectedIndex >= 0) ? subclassNames[selectedIndex] : null);
			}
			if (deleteIndex.HasValue)
			{
				_generator.Stages.RemoveAt(deleteIndex.Value);
			}
			else if (swapIndices.HasValue)
			{
				int index1 = swapIndices.Value.Item1;
				int index2 = swapIndices.Value.Item2;
				List<GeneratorStage> stages = _generator.Stages;
				int index3 = index1;
				List<GeneratorStage> stages2 = _generator.Stages;
				int index4 = index2;
				GeneratorStage value = _generator.Stages[index2];
				GeneratorStage value2 = _generator.Stages[index1];
				stages[index3] = value;
				stages2[index4] = value2;
			}
		}
	}

	/// <summary>
	/// Called when the generate button is clicked.
	/// </summary>
	private void OnGenerateClicked(object? sender, EventArgs eventArgs)
	{
		if (!_generator.IsValid)
		{
			return;
		}
		if (_incrementSeed)
		{
			_seed++;
		}
		_rand.Reseed(_seed);
		foreach (Ship ship in new List<Ship>(Sim.PlayerInput.SelectedShips))
		{
			Vector2 oldShipCenter = ship.WorldCenter;
			Sim.Ships.Remove(ship, dispose: true, handleLostShip: false);
			Sim.PlayerInput.DeselectShip(ship);
			Ship newShip = new Ship(_generator.ShipRules, Strings.GetText("Misc/DefaultShipName"), GetShipPlayerIndex());
			newShip.Location = ship.Location;
			if (_showGenerationSteps)
			{
				GenerateShipOverTime(newShip);
			}
			else
			{
				_generator.GenerateShipInstantly(newShip, _rand, createPhysical: true, initializeToMax: true);
				newShip.WorldCenter = oldShipCenter;
			}
			Sim.Ships.Add(newShip, giveDefaultCommand: true);
			Sim.PlayerInput.SelectShip(newShip);
		}
	}

	/// <summary>
	/// Randomly generates a ship over several seconds depending on how large the ship is.
	/// </summary>
	private async void GenerateShipOverTime(Ship ship)
	{
		SelfInputActive = false;
		bool wasPaused = Sim.IsPaused.Displayed;
		Sim.IsPaused = new MPValue<bool>(value: true);
		Time curTimeAvailable = 0f;
		Time timePerPart = 0.02f;
		GeneratorProgress progress = _generator.GenerateShipInSteps(ship, _rand, createPhysical: true, initializeToMax: true, builtByPlayer: true);
		while (!progress.IsFinished)
		{
			progress.Generate(1);
			curTimeAvailable -= timePerPart;
			for (; curTimeAvailable <= 0f; curTimeAvailable += App.Clock.DeltaTime)
			{
				await Sim.UntilUpdate();
			}
		}
		Sim.IsPaused = new MPValue<bool>(wasPaused);
		SelfInputActive = true;
	}

	/// <summary>
	/// Returns the player index of the ship to be created.
	/// </summary>
	protected int GetShipPlayerIndex()
	{
		int localPlayerIndex = Game.LocalPlayerIndex;
		if (localPlayerIndex < 0)
		{
			return 0;
		}
		return localPlayerIndex;
	}
}

using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Collections;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// A user interface to setup auto-building of ships.
/// </summary>
internal class AutoBuilder : QuickWindowBox
{
	/// <summary>
	/// Stores the savable configuration for the auto-builder.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class ConfigState
	{
		[Serialize(Optional = true)]
		public Part? StartingPart;

		[Serialize(Optional = true)]
		public Time Delay = 0f;

		[Serialize(Optional = true)]
		public Time Duration = 10f;

		[Serialize(Optional = true)]
		public BuildOrder BuildOrder;

		[Serialize(Optional = true, ReadContentOnly = true)]
		public PerlinNoise2D BuildOrderNoise = new PerlinNoise2D
		{
			GridSize = new Vector2(0.1f, 0.1f)
		};

		[Serialize(Optional = true)]
		public bool DepthFirst;

		[Serialize(Optional = true)]
		public bool SelfDestruct;

		[Serialize(Optional = true)]
		public Time SelfDestructDelay;

		[Serialize(Optional = true)]
		public Time SelfDestructDuration = 5f;

		[Serialize(Optional = true)]
		public bool SelfDestructAllParts;

		[Serialize(Optional = true)]
		public bool GoWhenUnpaused;
	}

	/// <summary>
	/// Determines the order in which parts will be built (restricted by contiguity).
	/// </summary>
	public enum BuildOrder
	{
		Random,
		Nearest,
		Farthest,
		Outer,
		Inner,
		LeftToRight,
		RightToLeft,
		TopToBottom,
		BottomToTop,
		Cheap,
		Expensive,
		PerlinNoise
	}

	private readonly GameRoot _game;

	private readonly EditorFactory _ef = new EditorFactory();

	private bool _isBuilding;

	/// <summary>
	/// Gets the current savable configuration state for the auto-builder.
	/// </summary>
	public ConfigState Config
	{
		get
		{
			CreativeSimModeManager mode = (CreativeSimModeManager)_game.Sim.Mode;
			return mode.AutoBuilderConfig ?? (mode.AutoBuilderConfig = new ConfigState());
		}
	}

	/// <summary>
	/// Creates a new AutoBuilder.
	/// </summary>
	public AutoBuilder(GameRoot game)
		: base(null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		TitleTextProvider = Strings.KeyString("CreativeMode/AutoBuilder/Title");
		BoundsProvider = game.Gui.RootWidget;
		Children.BorderPadding = new Borders(5f);
		Children.WidgetPadding = new Vector2(5f, 5f);
		QuickWidgetManager quickWidgetManager = QuickWidgetManager;
		quickWidgetManager.Callback = (QuickGuiCallback)Delegate.Combine(quickWidgetManager.Callback, new QuickGuiCallback(OnEditorGui));
		game.SwitchingSimulation += OnSwitchingSimulation;
		game.SwitchedSimulation += OnSwitchedSimulation;
		if (game.Sim != null)
		{
			OnSwitchedSimulation(null, null);
		}
		WidgetRules.AddDialogTweens(this);
		game.MapShown += OnCloseClicked;
	}

	/// <summary>
	/// Performs the ship auto-build.
	/// </summary>
	private async void DoAutoBuild()
	{
		Part initPart = Config.StartingPart;
		if (initPart == null || !initPart.ExistsInSim(_game.Sim))
		{
			return;
		}
		Ship ship = initPart.Ship;
		if (ship == null || !ship.ExistsInSim(_game.Sim))
		{
			return;
		}
		_isBuilding = true;
		List<Part> buildList = new List<Part>(ship.Parts.Where((Part p) => p != initPart));
		SortBuildList(buildList, initPart, ship);
		foreach (Part part in buildList)
		{
			ship.Parts.RemovePart(part, PartsManager.CrewAction.Delete, destroyed: false, removeDoors: true, (PartReplacementInfo?)null);
		}
		await App.Clock.UntilElapsed(Config.Delay);
		Time startTime = App.Clock.Time;
		Time endTime = startTime + Config.Duration;
		int lastAddIndex = -1;
		int totalParts = buildList.Count;
		Part lastBuiltPart = initPart;
		while (App.Clock.Time < endTime)
		{
			float t = Mathx.InverseLerp(startTime, endTime, App.Clock.Time);
			int index = Mathx.Lerp(0, totalParts - 1, t);
			AddParts(ship, buildList, index - lastAddIndex, ref lastBuiltPart);
			lastAddIndex = index;
			await _game.UntilUpdate();
		}
		AddParts(ship, buildList, totalParts - 1 - lastAddIndex, ref lastBuiltPart);
		if (Config.SelfDestruct)
		{
			await App.Clock.UntilElapsed(Config.SelfDestructDelay);
			ship.SelfDestruct(Config.SelfDestructDuration, Config.SelfDestructAllParts);
		}
		_isBuilding = false;
	}

	/// <summary>
	/// Sorts the build list according to the build order.
	/// </summary>
	private void SortBuildList(List<Part> buildList, Part initPart, Ship ship)
	{
		switch (Config.BuildOrder)
		{
		case BuildOrder.Random:
			App.Rand.RandomizeOrder(buildList);
			break;
		case BuildOrder.Nearest:
			buildList.Sort((Part p1, Part p2) =>
			{
				float num = p1.LocalCenter.DistanceSquaredTo(initPart.LocalCenter);
				float value = p2.LocalCenter.DistanceSquaredTo(initPart.LocalCenter);
				return num.CompareTo(value);
			});
			break;
		case BuildOrder.Farthest:
			buildList.Sort((Part p1, Part p2) =>
			{
				float value = p1.LocalCenter.DistanceSquaredTo(initPart.LocalCenter);
				return p2.LocalCenter.DistanceSquaredTo(initPart.LocalCenter).CompareTo(value);
			});
			break;
		case BuildOrder.Outer:
		{
			Dictionary<Part, int> distMap = _GetEdgeDistanceMap();
			buildList.Sort((Part p1, Part p2) =>
			{
				float num = distMap[p1];
				float value = distMap[p2];
				return num.CompareTo(value);
			});
			break;
		}
		case BuildOrder.Inner:
		{
			Dictionary<Part, int> distMap2 = _GetEdgeDistanceMap();
			buildList.Sort((Part p1, Part p2) =>
			{
				float value = distMap2[p1];
				return ((float)distMap2[p2]).CompareTo(value);
			});
			break;
		}
		case BuildOrder.LeftToRight:
			buildList.Sort((Part p1, Part p2) =>
			{
				float num = p1.PhysicalRect.Left;
				float value = p2.PhysicalRect.Left;
				return num.CompareTo(value);
			});
			break;
		case BuildOrder.RightToLeft:
			buildList.Sort((Part p1, Part p2) =>
			{
				float value = p1.PhysicalRect.Right;
				return ((float)p2.PhysicalRect.Right).CompareTo(value);
			});
			break;
		case BuildOrder.TopToBottom:
			buildList.Sort((Part p1, Part p2) =>
			{
				float num = p1.PhysicalRect.Top;
				float value = p2.PhysicalRect.Top;
				return num.CompareTo(value);
			});
			break;
		case BuildOrder.BottomToTop:
			buildList.Sort((Part p1, Part p2) =>
			{
				float value = p1.PhysicalRect.Bottom;
				return ((float)p2.PhysicalRect.Bottom).CompareTo(value);
			});
			break;
		case BuildOrder.PerlinNoise:
			buildList.Sort((Part p1, Part p2) =>
			{
				float value = Config.BuildOrderNoise.GetValue(p1.LocalCenter);
				float value2 = Config.BuildOrderNoise.GetValue(p2.LocalCenter);
				return value.CompareTo(value2);
			});
			break;
		case BuildOrder.Cheap:
			buildList.Sort((Part p1, Part p2) =>
			{
				float num = p1.Rules.Cost;
				float value = p2.Rules.Cost;
				return num.CompareTo(value);
			});
			break;
		case BuildOrder.Expensive:
			buildList.Sort((Part p1, Part p2) =>
			{
				float value = p1.Rules.Cost;
				return ((float)p2.Rules.Cost).CompareTo(value);
			});
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		Dictionary<Part, int> _GetEdgeDistanceMap()
		{
			Dictionary<Part, int> ret = new Dictionary<Part, int>();
			foreach (Part part in buildList)
			{
				ret.Add(part, GetDistToEdge(part, ship));
			}
			return ret;
		}
	}

	/// <summary>
	/// Returns the specified part's distance to the ship's edge.
	/// </summary>
	private static int GetDistToEdge(Part part, Ship ship)
	{
		TempHashSet<IntVector2> usedCells = TempHashSet<IntVector2>.Alloc();
		TempHashSet<IntVector2> nextCells;
		try
		{
			using TempHashSet<IntVector2> curCells = TempHashSet<IntVector2>.Alloc();
			nextCells = TempHashSet<IntVector2>.Alloc();
			try
			{
				curCells.AddRange(part.PhysicalRect);
				int dist = 0;
				while (true)
				{
					usedCells.AddRange(curCells);
					foreach (IntVector2 item in curCells)
					{
						IntVector2 cell = item;
						if (ship.Parts[cell, PartRectType.Physical] == null)
						{
							return dist;
						}
						_QueueCell(cell + new IntVector2(-1, 0));
						_QueueCell(cell + new IntVector2(1, 0));
						_QueueCell(cell + new IntVector2(0, -1));
						_QueueCell(cell + new IntVector2(0, 1));
					}
					curCells.Clear();
					curCells.AddRange(nextCells);
					nextCells.Clear();
					dist++;
				}
			}
			finally
			{
				if (nextCells != null)
				{
					((IDisposable)nextCells).Dispose();
				}
			}
		}
		finally
		{
			if (usedCells != null)
			{
				((IDisposable)usedCells).Dispose();
			}
		}
		void _QueueCell(IntVector2 item)
		{
			if (!usedCells.Contains(item))
			{
				nextCells.Add(item);
			}
		}
	}

	/// <summary>
	/// Adds the specified number of parts from the build list to the ship.
	/// </summary>
	private void AddParts(Ship ship, List<Part> buildList, int count, ref Part lastBuiltPart)
	{
		for (int i = 0; i < count; i++)
		{
			Part part = GetNextAddPart(ship, buildList, lastBuiltPart);
			ship.Parts.AddPart(part);
			lastBuiltPart = part;
			foreach (BlueprintDoor bd in part.MatchingBlueprintPart.GetBlueprintDoors())
			{
				if (ship.Doors.CanAddDoorAt(bd.Location))
				{
					ship.Doors.AddDoor(new Door(bd.Rules, bd.Location, DoorFlags.None));
				}
			}
		}
		ship.Crew.AdjustCrewPopulation();
		ship.InitializeToMax();
	}

	/// <summary>
	/// Returns the first part in the build list that is legal to be added.
	/// </summary>
	private Part GetNextAddPart(Ship ship, List<Part> buildList, Part lastBuiltPart)
	{
		if (Config.DepthFirst)
		{
			int lowestDist = int.MaxValue;
			int closestIndex = -1;
			for (int i = 0; i < buildList.Count; i++)
			{
				Part part = buildList[i];
				int dist = part.PhysicalRect.ManhattanDistanceTo(lastBuiltPart.PhysicalRect);
				if (dist < lowestDist && ship.Parts.IsNewPartContiguous(part))
				{
					closestIndex = i;
					lowestDist = dist;
				}
			}
			if (closestIndex >= 0)
			{
				Part part2 = buildList[closestIndex];
				buildList.RemoveAt(closestIndex);
				return part2;
			}
		}
		else
		{
			for (int j = 0; j < buildList.Count; j++)
			{
				Part part3 = buildList[j];
				if (ship.Parts.IsNewPartContiguous(part3))
				{
					buildList.RemoveAt(j);
					return part3;
				}
			}
		}
		throw new InvalidOperationException("No contiguous parts found.");
	}

	/// <summary>
	/// Called continuously to generate the camera helper GUI.
	/// </summary>
	private void OnEditorGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		if (Config.StartingPart != null && !Config.StartingPart.ExistsInSim(_game.Sim))
		{
			Config.StartingPart = null;
		}
		gui.Label(Strings.FormatText("CreativeMode/AutoBuilder/StartingPartFmt", Config.StartingPart?.Rules.NameKey.Text ?? "NONE"));
		bool canSet = _game.Sim.PlayerInput.GetSingleSelectedPart() != null;
		if (gui.Button(Strings.GetText("CreativeMode/AutoBuilder/SetStartingPart"), canSet ? null : QuickWidgetModifiers.InputDisabled))
		{
			Config.StartingPart = _game.Sim.PlayerInput.GetSingleSelectedPart();
		}
		using (gui.InlineLabelLayout(Strings.GetText("CreativeMode/AutoBuilder/Delay")))
		{
			Config.Delay = gui.DoubleEditField(Config.Delay);
		}
		using (gui.InlineLabelLayout(Strings.GetText("CreativeMode/AutoBuilder/Duration")))
		{
			Config.Duration = gui.DoubleEditField(Config.Duration);
		}
		using (gui.InlineLabelLayout(Strings.GetText("CreativeMode/AutoBuilder/BuildOrder")))
		{
			Config.BuildOrder = gui.EnumDropList(Config.BuildOrder, (BuildOrder v) => Strings.GetText($"CreativeMode/AutoBuilder/{v}"));
		}
		if (Config.BuildOrder == BuildOrder.PerlinNoise)
		{
			using (gui.BelowLabelLayout(Strings.GetText("CreativeMode/AutoBuilder/PerlinNoise")))
			{
				_ef.OnEditorGui(gui, null, Config.BuildOrderNoise);
			}
		}
		Config.DepthFirst = gui.ToggleButton(ToggleButton.Style.Check, Strings.GetText("CreativeMode/AutoBuilder/DepthFirst"), Config.DepthFirst);
		gui.ToggleButton(ToggleButton.Style.Check, Strings.GetText("CreativeMode/AutoBuilder/SelfDestruct"), ref Config.SelfDestruct);
		if (Config.SelfDestruct)
		{
			using (gui.InlineLabelLayout(Strings.GetText("CreativeMode/AutoBuilder/SelfDestructDelay")))
			{
				Config.SelfDestructDelay = gui.DoubleEditField(Config.SelfDestructDelay);
			}
			using (gui.InlineLabelLayout(Strings.GetText("CreativeMode/AutoBuilder/SelfDestructDuration")))
			{
				Config.SelfDestructDuration = gui.DoubleEditField(Config.SelfDestructDuration);
			}
			gui.ToggleButton(ToggleButton.Style.Check, Strings.GetText("CreativeMode/AutoBuilder/SelfDestructAllParts"), ref Config.SelfDestructAllParts);
		}
		gui.ToggleButton(ToggleButton.Style.Check, Strings.GetText("CreativeMode/AutoBuilder/GoWhenUnpaused"), ref Config.GoWhenUnpaused);
		bool canGo = CanGo();
		if (gui.Button(Strings.GetText("CreativeMode/AutoBuilder/Start"), QuickWidgetModifiers.Height(50f), canGo ? null : QuickWidgetModifiers.InputDisabled))
		{
			DoAutoBuild();
		}
	}

	/// <summary>
	/// Returns whether the auto-build is ready to start.
	/// </summary>
	private bool CanGo()
	{
		if (!_isBuilding && Config.StartingPart != null && Config.StartingPart.ExistsInSim(_game.Sim))
		{
			return Config.Duration > 0f;
		}
		return false;
	}

	/// <summary>
	/// Called when the simulation is about to be switched.
	/// </summary>
	private void OnSwitchingSimulation(object? sender, EventArgs e)
	{
		_game.Sim.Unpaused -= OnUnpaused;
	}

	/// <summary>
	/// Called when the simulation has been switched.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs? e)
	{
		_game.Sim.Unpaused += OnUnpaused;
	}

	/// <summary>
	/// Called when the simulation has been unpaused.
	/// </summary>
	private void OnUnpaused(object? sender, EventArgs e)
	{
		if (Config.GoWhenUnpaused && CanGo())
		{
			DoAutoBuild();
		}
	}
}

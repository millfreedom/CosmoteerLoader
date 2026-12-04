using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Cosmoteer.Backgrounds;
using Cosmoteer.Codex;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Gui;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Dynamics;

namespace Cosmoteer.Game.DebugTools;

/// <summary>
/// Contains debug-only tools for analysing and modifying the game state.
/// </summary>
internal class GameDebugTools
{
	private PartDebugger? _partDebugger;

	private bool _debugFixtures;

	private bool _renderPointLight;

	private DebugOverlay[] _debugOverlays;

	/// <summary>
	/// Gets the GameRoot being modified by these GameDebugTools.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot being modified by these GameDebugTools.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets whether the game simulation should be run at "full throttle", rendering and updating as fast as possible.
	/// </summary>
	public bool FullThrottle { get; set; }

	/// <summary>
	/// Gets or sets whether "tick step mode" (press tilde to advance one tick) should be enabled.
	/// </summary>
	public bool TickStepMode { get; set; }

	/// <summary>
	/// Gets or sets the number of ticks that should be advanced automatically while in "tick step mode", as if tilde had been pressed that many times.
	/// </summary>
	public int RequestedTickSteps { get; set; }

	/// <summary>
	/// Creates the GameDebugTools.
	/// </summary>
	public GameDebugTools(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		Game.PushingDelayed += delegate
		{
			App.Dev.AddDebugMenus(OnDebugMenu);
		};
		Game.PoppingDelayed += delegate
		{
			App.Dev.RemoveDebugMenus(OnDebugMenu);
		};
		_debugOverlays = (from type in AppDomain.CurrentDomain.GetAssemblies().SelectMany((Assembly assembly) => assembly.GetLoadableTypes())
			where typeof(DebugOverlay).IsAssignableFrom(type) && !type.IsAbstract
			select (DebugOverlay)Activator.CreateInstance(type)).ToArray();
	}

	/// <summary>
	/// Draws the debug point light if necessary.
	/// </summary>
	public void DrawDebugPointLight()
	{
		if (!_renderPointLight || Sim.Rendering.LightBuffer == null)
		{
			return;
		}
		using (App.Graphics.PushTransform(Sim.Viewport.WorldToViewportTransform))
		{
			using (App.Graphics.PushRenderTarget(Sim.Rendering.LightBuffer))
			{
				App.Graphics.SetToMaterial(Sim.Rules.DebugPointLightSprite);
				App.Graphics.SetVector3(ShaderConstantIDs.PointLightSource, new Vector3(Sim.WorldMouseLoc, Sim.Rules.DebugPointLightHeight));
				App.Graphics.Draw<Quad>(new Quad(Rect.CenteredOn(Sim.WorldMouseLoc, Sim.Rules.DebugPointLightSprite.Size), Sim.Rules.DebugPointLightSprite));
			}
		}
	}

	/// <summary>
	/// Called by the GameRoot to draw simulation debug overlays.
	/// </summary>
	public void DrawSimulationOverlays()
	{
		if (!_debugFixtures)
		{
			return;
		}
		using (App.Graphics.PushTransform(Sim.Viewport.WorldToViewportTransform))
		{
			foreach (Body body in Sim.PhysicsWorld.BodyList)
			{
				DrawBodyFixtures(body);
			}
		}
	}

	/// <summary>
	/// Opens the part debugger if it is not already open.
	/// </summary>
	public void OpenPartDebugger()
	{
		if (_partDebugger == null)
		{
			_partDebugger = new PartDebugger(Game);
			Game.Gui.RootWidget.AddChild(_partDebugger);
		}
		_partDebugger.SelfActive = true;
	}

	/// <summary>
	/// Called to generate the debug menus for the game.
	/// </summary>
	private void OnDebugMenu(QuickGui gui)
	{
		bool simOpen;
		using (gui.MenuCategory("Sim", out simOpen))
		{
			if (simOpen)
			{
				FullThrottle = gui.MenuToggleItem(ToggleButton.Style.Check, "GO FULL THROTTLE", FullThrottle);
				TickStepMode = gui.MenuToggleItem(ToggleButton.Style.Check, "TICK STEP MODE", TickStepMode);
				gui.MenuSeparator();
				if (gui.MenuItem("Edit GameRoot"))
				{
					App.Dev.OpenEditorWindow(Game);
				}
				if (gui.MenuItem("Part Debugger"))
				{
					OpenPartDebugger();
				}
				bool debugOpen;
				using (gui.MenuSubCategory("Debug", out debugOpen))
				{
					if (debugOpen)
					{
						DebugOverlay[] debugOverlays = _debugOverlays;
						foreach (DebugOverlay debugOverlay in debugOverlays)
						{
							gui.MenuToggleItem(ToggleButton.Style.Check, debugOverlay.ToggleName, ref debugOverlay.Enabled);
						}
						gui.MenuToggleItem(ToggleButton.Style.Check, "Fixtures", ref _debugFixtures);
					}
				}
				gui.MenuToggleItem(ToggleButton.Style.Check, "Point Light At Cursor", ref _renderPointLight);
				bool bgOpen;
				using (gui.MenuSubCategory("Load Background", out bgOpen))
				{
					if (bgOpen)
					{
						BackgroundStyleRules[] styles = Game.Rules.Backgrounds.Styles;
						foreach (BackgroundStyleRules style in styles)
						{
							if (gui.MenuItem(style.ID.ToString()))
							{
								Sim.Rendering.SetBackground(style, null);
							}
						}
					}
				}
				gui.MenuSeparator();
				if (gui.MenuItem("Recenter Ships"))
				{
					RecenterShips();
				}
				if (gui.MenuItem("Reseed RNGs"))
				{
					Sim.Rand.Reseed();
					foreach (Ship ship in Sim.Ships)
					{
						ship.Rand.Reseed();
					}
				}
				if (gui.MenuItem("Clear Junk"))
				{
					List<Ship> toRemove = new List<Ship>(Sim.Ships.Where((Ship s) => s.IsJunk));
					int totalCrew = 0;
					foreach (Ship ship2 in toRemove)
					{
						totalCrew += ship2.Crew.OnShip.Count;
						Sim.Ships.Remove(ship2, dispose: true, handleLostShip: false);
					}
					Logger.Log($"Removed {toRemove.Count} ships ({totalCrew} total crew).");
				}
				if (gui.MenuItem("Clear Resource Nuggets"))
				{
					Sim.Nuggets.Clear();
				}
				gui.MenuSeparator();
				if (Game.Gui.CameraHelper != null && gui.MenuItem("Camera Helper"))
				{
					Game.Gui.CameraHelper.SelfActive = !Game.Gui.CameraHelper.SelfActive;
					Game.Gui.FloatingWindows.Children.RaiseToFront(Game.Gui.CameraHelper);
				}
				if (Game.Gui.BenchmarkHelper != null && gui.MenuItem("Benchmark Helper"))
				{
					Game.Gui.BenchmarkHelper.SelfActive = !Game.Gui.BenchmarkHelper.SelfActive;
					Game.Gui.FloatingWindows.Children.RaiseToFront(Game.Gui.BenchmarkHelper);
				}
			}
		}
		bool mapOpen;
		using (gui.MenuCategory("Map", out mapOpen))
		{
			if (mapOpen)
			{
				if (gui.MenuItem("Regenerate"))
				{
					Game.Mode.Init.RandSeed = App.Rand.UInt64();
					Game.SwitchGalaxyMap(Game.Mode.InitGalaxyMap(out MapNode initNode), initNode, disposeCurrent: true);
				}
				if (gui.MenuItem("Regenerate Continuously"))
				{
					_RegenerateContinuously();
				}
			}
		}
		bool shipOpen;
		using (gui.MenuCategory("Ship", out shipOpen))
		{
			if (shipOpen)
			{
				OnShipAllegianceMenu(gui);
				bool healthOpen;
				using (gui.MenuSubCategory("Set Health", out healthOpen))
				{
					if (healthOpen)
					{
						if (gui.MenuItem("100%"))
						{
							foreach (Part part in GetSelectedParts())
							{
								part.Health = part.Rules.MaxHealth;
							}
						}
						if (gui.MenuItem("66%"))
						{
							foreach (Part part2 in GetSelectedParts())
							{
								part2.Health = (int)((double)part2.Rules.MaxHealth * 0.66);
							}
						}
						if (gui.MenuItem("33%"))
						{
							foreach (Part part3 in GetSelectedParts())
							{
								part3.Health = (int)((double)part3.Rules.MaxHealth * 0.33);
							}
						}
						if (gui.MenuItem("0%"))
						{
							foreach (Part part4 in GetSelectedParts().ToList())
							{
								part4.Health = 0;
							}
						}
						if (gui.MenuItem("Random"))
						{
							foreach (Part part5 in GetSelectedParts())
							{
								part5.Health = App.Rand.Int32(1, part5.Rules.MaxHealth);
							}
						}
					}
				}
				bool crewOpen;
				using (gui.MenuSubCategory("Crew", out crewOpen))
				{
					if (crewOpen)
					{
						if (gui.MenuItem("Set to Max"))
						{
							foreach (Ship ship3 in Sim.PlayerInput.SelectedShips)
							{
								ship3.Crew.AdjustCrewPopulation();
							}
						}
						if (gui.MenuItem("Set to Zero"))
						{
							foreach (Ship ship4 in Sim.PlayerInput.SelectedShips)
							{
								ship4.Crew.DeleteAllAssigned();
							}
						}
						if (gui.MenuItem("Add One"))
						{
							foreach (Ship ship5 in Sim.PlayerInput.SelectedShips)
							{
								ship5.Crew.CreateCrewsAtRandomParts(1);
							}
						}
						if (gui.MenuItem("Add Five"))
						{
							foreach (Ship ship6 in Sim.PlayerInput.SelectedShips)
							{
								ship6.Crew.CreateCrewsAtRandomParts(5);
							}
						}
						if (gui.MenuItem("Remove One"))
						{
							foreach (Ship ship7 in Sim.PlayerInput.SelectedShips)
							{
								ship7.Crew.DeleteRandomAssigned(1);
							}
						}
						if (gui.MenuItem("Remove Five"))
						{
							foreach (Ship ship8 in Sim.PlayerInput.SelectedShips)
							{
								ship8.Crew.DeleteRandomAssigned(5);
							}
						}
					}
				}
				bool drainOpen;
				using (gui.MenuSubCategory("Drain", out drainOpen))
				{
					if (drainOpen)
					{
						bool all = gui.MenuItem("All");
						gui.MenuSeparator();
						ResourceRules[] resources = GameApp.Rules.Resources;
						foreach (ResourceRules resourceType in resources)
						{
							if (!(gui.MenuItem(resourceType.ID.ToString()) | all))
							{
								continue;
							}
							foreach (Part part6 in GetSelectedParts())
							{
								foreach (PartComponent component in part6.Components)
								{
									PartComponent partComponent = component;
									if (!(partComponent is ResourceStorage rs))
									{
										if (!(partComponent is TypedResourceGrid trg))
										{
											if (!(partComponent is FlexResourceGrid frg))
											{
												continue;
											}
											foreach (FlexResourceGrid.ResourceTile tile in frg)
											{
												if (tile.ResourceType == resourceType.ID)
												{
													tile.ClearResources();
												}
											}
										}
										else if (trg.ResourceType == resourceType.ID)
										{
											trg.Resources = 0;
										}
									}
									else if (rs.ResourceType == resourceType.ID)
									{
										rs.Resources = 0;
									}
								}
							}
						}
					}
				}
				bool fillOpen;
				using (gui.MenuSubCategory("Fill", out fillOpen))
				{
					if (fillOpen)
					{
						bool all2 = gui.MenuItem("All");
						gui.MenuSeparator();
						ResourceRules[] resources2 = GameApp.Rules.Resources;
						foreach (ResourceRules resourceType2 in resources2)
						{
							if (!(gui.MenuItem(resourceType2.ID.ToString()) | all2))
							{
								continue;
							}
							foreach (Part part7 in GetSelectedParts())
							{
								foreach (PartComponent component2 in part7.Components)
								{
									PartComponent partComponent2 = component2;
									if (!(partComponent2 is ResourceStorage rs2))
									{
										if (!(partComponent2 is TypedResourceGrid trg2))
										{
											if (!(partComponent2 is FlexResourceGrid frg2))
											{
												continue;
											}
											foreach (FlexResourceGrid.ResourceTile tile2 in frg2)
											{
												if ((tile2.PreferredResourceType.Confirmed ?? tile2.ResourceType) == resourceType2.ID)
												{
													tile2.SetResources(resourceType2.MaxStackSize, resourceType2.ID);
												}
											}
										}
										else if (trg2.ResourceType == resourceType2.ID)
										{
											trg2.Resources = trg2.MaxResources;
										}
									}
									else if (rs2.ResourceType == resourceType2.ID)
									{
										rs2.Resources = rs2.MaxResources;
									}
								}
							}
						}
					}
				}
				bool addStatusOpen;
				using (gui.MenuSubCategory("Add Status", out addStatusOpen))
				{
					if (addStatusOpen)
					{
						float[] values = new float[11]
						{
							0f, 0.25f, 0.5f, 0.75f, 1f, 2f, 5f, 10f, 20f, 50f,
							100f
						};
						float[] durations = new float[7] { -1f, 0f, 1f, 5f, 10f, 30f, 60f };
						foreach (StatusType statusType in GameApp.Rules.Statuses)
						{
							bool statusTypeOpen;
							using (gui.MenuSubCategory(statusType.ID.ToString(), out statusTypeOpen))
							{
								if (!statusTypeOpen)
								{
									continue;
								}
								gui.Label("Value");
								gui.MenuSeparator();
								float[] array = values;
								for (int num3 = 0; num3 < array.Length; num3++)
								{
									float value = array[num3];
									bool statusValueOpen;
									using (gui.MenuSubCategory(value.ToString(CultureInfo.InvariantCulture), out statusValueOpen))
									{
										if (!statusValueOpen)
										{
											continue;
										}
										gui.Label("Duration");
										gui.MenuSeparator();
										float[] array2 = durations;
										for (int num4 = 0; num4 < array2.Length; num4++)
										{
											float duration = array2[num4];
											if (!gui.MenuItem(duration.ToString(CultureInfo.InvariantCulture)))
											{
												continue;
											}
											foreach (Part part8 in GetSelectedParts())
											{
												switch (statusType.Layer)
												{
												case StatusLayer.Part:
													part8.Ship?.Statuses.GetPartHandler(statusType).ApplyStatus(part8, duration, value, null, null, null);
													break;
												case StatusLayer.Tile:
													foreach (IntVector2 tile3 in part8.GetCells())
													{
														part8.Ship?.Statuses.GetTileHandler(statusType).ApplyStatus(tile3, duration, value, null, null, null);
													}
													break;
												default:
													throw new InvalidOperationException();
												}
											}
										}
									}
								}
							}
						}
					}
				}
				bool invulnerable = Sim.PlayerInput.SelectedShips.All((Ship s) => s.SelfInvulnerable);
				bool newInvulnerable = gui.MenuToggleItem(ToggleButton.Style.Check, "Invulnerable", invulnerable);
				if (newInvulnerable != invulnerable)
				{
					Sim.PlayerInput.SelectedShips.ForEach((Ship s) =>
					{
						s.SelfInvulnerable = newInvulnerable;
					});
				}
				bool isStatic = Sim.PlayerInput.SelectedShips.All((Ship s) =>
				{
					Body? body = s.Physics.Body;
					return body != null && body.BodyType == BodyType.Static;
				});
				bool newStatic = gui.MenuToggleItem(ToggleButton.Style.Check, "Static Physics", isStatic);
				if (newStatic != isStatic)
				{
					foreach (Ship ship9 in Sim.PlayerInput.SelectedShips)
					{
						if (ship9.Physics.Body != null)
						{
							ship9.Physics.Body.BodyType = BodyType.Static;
						}
					}
				}
				bool autoRotate = Sim.PlayerInput.SelectedShips.All((Ship s) => s.Weapons.AutoRotate);
				bool newAutoRotate = gui.MenuToggleItem(ToggleButton.Style.Check, "Auto Rotate Weapons", autoRotate);
				if (newAutoRotate != autoRotate)
				{
					Sim.PlayerInput.SelectedShips.ForEach((Ship s) =>
					{
						s.Weapons.AutoRotate = newAutoRotate;
					});
				}
				if (gui.MenuItem("Delete"))
				{
					foreach (Ship ship10 in new List<Ship>(Sim.PlayerInput.SelectedShips))
					{
						Sim.Ships.Remove(ship10, dispose: true, handleLostShip: false);
					}
				}
				Ship selectedShip = Sim.PlayerInput.GetSingleSelectedShip();
				if (selectedShip != null && gui.MenuItem("Generate Icon"))
				{
					Sim.AddOneTimePreDrawCallback(delegate
					{
						Texture icon = selectedShip.Renderer.GetIcon(ShipIconType.Indicator, new IntVector2(78, 78));
						SaveMediaDialog.SaveImage(icon);
					});
				}
			}
		}
		bool cheatOpen;
		using (gui.MenuCategory("Cheat", out cheatOpen))
		{
			if (cheatOpen)
			{
				if (gui.MenuItem($"Add ${100000}"))
				{
					Game.LocalPlayerState.AddMoney(100000);
				}
				using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(150f), QuickWidgetModifiers.MaxAutoWidth(150f)))
				{
					gui.Label(" Money: ", QuickWidgetModifiers.PercentileWidth(40f), QuickWidgetModifiers.TextAlignLeft);
					Game.LocalPlayerState.Money = gui.Int32EditField(Game.LocalPlayerMoney, QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.PercentileWidth(60f));
				}
				if (Game.Mode is CareerGameModeManager mode)
				{
					gui.MenuSeparator();
					if (gui.MenuItem($"Add {100} Fame"))
					{
						mode.PlayerFame += 100;
					}
					using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(150f), QuickWidgetModifiers.MaxAutoWidth(150f)))
					{
						gui.Label(" Fame: ", QuickWidgetModifiers.PercentileWidth(40f), QuickWidgetModifiers.TextAlignLeft);
						mode.PlayerFame = gui.Int32EditField(mode.PlayerFame, QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.PercentileWidth(60f));
					}
					gui.MenuSeparator();
					FactionRules[] factions = GameApp.Rules.Factions;
					foreach (FactionRules fr in factions)
					{
						bool factionOpen;
						using (gui.MenuSubCategory(fr.NameKey.Text, out factionOpen))
						{
							if (factionOpen)
							{
								if (gui.MenuItem($"Add {100} Rep"))
								{
									mode.AddFactionReputation(fr.ID, 100);
								}
								if (gui.MenuItem($"Sub {100} Rep"))
								{
									mode.AddFactionReputation(fr.ID, -100);
								}
								using (gui.LayoutRegion(LayoutAlgorithms.StretchLeftToRight, QuickWidgetModifiers.DisableAutoHeight, QuickWidgetModifiers.Height(28f), QuickWidgetModifiers.AutoWidth, QuickWidgetModifiers.MinAutoWidth(150f), QuickWidgetModifiers.MaxAutoWidth(150f)))
								{
									gui.Label(" Rep: ", QuickWidgetModifiers.PercentileWidth(40f), QuickWidgetModifiers.TextAlignLeft);
									int oldRep = mode.GetFactionReputation(fr.ID);
									int newRep = gui.Int32EditField(oldRep, QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.PercentileWidth(60f));
									mode.SetFactionReputation(fr.ID, newRep);
								}
							}
						}
					}
					gui.MenuSeparator();
					bool missionsOpen;
					using (gui.MenuSubCategory("Missions", out missionsOpen))
					{
						if (missionsOpen)
						{
							foreach (Mission m in mode.Missions)
							{
								bool missionOpen;
								using (gui.MenuSubCategory(m.Name.Text, out missionOpen))
								{
									if (missionOpen)
									{
										if (gui.MenuItem("Complete"))
										{
											m.Completion = CompletionState.Completed;
											break;
										}
										if (gui.MenuItem("Fail"))
										{
											m.Completion = CompletionState.Failed;
											break;
										}
									}
								}
							}
						}
					}
				}
			}
		}
		bool tutorialsOpen;
		using (gui.MenuCategory("Tutorials", out tutorialsOpen))
		{
			if (tutorialsOpen)
			{
				if (gui.MenuItem("Trigger All Tutorials"))
				{
					CodexPageRules[] codexPages = GameApp.Rules.Codex.CodexPages;
					foreach (CodexPageRules cpr in codexPages)
					{
						cpr.IsShown = true;
						cpr.IsHidden = false;
						cpr.IsSeen = false;
					}
				}
				gui.MenuSeparator();
				CodexPageRules[] codexPages2 = GameApp.Rules.Codex.CodexPages;
				foreach (CodexPageRules cpr2 in codexPages2)
				{
					bool codexOpen;
					using (gui.MenuSubCategory(cpr2.TitleKey.ToString(), out codexOpen))
					{
						if (codexOpen)
						{
							cpr2.IsShown = gui.MenuToggleItem(ToggleButton.Style.Check, "Shown", cpr2.IsShown);
							cpr2.IsSeen = gui.MenuToggleItem(ToggleButton.Style.Check, "Seen", cpr2.IsSeen);
							cpr2.IsHidden = gui.MenuToggleItem(ToggleButton.Style.Check, "Hidden", cpr2.IsHidden);
						}
					}
				}
			}
		}
		bool genOpen;
		using (gui.MenuCategory("Generate", out genOpen))
		{
			if (genOpen)
			{
				if (gui.MenuItem("Wreckage"))
				{
					GenerateWreckage();
				}
				if (gui.MenuItem("builtins_wreckage.rules"))
				{
					GenerateWreckageRules();
				}
			}
		}
		CareerGameModeManager gameMode = Game.Mode as CareerGameModeManager;
		Game.Mode.OnDebugMenus(gui);
		Sim.Mode.OnDebugMenus(gui);
		async void _RegenerateContinuously()
		{
			while (true)
			{
				Game.Mode.Init.RandSeed = App.Rand.UInt64();
				Game.SwitchGalaxyMap(Game.Mode.InitGalaxyMap(out MapNode initNode2), initNode2, disposeCurrent: true);
				await App.Clock.UntilElapsed(1f);
			}
		}
	}

	private void OnShipAllegianceMenu(QuickGui gui)
	{
		bool allegianceOpen;
		using (gui.MenuSubCategory("Set Allegiance", out allegianceOpen))
		{
			if (allegianceOpen)
			{
				for (int i = 0; i < 8; i++)
				{
					_AddAllegianceItem(i, $"Player {i}");
				}
				gui.MenuSeparator();
				_AddAllegianceItem(-1, "Neutral");
				_AddAllegianceItem(-2, "Pirate");
				_AddAllegianceItem(-3, "Junk");
			}
		}
		void _AddAllegianceItem(int playerIndex, string text)
		{
			if (gui.MenuItem(text))
			{
				foreach (Ship ship in Sim.PlayerInput.SelectedShips)
				{
					ship.Metadata.PlayerIndex = playerIndex;
				}
			}
		}
	}

	/// <summary>
	/// Returns the parts that are currently selected, or all of the parts of the currently-selected ships
	/// if no individual parts are selected.
	/// </summary>
	private IEnumerable<Part> GetSelectedParts()
	{
		if (Sim.PlayerInput.SelectedParts.Count > 0)
		{
			foreach (Part selectedPart in Sim.PlayerInput.SelectedParts)
			{
				yield return selectedPart;
			}
			yield break;
		}
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			foreach (Part part in ship.Parts)
			{
				yield return part;
			}
		}
	}

	/// <summary>
	/// Draws a rectangle around each fixture.
	/// </summary>
	private static void DrawBodyFixtures(Body body)
	{
		Matrix m = Matrix.Transformation2D(in Vector2.One, body.Rotation, (Vector2)body.Position);
		using (App.Graphics.PushTransformMultiply(m))
		{
			App.Graphics.SetToMaterial(null);
			foreach (Fixture fixture in body.FixtureList)
			{
				switch (fixture.Shape.ShapeType)
				{
				case ShapeType.Polygon:
				{
					PolygonShape polygon = (PolygonShape)fixture.Shape;
					for (int j = 0; j < polygon.Vertices.Count; j++)
					{
						Vector2 v3 = polygon.Vertices[j];
						Vector2 v4 = polygon.Vertices[(j + 1) % polygon.Vertices.Count];
						App.Graphics.Draw<Seg>(new Seg(new Segment(in v3, in v4), Color.Magenta));
					}
					break;
				}
				case ShapeType.Circle:
				{
					CircleShape circle = (CircleShape)fixture.Shape;
					for (int i = 0; i < 32; i++)
					{
						Angle a1 = (float)i / 32f * ((float)Math.PI * 2f);
						Angle a2 = (float)(i + 1) / 32f * ((float)Math.PI * 2f);
						Vector2 v1 = (Vector2)circle.Position + Vector2.FromAngle(a1) * circle.Radius;
						Vector2 v2 = (Vector2)circle.Position + Vector2.FromAngle(a2) * circle.Radius;
						App.Graphics.Draw<Seg>(new Seg(new Segment(in v1, in v2), Color.Magenta));
					}
					break;
				}
				}
			}
		}
	}

	/// <summary>
	/// Re-centers the ships in the game simulation.
	/// </summary>
	private void RecenterShips()
	{
		Rect? bounds = null;
		foreach (Ship ship in Sim.Ships)
		{
			Rect r = ship.DetWorldBoundingCircle.BoundingRect;
			bounds = ((!bounds.HasValue) ? new Rect?(r) : new Rect?(Rect.BoundRects(in r, bounds.Value)));
		}
		if (!bounds.HasValue)
		{
			return;
		}
		Vector2 center = bounds.Value.Center;
		foreach (Ship ship2 in Sim.Ships)
		{
			ship2.WorldCenter -= center;
		}
	}

	/// <summary>
	/// Generates wreckage files from all of the selected ships.
	/// </summary>
	private void GenerateWreckage()
	{
		int saved = 0;
		int existing = 0;
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
			sui.MatchBlueprintsToPhysical(matchDestroyed: false);
			sui.Apply();
			string hash = ship.BlueprintParts.GetHashString();
			AbsolutePath filepath = Paths.DataFolder / "builtin_ships" / "Wreckage" / (hash + ".ship.png");
			if (!File.Exists(filepath))
			{
				ship.SaveDesignAs(filepath, dialogOnError: true, out var error);
				if (!error)
				{
					saved++;
				}
			}
			else
			{
				existing++;
			}
		}
		OneButtonDialog.Show($"Saved {saved} ships. ({existing} existing)");
	}

	/// <summary>
	/// Regenerates the builtins_wreckage.rules file.
	/// </summary>
	private static void GenerateWreckageRules()
	{
		AbsolutePath folder = Paths.DataFolder / "builtin_ships" / "Wreckage";
		using StreamWriter w = new StreamWriter(folder / "builtins_wreckage.rules");
		w.Write("Tags = [wreckage]\nIDPrefix = \"Wreckage\"\n\nShips\n[\n");
		string[] files = Directory.GetFiles(folder, "*.ship.png");
		foreach (string shipFile in files)
		{
			string filename = Path.GetFileName(shipFile);
			w.Write("\t:~{ File=\"" + filename + "\"; }\n");
		}
		w.Write("]");
	}
}

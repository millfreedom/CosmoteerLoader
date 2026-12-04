using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the user to salvage parts of any ship.
/// </summary>
internal class SalvageCollectState : BaseSelectionState
{
	private static BatchedIconRenderer<Nugget>? _nuggetLocationOverlays;

	private static BatchedIconRenderer<Nugget>? _nuggetCancelCollectOverlays;

	private static BatchedIconRenderer<Nugget>? _tentativeNuggetCollectOverlays;

	private static BatchedPartNineSliceRenderer? _tentativeSalvageNineSliceOverlays;

	private static BatchedPartNineSliceRenderer? _cancelSalvageNineSliceOverlays;

	protected RotRect? _frSelectionRect;

	private bool _canSelect = true;

	/// <summary>
	/// Gets the simulation GUI rules.
	/// </summary>
	public SimGuiRules Rules => Sim.Rules.SimGui;

	/// <summary>
	/// Gets whether this election state should be cleared when the right mouse button is pressed.
	/// </summary>
	public override bool ClearOnRightClick => true;

	/// <summary>
	/// Creates a new SalvageCollectState.
	/// </summary>
	public SalvageCollectState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public override void OnSelected()
	{
		Sim.Camera.ViewController.FrameOfReferenceChanged += OnFrameOfReferenceChanged;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_frSelectionRect = null;
		Sim.Camera.ViewController.FrameOfReferenceChanged -= OnFrameOfReferenceChanged;
		_nuggetLocationOverlays?.Dispose();
		_nuggetLocationOverlays = null;
		_nuggetCancelCollectOverlays?.Dispose();
		_nuggetCancelCollectOverlays = null;
		_tentativeNuggetCollectOverlays?.Dispose();
		_tentativeNuggetCollectOverlays = null;
		_tentativeSalvageNineSliceOverlays?.Dispose();
		_tentativeSalvageNineSliceOverlays = null;
		_cancelSalvageNineSliceOverlays?.Dispose();
		_cancelSalvageNineSliceOverlays = null;
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		RotRect? frSelectionRect = _frSelectionRect;
		if (!frSelectionRect.HasValue || !(frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f))
		{
			float camScale = Sim.Camera.UniformScale;
			float pixelToWorldScale = Sim.PixelToWorldScale;
			Vector2 worldMouseLoc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
			foreach (Ship ship in Sim.PlayerInput.SelectedCommandExecutableShips)
			{
				ship.Commands.DrawCommandUnderlays(worldMouseLoc, camScale, pixelToWorldScale, widgetMode: false);
			}
			CommandContext cc = Game.Gui.UICommandContext ?? Sim.PlayerInput.GetCommandContext(!Inputs.Game.SelectParts, Inputs.Game.SelectParts, allowNugget: true, allowSelf: true);
			if ((bool)Inputs.Game.CancelSalvageCollect)
			{
				if (cc is CommandContext.ShipContext shipContext)
				{
					Sim.Overlays.DrawCancelSalvageContextUnderlay(shipContext.Ship);
				}
			}
			else if (cc is CommandContext.ShipContext shipContext2)
			{
				Sim.Overlays.DrawSalvageContextUnderlay(shipContext2.Ship);
			}
		}
		using TempHashSet<ID<ResourceRules>> bannedTypes = TempHashSet<ID<ResourceRules>>.Alloc();
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (Sim.PlayerInput.SelectedCrewCommandableShips.All((Ship s) => s.Metadata.IsResourceTypeBanned(rr.ID)))
			{
				bannedTypes.Add(rr.ID);
			}
		}
		using TempList<Nugget> onScreen = TempList<Nugget>.Alloc();
		Sim.Nuggets.FindIntersectingWith(Sim.WorldViewRect, onScreen, (Nugget nugget) => nugget.IsWithinSightOfLocalPlayer);
		if (onScreen.Count > 0)
		{
			if (_nuggetLocationOverlays == null)
			{
				_nuggetLocationOverlays = new BatchedIconRenderer<Nugget>(GameApp.Rules.Simulation.SimGui.NuggetLocationOverlaySprite);
			}
			for (int i2 = 0; i2 < onScreen.Count; i2++)
			{
				Nugget n = onScreen[i2];
				if (!bannedTypes.Contains(n.ResourceType))
				{
					_nuggetLocationOverlays.QueueIcon(n, n.Location);
				}
			}
			BatchedIconRenderer<Nugget>? nuggetLocationOverlays = _nuggetLocationOverlays;
			SimRoot sim = Sim;
			float scale = Mathx.Sqrt(Sim.Camera.WorldUniformScale);
			nuggetLocationOverlays.Draw(sim, null, scale);
		}
		else
		{
			_nuggetLocationOverlays?.Clear();
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		if (Game.Gui.Reacted)
		{
			return;
		}
		Game.Cursor = (Inputs.Game.CancelSalvageCollect ? Rules.CancelSalvageCollectCursor : Rules.SalvageCursor);
		RotRect? frSelectionRect = _frSelectionRect;
		if (frSelectionRect.HasValue)
		{
			RotRect frSelectionRect2 = frSelectionRect.GetValueOrDefault();
			if (frSelectionRect2.Size.Length >= 0.01f)
			{
				RotRect worldSelectionRect = GetWorldSelectionRect(in frSelectionRect2);
				if ((bool)Inputs.Game.CancelSalvageCollect)
				{
					using TempList<Nugget> nuggets = TempList<Nugget>.Alloc();
					GetCollectedNuggetsToCancel(nuggets, worldSelectionRect);
					if (nuggets.Count > 0)
					{
						if (_nuggetCancelCollectOverlays == null)
						{
							_nuggetCancelCollectOverlays = new BatchedIconRenderer<Nugget>(GameApp.Rules.Simulation.SimGui.NuggetCancelCollectSprite);
						}
						foreach (Nugget n in nuggets)
						{
							_nuggetCancelCollectOverlays.QueueIcon(n, n.Location);
						}
						BatchedIconRenderer<Nugget>? nuggetCancelCollectOverlays = _nuggetCancelCollectOverlays;
						SimRoot sim = Sim;
						float scale = Mathx.Sqrt(Sim.Camera.WorldUniformScale);
						nuggetCancelCollectOverlays.Draw(sim, null, scale);
					}
					else
					{
						_nuggetCancelCollectOverlays?.Clear();
					}
					using TempList<Part> parts = TempList<Part>.Alloc();
					GetSalvagedPartsToCancel(parts, worldSelectionRect);
					if (parts.Count > 0)
					{
						if (_cancelSalvageNineSliceOverlays == null)
						{
							_cancelSalvageNineSliceOverlays = new BatchedPartNineSliceRenderer(GameApp.Rules.Simulation.SimGui.CancelSalvageNineSlice);
						}
						for (int i = 0; i < parts.Count; i++)
						{
							_cancelSalvageNineSliceOverlays.QueueNineSlice(parts[i]);
						}
						_cancelSalvageNineSliceOverlays.Draw(Sim);
					}
					else
					{
						_cancelSalvageNineSliceOverlays?.Clear();
					}
				}
				else
				{
					using TempDictionary<Nugget, TempList<(Ship, int, float)>> nuggets2 = TempDictionary<Nugget, TempList<(Ship, int, float)>>.Alloc();
					using TempDictionary<ID<ResourceRules>, int> quantities = TempDictionary<ID<ResourceRules>, int>.Alloc();
					GetNuggetsToCollect(nuggets2, quantities, worldSelectionRect);
					if (nuggets2.Count > 0)
					{
						if (_tentativeNuggetCollectOverlays == null)
						{
							_tentativeNuggetCollectOverlays = new BatchedIconRenderer<Nugget>(GameApp.Rules.Simulation.SimGui.TentativeNuggetCollectSprite);
						}
						foreach (var (n2, destList) in nuggets2)
						{
							_tentativeNuggetCollectOverlays.QueueIcon(n2, n2.Location);
							destList.Dispose();
						}
						BatchedIconRenderer<Nugget>? tentativeNuggetCollectOverlays = _tentativeNuggetCollectOverlays;
						SimRoot sim2 = Sim;
						float scale = Mathx.Sqrt(Sim.Camera.WorldUniformScale);
						tentativeNuggetCollectOverlays.Draw(sim2, null, scale);
					}
					else
					{
						_tentativeNuggetCollectOverlays?.Clear();
					}
					using TempList<Part> parts2 = TempList<Part>.Alloc();
					GetPartsToSalvage(parts2, worldSelectionRect, Inputs.Game.AllowSalvageOwnShip);
					if (parts2.Count > 0)
					{
						if (_tentativeSalvageNineSliceOverlays == null)
						{
							_tentativeSalvageNineSliceOverlays = new BatchedPartNineSliceRenderer(GameApp.Rules.Simulation.SimGui.TentativeSalvageNineSlice);
						}
						foreach (Part part in parts2)
						{
							_tentativeSalvageNineSliceOverlays.QueueNineSlice(part);
						}
						_tentativeSalvageNineSliceOverlays.Draw(Sim);
					}
					else
					{
						_tentativeSalvageNineSliceOverlays?.Clear();
					}
					if (quantities.Count > 0)
					{
						StringBuilder sb;
						using (TempStringBuilder.Alloc(out sb))
						{
							int charsThisLine = 0;
							ResourceRules[] resources = GameApp.Rules.Resources;
							foreach (ResourceRules rr in resources)
							{
								if (quantities.TryGetValue(rr.ID, out var amount))
								{
									if (charsThisLine >= 100)
									{
										sb.AppendLine();
										charsThisLine = 0;
									}
									else if (sb.Length > 0)
									{
										sb.Append("  ");
										charsThisLine += 2;
									}
									int prevLength = sb.Length;
									if (amount >= 0)
									{
										sb.Append(rr.GetXmlResourceString(amount));
									}
									else
									{
										sb.Append(Strings.FormatText("Hud/ResourceCountStorageFullFmt", rr.GetXmlResourceString(~amount)));
									}
									int newLength = sb.Length;
									charsThisLine += newLength - prevLength;
								}
							}
							BaseSelectionState.DrawTextUnderCursor(sb.ToString());
						}
					}
				}
				ISprite sprite = (Inputs.Game.CancelSalvageCollect ? Rules.CancelSalvageCollectionSelectionFillSprite : Rules.SalvageCollectionSelectionFillSprite);
				App.Graphics.SetToMaterial(sprite);
				Color c = sprite.VertexColor;
				App.Graphics.Draw<Quad>(new Quad(worldSelectionRect, c, sprite.UVRect));
				ISprite sprite2 = (Inputs.Game.CancelSalvageCollect ? Rules.CancelSalvageCollectionSelectionOutlineSprite : Rules.SalvageCollectionSelectionOutlineSprite);
				App.Graphics.SetToMaterial(sprite2);
				Color c2 = sprite2.VertexColor;
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge1, c2, sprite2.UVRect.LeftEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge2, c2, sprite2.UVRect.TopEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge3, c2, sprite2.UVRect.RightEdge));
				App.Graphics.Draw<Seg>(new Seg(worldSelectionRect.Edge4, c2, sprite2.UVRect.BottomEdge));
				return;
			}
		}
		CommandContext cc = Game.Gui.UICommandContext ?? Sim.PlayerInput.GetCommandContext(!Inputs.Game.SelectParts, Inputs.Game.SelectParts, allowNugget: true, allowSelf: true);
		if ((bool)Inputs.Game.CancelSalvageCollect)
		{
			if (!(cc is CommandContext.PartContext partContext))
			{
				if (cc is CommandContext.NuggetContext nuggetContext)
				{
					Sim.Overlays.DrawCancelNuggetContextOverlay(nuggetContext.Nugget);
				}
			}
			else
			{
				Sim.Overlays.DrawCancelSalvageContextOverlay(partContext.Part);
			}
		}
		else if (!(cc is CommandContext.PartContext partContext2))
		{
			if (cc is CommandContext.NuggetContext nuggetContext2)
			{
				Sim.Overlays.DrawNuggetContextOverlay(nuggetContext2.Nugget);
			}
		}
		else
		{
			Sim.Overlays.DrawSalvageContextOverlay(partContext2.Part);
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		RotRect? frSelectionRect = _frSelectionRect;
		if ((!frSelectionRect.HasValue || !(frSelectionRect.GetValueOrDefault().Size.Length >= 0.01f)) && Inputs.Game.UseTool.WasReleased)
		{
			CommandContext cc = Game.Gui.UICommandContext ?? Sim.PlayerInput.GetCommandContext(!Inputs.Game.SelectParts, Inputs.Game.SelectParts, allowNugget: true, allowSelf: true);
			bool didAction = false;
			if (!(cc is CommandContext.ShipContext shipContext))
			{
				if (!(cc is CommandContext.PartContext partContext))
				{
					if (cc is CommandContext.NuggetContext nuggetContext)
					{
						didAction = Sim.PlayerInput.HandleNuggetContextClicked(nuggetContext.Nugget, _GetClicks(), Inputs.Game.CancelSalvageCollect, allowMultiCancel: true);
					}
				}
				else
				{
					didAction = Sim.PlayerInput.HandleSalvageContextClicked(partContext.Part, _GetClicks(), autoCancel: false, Inputs.Game.CancelSalvageCollect);
				}
			}
			else
			{
				didAction = Sim.PlayerInput.HandleSalvageContextClicked(shipContext.Ship, Inputs.Game.CancelSalvageCollect);
			}
			if (didAction && !Inputs.Game.AppendSelection)
			{
				Game.Gui.StateSelectionManager.ClearSelected();
			}
			return;
		}
		if (!_canSelect)
		{
			_canSelect = !Inputs.Game.UseTool;
		}
		if (_frSelectionRect.HasValue && (bool)Inputs.Game.UseTool && !Inputs.Game.UseTool.WasPressed)
		{
			Vector2 frameLoc = Sim.Camera.ViewController.FrameOfReference?.WorldLocation ?? Vector2.Zero;
			Vector2 frameMouseLoc = Sim.WorldMouseLoc - frameLoc;
			RotRect r = _frSelectionRect.Value;
			r.Rotation = Sim.Camera.WorldRotation;
			Vector2 rotatedMouseLoc = frameMouseLoc.RotateAround(r.Location, 0f - (float)r.Rotation);
			r.Right = rotatedMouseLoc.X;
			r.Bottom = rotatedMouseLoc.Y;
			_frSelectionRect = r;
			return;
		}
		if (Inputs.Game.UseTool.WasReleased && _frSelectionRect.HasValue)
		{
			OnSelectionFinished();
			Inputs.General.UIEitherDoubleClick.ResetPresses();
			Inputs.General.UIEitherTripleClick.ResetPresses();
			Inputs.General.UIEitherQuadrupleClick.ResetPresses();
		}
		if (!Game.Gui.Reacted && _canSelect)
		{
			Vector2 frameLoc2 = Sim.Camera.ViewController.FrameOfReference?.WorldLocation ?? Vector2.Zero;
			_frSelectionRect = new RotRect(Sim.WorldMouseLoc - frameLoc2, in Vector2.Zero, Sim.Camera.WorldRotation);
		}
		else
		{
			_frSelectionRect = null;
		}
		static int _GetClicks()
		{
			if (Inputs.General.UIEitherQuadrupleClick.WasReleased)
			{
				return 4;
			}
			if (Inputs.General.UIEitherTripleClick.WasReleased)
			{
				return 3;
			}
			if (Inputs.General.UIEitherDoubleClick.WasReleased)
			{
				return 2;
			}
			return 1;
		}
	}

	/// <summary>
	/// Called when the player finishes drag-selecting.
	/// </summary>
	private void OnSelectionFinished()
	{
		RotRect worldSelectionRect = GetWorldSelectionRect(_frSelectionRect.Value);
		if ((bool)Inputs.Game.CancelSalvageCollect)
		{
			using (TempList<Part> parts = TempList<Part>.Alloc())
			{
				GetSalvagedPartsToCancel(parts, worldSelectionRect);
				if (parts.Count > 0)
				{
					foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
					{
						foreach (Part salvagePart in parts)
						{
							if (ship.Resources.IsSalvaging(salvagePart, MPValueType.Displayed))
							{
								Game.NetManager.EnqueueInput(new MPCancelSalvagePartInput(ship, salvagePart));
							}
						}
					}
					App.Audio.Play(Sim.Rules.SimGui.SalvageCancelSound, AudioGroups.Interface);
				}
				using TempHashSet<Nugget> nuggets = TempHashSet<Nugget>.Alloc();
				GetCollectedNuggetsToCancel(nuggets, worldSelectionRect);
				if (nuggets.Count > 0)
				{
					foreach (Ship ship2 in Sim.PlayerInput.SelectedCrewCommandableShips)
					{
						foreach (ResourceTransferJob job in ship2.Resources.GetTransferJobs(autoJobs: false))
						{
							if (job.Source is Nugget n && nuggets.Contains(n))
							{
								Game.NetManager.EnqueueInput(new MPCancelMoveResourcesInput(job));
							}
						}
					}
					if (parts.Count == 0)
					{
						App.Audio.Play(Sim.Rules.SimGui.NuggetCollectCancelSound, AudioGroups.Interface);
					}
				}
				if ((parts.Count > 0 || nuggets.Count > 0) && !Inputs.Game.AppendSelection)
				{
					Game.Gui.StateSelectionManager.ClearSelected();
				}
				return;
			}
		}
		using TempList<Part> parts2 = TempList<Part>.Alloc();
		GetPartsToSalvage(parts2, worldSelectionRect, Inputs.Game.AllowSalvageOwnShip);
		if (parts2.Count > 0)
		{
			foreach (Ship ship3 in Sim.PlayerInput.SelectedCrewCommandableShips)
			{
				HashSet<ID<ResourceRules>> autoCollectTypes = ship3.Metadata.GetAutoCollectResourceTypes();
				foreach (Part part in parts2)
				{
					if (CanShipSalvage(ship3, part))
					{
						Game.NetManager.EnqueueInput(new MPSalvagePartInput(ship3, part, autoCollectTypes));
					}
				}
			}
			App.Audio.Play(Rules.SalvageMineSound, AudioGroups.Interface);
		}
		using TempDictionary<Nugget, TempList<(Ship, int, float)>> nuggets2 = TempDictionary<Nugget, TempList<(Ship, int, float)>>.Alloc();
		GetNuggetsToCollect(nuggets2, null, worldSelectionRect);
		if (nuggets2.Count > 0)
		{
			using TempDictionary<(Ship, ID<ResourceRules>), TempList<(IResourceSink, int)>> shipSinks = TempDictionary<(Ship, ID<ResourceRules>), TempList<(IResourceSink, int)>>.Alloc();
			foreach (var (n2, destList) in nuggets2)
			{
				foreach (var item in destList)
				{
					Ship ship4 = item.Item1;
					int amount = item.Item2;
					(Ship, ID<ResourceRules>) key = (ship4, n2.ResourceType);
					if (!shipSinks.TryGetValue(key, out var sinks))
					{
						shipSinks.Add(key, sinks = TempList<(IResourceSink, int)>.Alloc());
						ship4.Resources.GetAllAvailableResourceSinks(n2.ResourceType, MPValueType.Displayed, sinks, includeAnticipatedDeliveries: true);
					}
					int remainingQuantity = amount;
					while (remainingQuantity > 0)
					{
						IResourceSink sink = ship4.Resources.GetBestReceivingSink(n2, remainingQuantity, MPValueType.Displayed, out var capacity, sinks);
						if (sink == null)
						{
							break;
						}
						int quantity = Mathx.Min(remainingQuantity, capacity);
						Game.NetManager.EnqueueInput(new MPMoveResourcesInput(n2, sink, quantity, ship4.Jobs.AllocLocalJobID()));
						remainingQuantity -= quantity;
					}
				}
				destList.Dispose();
			}
			foreach (TempList<(IResourceSink, int)> value in shipSinks.Values)
			{
				value.Dispose();
			}
			if (parts2.Count == 0)
			{
				App.Audio.Play(Rules.GatherFloatingResourcesSound, AudioGroups.Interface);
			}
		}
		if ((parts2.Count > 0 || nuggets2.Count > 0) && !Inputs.Game.AppendSelection)
		{
			Game.Gui.StateSelectionManager.ClearSelected();
		}
	}

	/// <summary>
	/// Fills the specified collection with all of the collectible nuggets within the specified selection rect, along with the ship to which each one should be assigned.
	/// </summary>
	private void GetNuggetsToCollect(Dictionary<Nugget, TempList<(Ship Ship, int Amount, float Dist)>> nuggets, Dictionary<ID<ResourceRules>, int>? quantities, RotRect worldSelectionRect)
	{
		bool changedAssignments;
		using (TempList<Nugget> inRect = TempList<Nugget>.Alloc())
		{
			Sim.Nuggets.FindIntersectingWith(worldSelectionRect, inRect, (Nugget nugget) => nugget.IsWithinSightOfLocalPlayer);
			if (inRect.Count == 0)
			{
				return;
			}
			using TempDictionary<ID<ResourceRules>, TempList<Nugget>> byType = TempDictionary<ID<ResourceRules>, TempList<Nugget>>.Alloc();
			using TempList<(ID<ResourceRules>, TempList<Nugget>)> sortedTypes = TempList<(ID<ResourceRules>, TempList<Nugget>)>.Alloc();
			foreach (Nugget n in inRect)
			{
				if (!byType.TryGetValue(n.ResourceType, out var list))
				{
					list = TempList<Nugget>.Alloc();
					byType.Add(n.ResourceType, list);
					sortedTypes.Add((n.ResourceType, list));
				}
				list.Add(n);
			}
			sortedTypes.Sort(((ID<ResourceRules> Type, TempList<Nugget> List) t1, (ID<ResourceRules> Type, TempList<Nugget> List) t2) =>
			{
				ResourceRules resourceRules = t1.Type.GetResourceRules();
				ResourceRules resourceRules2 = t2.Type.GetResourceRules();
				return resourceRules2.StackCost - resourceRules.StackCost;
			});
			changedAssignments = true;
			using TempDictionary<Ship, TempDictionary<ID<ResourceRules>, int>> plannedDeliveriesPerShip = TempDictionary<Ship, TempDictionary<ID<ResourceRules>, int>>.Alloc();
			using TempHashSet<Nugget> attemptedNuggets = TempHashSet<Nugget>.Alloc();
			while (changedAssignments)
			{
				changedAssignments = false;
				foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
				{
					foreach (var (type, nuggetList) in sortedTypes)
					{
						if (ship.Metadata.IsResourceTypeBanned(type))
						{
							continue;
						}
						if (!plannedDeliveriesPerShip.TryGetValue(ship, out var plannedDeliveries))
						{
							plannedDeliveriesPerShip.Add(ship, plannedDeliveries = TempDictionary<ID<ResourceRules>, int>.Alloc());
						}
						nuggetList.Sort((Nugget nugget, Nugget nugget2) =>
						{
							float num2 = nugget.Location.DistanceTo(ship.WorldBoundingCircle);
							float value = nugget2.Location.DistanceTo(ship.WorldBoundingCircle);
							return num2.CompareTo(value);
						});
						int capacity = ship.Resources.GetRemainingCapacity(type, includeUntypedStorages: true, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, applyResourceLimit: true, plannedDeliveries, MPValueType.Displayed);
						for (int i = 0; i < nuggetList.Count; i++)
						{
							Nugget n2 = nuggetList[i];
							if (ship.Resources.GetAnticipatedPickUp(n2, MPValueType.Displayed) > 0 || ship.WorldBoundingCircle.DistanceTo(n2.WorldLocation) >= GameApp.Rules.Crew.LoseHomeShipWarningDistance)
							{
								continue;
							}
							attemptedNuggets.Add(n2);
							float d = n2.Location.DistanceTo(ship.WorldBoundingCircle);
							int available = _GetRemainingQuantity(n2, d);
							if (available > 0 && capacity > 0)
							{
								int used = Mathx.Min(capacity, available);
								_RecordUsed(n2, ship, used, d);
								plannedDeliveries.AddCount(type, used);
								if (quantities != null)
								{
									quantities.AddCount(type, used);
								}
								capacity -= used;
							}
						}
					}
				}
			}
			if (quantities != null)
			{
				using TempDictionary<ID<ResourceRules>, int> availableAmounts = TempDictionary<ID<ResourceRules>, int>.Alloc();
				foreach (Nugget n3 in attemptedNuggets)
				{
					availableAmounts.AddCount(n3.ResourceType, n3.Quantity);
				}
				foreach (var (resourceType, available2) in availableAmounts)
				{
					int amount = quantities.GetCount(resourceType);
					if (amount < available2)
					{
						quantities[resourceType] = ~amount;
					}
				}
			}
			foreach (TempDictionary<ID<ResourceRules>, int> dict in plannedDeliveriesPerShip.Values)
			{
				dict.Dispose();
			}
			foreach (var item in sortedTypes)
			{
				TempList<Nugget> nuggetList2 = item.Item2;
				nuggetList2.Dispose();
			}
		}
		int _GetRemainingQuantity(Nugget nugget, float distance)
		{
			if (!nuggets.TryGetValue(nugget, out TempList<(Ship, int, float)> list2))
			{
				return nugget.Quantity;
			}
			int quantity = nugget.Quantity;
			for (int j = 0; j < list2.Count && list2[j].Item3 <= distance; j++)
			{
				quantity -= list2[j].Item2;
			}
			return quantity;
		}
		void _RecordUsed(Nugget nugget, Ship item, int num2, float distance)
		{
			if (!nuggets.TryGetValue(nugget, out TempList<(Ship, int, float)> list2))
			{
				nuggets.Add(nugget, list2 = TempList<(Ship, int, float)>.Alloc());
			}
			int nuggetQuantity = nugget.Quantity;
			for (int j = 0; j < list2.Count; j++)
			{
				if (distance < list2[j].Item3)
				{
					list2.Insert(j, (item, num2, distance));
					nuggetQuantity -= num2;
					for (int k = j + 1; k < list2.Count; k++)
					{
						if (nuggetQuantity <= 0)
						{
							changedAssignments = true;
							list2.RemoveRange(k, list2.Count - k);
							break;
						}
						var (s, a, d2) = list2[k];
						if (nuggetQuantity < a)
						{
							a = Mathx.Min(nuggetQuantity, a);
							list2[k] = (s, a, d2);
							changedAssignments = true;
						}
						nuggetQuantity -= a;
					}
					return;
				}
				nuggetQuantity -= list2[j].Item2;
			}
			list2.Add((item, num2, distance));
		}
	}

	/// <summary>
	/// Fills the specified list with all of the parts within the specified selection rect that should be salvaged.
	/// </summary>
	private void GetPartsToSalvage(List<Part> parts, RotRect worldSelectionRect, bool allowSalvageOwnShip)
	{
		bool hasSalvageWeapons = Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => s.Weapons.HasOperationalSalvageWeapons);
		using (TempList<Ship> ships = TempList<Ship>.Alloc())
		{
			Sim.Ships.FindIntersectingWith(worldSelectionRect, ships, approximate: false, (Ship s) => s.IsWithinSightOfLocalPlayer && (allowSalvageOwnShip || (s.CanBeAttackedByLocalPlayer && s.IsJunk && !s.IsSelected)));
			foreach (Ship ship in ships)
			{
				ship.Parts.FindIntersectsWithWorldShape(worldSelectionRect, parts, _CanSalvage);
			}
		}
		bool _CanSalvage(Part p)
		{
			if (p.CanBeSalvagedByLocalPlayer(allowSalvageOwnShip) && (p.Rules.IsCrewSalvageable | hasSalvageWeapons) && p.IsWithinSightOfLocalPlayer)
			{
				return Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => CanShipSalvage(s, p));
			}
			return false;
		}
	}

	/// <summary>
	/// Fills the specified list with all the parts currently being salvaged with the specified selection rect that should be canceled.
	/// </summary>
	private void GetSalvagedPartsToCancel(List<Part> parts, RotRect worldSelectionRect)
	{
		using (TempList<Ship> ships = TempList<Ship>.Alloc())
		{
			Sim.Ships.FindIntersectingWith(worldSelectionRect, ships);
			foreach (Ship ship in ships)
			{
				ship.Parts.FindIntersectsWithWorldShape(worldSelectionRect, parts, _CanCancel);
			}
		}
		bool _CanCancel(Part p)
		{
			return Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => s.Resources.IsSalvaging(p, MPValueType.Displayed));
		}
	}

	/// <summary>
	/// Fills the specified list with all of the nuggets currently being collected within the specified selection rect that should be canceled.
	/// </summary>
	private void GetCollectedNuggetsToCancel(ICollection<Nugget> nuggets, RotRect worldSelectionRect)
	{
		Sim.Nuggets.FindIntersectingWith(worldSelectionRect, nuggets, _CanCancel);
		static bool _CanCancel(Nugget n)
		{
			foreach (ResourceTransferJob rtj in ResourceTransferJob.GetTransferJobsFor(n, MPValueType.Displayed))
			{
				if (rtj.Ship.IsSelected && rtj.Ship.Commands.CanExecuteCrewCommandsFromLocalPlayer)
				{
					return true;
				}
			}
			return false;
		}
	}

	private RotRect GetWorldSelectionRect(in RotRect frRect)
	{
		Vector2 frameLoc = Sim.Camera.ViewController.FrameOfReference?.WorldLocation ?? Vector2.Zero;
		RotRect selectionRect = frRect.Regularize();
		Vector2 worldRectLoc = selectionRect.Location + frameLoc;
		Direction worldRectRot = selectionRect.Rotation;
		return new RotRect(in worldRectLoc, selectionRect.Size, worldRectRot);
	}

	/// <summary>
	/// Returns whether the specified ship can salvage the specified part.
	/// </summary>
	private static bool CanShipSalvage(Ship ship, Part part)
	{
		if ((ship.Metadata.StripSalvage || ship.Metadata.PartProducesUnbannedResourceType(part)) && ship.WorldBoundingCircle.DistanceTo(part.WorldCenter) < GameApp.Rules.Crew.LoseHomeShipWarningDistance)
		{
			return !ship.Resources.IsSalvaging(part, MPValueType.Displayed);
		}
		return false;
	}

	/// <summary>
	/// Called when the frame of reference has changed.
	/// </summary>
	private void OnFrameOfReferenceChanged(object? sender, ValueChangedEventArgs<IFrameOfReference?> e)
	{
		RotRect? frSelectionRect = _frSelectionRect;
		if (frSelectionRect.HasValue)
		{
			RotRect rr = frSelectionRect.GetValueOrDefault();
			Vector2 oldFrameLoc = e.OldValue?.WorldLocation ?? Vector2.Zero;
			Vector2 newFrameLoc = e.NewValue?.WorldLocation ?? Vector2.Zero;
			rr.Location = rr.Corner1 + oldFrameLoc - newFrameLoc;
			_frSelectionRect = rr;
		}
	}
}

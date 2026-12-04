using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Buffs;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Buffs;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The base class for selection states that edit ships.
/// </summary>
internal abstract class BaseBuildState : BaseSelectionState
{
	private Time _lastSoundPlayTime = Time.MinValue;

	private readonly RemovePartState? _removePartState;

	protected readonly IBuildModeProvider _buildModeProvider;

	private bool _showingFloatingError;

	/// <summary>
	/// Gets the rules for this ship design state.
	/// </summary>
	public BuildGuiRules Rules => Game.Rules.GameGui.Build;

	/// <summary>
	/// Gets whether the player is currently editing the ship's blueprints as opposed to the ship itself.
	/// </summary>
	public bool IsEditingBlueprints => _buildModeProvider.IsEditingBlueprints;

	/// <summary>
	/// Gets the text to display in the heads-up-info area.
	/// </summary>
	public virtual string? HudInfo => null;

	/// <summary>
	/// Gets information for any FTL drives being added, or null if no FTL drive is being added.
	/// </summary>
	public virtual List<PendingFtlDrive>? PendingFtlDrives => null;

	/// <summary>
	/// Gets whether this tool is compatible with custom brushes.
	/// </summary>
	public virtual bool IsBrushCompatible => false;

	/// <summary>
	/// Gets whether temporary erase-cursor mode should handle input and drawing.
	/// </summary>
	protected virtual bool EraseCursorMode => Inputs.Design.EraseCursorMode;

	/// <summary>
	/// Invoked when this selection state has executed its action.
	/// </summary>
	public event EventHandler<EventArgs>? Executed;

	/// <summary>
	/// Initializes a new BaseBuildState.
	/// </summary>
	protected BaseBuildState(GameRoot game, IBuildModeProvider buildModeProvider)
		: base(game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (buildModeProvider == null)
		{
			throw new ArgumentNullException("buildModeProvider");
		}
		if (!(this is RemovePartState))
		{
			_removePartState = new RemovePartState(game, buildModeProvider);
		}
		_buildModeProvider = buildModeProvider;
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public virtual void GetContextButtons(List<Widget> btns)
	{
		if (btns == null)
		{
			throw new ArgumentNullException("btns");
		}
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public sealed override void DrawUnderlay()
	{
		if (_removePartState != null && EraseCursorMode)
		{
			_removePartState.DrawUnderlay();
		}
		else
		{
			DrawUnderlayImpl();
		}
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public sealed override void DrawOverlay()
	{
		if (_removePartState != null && EraseCursorMode)
		{
			_removePartState.DrawOverlay();
		}
		else
		{
			DrawOverlayImpl();
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public sealed override void Input()
	{
		if (_removePartState != null && EraseCursorMode)
		{
			_removePartState.Input();
		}
		else
		{
			InputImpl();
		}
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	protected virtual void DrawUnderlayImpl()
	{
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected virtual void DrawOverlayImpl()
	{
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected virtual void InputImpl()
	{
	}

	/// <summary>
	/// Applies the specified ShipUpdateInfo.
	/// This will fail if in live edit mode and the player doesn't have enough money to afford the update.
	/// </summary>
	/// <param name="worldCenter">The world-relative center of the modification; the point at which the floating cost text will appear.</param>
	protected bool TryApplyUpdate(ShipUpdateInfo sui, Vector2 worldCenter, Dictionary<PartSaveData, PartMetadata>? partMetadata = null, bool playSound = true)
	{
		if (sui == null)
		{
			throw new ArgumentNullException("sui");
		}
		if (sui.HasModifications || (partMetadata != null && partMetadata.Values.Any((PartMetadata pm) => pm.HasMetadata)))
		{
			if (sui.HasPhysicalModifications && !sui.Ship.IsConstructionLegal)
			{
				return false;
			}
			using ShipCost cost = GetCost(sui);
			bool allowPartialConstruction = (bool)Inputs.Design.ConfirmPartialBuild && Sim.Mode.AllowInsufficientResources(sui.Ship);
			if (!IsEditingBlueprints)
			{
				using TempList<ID<ResourceRules>> insufficientResources = TempList<ID<ResourceRules>>.Alloc();
				if (!allowPartialConstruction && !cost.CanLocalPlayerAfford(sui.Ship, out var insufficientCredits, insufficientResources, MPValueType.Displayed))
				{
					PlayErrorSound();
					if (!_showingFloatingError)
					{
						_showingFloatingError = true;
						string text = ShipCost.GetInsufficientText(insufficientCredits, insufficientResources);
						Game.Gui.CreateFloatingText(text, Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor, 1f, null, 1f, xmlFormatting: false, () =>
						{
							_showingFloatingError = false;
						});
						if (insufficientCredits)
						{
							Game.Gui.PlayerMoneyLabel.Flash(Rules.ErrorFlashCount, Rules.ErrorFlashInterval);
						}
						else
						{
							Game.Gui.PlayerResourcesDisplay.FlashResources(insufficientResources, Rules.ErrorFlashCount, Rules.ErrorFlashInterval);
						}
					}
					return false;
				}
				if (Game.Gui.ShipGui.BuildToolbox.HasInsufficientCommandPoints(sui.GetNetPhysicalCommandPointDelta()))
				{
					PlayErrorSound();
					if (!_showingFloatingError)
					{
						_showingFloatingError = true;
						Game.Gui.CreateFloatingText(Strings.GetText("BuildBox/InsufficientCommandPoints"), Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor, 1f, null, 1f, xmlFormatting: false, () =>
						{
							_showingFloatingError = false;
						});
						Game.Gui.ShipGui.BuildToolbox.FlashCommandPoints();
					}
					return false;
				}
				if ((sui.CrewToHireOrFire < 0 || sui.CrewIDsToFire.Count > 0) && !sui.Ship.Sim.Mode.AllowRemoveCrew(sui.Ship, automatic: true, out var _))
				{
					PlayErrorSound();
					if (!_showingFloatingError)
					{
						_showingFloatingError = true;
						Game.Gui.CreateFloatingText(Strings.GetText("BuildBox/InsufficientBeds"), Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor, 1f, null, 1f, xmlFormatting: false, () =>
						{
							_showingFloatingError = false;
						});
					}
					return false;
				}
			}
			if (Settings.RequirePartialRefundConfirmation && !Inputs.Design.ConfirmPartialRefund && sui.IsPartialDeconstructionRefund())
			{
				PlayErrorSound();
				if (!_showingFloatingError)
				{
					_showingFloatingError = true;
					string text2 = Strings.GetText("BuildBox/PartialRefundOnly") + "\n" + Strings.GetText("BuildBox/PartialRefundOnlyConfirm");
					Game.Gui.CreateFloatingText(text2, Sim.WorldMouseLoc, Color.White, 1f, null, 1f, xmlFormatting: true, () =>
					{
						_showingFloatingError = false;
					});
				}
				return false;
			}
			if (sui.Ship.NeedsRebuild)
			{
				using ShipUpdateInfo rebuildSui = ShipUpdateInfo.Alloc(sui.Ship);
				if (!rebuildSui.TryConstruct(ConstructionFlags.RebuildDestroyed, 0, checkBlocked: false))
				{
					throw new Exception("Needed to rebuild before constructing but failed for some reason.");
				}
				using ShipUpdateInfo historySui = sui.Clone();
				historySui.Exclude(rebuildSui);
				sui.Ship.BuildHistory.RegisterUpdate(historySui);
			}
			else
			{
				sui.Ship.BuildHistory.RegisterUpdate(sui);
			}
			UpdateShipFlags flags = UpdateShipFlags.Build | UpdateShipFlags.DestroyBlocking;
			flags = (IsEditingBlueprints ? (flags | UpdateShipFlags.BlueprintsOnly) : (flags | UpdateShipFlags.UpdateDestroyed));
			if (allowPartialConstruction)
			{
				flags |= UpdateShipFlags.AllowPartialConstruction;
			}
			Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, flags, partMetadata));
			sui.Ship.Metadata.HasUnsavedChanges = true;
			CreateFloatingCostText(cost, worldCenter);
			if (playSound && App.Clock.Time > _lastSoundPlayTime + 0.05f)
			{
				bool playedSound = true;
				if (sui.HasPhysicalModifications && Sim.Mode.GetConstructionMode(sui.Ship) != ConstructionMode.CrewResources)
				{
					Game.Gui.ShipGui.BuildToolbox.PlayBuildPartSound(sui);
				}
				else if (sui.HasBlueprintAdditions)
				{
					Game.Gui.ShipGui.BuildToolbox.PlayBuildBlueprintPartSound(sui);
				}
				else if (sui.HasBlueprintModifications)
				{
					App.Audio.Play(Rules.BlueprintDeleteSound, AudioGroups.Interface);
				}
				else
				{
					playedSound = false;
				}
				if (playedSound)
				{
					_lastSoundPlayTime = App.Clock.Time;
				}
			}
		}
		Executed?.Invoke(this, EventArgs.Empty);
		return true;
	}

	/// <summary>
	/// Returns the cost of applying the specified ShipUpdateInfo.
	/// This will return either the physical cost or the blueprint cost depending on whether
	/// we are in live edit mode or blueprint mode.
	/// </summary>
	protected ShipCost GetCost(ShipUpdateInfo sui, bool returnFinalCost = true)
	{
		if (sui == null)
		{
			throw new ArgumentNullException("sui");
		}
		if (IsEditingBlueprints)
		{
			return sui.GetTotalBlueprintCost();
		}
		return sui.GetTotalPhysicalCost(MPValueType.Displayed, null, null, returnFinalCost);
	}

	/// <summary>
	/// Draws a small text label beneath the mouse cursor showing the specified cost.
	/// </summary>
	protected void DrawCostTextUnderCursor(ShipUpdateInfo sui, string? extraText = null)
	{
		if (sui.IsPartialDeconstructionRefund())
		{
			if (extraText != null)
			{
				extraText += "\n";
			}
			extraText = extraText + "\n" + Strings.GetText("BuildBox/PartialRefundOnly");
			if (Settings.RequirePartialRefundConfirmation)
			{
				extraText = extraText + "\n" + Strings.GetText("BuildBox/PartialRefundOnlyConfirm");
			}
		}
		using ShipCost cost = GetCost(sui);
		DrawCostTextUnderCursor(cost, sui.Ship, extraText);
	}

	/// <summary>
	/// Draws a small text label beneath the mouse cursor showing the specified cost.
	/// </summary>
	protected void DrawCostTextUnderCursor(ShipCost cost, Ship ship, string? extraText = null)
	{
		DrawCostTextUnderCursor(cost, ship, !IsEditingBlueprints, !IsEditingBlueprints, extraText);
	}

	/// <summary>
	/// Draws the prohibited zones for the specified part.
	/// </summary>
	protected void DrawProhibitedZones(PartRules part, IntVector2 partLoc, int partRot, bool partFlipX)
	{
		foreach (ID<ProhibitCategory> cat in part.ShipRules.Blueprints.DrawProhibitedZoneCategories)
		{
			foreach (IntVector2 cell in part.GetProhibitedCells(cat, partLoc, partRot, partFlipX))
			{
				DrawProhibitedCell(cell);
			}
		}
		IntRect fullRect = part.GetRect(partLoc, partRot);
		IntRect physicalRect = part.GetPhysicalRect(partLoc, partRot, partFlipX);
		if (!(fullRect != physicalRect))
		{
			return;
		}
		foreach (IntVector2 cell2 in fullRect.Where((IntVector2 c) => !physicalRect.Contains(in c)))
		{
			DrawProhibitedCell(cell2);
		}
	}

	/// <summary>
	/// Draws a prohibited cell at the specified location.
	/// </summary>
	private void DrawProhibitedCell(IntVector2 cell)
	{
		Rect r = new Rect((Vector2)cell, in Vector2.One);
		App.Graphics.SetToMaterial(Rules.ProhibitedZoneSprite);
		App.Graphics.Draw<Quad>(new Quad(r, Rules.ProhibitedZoneSprite));
	}

	/// <summary>
	/// Draws an X over a part to be removed.
	/// </summary>
	protected void DrawRemovePartXRect(Rect rect)
	{
		Vector2 size = new Vector2(Mathx.Max(rect.Width, 0.4f), Mathx.Max(rect.Height, 0.4f));
		rect = Rect.CenteredOn(rect.Center, in size);
		rect = rect.Inflate(0f - Rules.RemovePartXLineRectDeflate);
		Rules.RemovePartXLine.Draw(rect.TopLeftCorner, rect.BottomRightCorner, Color.White, Mathx.Sqrt(Sim.Camera.UniformScale));
		Rules.RemovePartXLine.Draw(rect.TopRightCorner, rect.BottomLeftCorner, Color.White, Mathx.Sqrt(Sim.Camera.UniformScale));
	}

	/// <summary>
	/// Draws a buff icon.
	/// </summary>
	protected void DrawBuffIcon(Ship ship, BuffType buffType, IntRect receiverRect, float buffValue, out bool drewIcon)
	{
		Vector2 center = ((Rect)receiverRect).Center;
		drewIcon = false;
		if (buffType.Icon != null)
		{
			Direction rot = Sim.Camera.Rotation - (Angle)ship.WorldRotation;
			RotRect rect = RotRect.CenteredOn(in center, buffType.Icon.Size, rot);
			App.Graphics.SetToMaterial(buffType.Icon);
			App.Graphics.Draw<Quad>(new Quad(rect, buffType.Icon));
			drewIcon = true;
		}
		if (buffType.IconTextFormatKey != null)
		{
			float textValue = buffValue * buffType.IconTextMultiply + buffType.IconTextAdd;
			if (buffType.ShowIconTextForZeroValue || !textValue.Equals(0f))
			{
				string text = Strings.FormatText(buffType.IconTextFormatKey, textValue);
				Vector2 textLoc = Sim.Viewport.TransformScreenPointFromWorld(ship.TransformPointToWorld(center));
				BaseSelectionState.DrawText(textLoc, text, HAlignment.Center, VAlignment.Center, background: false);
				drewIcon = true;
			}
		}
	}

	/// <summary>
	/// Draws buff information for the specified part.
	/// </summary>
	protected void DrawBuffInfoForPart(BlueprintPart part)
	{
		Ship ship = part.Ship;
		foreach (BlueprintPartBuffProvider buffProvider in part.Components.OfType<BlueprintPartBuffProvider>())
		{
			if (!BasePartBuffProviderRules.ShouldDrawProviderOverlay(buffProvider, (ID<PartToggleGuiRules> id) => GetToggleMode(ship, buffProvider.Part, id)))
			{
				continue;
			}
			using TempList<(BlueprintPart, BuffType, float)> receivers = TempList<(BlueprintPart, BuffType, float)>.Alloc();
			GetBuffReceiversRecursive(ship, buffProvider, receivers, part, GetToggleMode);
			receivers.Sort(((BlueprintPart Receiver, BuffType BuffType, float BuffValue) r1, (BlueprintPart Receiver, BuffType BuffType, float BuffValue) r2) => r2.BuffType.IconPriority.CompareTo(r1.BuffType.IconPriority));
			using TempHashSet<BlueprintPart> drawnBuffIcons = TempHashSet<BlueprintPart>.Alloc();
			foreach (var (receiver, buffType, buffValue) in receivers)
			{
				if (!drawnBuffIcons.Contains(receiver))
				{
					DrawBuffIcon(ship, buffType, receiver.PhysicalRect, buffValue, out var drewIcon);
					if (drewIcon)
					{
						drawnBuffIcons.Add(receiver);
					}
				}
			}
		}
		if (part.Rules.ReceivableBuffs == null)
		{
			return;
		}
		bool drewIcon2 = false;
		foreach (BuffType buffType2 in part.Rules.ReceivableBuffs.OrderBy((BuffType b) => -b.IconPriority))
		{
			using TempList<BlueprintPartBuffProvider> providers = TempList<BlueprintPartBuffProvider>.Alloc();
			float? buffValue2 = GetBuffValueAndProvidersRecursive(ship, part, buffType2, providers, part, GetToggleMode);
			for (int i = 0; i < providers.Count; i++)
			{
				BaseSelectionState.DrawRect(providers[i].Part.PhysicalRect, buffType2.RectBorderColor, buffType2.RectFillColor);
			}
			if (buffValue2.HasValue && providers.Count > 0 && !drewIcon2)
			{
				DrawBuffIcon(ship, buffType2, part.PhysicalRect, buffValue2.Value, out drewIcon2);
			}
		}
	}

	/// <summary>
	/// Returns the receiver for the specified provider, including any indirect receivers.
	/// </summary>
	protected static void GetBuffReceiversRecursive(Ship ship, BlueprintPartBuffProvider buffProvider, List<(BlueprintPart, BuffType, float)> receivers, BlueprintPart originalPart, Func<Ship, PartInfo, ID<PartToggleGuiRules>, int> getToggleMode)
	{
		BuffType buffType = buffProvider.Rules.BuffType;
		BuffManager shipBuffs = ship.BlueprintParts.GetBuffManager(buffType);
		using TempList<(IBuffReceiver, float)> localReceivers = TempList<(IBuffReceiver, float)>.Alloc();
		shipBuffs.GetBuffReceivers(buffProvider, localReceivers);
		foreach (var (receiver, value) in localReceivers)
		{
			if (!(receiver is BlueprintPart receiverPart) || receivers.Contains((receiverPart, buffType, value)))
			{
				continue;
			}
			if (receiverPart != originalPart)
			{
				receivers.Add((receiverPart, buffType, value));
			}
			foreach (BlueprintPartBuffProvider provider in receiverPart.Components.OfType<BlueprintPartBuffProvider>())
			{
				if (provider.Rules.ChainsFromBuffType == buffType && BasePartBuffProviderRules.ShouldDrawProviderOverlay(provider, (ID<PartToggleGuiRules> id) => getToggleMode(ship, provider.Part, id)))
				{
					GetBuffReceiversRecursive(ship, provider, receivers, originalPart, getToggleMode);
				}
			}
		}
	}

	/// <summary>
	/// Returns the value and providers for the specified part and buff type, including any indirect providers.
	/// </summary>
	protected static float? GetBuffValueAndProvidersRecursive(Ship ship, BlueprintPart part, BuffType buffType, List<BlueprintPartBuffProvider> providers, BlueprintPart originalPart, Func<Ship, PartInfo, ID<PartToggleGuiRules>, int> getToggleMode)
	{
		BuffManager shipBuffs = ship.BlueprintParts.GetBuffManager(buffType);
		using TempList<IBuffProvider> localProviders = TempList<IBuffProvider>.Alloc();
		float? buffValue = shipBuffs.GetBuffProviders(part, localProviders);
		foreach (IBuffProvider lp in localProviders)
		{
			BlueprintPartBuffProvider bpbp = lp as BlueprintPartBuffProvider;
			if (bpbp != null && !providers.Contains(bpbp) && BasePartBuffProviderRules.ShouldDrawProviderOverlay(bpbp, (ID<PartToggleGuiRules> id) => getToggleMode(ship, bpbp.Part, id)))
			{
				if (bpbp.Part != originalPart)
				{
					providers.Add(bpbp);
				}
				if (bpbp.Rules.ChainsFromBuffType != null)
				{
					GetBuffValueAndProvidersRecursive(ship, bpbp.Part, bpbp.Rules.ChainsFromBuffType, providers, originalPart, getToggleMode);
				}
			}
		}
		return buffValue;
	}

	/// <summary>
	/// Returns the parts that mirror the specified part depending on the current mirror settings.
	/// </summary>
	protected static IEnumerable<BlueprintPart> GetMirroredParts(BlueprintPart part, bool allowDuplicates = false)
	{
		return part.Ship?.BlueprintParts.GetMirroredParts(part, MirrorClass.Build, allowDuplicates) ?? Enumerable.Empty<BlueprintPart>();
	}

	/// <summary>
	/// Returns the parts that mirror the specified part depending on the current mirror settings.
	/// </summary>
	protected static IEnumerable<Part> GetMirroredParts(Part part, bool allowDuplicates = false)
	{
		return part.Ship.Parts.GetMirroredParts(part, MirrorClass.Build, allowDuplicates);
	}

	/// <summary>
	/// Returns the doors that mirror the specified door depending on the current mirror settings.
	/// </summary>
	protected static IEnumerable<BlueprintDoor> GetMirroredDoors(BlueprintDoor door, bool allowDuplicates = false)
	{
		return door.Ship?.BlueprintDoors.GetMirroredDoors(door, MirrorClass.Build, allowDuplicates) ?? Enumerable.Empty<BlueprintDoor>();
	}

	/// <summary>
	/// Returns the doors that mirror the specified door depending on the current mirror settings.
	/// </summary>
	protected static IEnumerable<Door> GetMirroredDoors(Door door, bool allowDuplicates = false)
	{
		return door.Ship.Doors.GetMirroredDoors(door, MirrorClass.Build, allowDuplicates);
	}

	/// <summary>
	/// Outputs info about crew paths for the specified part.
	/// </summary>
	/// <returns>Whether all of the required sources are satisfied.</returns>
	protected bool GetCrewPathInfo(Ship ship, PartInfo part, List<(List<IntVector2>, CappedLine)> paths, StringBuilder cursorText, Func<PartInfo, ID<PartToggleGuiRules>, int> getToggleMode, ShipUpdateInfo? sui = null, int indent = 0, bool checkDoorAccess = true)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (paths == null)
		{
			throw new ArgumentNullException("paths");
		}
		if (cursorText == null)
		{
			throw new ArgumentNullException("cursorText");
		}
		BlueprintPathfinder pathfinder = null;
		bool firstCursorText = true;
		string indentStr = _MakeIndentString();
		if (checkDoorAccess && !part.Rules.NoAutoDoors && part.Rules.HasDoorLocations && part.Rules.DoorAccessWarningLevel != AccessWarningLevel.None)
		{
			if (pathfinder == null)
			{
				pathfinder = new BlueprintPathfinder(ship, sui);
			}
			if (!pathfinder.HasPathToOutside(part, requireWalled: true))
			{
				if (part.Rules.DoorAccessWarningLevel == AccessWarningLevel.Strong)
				{
					_AddCursorText(indentStr + Strings.GetText("BuildBox/NoDoorAccess"));
				}
				else
				{
					_AddCursorText(indentStr + Strings.GetText("BuildBox/NoDoorAccessWeak"));
				}
			}
			else
			{
				_AddCursorText(indentStr + Strings.GetText("BuildBox/HasDoorAccess"));
			}
		}
		if (!Settings.BuildShowNearestPaths)
		{
			return true;
		}
		AccessWarningLevel requiresCrew = AccessWarningLevel.None;
		TempDictionary<ID<ResourceRules>, AccessWarningLevel> requiresResources = TempDictionary<ID<ResourceRules>, AccessWarningLevel>.Alloc();
		try
		{
			_ScanComponents(part.Rules.Components);
			bool satisfied = true;
			if (requiresCrew != AccessWarningLevel.None)
			{
				if (pathfinder == null)
				{
					pathfinder = new BlueprintPathfinder(ship, sui);
				}
				List<IntVector2> path = new List<IntVector2>();
				if (float.IsPositiveInfinity(pathfinder.GetPathToNearestCrewSource(part, path)))
				{
					if (requiresCrew == AccessWarningLevel.Strong)
					{
						_AddCursorText(indentStr + Strings.GetText("BuildBox/NoCrewAccess"));
					}
					else
					{
						_AddCursorText(indentStr + Strings.GetText("BuildBox/NoCrewAccessWeak"));
					}
					satisfied = false;
				}
				else if (indent == 0)
				{
					int dist = path.Count - 1;
					if (dist >= Rules.CrewPathLineStrongWarningDist && requiresCrew == AccessWarningLevel.Strong)
					{
						paths.Add((path, Rules.CrewPathStrongWarningLine));
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NearestCrewStrongWarningFmt", dist));
					}
					else if (dist >= Rules.CrewPathLineWarningDist)
					{
						paths.Add((path, Rules.CrewPathWarningLine));
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NearestCrewWarningFmt", dist));
					}
					else
					{
						paths.Add((path, Rules.CrewPathLine));
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NearestCrewFmt", dist));
					}
				}
			}
			foreach (var (resourceType, lvl) in requiresResources)
			{
				if (pathfinder == null)
				{
					pathfinder = new BlueprintPathfinder(ship, sui);
				}
				ResourceRules resourceRules = resourceType.GetResourceRules();
				string resourceName = (resourceRules.PluralNameKey ?? resourceRules.NameKey).Text;
				List<IntVector2> path2 = new List<IntVector2>();
				if (float.IsPositiveInfinity(pathfinder.GetPathToNearestResourceSupplier(part, resourceType, getToggleMode, path2)))
				{
					if (lvl == AccessWarningLevel.Strong)
					{
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NoResourceAccessFmt", resourceName));
					}
					else
					{
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NoResourceAccessWeakFmt", resourceName));
					}
					satisfied = false;
					continue;
				}
				PartInfo? partInfo;
				if (sui == null)
				{
					partInfo = null;
				}
				else
				{
					partInfo = sui.GetCurrentBlueprintPartAtCell(path2[path2.Count - 1]);
				}
				PartInfo? partInfo2 = partInfo;
				PartInfo partInfo3;
				if (!partInfo2.HasValue)
				{
					partInfo3 = ship.BlueprintParts[path2[path2.Count - 1]];
				}
				else
				{
					partInfo3 = partInfo2.GetValueOrDefault();
				}
				PartInfo supplier = partInfo3;
				StringBuilder subPartCursorText;
				using (TempStringBuilder.Alloc(out subPartCursorText))
				{
					bool subPartSatisfied = GetCrewPathInfo(ship, supplier, paths, subPartCursorText, getToggleMode, sui, indent + 1, checkDoorAccess: false);
					int dist2 = path2.Count - 1;
					if (indent == 0)
					{
						if (dist2 >= Rules.CrewPathLineStrongWarningDist)
						{
							paths.Add((path2, Rules.CrewPathStrongWarningLine));
						}
						else if (dist2 >= Rules.CrewPathLineWarningDist || !subPartSatisfied)
						{
							paths.Add((path2, Rules.CrewPathWarningLine));
						}
						else
						{
							paths.Add((path2, Rules.CrewPathLine));
						}
					}
					if (dist2 >= Rules.CrewPathLineStrongWarningDist && lvl == AccessWarningLevel.Strong)
					{
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NearestResourceStrongWarningFmt", resourceName, dist2));
					}
					else if (dist2 >= Rules.CrewPathLineWarningDist || !subPartSatisfied)
					{
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NearestResourceWarningFmt", resourceName, dist2));
					}
					else if (indent == 0)
					{
						_AddCursorText(indentStr + Strings.FormatText("BuildBox/NearestResourceFmt", resourceName, dist2));
					}
					cursorText.Append(subPartCursorText);
					if (!subPartSatisfied)
					{
						satisfied = false;
					}
				}
			}
			return satisfied;
		}
		finally
		{
			if (requiresResources != null)
			{
				((IDisposable)requiresResources).Dispose();
			}
		}
		void _AddCursorText(string text)
		{
			if (firstCursorText && indent == 0)
			{
				if (cursorText.Length == 0)
				{
					cursorText.Append("<s8> \n</s8>" + text);
				}
				else
				{
					cursorText.Append("<s8>\n \n</s8>" + text);
				}
				firstCursorText = false;
			}
			else
			{
				cursorText.Append("\n" + text);
			}
		}
		string _MakeIndentString()
		{
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				for (int i = 0; i < indent; i++)
				{
					if (i < indent - 1)
					{
						sb.Append(Strings.GetText("BuildBox/IndentTransparent"));
					}
					else
					{
						sb.Append(Strings.GetText("BuildBox/Indent"));
					}
				}
				return sb.ToString();
			}
		}
		void _ScanComponents(IEnumerable<PartComponentRules> components)
		{
			foreach (PartComponentRules pcr in components)
			{
				if (!(pcr is PartCrewRules partCrewRules))
				{
					if (pcr is BaseResourceStorageRules storageRules)
					{
						if (storageRules.SuppliesResources)
						{
							requiresCrew = (AccessWarningLevel)Mathx.Max((int)requiresCrew, (int)storageRules.AccessWarningLevel);
						}
					}
					else if (!(pcr is FlexResourceGridRules flexGridRules))
					{
						if (!(pcr is ResourceConsumerRules consumer))
						{
							if (pcr is PartToggledComponentsRules toggledComponents && (toggledComponents.IncludeInBlueprints == PartToggledComponentsRules.IncludeInBlueprintsMode.True || (toggledComponents.IncludeInBlueprints == PartToggledComponentsRules.IncludeInBlueprintsMode.Dynamic && toggledComponents.IsBlueprintToggleOn(part.Rules, (ID<PartToggleGuiRules> id) => getToggleMode(part, id)))))
							{
								_ScanComponents(toggledComponents.Components);
							}
						}
						else if (consumer.AccessWarningLevel != AccessWarningLevel.None)
						{
							requiresResources.TryGetValue(consumer.ResourceType, out var curLvl);
							requiresResources[consumer.ResourceType] = (AccessWarningLevel)Mathx.Max((int)curLvl, (int)consumer.AccessWarningLevel);
						}
					}
					else
					{
						requiresCrew = (AccessWarningLevel)Mathx.Max((int)requiresCrew, (int)flexGridRules.AccessWarningLevel);
					}
				}
				else
				{
					requiresCrew = (AccessWarningLevel)Mathx.Max((int)requiresCrew, (int)partCrewRules.AccessWarningLevel);
				}
			}
		}
	}

	/// <summary>
	/// Draws any relevant crew paths for the specified part.
	/// </summary>
	protected void DrawCrewPaths(List<(List<IntVector2>, CappedLine)> paths)
	{
		if (paths.Count == 0)
		{
			return;
		}
		Vector2 offset = (float)(paths.Count - 1) * Rules.CrewPathOverlapSeparation / -2f;
		foreach (var (path, lineType) in paths)
		{
			DrawCrewPath(path, lineType, offset);
			offset += Rules.CrewPathOverlapSeparation;
		}
	}

	/// <summary>
	/// Draws the specified crew path.
	/// </summary>
	private void DrawCrewPath(List<IntVector2> path, CappedLine lineType, Vector2 offset)
	{
		Vector2 p1 = (Vector2)path[0] + Vector2.Half + offset;
		Vector2? p2 = null;
		float length = 0f;
		for (int i = 1; i < path.Count; i++)
		{
			Vector2 p3 = (Vector2)path[i] + Vector2.Half + offset;
			if (!p2.HasValue || new Line(in p1, p2.Value).DistanceTo(in p3) < 0.01f)
			{
				p2 = p3;
				continue;
			}
			_DrawPath(new Segment(p2.Value, in p1), drawBeginCap: false);
			p1 = p2.Value;
			p2 = p3;
		}
		if (p2.HasValue)
		{
			_DrawPath(new Segment(p2.Value, in p1), drawBeginCap: true);
		}
		void _DrawPath(Segment seg, bool drawBeginCap)
		{
			length += seg.Length;
			float scale = Mathx.Sqrt(Sim.Camera.UniformScale);
			lineType.Draw(seg.Point1, seg.Point2, Color.White, scale, 0f - length - (float)App.Clock.Time * Rules.CrewPathLineUSpeed * scale, drawLine: true, drawBeginCap);
		}
	}

	/// <summary>
	/// Returns the mode of a toggle for the specified part.
	/// </summary>
	protected int GetToggleMode(Ship ship, PartInfo part, ID<PartToggleGuiRules> id)
	{
		(PartSaveData, ID<PartToggleGuiRules>) key = (new PartSaveData(part), id);
		return ship.Metadata.PartUIToggleStates.Get(key, IsEditingBlueprints) ?? part.Rules.UIToggleComponentsByID[id].Default;
	}
}

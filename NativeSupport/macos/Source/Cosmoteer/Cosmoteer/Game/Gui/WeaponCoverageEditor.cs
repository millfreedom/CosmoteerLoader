using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Provides live interaction and rendering for editing selected weapons' coverage.
/// </summary>
internal class WeaponCoverageEditor
{
	/// <summary>
	/// Specifies which idle coverage interactions are permitted for the current pointer location.
	/// </summary>
	public enum InteractionMode
	{
		Disabled,
		PartObstructed,
		Full
	}

	public enum HandleType
	{
		None,
		Range,
		EitherAngle,
		NearAngle,
		FarAngle,
		NearCorner,
		FarCorner,
		Rest
	}

	/// <summary>
	/// Identifies each weapon's distinct lines within a coverage batch.
	/// </summary>
	private enum CoverageLineSide
	{
		Near,
		Far
	}

	/// <summary>
	/// Stores one frame-local coverage entry.
	/// </summary>
	private readonly record struct EditorCoverage(WeaponCoverage Coverage, MirrorAxis MirrorAxis);

	private sealed class DragInfo
	{
		public readonly Weapon Weapon;

		public HandleType Handle;

		public readonly Vector2 StartShipMouseLoc;

		public readonly Vector2 ShipGrabOffset;

		public readonly MirrorAxis MirrorAxis;

		/// <summary>
		/// Stores the stable origin information for one drag.
		/// </summary>
		public DragInfo(Weapon weapon, HandleType handle, Vector2 startShipMouseLoc, Vector2 shipGrabPoint, MirrorAxis mirrorAxis)
		{
			Weapon = weapon;
			Handle = handle;
			StartShipMouseLoc = startShipMouseLoc;
			ShipGrabOffset = startShipMouseLoc - shipGrabPoint;
			MirrorAxis = mirrorAxis;
		}
	}

	private readonly record struct Hit(Weapon? Weapon, HandleType Handle, Vector2 Location, Direction Direction, float DistanceSquared)
	{
		/// <summary>
		/// Gets whether this hit does not represent a handle.
		/// </summary>
		public bool IsEmpty => Handle == HandleType.None;

		public static readonly Hit None = new Hit(null, HandleType.None, default, default, float.MaxValue);
	}

	private readonly Dictionary<Weapon, EditorCoverage> _coverages = new Dictionary<Weapon, EditorCoverage>();

	private Hit _hover;

	private DragInfo? _currentDrag;

	private MirrorClass? _mirrorClass;

	private BatchedCappedLineRenderer<Weapon, CoverageLineSide>? _coverageLines;

	private BatchedCappedLineRenderer<Weapon, CoverageLineSide>? _mirroredCoverageLines;

	/// <summary>
	/// Gets whether rotation is requested or implied by the hovered or dragged weapon's forced zero-width arc.
	/// </summary>
	private bool RotateArcInput
	{
		get
		{
			if (!Inputs.Game.AdjustWeaponCoverageRotateArc)
			{
				if ((_currentDrag?.Weapon ?? _hover.Weapon) is TurretWeapon turretWeapon)
				{
					TurretWeaponRules rules = turretWeapon.Rules;
					if (rules != null)
					{
						return rules.ForceCustomCoverageWidthZero;
					}
				}
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether the sides of the coverage arc should converge. (The effective rotate input and symmetric input are both active.)
	/// </summary>
	public bool ConvergeSides
	{
		get
		{
			if (RotateArcInput)
			{
				return Inputs.Game.AdjustWeaponCoverageSymmetricSides;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether moving one side of the coverage arc should move the other side by the same amount in the same direction, preserving the arc's width.
	/// </summary>
	public bool RotateArc
	{
		get
		{
			if (RotateArcInput)
			{
				return !Inputs.Game.AdjustWeaponCoverageSymmetricSides;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether moving one side of the coverage arc should move the other side by the same amount in the opposite direction.
	/// </summary>
	public bool SymmetricSides
	{
		get
		{
			if ((bool)Inputs.Game.AdjustWeaponCoverageSymmetricSides)
			{
				return !RotateArcInput;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether all selected weapons should be edited.
	/// </summary>
	public static bool EditAll => Settings.AdjustWeaponCoverageEditAll != (bool)Inputs.Game.AdjustWeaponCoverageEditAll;

	/// <summary>
	/// Gets range Snap Increment
	/// </summary>
	public float RangeSnapIncrement
	{
		get
		{
			if (Settings.AdjustWeaponCoverageIntegerSnapping != (bool)Inputs.Game.AdjustWeaponCoverageFinePrecision)
			{
				return Rules.CoverageRangeSnapIncrement;
			}
			return Rules.CoverageFineRangeSnapIncrement;
		}
	}

	/// <summary>
	/// Gets angle Snap Increment
	/// </summary>
	public float AngleSnapIncrement
	{
		get
		{
			if (Settings.AdjustWeaponCoverageIntegerSnapping != (bool)Inputs.Game.AdjustWeaponCoverageFinePrecision)
			{
				return Rules.CoverageAngleSnapIncrement;
			}
			return Rules.CoverageFineAngleSnapIncrement;
		}
	}

	/// <summary>
	/// Gets the angular tolerance in degrees for treating dragged arc edges as coincident.
	/// </summary>
	private float AngleSnapTolerance => AngleSnapIncrement / 2f;

	/// <summary>
	/// Gets the game that owns this editor.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets whether this editor is being used from build mode.
	/// </summary>
	public bool IsBuildMode { get; }

	/// <summary>
	/// Gets whether this editor is currently adjusting weapon coverage.
	/// </summary>
	public bool IsDragging => _currentDrag != null;

	/// <summary>
	/// Gets whether the cursor is over a grabbable coverage handle (or dragging one).
	/// </summary>
	public bool IsOverHandle
	{
		get
		{
			if (_hover.IsEmpty)
			{
				return IsDragging;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the current localized coverage readout.
	/// </summary>
	public string? ReadoutText { get; private set; }

	/// <summary>
	/// Gets the presentation rules used by this editor.
	/// </summary>
	private AdjustWeaponCoverageGuiRules Rules => Game.Gui.Rules.AdjustWeaponCoverage;

	/// <summary>
	/// Creates a weapon coverage editor for the specified game.
	/// </summary>
	public WeaponCoverageEditor(GameRoot game, bool isBuildMode = false)
	{
		Game = game;
		IsBuildMode = isBuildMode;
	}

	/// <summary>
	/// Updates coverage interaction for the currently selected parts.
	/// Returns true when a coverage change was submitted.
	/// </summary>
	public bool Update(IEnumerable<Part> selectedParts, InteractionMode interactionMode, MirrorClass? mirrorClass = null)
	{
		UpdateCoverages(selectedParts, mirrorClass);
		_mirrorClass = mirrorClass;
		UpdateHover(interactionMode);
		ReadoutText = GetReadoutText();
		if (!_hover.IsEmpty || _currentDrag != null)
		{
			Game.Cursor = Rules.CoverageCursor;
		}
		bool submitted = false;
		if (_currentDrag != null)
		{
			if (Inputs.Game.CancelTool.WasPressed)
			{
				CancelDragging();
				UpdateHover(interactionMode);
			}
			else if (!Inputs.Game.UseTool)
			{
				submitted = CommitCoverages();
				CancelDragging();
				UpdateHover(interactionMode);
			}
		}
		else if (interactionMode != InteractionMode.Disabled && !_hover.IsEmpty)
		{
			if (Inputs.Game.CancelTool.WasPressed)
			{
				submitted = ResetHoveredCoverage();
			}
			else if (Inputs.Game.UseTool.WasPressed && !_hover.IsEmpty)
			{
				BeginDragging();
			}
		}
		return submitted;
	}

	/// <summary>
	/// Draws the current effective coverage for every weapon.
	/// </summary>
	public void Draw()
	{
		DrawArcFills();
		DrawPhysicalLimits();
		DrawWeapons();
	}

	/// <summary>
	/// Idempotently clears the active drag and hover state.
	/// </summary>
	public void Clear()
	{
		CancelDragging();
		_hover = Hit.None;
		_coverages.Clear();
		ReadoutText = null;
		_coverageLines?.Dispose();
		_coverageLines = null;
		_mirroredCoverageLines?.Dispose();
		_mirroredCoverageLines = null;
	}

	/// <summary>
	/// Gets whether the specified parts have custom weapon coverage that can be reset by the local player.
	/// </summary>
	public static bool HasResettableCustomWeaponCoverage(GameRoot game, IEnumerable<Part> parts, bool isBuildMode = false)
	{
		foreach (Part part in parts)
		{
			foreach (Weapon weapon in Weapon.GetAllOnPart(part))
			{
				if (weapon.GetCustomWeaponCoverage(MPValueType.Displayed, allowMatch: false).HasValue && weapon.CanPlayerEditCustomCoverage(game.LocalPlayerIndex, isBuildMode))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Resets all custom weapon coverage for the specified parts that the local player is allowed to edit.
	/// </summary>
	public static bool TryResetCustomWeaponCoverages(GameRoot game, IEnumerable<Part> parts, bool isBuildMode = false)
	{
		bool reset = false;
		foreach (Part part in parts)
		{
			foreach (Weapon weapon in Weapon.GetAllOnPart(part))
			{
				if (weapon.GetCustomWeaponCoverage(MPValueType.Displayed, allowMatch: false).HasValue && weapon.CanApplyCustomCoverage(default) && weapon.CanPlayerEditCustomCoverage(game.LocalPlayerIndex, isBuildMode))
				{
					game.NetManager.EnqueueInput(new MPSetWeaponCoverageInput(weapon, default, isBuildMode));
					reset = true;
				}
			}
		}
		if (!reset)
		{
			return false;
		}
		App.Audio.Play(game.Gui.Rules.AdjustWeaponCoverage.CoverageResetSound, AudioGroups.Interface);
		return true;
	}

	/// <summary>
	/// Builds every editable weapon's effective coverage for the current frame.
	/// </summary>
	private void UpdateCoverages(IEnumerable<Part> selectedParts, MirrorClass? mirrorClass)
	{
		if (_currentDrag != null && (_currentDrag.Weapon.Part.IsDestroyed || !CanEdit(_currentDrag.Weapon)))
		{
			CancelDragging();
		}
		_coverages.Clear();
		float rangeDelta = GetDragRangeDelta(RangeSnapIncrement);
		float angleDelta = GetDragAngleDelta(AngleSnapIncrement);
		DragInfo? currentDrag = _currentDrag;
		if (currentDrag != null && currentDrag.Handle == HandleType.EitherAngle && _currentDrag.Weapon is TurretWeapon turretWeapon && Mathx.Abs(angleDelta) >= AngleSnapIncrement)
		{
			Arc originArc = turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Displayed);
			_currentDrag.Handle = ((angleDelta > 0f == (float)originArc.Width < (float)Angle.OneEighty) ? HandleType.FarAngle : HandleType.NearAngle);
		}
		foreach (Part part in selectedParts)
		{
			if (part.IsDestroyed)
			{
				continue;
			}
			using TempList<(Part, MirrorAxis)> mirroredParts = TempList<(Part, MirrorAxis)>.Alloc();
			if (mirrorClass.HasValue)
			{
				mirroredParts.AddRange(part.Ship.Parts.GetMirroredPartsAxes(part, mirrorClass.Value));
			}
			foreach (Weapon weapon in Weapon.GetAllOnPart(part))
			{
				if (!CanEdit(weapon))
				{
					continue;
				}
				using TempList<(Weapon, MirrorAxis)> mirrorGroup = TempList<(Weapon, MirrorAxis)>.Alloc();
				mirrorGroup.Add((weapon, (MirrorAxis)0));
				foreach (var (mirroredPart, mirrorAxis) in mirroredParts)
				{
					if (!mirroredPart.IsDestroyed && mirroredPart.TryGetComponent<Weapon>(weapon.Rules.ID, out Weapon mirroredWeapon) && CanEdit(mirroredWeapon) && !_coverages.ContainsKey(mirroredWeapon))
					{
						mirrorGroup.Add((mirroredWeapon, mirrorAxis));
					}
				}
				Weapon driver = null;
				foreach (var (groupWeapon, mirrorAxis2) in mirrorGroup)
				{
					if (_currentDrag != null && mirrorAxis2 == _currentDrag.MirrorAxis && (EditAll || groupWeapon.Equals(_currentDrag.Weapon)))
					{
						driver = groupWeapon;
						break;
					}
				}
				WeaponCoverage? driverCoverage = ((driver == null) ? ((WeaponCoverage?)null) : new WeaponCoverage?(CalculateDraggedCoverage(driver, rangeDelta, angleDelta)));
				foreach (var item in mirrorGroup)
				{
					Weapon groupWeapon2 = item.Item1;
					MirrorAxis mirrorAxis3 = item.Item2;
					WeaponCoverage coverage;
					if (groupWeapon2.Equals(driver))
					{
						coverage = driverCoverage.Value;
					}
					else
					{
						coverage = (driverCoverage.HasValue ? CalculateMatchedCoverage(groupWeapon2, driverCoverage.Value, mirrorAxis3) : GetCoverage(groupWeapon2));
					}
					_coverages[groupWeapon2] = new EditorCoverage(coverage, mirrorAxis3);
				}
			}
		}
	}

	/// <summary>
	/// Calculates one directly-edited weapon's dragged coverage using its own baseline and physical limits.
	/// </summary>
	private WeaponCoverage CalculateDraggedCoverage(Weapon weapon, float rangeDelta, float angleDelta)
	{
		WeaponCoverage coverage = GetCoverage(weapon);
		if (ControlsRange(_currentDrag.Handle) && weapon.Rules.AllowCustomCoverageRangeEditing)
		{
			coverage = new WeaponCoverage(Math.Clamp(coverage.Range.Value + rangeDelta, Rules.CoverageMinimumRange, GetEditorRange(weapon, WeaponCoverageMode.Physical)), coverage.Arc, coverage.RestPosition);
		}
		if (_currentDrag.Handle != HandleType.EitherAngle && ControlsArc(_currentDrag.Handle) && weapon is TurretWeapon turretWeapon && turretWeapon.Rules.AllowCustomCoverageArcEditing)
		{
			Arc draggedArc = (ConvergeSides ? GetLineTargetedDraggedArc(turretWeapon, _currentDrag.MirrorAxis) : GetDraggedArc(turretWeapon, coverage.Arc.Value, angleDelta));
			coverage = new WeaponCoverage(coverage.Range, draggedArc, GetRestPositionAfterArcChange(weapon, coverage, draggedArc));
		}
		if (ControlsRest(_currentDrag.Handle))
		{
			float? restPosition = coverage.RestPosition;
			if (restPosition.HasValue)
			{
				float restPosition2 = restPosition.GetValueOrDefault();
				if ((float)coverage.Arc.Value.Width > (float)Angle.Zero)
				{
					Arc arc = coverage.Arc.Value;
					Direction restDirection = Direction.Lerp(arc, restPosition2) + Angle.FromDegrees(angleDelta);
					coverage = new WeaponCoverage(coverage.Range, coverage.Arc, Direction.InverseLerp(arc, restDirection));
				}
			}
		}
		return coverage;
	}

	/// <summary>
	/// Matches the controlled coverage dimensions from a symmetry source within the target weapon's physical limits.
	/// </summary>
	private WeaponCoverage CalculateMatchedCoverage(Weapon weapon, WeaponCoverage sourceCoverage, MirrorAxis targetMirrorAxis)
	{
		WeaponCoverage coverage = GetCoverage(weapon);
		if (ControlsRange(_currentDrag.Handle) && weapon.Rules.AllowCustomCoverageRangeEditing)
		{
			coverage = new WeaponCoverage(Math.Clamp(sourceCoverage.Range.Value, Rules.CoverageMinimumRange, GetEditorRange(weapon, WeaponCoverageMode.Physical)), coverage.Arc, coverage.RestPosition);
		}
		if (_currentDrag.Handle == HandleType.Rest && coverage.RestPosition.HasValue)
		{
			float? restPosition = sourceCoverage.RestPosition;
			if (restPosition.HasValue)
			{
				float sourceRestPosition = restPosition.GetValueOrDefault();
				coverage = new WeaponCoverage(coverage.Range, coverage.Arc, ReversesArcSides(_currentDrag.MirrorAxis, targetMirrorAxis) ? (1f - sourceRestPosition) : sourceRestPosition);
			}
		}
		if (_currentDrag.Handle != HandleType.EitherAngle && ControlsArc(_currentDrag.Handle) && weapon is TurretWeapon turretWeapon && turretWeapon.Rules.AllowCustomCoverageArcEditing)
		{
			Arc targetArc;
			if (ConvergeSides && EditAll)
			{
				targetArc = GetLineTargetedDraggedArc(turretWeapon, targetMirrorAxis);
			}
			else
			{
				bool sourceMovesNear = MovesNearSide(_currentDrag.Handle);
				bool reverseArcSides = ReversesArcSides(_currentDrag.MirrorAxis, targetMirrorAxis);
				bool moveNear = sourceMovesNear != reverseArcSides;
				Arc sourceArc = sourceCoverage.Arc.Value;
				Direction sourceDirection = (sourceMovesNear ? sourceArc.NearEdge : sourceArc.FarEdge);
				Direction targetDirection = (reverseArcSides ? ((Direction)(0f - (float)sourceDirection)) : sourceDirection);
				Arc physicalArc = turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Physical);
				if ((float)physicalArc.Width < (float)Angle.ThreeSixty)
				{
					targetDirection = physicalArc.ClampDirection(targetDirection);
				}
				if (ConvergeSides || turretWeapon.Rules.ForceCustomCoverageWidthZero)
				{
					targetArc = new Arc(targetDirection, Angle.Zero);
				}
				else if (SymmetricSides || RotateArc)
				{
					Direction targetCenter = (reverseArcSides ? ((Direction)(0f - (float)sourceArc.Center)) : sourceArc.Center);
					targetArc = (SymmetricSides ? ClampSymmetricArc(targetCenter, sourceArc.Width.ToDegrees(), physicalArc) : ClampRotatedArc(new Arc(targetCenter - (float)sourceArc.Width / 2f, sourceArc.Width), physicalArc));
				}
				else
				{
					Arc currentArc = coverage.Arc.Value;
					Direction editedEdge = (moveNear ? currentArc.NearEdge : currentArc.FarEdge);
					Direction uneditedEdge = (moveNear ? currentArc.FarEdge : currentArc.NearEdge);
					targetArc = (moveNear ? Arc.FromEdges(targetDirection, uneditedEdge) : Arc.FromEdges(uneditedEdge, targetDirection));
					float targetAngleDelta = editedEdge.AngleTo(targetDirection).ToDegrees();
					if ((float)physicalArc.Width < (float)Angle.ThreeSixty && (float)targetArc.Width > (float)currentArc.Width && (moveNear ? (targetAngleDelta > 0f) : (targetAngleDelta < 0f)))
					{
						targetArc = new Arc(targetDirection, Angle.Zero);
					}
				}
			}
			coverage = new WeaponCoverage(coverage.Range, targetArc, GetRestPositionAfterArcChange(weapon, coverage, targetArc));
		}
		return coverage;
	}

	/// <summary>
	/// Resolves the closest idle handle from the effective coverages drawn this frame.
	/// </summary>
	private void UpdateHover(InteractionMode interactionMode)
	{
		_hover = Hit.None;
		if (_currentDrag != null)
		{
			return;
		}
		float num;
		switch (interactionMode)
		{
		case InteractionMode.Disabled:
			return;
		case InteractionMode.Full:
			num = Rules.CoverageHitTolerance;
			break;
		default:
			num = Rules.CoveragePartObstructedHitTolerance;
			break;
		}
		float toleranceSquared = (num * Sim.PixelToWorldScale).Squared();
		foreach (var (weapon2, editorCoverage2) in _coverages)
		{
			WeaponCoverage coverage = editorCoverage2.Coverage;
			if (coverage.Arc.HasValue)
			{
				Hit weaponHit = TestSector((TurretWeapon)weapon2, coverage, Sim.WorldMouseLoc, toleranceSquared);
				if (!weaponHit.IsEmpty)
				{
					ConsiderHit(in weaponHit);
				}
			}
			else if (weapon2.Rules.AllowCustomCoverageRangeEditing)
			{
				Sector sector = GetWorldCoverageSector(coverage, weapon2);
				Vector2 location = sector.NearSegment.FindClosestPoint(Sim.WorldMouseLoc);
				float distanceSquared = location.DistanceSquaredTo(Sim.WorldMouseLoc);
				if (distanceSquared <= toleranceSquared)
				{
					ConsiderHit(new Hit(weapon2, HandleType.Range, location, sector.Arc.NearEdge, distanceSquared));
				}
			}
		}
	}

	/// <summary>
	/// Returns one turret's resolved coverage handle hit, or Hit.None if no handle qualifies.
	/// </summary>
	private Hit TestSector(TurretWeapon turretWeapon, WeaponCoverage coverage, Vector2 pointer, float toleranceSquared)
	{
		Sector sector = GetWorldCoverageSector(coverage, turretWeapon);
		Hit range = Hit.None;
		Hit near = Hit.None;
		Hit far = Hit.None;
		Hit rest = Hit.None;
		if (turretWeapon.Rules.AllowCustomCoverageRangeEditing)
		{
			Direction direction = sector.Arc.ClampDirection(sector.Circle.Center.DirectionTo(in pointer));
			Vector2 location = sector.Circle.FindPointAtDirection(direction);
			float distanceSquared = location.DistanceSquaredTo(in pointer);
			if (distanceSquared <= toleranceSquared)
			{
				range = new Hit(turretWeapon, HandleType.Range, location, direction, distanceSquared);
			}
		}
		if (turretWeapon.Rules.AllowCustomCoverageArcEditing)
		{
			near = _TestSegment(sector.NearSegment, HandleType.NearAngle, sector.Arc.NearEdge);
			far = _TestSegment(sector.FarSegment, HandleType.FarAngle, sector.Arc.FarEdge);
		}
		Segment? restSegment = GetRestSegment(coverage, sector);
		if (restSegment.HasValue)
		{
			Segment restSegment2 = restSegment.GetValueOrDefault();
			rest = _TestSegment(restSegment2, HandleType.Rest, restSegment2.Point1.DirectionTo(in restSegment2.Point2));
		}
		bool hasRange = !range.IsEmpty;
		bool hasNear = !near.IsEmpty;
		bool hasFar = !far.IsEmpty;
		if (!rest.IsEmpty)
		{
			return rest;
		}
		if (hasRange && turretWeapon.Rules.AllowCustomCoverageArcEditing && ((bool)Inputs.Game.AdjustWeaponCoverageRotateArc || (bool)Inputs.Game.AdjustWeaponCoverageSymmetricSides || turretWeapon.Rules.ForceCustomCoverageWidthZero))
		{
			return GetNearerCornerHit(in range, sector);
		}
		if (hasRange & hasNear & hasFar)
		{
			return range;
		}
		if (hasRange && (hasNear | hasFar))
		{
			return GetNearerCornerHit(in range, sector);
		}
		if (hasNear & hasFar)
		{
			if (!IsArcConverged(sector.Arc))
			{
				if (!(near.DistanceSquared <= far.DistanceSquared))
				{
					return far;
				}
				return near;
			}
			return new Hit(turretWeapon, HandleType.EitherAngle, near.Location, near.Direction, MathF.Min(near.DistanceSquared, far.DistanceSquared));
		}
		if (hasRange)
		{
			return range;
		}
		if (hasNear)
		{
			return near;
		}
		if (hasFar)
		{
			return far;
		}
		return Hit.None;
		Hit _TestSegment(Segment segment, HandleType handle, Direction direction2)
		{
			Vector2 location2 = segment.FindClosestPoint(in pointer);
			float distanceSquared2 = location2.DistanceSquaredTo(in pointer);
			if (distanceSquared2 <= toleranceSquared)
			{
				return new Hit(turretWeapon, handle, location2, direction2, distanceSquared2);
			}
			return Hit.None;
		}
	}

	/// <summary>
	/// Converts a range edge hit into a hit on whichever of the sector's corners is nearer, keeping the grabbed location
	/// so that dragging tracks the cursor's movement around the arc.
	/// </summary>
	private static Hit GetNearerCornerHit(in Hit range, Sector sector)
	{
		bool nearIsNearer = (float)range.Direction.AngularDistanceTo(sector.Arc.NearEdge) <= (float)range.Direction.AngularDistanceTo(sector.Arc.FarEdge);
		return new Hit(range.Weapon, nearIsNearer ? HandleType.NearCorner : HandleType.FarCorner, range.Location, nearIsNearer ? sector.Arc.NearEdge : sector.Arc.FarEdge, range.DistanceSquared);
	}

	/// <summary>
	/// Retains the closest resolved hit across all weapons.
	/// </summary>
	private void ConsiderHit(in Hit hit)
	{
		if (_hover.IsEmpty || hit.DistanceSquared < _hover.DistanceSquared)
		{
			_hover = hit;
		}
	}

	/// <summary>
	/// Begins a stable-offset drag from the hovered handle.
	/// </summary>
	private void BeginDragging()
	{
		_currentDrag = new DragInfo(_hover.Weapon, _hover.Handle, _hover.Weapon.Ship.TransformPointFromWorld(Sim.WorldMouseLoc), _hover.Weapon.Ship.TransformPointFromWorld(_hover.Location), _coverages[_hover.Weapon].MirrorAxis);
	}

	/// <summary>
	/// Calculates the origin weapon's optionally snapped, unclamped requested range change.
	/// </summary>
	private float GetDragRangeDelta(float snapIncrement)
	{
		if (_currentDrag == null || !ControlsRange(_currentDrag.Handle))
		{
			return 0f;
		}
		Weapon weapon = _currentDrag.Weapon;
		Vector2 startShipHandle = _currentDrag.StartShipMouseLoc - _currentDrag.ShipGrabOffset;
		Vector2 currentShipHandle = weapon.Ship.TransformPointFromWorld(Sim.WorldMouseLoc) - _currentDrag.ShipGrabOffset;
		float rangeDelta = ((weapon is TurretWeapon) ? (weapon.ShipLocation.DistanceTo(in currentShipHandle) - weapon.ShipLocation.DistanceTo(in startShipHandle)) : (currentShipHandle - startShipHandle).Dot(Vector2.FromAngle(weapon.ShipDirection)));
		float displayedRange = GetEditorRange(weapon);
		float rawRange = displayedRange + rangeDelta * weapon.Ship.WorldUniformScale;
		return Snap(rawRange, snapIncrement) - displayedRange;
	}

	/// <summary>
	/// Calculates the origin weapon's optionally snapped, unclamped requested angular change.
	/// </summary>
	private float GetDragAngleDelta(float snapIncrement)
	{
		if (_currentDrag == null || (!ControlsArc(_currentDrag.Handle) && !ControlsRest(_currentDrag.Handle)) || !(_currentDrag.Weapon is TurretWeapon turretWeapon))
		{
			return 0f;
		}
		Vector2 startShipHandle = _currentDrag.StartShipMouseLoc - _currentDrag.ShipGrabOffset;
		Vector2 currentShipHandle = _currentDrag.Weapon.Ship.TransformPointFromWorld(Sim.WorldMouseLoc) - _currentDrag.ShipGrabOffset;
		Vector2 center = _currentDrag.Weapon.ShipLocation;
		float rawDelta = center.DirectionTo(in startShipHandle).AngleTo(center.DirectionTo(in currentShipHandle)).ToDegrees();
		Arc displayedArc = turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Displayed);
		Direction baselineDirection;
		if (ControlsRest(_currentDrag.Handle))
		{
			baselineDirection = Direction.Lerp(displayedArc, GetCoverage(turretWeapon).RestPosition.Value);
		}
		else
		{
			baselineDirection = ((MovesNearSide(_currentDrag.Handle) || _currentDrag.Handle == HandleType.EitherAngle) ? displayedArc.NearEdge : displayedArc.FarEdge);
		}
		float baselineDegrees = Direction.Zero.AngleTo(baselineDirection).ToDegrees();
		if (snapIncrement != 0f)
		{
			return Snap(baselineDegrees + rawDelta, snapIncrement) - baselineDegrees;
		}
		return rawDelta;
	}

	/// <summary>
	/// Aims a zero-width coverage line at the current edit position within its physical limits.
	/// </summary>
	private Arc GetLineTargetedDraggedArc(TurretWeapon turretWeapon, MirrorAxis targetMirrorAxis)
	{
		Ship ship = turretWeapon.Ship;
		Vector2 editShipPosition = ship.TransformPointFromWorld(Sim.WorldMouseLoc) - _currentDrag.ShipGrabOffset;
		if (_currentDrag.MirrorAxis != targetMirrorAxis)
		{
			if ((_currentDrag.MirrorAxis & MirrorAxis.DiagonalNWSE) != 0)
			{
				editShipPosition = Ship.MirrorPointNWSE(editShipPosition, ship.Metadata.GetCenterlineNWSE(MirrorClass.Build));
			}
			if ((_currentDrag.MirrorAxis & MirrorAxis.DiagonalNESW) != 0)
			{
				editShipPosition = Ship.MirrorPointNESW(editShipPosition, ship.Metadata.GetCenterlineNESW(MirrorClass.Build));
			}
			if ((_currentDrag.MirrorAxis & MirrorAxis.Horizontal) != 0)
			{
				editShipPosition = Ship.MirrorPointY(editShipPosition, ship.Metadata.GetCenterlineY(MirrorClass.Build));
			}
			if ((_currentDrag.MirrorAxis & MirrorAxis.Vertical) != 0)
			{
				editShipPosition = Ship.MirrorPointX(editShipPosition, ship.Metadata.GetCenterlineX(MirrorClass.Build));
			}
			if ((targetMirrorAxis & MirrorAxis.Vertical) != 0)
			{
				editShipPosition = Ship.MirrorPointX(editShipPosition, ship.Metadata.GetCenterlineX(MirrorClass.Build));
			}
			if ((targetMirrorAxis & MirrorAxis.Horizontal) != 0)
			{
				editShipPosition = Ship.MirrorPointY(editShipPosition, ship.Metadata.GetCenterlineY(MirrorClass.Build));
			}
			if ((targetMirrorAxis & MirrorAxis.DiagonalNESW) != 0)
			{
				editShipPosition = Ship.MirrorPointNESW(editShipPosition, ship.Metadata.GetCenterlineNESW(MirrorClass.Build));
			}
			if ((targetMirrorAxis & MirrorAxis.DiagonalNWSE) != 0)
			{
				editShipPosition = Ship.MirrorPointNWSE(editShipPosition, ship.Metadata.GetCenterlineNWSE(MirrorClass.Build));
			}
		}
		Direction targetDirection = Direction.Zero + turretWeapon.GetLocalCoverageArc(WeaponCoverageMode.Physical).Center.AngleTo(turretWeapon.ShipLocation.DirectionTo(in editShipPosition));
		if (!EditAll)
		{
			targetDirection = Direction.Zero + Angle.FromDegrees(Snap(Direction.Zero.AngleTo(targetDirection).ToDegrees(), AngleSnapIncrement));
		}
		return new Arc(turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Physical).ClampDirection(targetDirection), Angle.Zero);
	}

	/// <summary>
	/// Applies the direct driver's angular intent within its physical limits.
	/// </summary>
	private Arc GetDraggedArc(TurretWeapon turretWeapon, Arc displayedArc, float angleDelta)
	{
		bool moveNear = MovesNearSide(_currentDrag.Handle);
		Direction editedEdge = (moveNear ? displayedArc.NearEdge : displayedArc.FarEdge);
		Direction uneditedEdge = (moveNear ? displayedArc.FarEdge : displayedArc.NearEdge);
		Direction targetDirection = editedEdge + Angle.FromDegrees(angleDelta);
		Arc physicalArc = turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Physical);
		bool collapseSides = ConvergeSides || turretWeapon.Rules.ForceCustomCoverageWidthZero;
		if (SymmetricSides && !collapseSides)
		{
			float widthDelta = (moveNear ? (-2f * angleDelta) : (2f * angleDelta));
			return ClampSymmetricArc(displayedArc.Center, displayedArc.Width.ToDegrees() + widthDelta, physicalArc);
		}
		if (RotateArc && !collapseSides)
		{
			return ClampRotatedArc(new Arc(displayedArc.NearEdge + Angle.FromDegrees(angleDelta), displayedArc.Width), physicalArc);
		}
		if ((float)physicalArc.Width < (float)Angle.ThreeSixty)
		{
			if (collapseSides)
			{
				targetDirection = physicalArc.ClampDirection(targetDirection);
			}
			else
			{
				targetDirection = (moveNear ? Arc.FromEdges(physicalArc.NearEdge, uneditedEdge) : Arc.FromEdges(uneditedEdge, physicalArc.FarEdge)).ClampDirection(targetDirection);
				if (MathF.Abs(targetDirection.AngleTo(uneditedEdge).ToDegrees()) <= AngleSnapTolerance)
				{
					targetDirection = uneditedEdge;
				}
			}
		}
		if (collapseSides)
		{
			return new Arc(targetDirection, Angle.Zero);
		}
		if (MathF.Abs(targetDirection.AngleTo(uneditedEdge).ToDegrees()) <= AngleSnapTolerance && (float)physicalArc.Width >= (float)Angle.ThreeSixty)
		{
			float rawAngleDelta = GetDragAngleDelta(0f);
			Direction rawTargetDirection = editedEdge + Angle.FromDegrees(rawAngleDelta);
			return new Arc(uneditedEdge, ((float)(moveNear ? Arc.FromEdges(rawTargetDirection, uneditedEdge) : Arc.FromEdges(uneditedEdge, rawTargetDirection)).Width > (float)Angle.OneEighty) ? Angle.ThreeSixty : Angle.Zero);
		}
		if (!moveNear)
		{
			return Arc.FromEdges(uneditedEdge, targetDirection);
		}
		return Arc.FromEdges(targetDirection, uneditedEdge);
	}

	/// <summary>
	/// Returns an arc centered on the specified direction with the specified width, clamped so that it stays within the physical arc
	/// without moving its center (unless the center itself is outside the physical arc).
	/// </summary>
	private static Arc ClampSymmetricArc(Direction center, float widthDegrees, Arc physicalArc)
	{
		float maxWidthDegrees = 360f;
		if ((float)physicalArc.Width < (float)Angle.ThreeSixty)
		{
			center = physicalArc.ClampDirection(center);
			float nearDistance = physicalArc.NearEdge.AngleTo(center).ToDegrees();
			if (nearDistance < 0f)
			{
				nearDistance += 360f;
			}
			float farDistance = physicalArc.Width.ToDegrees() - nearDistance;
			maxWidthDegrees = 2f * Mathx.Min(nearDistance, farDistance);
		}
		Angle width = Angle.FromDegrees(Math.Clamp(widthDegrees, 0f, maxWidthDegrees));
		return new Arc(center - (float)width / 2f, width);
	}

	/// <summary>
	/// Returns the specified arc rotated (without changing its width, unless wider than the physical arc) so that it stays within the physical arc.
	/// If the arc extends past the physical arc, it's moved to whichever physical edge is closer.
	/// </summary>
	private static Arc ClampRotatedArc(Arc arc, Arc physicalArc)
	{
		if ((float)physicalArc.Width >= (float)Angle.ThreeSixty)
		{
			return arc;
		}
		float physicalWidth = physicalArc.Width.ToDegrees();
		float width = Mathx.Min(arc.Width.ToDegrees(), physicalWidth);
		float maxNearDistance = physicalWidth - width;
		float nearDistance = physicalArc.NearEdge.AngleTo(arc.NearEdge).ToDegrees();
		if (nearDistance < 0f)
		{
			nearDistance += 360f;
		}
		if (nearDistance > maxNearDistance)
		{
			nearDistance = ((nearDistance - maxNearDistance < 360f - nearDistance) ? maxNearDistance : 0f);
		}
		return new Arc(physicalArc.NearEdge + Angle.FromDegrees(nearDistance), Angle.FromDegrees(width));
	}

	/// <summary>
	/// Commits only effective coverage values that differ from each weapon's displayed coverage.
	/// </summary>
	private bool CommitCoverages()
	{
		bool submitted = false;
		foreach (var (weapon2, coverage) in _coverages)
		{
			submitted |= CommitCoverage(weapon2, coverage.Coverage);
		}
		return submitted;
	}

	/// <summary>
	/// Commits the drawnCoverage proposal when it differs from the weapon's custom coverage.
	/// </summary>
	private bool CommitCoverage(Weapon weapon, WeaponCoverage drawnCoverage)
	{
		WeaponCoverage currentCoverage = GetCoverage(weapon);
		WeaponCoverage customCoverage = weapon.GetCustomWeaponCoverage(MPValueType.Displayed).GetValueOrDefault();
		return NormalizeAndSubmit(weapon, new WeaponCoverage((!CoverageRangesEqual(drawnCoverage.Range, currentCoverage.Range)) ? drawnCoverage.Range : customCoverage.Range, (!CoverageArcsEqual(drawnCoverage.Arc, currentCoverage.Arc)) ? drawnCoverage.Arc : customCoverage.Arc, (!CoverageRestPositionsEqual(drawnCoverage.RestPosition, currentCoverage.RestPosition)) ? drawnCoverage.RestPosition : customCoverage.RestPosition));
	}

	/// <summary>
	/// Normalizes and submits a complete custom coverage proposal when it differs from the stored coverage.
	/// </summary>
	private bool NormalizeAndSubmit(Weapon weapon, WeaponCoverage proposal)
	{
		WeaponCoverage uncustomizedCoverage = GetCoverage(weapon, WeaponCoverageMode.Default);
		proposal = new WeaponCoverage(CoverageRangesEqual(proposal.Range, uncustomizedCoverage.Range) ? ((float?)null) : proposal.Range, CoverageArcsEqual(proposal.Arc, uncustomizedCoverage.Arc) ? ((Arc?)null) : proposal.Arc, CoverageRestPositionsEqual(proposal.RestPosition, uncustomizedCoverage.RestPosition) ? ((float?)null) : proposal.RestPosition);
		WeaponCoverage customCoverage = weapon.GetCustomWeaponCoverage(MPValueType.Displayed).GetValueOrDefault();
		if (CoverageRangesEqual(proposal.Range, customCoverage.Range) && CoverageArcsEqual(proposal.Arc, customCoverage.Arc) && CoverageRestPositionsEqual(proposal.RestPosition, customCoverage.RestPosition))
		{
			return false;
		}
		if (!weapon.CanApplyCustomCoverage(proposal))
		{
			return false;
		}
		Game.NetManager.EnqueueInput(new MPSetWeaponCoverageInput(weapon, proposal, IsBuildMode));
		return true;
	}

	/// <summary>
	/// Compares optional ranges within half the editor's finest range increment.
	/// </summary>
	private bool CoverageRangesEqual(float? first, float? second)
	{
		if (!first.Equals(second))
		{
			if (first.HasValue && second.HasValue)
			{
				return Mathx.Abs(first.Value - second.Value) < Rules.CoverageFineRangeSnapIncrement / 2f;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Compares optional arc directions and widths within half the editor's finest angle increment.
	/// </summary>
	private bool CoverageArcsEqual(Arc? first, Arc? second)
	{
		if (!first.Equals(second))
		{
			if (first.HasValue && second.HasValue && first.Value.NearEdge.AngularDistanceTo(second.Value.NearEdge).ToDegrees() < Rules.CoverageFineAngleSnapIncrement / 2f)
			{
				return Mathx.Abs(first.Value.Width.ToDegrees() - second.Value.Width.ToDegrees()) < Rules.CoverageFineAngleSnapIncrement / 2f;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Compares optional rest positions using a tolerance that represents at most half the editor's finest angle increment.
	/// </summary>
	private bool CoverageRestPositionsEqual(float? first, float? second)
	{
		if (!first.Equals(second))
		{
			if (first.HasValue && second.HasValue)
			{
				return Mathx.Abs(first.Value - second.Value) < Rules.CoverageFineAngleSnapIncrement / 2f / Angle.ThreeSixty.ToDegrees();
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Resets the current hovered coverage dimensions for the active edit scope.
	/// </summary>
	private bool ResetHoveredCoverage()
	{
		MirrorAxis hoverMirrorAxis = _coverages[_hover.Weapon].MirrorAxis;
		using TempHashSet<Weapon> resetWeapons = TempHashSet<Weapon>.Alloc();
		GetAffectedWeapons(_hover.Weapon, resetWeapons);
		bool submitted = false;
		foreach (Weapon weapon in resetWeapons)
		{
			EditorCoverage editorCoverage = _coverages[weapon];
			HandleType handle = GetEquivalentHandle(_hover.Handle, hoverMirrorAxis, editorCoverage.MirrorAxis);
			bool isConverged = IsArcConverged(GetWorldCoverageSector(editorCoverage.Coverage, weapon).Arc);
			(bool Near, bool Far, bool Range, bool RestPosition) handleHighlights = GetHandleHighlights(handle, isConverged);
			bool highlightNear = handleHighlights.Near;
			bool highlightFar = handleHighlights.Far;
			bool highlightRange = handleHighlights.Range;
			bool highlightRest = handleHighlights.RestPosition;
			WeaponCoverage customCoverage = weapon.GetCustomWeaponCoverage(MPValueType.Displayed).GetValueOrDefault();
			bool resetRange = highlightRange && weapon.Rules.AllowCustomCoverageRangeEditing && customCoverage.Range.HasValue;
			TurretWeapon turretWeapon = weapon as TurretWeapon;
			bool resetArc = (highlightNear | highlightFar) && turretWeapon != null && turretWeapon.Rules.AllowCustomCoverageArcEditing && customCoverage.Arc.HasValue;
			bool resetRest = highlightRest && customCoverage.RestPosition.HasValue;
			if (!resetRange && !resetArc && !resetRest)
			{
				continue;
			}
			WeaponCoverage proposal = new WeaponCoverage(resetRange ? ((float?)null) : customCoverage.Range, customCoverage.Arc, resetRest ? ((float?)null) : customCoverage.RestPosition);
			if (resetArc)
			{
				if (highlightNear && (highlightFar | isConverged))
				{
					proposal = new WeaponCoverage(proposal.Range, null, proposal.RestPosition);
				}
				else
				{
					Arc currentArc = turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Displayed);
					Arc uncustomizedArc = turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Default);
					Arc resetProposalArc = (highlightNear ? Arc.FromEdges(uncustomizedArc.NearEdge, currentArc.FarEdge) : Arc.FromEdges(currentArc.NearEdge, uncustomizedArc.FarEdge));
					proposal = new WeaponCoverage(proposal.Range, IsArcConverged(resetProposalArc) ? ((Arc?)null) : new Arc?(resetProposalArc), proposal.RestPosition);
				}
				if (!resetRest)
				{
					Arc newArc = proposal.Arc ?? turretWeapon.GetBaseCoverageArc(WeaponCoverageMode.Default);
					proposal = new WeaponCoverage(proposal.Range, proposal.Arc, GetRestPositionAfterArcChange(weapon, GetCoverage(weapon), newArc, rotateWithArc: false));
				}
			}
			submitted |= NormalizeAndSubmit(weapon, proposal);
		}
		if (!submitted)
		{
			return false;
		}
		App.Audio.Play(Rules.CoverageResetSound, AudioGroups.Interface);
		Game.Gui.CreateFloatingText(Strings.GetText("WeaponCoverageEditor/ResetFloatingText"), _hover.Location, Rules.CoverageColor);
		return true;
	}

	/// <summary>
	/// Updates the localized coverage readout and cursor for the current interaction.
	/// </summary>
	private string? GetReadoutText()
	{
		if (_hover.IsEmpty && _currentDrag == null)
		{
			return null;
		}
		HandleType handle = _currentDrag?.Handle ?? _hover.Handle;
		if (!_coverages.TryGetValue(_currentDrag?.Weapon ?? _hover.Weapon, out var editorCoverage))
		{
			return null;
		}
		WeaponCoverage coverage = editorCoverage.Coverage;
		float? range = ((!ControlsRange(handle)) ? ((float?)null) : coverage.Range);
		float? angle = null;
		if (ControlsRest(handle))
		{
			angle = Direction.Zero.AngleTo(Direction.Lerp(coverage.Arc.Value, coverage.RestPosition.Value)).ToDegrees();
		}
		else if (ControlsArc(handle))
		{
			angle = Direction.Zero.AngleTo(MovesNearSide(handle) ? coverage.Arc.Value.NearEdge : coverage.Arc.Value.FarEdge).ToDegrees();
		}
		float? rangeDelta = ((_currentDrag == null || !EditAll || (ConvergeSides && ControlsArc(handle) && !ControlsRange(handle))) ? ((float?)null) : new float?(GetDragRangeDelta(RangeSnapIncrement)));
		float? angleDelta = ((_currentDrag == null || !EditAll || (ConvergeSides && ControlsArc(handle))) ? ((float?)null) : new float?(GetDragAngleDelta(AngleSnapIncrement)));
		string formatPrefix;
		if ((!range.HasValue || (!angle.HasValue && !rangeDelta.HasValue)) && (!angle.HasValue || !angleDelta.HasValue))
		{
			formatPrefix = "";
		}
		else
		{
			formatPrefix = ((Settings.AdjustWeaponCoverageIntegerSnapping == (bool)Inputs.Game.AdjustWeaponCoverageFinePrecision) ? "Fine" : "Integer");
		}
		string rangeDeltaText = ((!range.HasValue || !rangeDelta.HasValue) ? null : ("Δ" + Strings.FormatText("WeaponCoverageEditor/" + formatPrefix + "RangeDeltaFmt", rangeDelta)));
		string angleDeltaText = ((!angle.HasValue || !angleDelta.HasValue) ? null : ("Δ" + Strings.FormatText("WeaponCoverageEditor/" + formatPrefix + "AngleFmt", angleDelta)));
		string deltaText;
		if (rangeDeltaText == null)
		{
			deltaText = angleDeltaText;
		}
		else
		{
			deltaText = ((angleDeltaText == null) ? rangeDeltaText : (rangeDeltaText + ", " + angleDeltaText));
		}
		string rangeText = ((!range.HasValue) ? null : Strings.FormatText("WeaponCoverageEditor/" + formatPrefix + "RangeFmt", range));
		string angleText = ((!angle.HasValue) ? null : Strings.FormatText("WeaponCoverageEditor/" + formatPrefix + "AngleFmt", angle));
		string valueText;
		if (rangeText == null)
		{
			valueText = angleText;
		}
		else
		{
			valueText = ((angleText == null) ? rangeText : (rangeText + ", " + angleText));
		}
		if (deltaText != null)
		{
			return valueText + " (" + deltaText + ")";
		}
		return valueText;
	}

	/// <summary>
	/// Draws a translucent fill over the arc area of every weapon whose arc is displayed.
	/// </summary>
	private void DrawArcFills()
	{
		App.Graphics.Clear(null, null, 0);
		StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
		App.Graphics.StencilBufferMode = new StencilBufferMode(byte.MaxValue, byte.MaxValue, (byte)Rules.CoverageArcFillMaxOverlap, StencilComparison.Greater, StencilModification.Increment);
		Weapon activeWeapon = _currentDrag?.Weapon ?? _hover.Weapon;
		using TempHashSet<Weapon> affectedWeapons = TempHashSet<Weapon>.Alloc();
		GetAffectedWeapons(activeWeapon, affectedWeapons);
		CircleRenderer fill = Rules.CoverageArcFill;
		foreach (var (weapon2, editorCoverage2) in _coverages)
		{
			if (weapon2.Part != null && !weapon2.Part.IsDestroyed && editorCoverage2.Coverage.Arc.HasValue && (activeWeapon == null || affectedWeapons.Contains(weapon2)))
			{
				Sector sector = GetWorldCoverageSector(editorCoverage2.Coverage, weapon2);
				if (!IsArcConverged(sector.Arc) || !((float)sector.Arc.Width < (float)Angle.OneEighty))
				{
					float radius = sector.Circle.Radius;
					Vector2 center = sector.Circle.Center;
					float radius2 = radius / 2f;
					float thicknessScale = radius / fill.Thickness;
					Arc? arc = sector.Arc;
					fill.Draw(center, radius2, thicknessScale, null, arc);
				}
			}
		}
		App.Graphics.StencilBufferMode = oldStencil;
	}

	/// <summary>
	/// Draws weapon coverages and their batched lines.
	/// </summary>
	private void DrawWeapons()
	{
		Weapon activeWeapon = _currentDrag?.Weapon ?? _hover.Weapon;
		HandleType activeHandle = _currentDrag?.Handle ?? _hover.Handle;
		MirrorAxis activeMirrorAxis = _currentDrag?.MirrorAxis ?? ((activeWeapon != null && _coverages.TryGetValue(activeWeapon, out var activeCoverage)) ? activeCoverage.MirrorAxis : ((MirrorAxis)0));
		using TempHashSet<Weapon> affectedWeapons = TempHashSet<Weapon>.Alloc();
		GetAffectedWeapons(activeWeapon, affectedWeapons);
		using TempList<(Segment, float, Color)> restLines = TempList<(Segment, float, Color)>.Alloc();
		foreach (var (weapon2, editorCoverage2) in _coverages)
		{
			if (weapon2.Part == null || weapon2.Part.IsDestroyed)
			{
				continue;
			}
			Sector sector = GetWorldCoverageSector(editorCoverage2.Coverage, weapon2);
			float cameraThicknessScale = Mathx.Pow(weapon2.Sim.Camera.WorldUniformScale, Rules.CoverageThicknessScaleExponent);
			float coverageThicknessScale = cameraThicknessScale * Rules.CoverageThicknessScale;
			float handleThicknessScale = cameraThicknessScale * Rules.CoverageHandleThickness;
			BatchedCappedLineRenderer<Weapon, CoverageLineSide> lines = ((editorCoverage2.MirrorAxis == 0) ? (_coverageLines ?? (_coverageLines = new BatchedCappedLineRenderer<Weapon, CoverageLineSide>(Rules.CoverageLine))) : (_mirroredCoverageLines ?? (_mirroredCoverageLines = new BatchedCappedLineRenderer<Weapon, CoverageLineSide>(Rules.CoverageLine))));
			Color lineColor = ((editorCoverage2.MirrorAxis == 0) ? Rules.CoverageColor : Rules.CoverageMirroredColor);
			Color handleColor = Rules.CoverageHandleColor;
			bool isHovering = affectedWeapons.Contains(weapon2);
			if (activeWeapon != null && !isHovering)
			{
				Color color = lineColor;
				color.A = lineColor.A * Rules.CoverageUnaffectedAlphaMultiplier;
				lineColor = color;
			}
			HandleType handle = (isHovering ? GetEquivalentHandle(activeHandle, activeMirrorAxis, editorCoverage2.MirrorAxis) : HandleType.None);
			bool isConverged = IsArcConverged(sector.Arc);
			(bool Near, bool Far, bool Range, bool RestPosition) handleHighlights = GetHandleHighlights(handle, isConverged);
			bool highlightNear = handleHighlights.Near;
			bool highlightFar = handleHighlights.Far;
			bool highlightRange = handleHighlights.Range;
			bool highlightRest = handleHighlights.RestPosition;
			Segment? restSegment = GetRestSegment(editorCoverage2.Coverage, sector);
			if (restSegment.HasValue)
			{
				Segment restSegment2 = restSegment.GetValueOrDefault();
				restLines.Add((restSegment2, highlightRest ? handleThicknessScale : coverageThicknessScale, highlightRest ? handleColor : lineColor));
			}
			bool isHandle = highlightNear;
			lines.QueueLine(weapon2, CoverageLineSide.Near, sector.NearSegment.Point1, sector.NearSegment.Point2, isHandle ? handleColor : lineColor, isHandle ? handleThicknessScale : coverageThicknessScale);
			if (!isConverged || (float)sector.Arc.Width > (float)Angle.OneEighty)
			{
				isHandle = highlightRange;
				(isHandle ? Rules.CoverageHandleRim : Rules.CoverageRim).Draw(sector.Circle, isHandle ? handleThicknessScale : coverageThicknessScale, isHandle ? handleColor : lineColor, sector.Arc);
				if (!isConverged)
				{
					isHandle = highlightFar;
					lines.QueueLine(weapon2, CoverageLineSide.Far, sector.FarSegment.Point1, sector.FarSegment.Point2, isHandle ? handleColor : lineColor, isHandle ? handleThicknessScale : coverageThicknessScale);
				}
			}
			foreach (WeaponTarget target in weapon2.ExplicitTargets.DisplayedTargets)
			{
				if (target.Target is Part part && part.Ship == weapon2.Ship)
				{
					CappedLine targetLine = weapon2.Rules.OverrideTargetLine ?? GameApp.Rules.Commands.WeaponTarget.TargetLine;
					SimOverlayRenderer.DrawWeaponTargetLine(new TargetLineOverlayInfo(new Segment(weapon2.WorldLocation, part.WorldCenter), targetLine), weapon2.Sim.Camera.WorldUniformScale);
				}
			}
		}
		_mirroredCoverageLines?.Draw(Sim);
		_coverageLines?.Draw(Sim);
		foreach (var (segment, thicknessScale, color2) in restLines)
		{
			DrawFractalDashedLine(Rules.CoverageRestLine, segment, thicknessScale, color2, Rules.CoverageRestLineDotLengthPerThickness);
		}
	}

	/// <summary>
	/// Draws the physical limits of the weapons being edited.
	/// When a handle is hovered or dragged, only the weapons that the handle would affect are drawn; otherwise all of them are.
	/// </summary>
	private void DrawPhysicalLimits()
	{
		Weapon activeWeapon = _currentDrag?.Weapon ?? _hover.Weapon;
		using TempHashSet<Weapon> affectedWeapons = TempHashSet<Weapon>.Alloc();
		GetAffectedWeapons(activeWeapon, affectedWeapons);
		bool drawAll = activeWeapon == null;
		foreach (Weapon weapon in _coverages.Keys)
		{
			if ((!drawAll && !affectedWeapons.Contains(weapon)) || weapon.Part == null || weapon.Part.IsDestroyed)
			{
				continue;
			}
			Color color = Rules.CoveragePhysicalLimitColor;
			float thicknessScale = Mathx.Pow(weapon.Sim.Camera.WorldUniformScale, Rules.CoverageThicknessScaleExponent) * Rules.CoveragePhysicalLimitThicknessScale;
			if (weapon is TurretWeapon turretWeapon)
			{
				Sector physicalSector = GetWorldCoverageSector(GetCoverage(turretWeapon, WeaponCoverageMode.Physical), turretWeapon);
				if (float.IsFinite(turretWeapon.GetEffectiveRange(WeaponCoverageMode.Physical)) && (!IsArcConverged(physicalSector.Arc) || (float)physicalSector.Arc.Width > (float)Angle.OneEighty))
				{
					DrawPhysicalLimitRim(physicalSector, thicknessScale, color);
				}
				if ((float)physicalSector.Arc.Width < (float)Angle.ThreeSixty)
				{
					DrawPhysicalLimitLine(physicalSector.NearSegment, thicknessScale, color);
					if ((float)physicalSector.Arc.Width > (float)Angle.Zero)
					{
						DrawPhysicalLimitLine(physicalSector.FarSegment, thicknessScale, color);
					}
				}
			}
			else
			{
				float physicalRange = GetEditorRange(weapon, WeaponCoverageMode.Physical);
				Segment physicalLine = new Segment(weapon.WorldLocation, weapon.WorldLocation + Vector2.FromAngle(weapon.WorldDirection) * physicalRange);
				DrawPhysicalLimitLine(physicalLine, thicknessScale, color);
			}
		}
	}

	/// <summary>
	/// Adds the weapons that would be affected by adjusting a handle of the specified weapon to the specified set:
	/// every edited weapon if editing all, otherwise the weapon plus its mirrors (if mirroring). Adds nothing if the weapon is null.
	/// </summary>
	private void GetAffectedWeapons(Weapon? activeWeapon, HashSet<Weapon> affectedWeapons)
	{
		if (activeWeapon == null)
		{
			return;
		}
		if (EditAll)
		{
			affectedWeapons.UnionWith(_coverages.Keys);
			return;
		}
		affectedWeapons.Add(activeWeapon);
		if (!_mirrorClass.HasValue)
		{
			return;
		}
		foreach (var mirroredPart in activeWeapon.Part.Ship.Parts.GetMirroredPartsAxes(activeWeapon.Part, _mirrorClass.Value))
		{
			if (!mirroredPart.Part.IsDestroyed && mirroredPart.Part.TryGetComponent<Weapon>(activeWeapon.Rules.ID, out Weapon mirroredWeapon) && _coverages.ContainsKey(mirroredWeapon))
			{
				affectedWeapons.Add(mirroredWeapon);
			}
		}
	}

	/// <summary>
	/// Returns which parts of a weapon's coverage (near side, far side, range edge, and rest position line) are highlighted as handles
	/// (and thus would be adjusted or reset) for the specified handle, taking into account which sides-moving inputs are held.
	/// Returns all false for HandleType.None.
	/// </summary>
	private (bool Near, bool Far, bool Range, bool RestPosition) GetHandleHighlights(HandleType handle, bool isConverged)
	{
		if (handle == HandleType.None)
		{
			return (Near: false, Far: false, Range: false, RestPosition: false);
		}
		if (ControlsRest(handle))
		{
			return (Near: false, Far: false, Range: false, RestPosition: true);
		}
		bool movesBothSides = (SymmetricSides || RotateArc || ConvergeSides) && ControlsArc(handle);
		bool flag = isConverged | movesBothSides;
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3 = (((uint)(handle - 2) <= 1u || handle == HandleType.NearCorner) ? true : false);
			flag2 = flag3;
		}
		bool flag4 = movesBothSides;
		bool flag5 = flag4;
		if (!flag5)
		{
			bool flag3 = ((handle == HandleType.FarAngle || handle == HandleType.FarCorner) ? true : false);
			flag5 = flag3;
		}
		return (Near: flag2, Far: flag5, Range: ControlsRange(handle), RestPosition: false);
	}

	/// <summary>
	/// Returns the world-space segment of the rest position line for the specified effective coverage and its world sector,
	/// or null if the weapon has no editable rest position or its arc has no width.
	/// </summary>
	private Segment? GetRestSegment(WeaponCoverage coverage, Sector sector)
	{
		float? restPosition = coverage.RestPosition;
		if (restPosition.HasValue)
		{
			float restPosition2 = restPosition.GetValueOrDefault();
			if (!IsArcConverged(sector.Arc) || !((float)sector.Arc.Width < (float)Angle.OneEighty))
			{
				Vector2 origin = sector.Circle.Center;
				return new Segment(in origin, origin + Vector2.FromAngle(Direction.Lerp(sector.Arc, restPosition2)) * Rules.CoverageRestLineLength);
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the handle on a weapon with the target mirror axis that corresponds to the specified handle on a weapon with the source mirror axis.
	/// An odd number of differing mirror axes reverses the arc's sides, swapping near and far handles.
	/// </summary>
	private static HandleType GetEquivalentHandle(HandleType handle, MirrorAxis sourceMirrorAxis, MirrorAxis targetMirrorAxis)
	{
		if (!ReversesArcSides(sourceMirrorAxis, targetMirrorAxis))
		{
			return handle;
		}
		return handle switch
		{
			HandleType.NearAngle => HandleType.FarAngle, 
			HandleType.FarAngle => HandleType.NearAngle, 
			HandleType.NearCorner => HandleType.FarCorner, 
			HandleType.FarCorner => HandleType.NearCorner, 
			_ => handle, 
		};
	}

	/// <summary>
	/// Draws a fractally-dashed physical limit rim along the specified sector's arc.
	/// </summary>
	private void DrawPhysicalLimitRim(Sector sector, float thicknessScale, Color color)
	{
		CircleRenderer rim = Rules.CoveragePhysicalLimitRim;
		float arcLength = (float)sector.Arc.Width * sector.Circle.Radius;
		(int CellCount, float T) fractalDashes = GetFractalDashes(arcLength, Rules.CoveragePhysicalLimitDashLengthPerThickness * rim.Thickness * thicknessScale);
		int cellCount = fractalDashes.CellCount;
		float t = fractalDashes.T;
		Rect uvRect = rim.UVRect;
		uvRect.Width *= cellCount;
		App.Graphics.SetFloat(ShaderConstantIDs.T, t);
		rim.Draw(sector.Circle, thicknessScale, color, sector.Arc, uvRect);
	}

	/// <summary>
	/// Draws a fractally-dashed physical limit line along the specified segment.
	/// </summary>
	private void DrawPhysicalLimitLine(Segment segment, float thicknessScale, Color color)
	{
		DrawFractalDashedLine(Rules.CoveragePhysicalLimitLine, segment, thicknessScale, color, Rules.CoveragePhysicalLimitDashLengthPerThickness);
	}

	/// <summary>
	/// Draws the specified line (whose line sprite must use a fractal-dashed shader) along the specified segment,
	/// with dashes approximately the specified length relative to the line's thickness.
	/// </summary>
	private static void DrawFractalDashedLine(CappedLine line, Segment segment, float thicknessScale, Color color, float dashLengthPerThickness)
	{
		(int CellCount, float T) fractalDashes = GetFractalDashes(segment.Length, dashLengthPerThickness * line.LineThickness * thicknessScale);
		int cellCount = fractalDashes.CellCount;
		float t = fractalDashes.T;
		Rect uvRect = line.LineSprite.UVRect;
		uvRect.Width *= cellCount;
		App.Graphics.SetFloat(ShaderConstantIDs.T, t);
		line.Draw(segment.Point1, segment.Point2, color, thicknessScale, 0f, drawLine: true, drawBeginCap: true, drawEndCap: true, uvRect);
	}

	/// <summary>
	/// Computes the number of whole dash cells and the fractal dash insertion factor (for the "_t" shader constant) for a fractally-dashed
	/// line of the specified length whose dashes should be approximately the specified length.
	/// The cell count is always a power of 2 so that dashes are inserted between existing dashes as the ideal dash count grows,
	/// rather than existing dashes moving or popping.
	/// </summary>
	private static (int CellCount, float T) GetFractalDashes(float length, float dashLength)
	{
		float idealCount = Mathx.Max(length / dashLength, 1f);
		int cellCount = Mathx.Pow2Floor((int)Mathx.Floor(idealCount));
		return (CellCount: cellCount, T: Mathx.Log2(idealCount / (float)cellCount));
	}

	/// <summary>
	/// Returns whether the local player is currently allowed to edit the specified weapon's coverage.
	/// </summary>
	private bool CanEdit(Weapon weapon)
	{
		return weapon.CanPlayerEditCustomCoverage(Game.LocalPlayerIndex, IsBuildMode);
	}

	/// <summary>
	/// Clears the active drag state.
	/// </summary>
	private void CancelDragging()
	{
		_currentDrag = null;
	}

	/// <summary>
	/// Gets the selected coverage with finite range geometry for the editor.
	/// </summary>
	private static WeaponCoverage GetCoverage(Weapon weapon, WeaponCoverageMode coverageMode = WeaponCoverageMode.Displayed)
	{
		TurretWeapon turretWeapon = weapon as TurretWeapon;
		return new WeaponCoverage(GetEditorRange(weapon, coverageMode), turretWeapon?.GetBaseCoverageArc(coverageMode), (turretWeapon != null && turretWeapon.Rules.CanEditCustomCoverageRestPosition) ? new float?(weapon.GetWeaponCoverage(coverageMode)?.RestPosition ?? 0.5f) : ((float?)null));
	}

	/// <summary>
	/// Returns the rest position to use after the specified coverage's arc is changed to the specified new arc by dragging its edges.
	/// A customized rest position keeps pointing in the same direction (clamped to the new arc) so that moving an edge doesn't also move it,
	/// except (if rotateWithArc is true) in rotate mode where it turns with the arc. An uncustomized rest position stays unset.
	/// </summary>
	private float? GetRestPositionAfterArcChange(Weapon weapon, WeaponCoverage coverage, Arc newArc, bool rotateWithArc = true)
	{
		float? customRestPosition = weapon.GetCustomWeaponCoverage(MPValueType.Displayed)?.RestPosition;
		float? restPosition = coverage.RestPosition;
		if (restPosition.HasValue)
		{
			float restPosition2 = restPosition.GetValueOrDefault();
			if ((!rotateWithArc || !RotateArc) && !((float)newArc.Width <= (float)Angle.Zero) && customRestPosition.HasValue)
			{
				return Direction.InverseLerp(newArc, Direction.Lerp(coverage.Arc.Value, restPosition2));
			}
		}
		return coverage.RestPosition;
	}

	/// <summary>
	/// Gets the selected coverage range with finite geometry for the editor.
	/// </summary>
	private static float GetEditorRange(Weapon weapon, WeaponCoverageMode coverageMode = WeaponCoverageMode.Displayed)
	{
		float range = weapon.GetEffectiveRange(coverageMode);
		if (!float.IsInfinity(range))
		{
			return range;
		}
		return GameApp.Rules.Game.GameGui.AdjustWeaponCoverage.CoverageInfiniteRangeFallback;
	}

	/// <summary>
	/// Transforms an effective weapon coverage into world coordinates.
	/// </summary>
	private static Sector GetWorldCoverageSector(WeaponCoverage coverage, Weapon weapon)
	{
		Arc arc = coverage.Arc.GetValueOrDefault();
		Direction direction = ((weapon is TurretWeapon { Ship: var ship } turretWeapon) ? ship.TransformRotationToWorld(turretWeapon.GetLocalCoverageArc(WeaponCoverageMode.Physical).Center) : weapon.WorldDirection);
		return new Sector(new Circle(weapon.WorldLocation, coverage.Range.GetValueOrDefault()), new Arc(direction + arc.NearEdge.ToRadians(), arc.Width));
	}

	/// <summary>
	/// Returns whether the arc's edges coincide within half the editor's finest angle snap increment.
	/// </summary>
	private bool IsArcConverged(Arc arc)
	{
		return arc.NearEdge.AngularDistanceTo(arc.FarEdge).ToDegrees() < Rules.CoverageFineAngleSnapIncrement / 2f;
	}

	/// <summary>
	/// Snaps a value to the configured active increment.
	/// </summary>
	private static float Snap(float value, float increment)
	{
		return MathF.Round(value / increment) * increment;
	}

	/// <summary>
	/// Returns whether a handle controls range.
	/// </summary>
	private static bool ControlsRange(HandleType handle)
	{
		if (handle == HandleType.Range || (uint)(handle - 5) <= 1u)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether a handle controls arc.
	/// </summary>
	private static bool ControlsArc(HandleType handle)
	{
		if ((uint)(handle - 2) <= 4u)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether a handle controls rest position.
	/// </summary>
	private static bool ControlsRest(HandleType handle)
	{
		return handle == HandleType.Rest;
	}

	/// <summary>
	/// Returns whether mirroring between the two mirror axes reverses an arc's sides (an odd number of differing axes).
	/// </summary>
	private static bool ReversesArcSides(MirrorAxis sourceMirrorAxis, MirrorAxis targetMirrorAxis)
	{
		return (int.PopCount((int)(sourceMirrorAxis ^ targetMirrorAxis)) & 1) == 1;
	}

	/// <summary>
	/// Returns whether the handle starts by moving the near side.
	/// </summary>
	private static bool MovesNearSide(HandleType handle)
	{
		if (handle == HandleType.NearAngle || handle == HandleType.NearCorner)
		{
			return true;
		}
		return false;
	}
}

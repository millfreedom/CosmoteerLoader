using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Allows the player to "paste" a copied selection of parts onto the ship.
/// </summary>
internal class PastePartsState : BaseAddPartsState
{
	private readonly ShipRules _shipRules;

	private readonly Vector2 _mouseLocOffset;

	private readonly List<(PartInfo Part, PartMetadata Metadata)> _parts = new List<(PartInfo, PartMetadata)>();

	private readonly List<DoorInfo> _doors = new List<DoorInfo>();

	private IntRect? _bounds;

	private bool _updated = true;

	private IntVector2 _prevOffset;

	private bool _firstFlipForSound = true;

	/// <summary>
	/// Creates a new PastePartsState.
	/// </summary>
	public PastePartsState(GameRoot game, IBuildModeProvider buildModeProvider, ShipRules shipRules, IEnumerable<(PartInfo Part, PartMetadata Metadata)> parts, IEnumerable<DoorInfo> doors, Vector2 mouseLocOffset = default(Vector2))
		: base(game, buildModeProvider)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		if (doors == null)
		{
			throw new ArgumentNullException("doors");
		}
		_shipRules = shipRules;
		_parts.AddRange(parts.Select(((PartInfo Part, PartMetadata Metadata) tuple) => (Part: tuple.Part, tuple.Metadata.Clone())));
		_doors.AddRange(doors);
		_mouseLocOffset = mouseLocOffset;
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public override void GetContextButtons(List<Widget> btns)
	{
		base.GetContextButtons(btns);
		SharedContextButtons shared = GetSharedContextButtons();
		btns.Add(shared.RotateLeftBtn);
		btns.Add(shared.RotateRightBtn);
		btns.Add(shared.FlipXBtn);
		btns.Add(shared.FlipYBtn);
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	protected override void OnSelected2()
	{
		SharedContextButtons shared = GetSharedContextButtons();
		shared.RotateLeftBtn.Clicked += OnRotateLeftClicked;
		shared.RotateRightBtn.Clicked += OnRotateRightClicked;
		shared.FlipXBtn.Clicked += OnFlipXClicked;
		shared.FlipYBtn.Clicked += OnFlipYClicked;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	protected override void OnDeselected2()
	{
		SharedContextButtons shared = GetSharedContextButtons();
		shared.RotateLeftBtn.Clicked -= OnRotateLeftClicked;
		shared.RotateRightBtn.Clicked -= OnRotateRightClicked;
		shared.FlipXBtn.Clicked -= OnFlipXClicked;
		shared.FlipYBtn.Clicked -= OnFlipYClicked;
	}

	/// <summary>
	/// Updates the specified collections of parts that should be added to the ship.
	/// </summary>
	/// <param name="ship">The ship being modified.</param>
	/// <param name="shipMouseLoc">The ship-relative location of the mouse cursor.</param>
	/// <param name="parts">The parts that should be added to the ship.</param>
	/// <param name="doors">The doors that should be added to the ship.</param>
	/// <param name="force">If true, the collections should be updated even if there is no known cause for them to be updated.</param>
	/// <param name="cursorText">Any additional text that should be displayed near the mouse cursor.</param>
	/// <returns>True if either of the collections were updated, otherwise false.</returns>
	protected override bool UpdateAddedParts(Ship ship, Vector2 shipMouseLoc, HashSet<(PartInfo Part, PartMetadata? Metadata)> parts, HashSet<DoorInfo> doors, bool force, out string? cursorText)
	{
		cursorText = null;
		IntRect bounds = GetBounds();
		IntVector2 offset = BaseSelectionState.GetPartLoc(shipMouseLoc + _mouseLocOffset, bounds.Size) - bounds.Location;
		if (force || _updated || offset != _prevOffset)
		{
			parts.Clear();
			doors.Clear();
			foreach (var part in _parts)
			{
				var (pi, metadata) = part;
				parts.Add((new PartInfo(pi.Rules, pi.Location + offset, pi.Rotation, pi.FlipX), metadata));
			}
			foreach (DoorInfo di in _doors)
			{
				doors.Add(new DoorInfo(di.Rules, di.Location + offset));
			}
			_prevOffset = offset;
			_updated = false;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the bounds around all the parts to be added.
	/// </summary>
	private IntRect GetBounds()
	{
		if (_bounds.HasValue)
		{
			return _bounds.Value;
		}
		foreach (var part2 in _parts)
		{
			PartInfo part = part2.Part;
			IntRect partRect = part.Rules.GetRect(part.Location, part.Rotation);
			if (!_bounds.HasValue)
			{
				_bounds = partRect;
			}
			else
			{
				_bounds = IntRect.BoundRects(_bounds.Value, in partRect);
			}
		}
		return _bounds.Value;
	}

	/// <summary>
	/// Rotates the parts and doors by the specified number of rotations.
	/// </summary>
	private void Rotate(int rotations)
	{
		IntRect bounds = GetBounds();
		IntVector2 center = bounds.IntCenter;
		for (int i = 0; i < _parts.Count; i++)
		{
			(PartInfo Part, PartMetadata Metadata) tuple = _parts[i];
			PartInfo pi = tuple.Part;
			PartMetadata metadata = tuple.Metadata;
			PartInfo rotated = pi.RotateAround(center, rotations);
			if (!pi.Rules.IsRotateable)
			{
				metadata.Rotate(rotations, pi, rotated, pi.Rules.ShipRules, bounds);
			}
			_parts[i] = (rotated, metadata);
		}
		for (int j = 0; j < _doors.Count; j++)
		{
			DoorInfo di = _doors[j];
			di.Location = di.Location.RotateAround(center, rotations);
			_doors[j] = di;
		}
		_updated = true;
		_bounds = null;
		App.Audio.Play((rotations > 0) ? Game.Gui.Rules.Build.RotateRightSound : Game.Gui.Rules.Build.RotateLeftSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Flips the parts and doors horizontally.
	/// </summary>
	private void FlipX()
	{
		IntRect bounds = GetBounds();
		for (int i = 0; i < _parts.Count; i++)
		{
			(PartInfo Part, PartMetadata Metadata) tuple = _parts[i];
			PartInfo pi = tuple.Part;
			PartMetadata metadata = tuple.Metadata;
			PartInfo flipped = pi.MirrorX(bounds.XRange);
			metadata.FlipX(pi, flipped, pi.Rules.ShipRules, bounds.XRange);
			_parts[i] = (flipped, metadata);
		}
		for (int j = 0; j < _doors.Count; j++)
		{
			_doors[j] = _doors[j].MirrorX(bounds.XRange);
		}
		_updated = true;
		_bounds = null;
		App.Audio.Play(_firstFlipForSound ? Rules.ItemFlipFirstSound : Rules.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Flips the parts and doors vertically.
	/// </summary>
	private void FlipY()
	{
		IntRect bounds = GetBounds();
		for (int i = 0; i < _parts.Count; i++)
		{
			(PartInfo Part, PartMetadata Metadata) tuple = _parts[i];
			PartInfo pi = tuple.Part;
			PartMetadata metadata = tuple.Metadata;
			PartInfo flipped = pi.MirrorY(bounds.YRange);
			metadata.FlipY(pi, flipped, pi.Rules.ShipRules, bounds.YRange);
			_parts[i] = (flipped, metadata);
		}
		for (int j = 0; j < _doors.Count; j++)
		{
			_doors[j] = _doors[j].MirrorY(bounds.YRange);
		}
		_updated = true;
		_bounds = null;
		App.Audio.Play(_firstFlipForSound ? Rules.ItemFlipFirstSound : Rules.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Returns whether this state can edit the specified ship.
	/// </summary>
	protected override bool CanEdit(Ship ship)
	{
		return ship.Rules == _shipRules;
	}

	/// <summary>
	/// Returns whether algorithms that are expensive to run on large numbers of parts should be suppressed.
	/// </summary>
	protected override bool SuppressExpensiveAlgorithms()
	{
		return true;
	}

	/// <summary>
	/// Returns whether crew paths should be shown for the parts.
	/// </summary>
	protected override bool ShowCrewPaths()
	{
		return false;
	}

	/// <summary>
	/// Returns whether buffs should be shown for the parts.
	/// </summary>
	protected override bool ShowBuffs()
	{
		return false;
	}

	/// <summary>
	/// Returns whether parts should be added only on initial mouse press and not as the mouse is held.
	/// </summary>
	protected override bool ExecuteOnPressOnly()
	{
		return true;
	}

	/// <summary>
	/// Called when the rotate left button is clicked.
	/// </summary>
	private void OnRotateLeftClicked(object? sender, EventArgs e)
	{
		Rotate(-1);
	}

	/// <summary>
	/// Called when the rotate right button is clicked.
	/// </summary>
	private void OnRotateRightClicked(object? sender, EventArgs e)
	{
		Rotate(1);
	}

	/// <summary>
	/// Called when the flip horizontally button is clicked.
	/// </summary>
	private void OnFlipXClicked(object? sender, EventArgs e)
	{
		FlipX();
	}

	/// <summary>
	/// Called when the flip vertically button is clicked.
	/// </summary>
	private void OnFlipYClicked(object? sender, EventArgs e)
	{
		FlipY();
	}
}

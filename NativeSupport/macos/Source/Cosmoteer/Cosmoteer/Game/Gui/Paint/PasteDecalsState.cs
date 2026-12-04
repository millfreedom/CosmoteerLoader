using System;
using System.Collections.Generic;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// Allows the player to "paste" a copied selection of decals onto the ship.
/// </summary>
internal class PasteDecalsState : BaseAddDecalsState
{
	private readonly ShipRules _shipRules;

	private readonly Vector2 _mouseLocOffset;

	private readonly List<Decal> _decals = new List<Decal>();

	private IntRect? _bounds;

	private bool _updated = true;

	private IntVector2 _prevOffset;

	private bool _firstFlipForSound = true;

	/// <summary>
	/// Creates a new PasteDecalsState.
	/// </summary>
	public PasteDecalsState(GameRoot game, ShipRules shipRules, IPaintModeProvider paintModeProvider, Func<Ship, Color> getDecalColor, Func<int> getLayer, IEnumerable<Decal> decals, Vector2 mouseLocOffset = default(Vector2))
		: base(game, paintModeProvider, getDecalColor, getLayer)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		if (decals == null)
		{
			throw new ArgumentNullException("decals");
		}
		if (getDecalColor == null)
		{
			throw new ArgumentNullException("getDecalColor");
		}
		_shipRules = shipRules;
		_decals.AddRange(decals);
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
		btns.Add(shared.InvertBtn);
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
		shared.InvertBtn.Clicked += OnInvertClicked;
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
		shared.InvertBtn.Clicked -= OnInvertClicked;
	}

	/// <summary>
	/// Updates the specified collection of decals that should be added to the ship.
	/// </summary>
	/// <param name="ship">The ship being modified.</param>
	/// <param name="shipMouseLoc">The ship-relative location of the mouse cursor.</param>
	/// <param name="decals">The decals that should be added to the ship.</param>
	/// <param name="force">If true, the collection should be updated even if there is no known cause for them to be updated.</param>
	/// <param name="cursorText">Any additional text that should be displayed near the mouse cursor.</param>
	/// <returns>True if the collection was updated, otherwise false.</returns>
	protected override bool UpdateAddedDecals(Ship ship, Vector2 shipMouseLoc, HashSet<Decal> decals, bool force, out string? cursorText)
	{
		cursorText = null;
		IntRect bounds = GetBounds();
		IntVector2 offset = BaseSelectionState.GetPartLoc(shipMouseLoc + _mouseLocOffset, bounds.Size) - bounds.Location;
		if (force || _updated || offset != _prevOffset)
		{
			decals.Clear();
			foreach (Decal decal in _decals)
			{
				Decal d = decal;
				decals.Add(new Decal(d.ID, d.Location + offset, d.Rot0Size, d.Rotation, d.FlipX, d.Invert));
			}
			_prevOffset = offset;
			_updated = false;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the bounds around all of the decals to be added.
	/// </summary>
	private IntRect GetBounds()
	{
		if (_bounds.HasValue)
		{
			return _bounds.Value;
		}
		foreach (Decal decal in _decals)
		{
			IntRect decalRect = decal.GetRect(_shipRules);
			if (!_bounds.HasValue)
			{
				_bounds = decalRect;
			}
			else
			{
				_bounds = IntRect.BoundRects(_bounds.Value, in decalRect);
			}
		}
		return _bounds.Value;
	}

	/// <summary>
	/// Rotates the decals by the specified number of rotations.
	/// </summary>
	private void Rotate(int rotations)
	{
		IntVector2 center = GetBounds().IntCenter;
		for (int i = 0; i < _decals.Count; i++)
		{
			Decal d = _decals[i];
			IntRect rect = d.GetRect(_shipRules);
			rect.Size -= IntVector2.One;
			d.Rotation = Mathx.Wrap(d.Rotation + rotations, 0, 3);
			d.Location = rect.Rotate90Around(in center, rotations).Location;
			_decals[i] = d;
		}
		_updated = true;
		_bounds = null;
		App.Audio.Play((rotations > 0) ? Game.Gui.Rules.Build.RotateRightSound : Game.Gui.Rules.Build.RotateLeftSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Flips the decals horizontally.
	/// </summary>
	private void FlipX()
	{
		IntRect bounds = GetBounds();
		for (int i = 0; i < _decals.Count; i++)
		{
			_decals[i] = _decals[i].MirrorX(_shipRules, bounds.XRange);
		}
		_updated = true;
		_bounds = null;
		App.Audio.Play(_firstFlipForSound ? Game.Gui.Rules.Build.ItemFlipFirstSound : Game.Gui.Rules.Build.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Flips the decals vertically.
	/// </summary>
	private void FlipY()
	{
		IntRect bounds = GetBounds();
		for (int i = 0; i < _decals.Count; i++)
		{
			_decals[i] = _decals[i].MirrorY(_shipRules, bounds.YRange);
		}
		_updated = true;
		_bounds = null;
		App.Audio.Play(_firstFlipForSound ? Game.Gui.Rules.Build.ItemFlipFirstSound : Game.Gui.Rules.Build.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Inverts all of the decals' transparency.
	/// </summary>
	private void Invert()
	{
		for (int i = 0; i < _decals.Count; i++)
		{
			Decal d = _decals[i];
			d.Invert = !d.Invert;
			_decals[i] = d;
		}
		_updated = true;
	}

	/// <summary>
	/// Returns whether this state can edit the specified ship.
	/// </summary>
	protected override bool CanEdit(Ship ship)
	{
		return ship.Rules == _shipRules;
	}

	/// <summary>
	/// Returns whether decals should be added only on initial mouse press and not as the mouse is held.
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

	/// <summary>
	/// Called when the transparency invert button is clicked.
	/// </summary>
	private void OnInvertClicked(object? sender, EventArgs e)
	{
		Invert();
	}
}

using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// The state active when a specific decal is selected to be "painted" onto the ship.
/// </summary>
internal class DecalBrushState : BaseAddDecalsState, TileBrush.IBrushable
{
	private Vector2 _mouseLocOffset;

	private IntVector2? _grabbedDecalLoc;

	private IntVector2 _startDecalLoc;

	private IntVector2? _appendStartDecalLoc;

	private IntVector2? _prevDecalLoc;

	private IntVector2? _prevStartDecalLoc;

	private TileBrush? _prevBrush;

	private bool _prevRestrictShapeMode;

	private string? _cursorText;

	private bool _firstFlipForSound = true;

	/// <summary>
	/// Gets the rules for the class of ship that can be modified by this state.
	/// </summary>
	public ShipRules ShipRules { get; }

	/// <summary>
	/// Gets the decal that this AddDecalState adds.
	/// </summary>
	public ID<Decal> DecalID { get; }

	/// <summary>
	/// Gets or sets the size of the decal at rotation 0.
	/// </summary>
	public IntVector2 Rot0Size
	{
		get;
		set
		{
			if (value != field)
			{
				IntVector2 old = field;
				field = value;
				_prevDecalLoc = null;
				Rot0SizeChanged?.Invoke(this, new ValueChangedEventArgs<IntVector2>(old, value));
			}
		}
	}

	/// <summary>
	/// Gets or sets the rotation of the decal.
	/// </summary>
	public int Rotation
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_prevDecalLoc = null;
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the decal is flipped.
	/// </summary>
	public bool FlipX
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_prevDecalLoc = null;
			}
		}
	}

	/// <summary>
	/// Gets or sets whether the decal is inverted.
	/// </summary>
	public bool Invert
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				_prevDecalLoc = null;
				InvertChanged?.Invoke(this, new ValueChangedEventArgs<bool>(!value, value));
			}
		}
	}

	/// <summary>
	/// Gets whether this tool is compatible with custom brushes.
	/// </summary>
	public override bool IsBrushCompatible
	{
		get
		{
			if (field)
			{
				return ShipRules.Roofs.RoofDecals[DecalID].GetSize(Rot0Size, Rotation) == IntVector2.One;
			}
			return false;
		}
	}

	/// <summary>
	/// Invoked when the size at rotation 0 has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<IntVector2>>? Rot0SizeChanged;

	/// <summary>
	/// Invoked when the decal's inversion has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<bool>>? InvertChanged;

	/// <summary>
	/// Creates a new DecalBrushState.
	/// </summary>
	/// <param name="decalID">The string identifier of the decal that this state adds.</param>
	/// <param name="getDecalColor">A function that will be called to get the appropriate decal color for a particular ship.</param>
	/// <param name="getLayer">A function that will be called to get the layer that this BaseDecalState should modify.</param>
	public DecalBrushState(GameRoot game, ShipRules shipRules, ID<Decal> decalID, IPaintModeProvider paintModeProvider, Func<Ship, Color> getDecalColor, Func<int> getLayer, IntVector2? rot0Size = null, int rotation = 0, bool flipX = false, bool invert = false, Vector2 mouseLocOffset = default(Vector2), bool allowBrushes = true, IntVector2? grabbedDecalLoc = null)
		: base(game, paintModeProvider, getDecalColor, getLayer)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		ShipRules = shipRules;
		DecalID = decalID;
		_mouseLocOffset = mouseLocOffset;
		IsBrushCompatible = allowBrushes;
		_grabbedDecalLoc = grabbedDecalLoc;
		Rot0Size = rot0Size ?? shipRules.Roofs.RoofDecals[DecalID].DefaultBrushSize;
		Rotation = rotation;
		FlipX = flipX;
		Invert = invert;
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public override void GetContextButtons(List<Widget> btns)
	{
		base.GetContextButtons(btns);
		SharedContextButtons shared = GetSharedContextButtons();
		bool reacted = Game.Gui.Reacted && !shared.SizePickerBtn.IsPopoutOpen;
		btns.Add(shared.RotateLeftBtn);
		shared.RotateLeftBtn.InputStateController.AllowHotkeyPressed = !reacted;
		btns.Add(shared.RotateRightBtn);
		shared.RotateRightBtn.InputStateController.AllowHotkeyPressed = !reacted;
		btns.Add(shared.FlipXBtn);
		shared.FlipXBtn.InputStateController.AllowHotkeyPressed = !reacted;
		btns.Add(shared.FlipYBtn);
		shared.FlipYBtn.InputStateController.AllowHotkeyPressed = !reacted;
		btns.Add(shared.InvertBtn);
		shared.InvertBtn.InputStateController.AllowHotkeyPressed = !reacted;
		RoofDecalInfo info = ShipRules.Roofs.RoofDecals[DecalID];
		if (info.Rot0MaxSize != IntVector2.One)
		{
			btns.Add(shared.SizePickerBtn);
			shared.SizePickerBtn.SetDecalInfo(ShipRules, DecalID, Rot0Size, Rotation, FlipX, Invert, GetDecalColor());
		}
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
		shared.SizePickerBtn.Rot0SizeChanged += OnSizeChanged;
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	protected override void OnDeselected2()
	{
		SharedContextButtons shared = GetSharedContextButtons();
		shared.RotateLeftBtn.Clicked -= OnRotateLeftClicked;
		shared.RotateLeftBtn.InputStateController.AllowHotkeyPressed = true;
		shared.RotateRightBtn.Clicked -= OnRotateRightClicked;
		shared.RotateRightBtn.InputStateController.AllowHotkeyPressed = true;
		shared.FlipXBtn.Clicked -= OnFlipXClicked;
		shared.FlipXBtn.InputStateController.AllowHotkeyPressed = true;
		shared.FlipYBtn.Clicked -= OnFlipYClicked;
		shared.FlipYBtn.InputStateController.AllowHotkeyPressed = true;
		shared.InvertBtn.Clicked -= OnInvertClicked;
		shared.InvertBtn.InputStateController.AllowHotkeyPressed = true;
		shared.SizePickerBtn.Rot0SizeChanged -= OnSizeChanged;
		shared.SizePickerBtn.InputStateController.AllowHotkeyPressed = true;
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
		TileBrush brush = _paintModeProvider.Brush;
		bool useBrush = IsBrushCompatible;
		IntVector2 size = ShipRules.Roofs.RoofDecals[DecalID].GetSize(Rot0Size, Rotation);
		Vector2 decalLocOffset = _mouseLocOffset;
		if (useBrush)
		{
			decalLocOffset += brush.CursorOffset;
		}
		IntVector2 decalLoc = BaseSelectionState.GetPartLoc(shipMouseLoc + decalLocOffset, size);
		if (Inputs.Game.UseTool.WasPressed || (!Inputs.Game.UseTool && !Inputs.Game.UseTool.WasReleased))
		{
			_startDecalLoc = decalLoc;
		}
		IntVector2 startDecalLoc = ((!_appendStartDecalLoc.HasValue || !Inputs.Design.AppendShapeMode) ? _startDecalLoc : _appendStartDecalLoc.Value);
		if (Inputs.Game.UseTool.WasReleased)
		{
			_appendStartDecalLoc = decalLoc;
		}
		bool ret;
		if (!force)
		{
			IntVector2 v = decalLoc;
			IntVector2? prevDecalLoc = _prevDecalLoc;
			if (prevDecalLoc.HasValue && !(v != prevDecalLoc.GetValueOrDefault()))
			{
				v = startDecalLoc;
				prevDecalLoc = _prevStartDecalLoc;
				if (prevDecalLoc.HasValue && !(v != prevDecalLoc.GetValueOrDefault()) && brush == _prevBrush && (bool)Inputs.Design.RestrictShapeMode == _prevRestrictShapeMode)
				{
					ret = false;
					goto IL_0267;
				}
			}
		}
		decals.Clear();
		if (useBrush)
		{
			using TempList<IntVector2> tiles = TempList<IntVector2>.Alloc();
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				brush.GetTiles(startDecalLoc, decalLoc, tiles, ship, this, sb);
				for (int i = 0; i < tiles.Count; i++)
				{
					decals.Add(new Decal(DecalID, tiles[i], Rot0Size, Rotation, FlipX, Invert));
				}
				_cursorText = sb.ToString();
			}
		}
		else
		{
			decals.Add(new Decal(DecalID, decalLoc, Rot0Size, Rotation, FlipX, Invert));
			_cursorText = null;
		}
		_prevDecalLoc = decalLoc;
		_prevStartDecalLoc = startDecalLoc;
		_prevBrush = brush;
		_prevRestrictShapeMode = Inputs.Design.RestrictShapeMode;
		ret = true;
		goto IL_0267;
		IL_0267:
		cursorText = _cursorText;
		return ret;
	}

	/// <summary>
	/// Returns whether this state can edit the specified ship.
	/// </summary>
	protected override bool CanEdit(Ship ship)
	{
		return ship.Rules == ShipRules;
	}

	/// <summary>
	/// Called when the rotate left button is clicked.
	/// </summary>
	private void OnRotateLeftClicked(object? sender, EventArgs e)
	{
		if (Rotation > 0)
		{
			Rotation--;
		}
		else
		{
			Rotation = 3;
		}
		_mouseLocOffset = -_mouseLocOffset.Perp();
		App.Audio.Play(Game.Gui.Rules.Build.RotateLeftSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the rotate right button is clicked.
	/// </summary>
	private void OnRotateRightClicked(object? sender, EventArgs e)
	{
		if (Rotation < 3)
		{
			Rotation++;
		}
		else
		{
			Rotation = 0;
		}
		_mouseLocOffset = _mouseLocOffset.Perp();
		App.Audio.Play(Game.Gui.Rules.Build.RotateRightSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the flip horizontal button is clicked.
	/// </summary>
	private void OnFlipXClicked(object? sender, EventArgs e)
	{
		FlipX = !FlipX;
		switch (Rotation)
		{
		case 1:
			Rotation = 3;
			break;
		case 3:
			Rotation = 1;
			break;
		}
		_mouseLocOffset.X = 0f - _mouseLocOffset.X;
		App.Audio.Play(_firstFlipForSound ? Game.Gui.Rules.Build.ItemFlipFirstSound : Game.Gui.Rules.Build.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Called when the flip vertical button is clicked.
	/// </summary>
	private void OnFlipYClicked(object? sender, EventArgs e)
	{
		FlipX = !FlipX;
		switch (Rotation)
		{
		case 0:
			Rotation = 2;
			break;
		case 2:
			Rotation = 0;
			break;
		}
		_mouseLocOffset.Y = 0f - _mouseLocOffset.Y;
		App.Audio.Play(_firstFlipForSound ? Game.Gui.Rules.Build.ItemFlipFirstSound : Game.Gui.Rules.Build.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Called when the player clicks to invert transparency.
	/// </summary>
	private void OnInvertClicked(object? sender, EventArgs e)
	{
		Invert = !Invert;
	}

	/// <summary>
	/// Called when the decal's size has changed.
	/// </summary>
	private void OnSizeChanged(object? sender, ValueChangedEventArgs<IntVector2> e)
	{
		Rot0Size = e.NewValue;
	}

	/// <summary>
	/// Returns whether overwrite mode should be forced to on even if disabled in the settings.
	/// </summary>
	protected override bool ForceAllowOverwrite()
	{
		if (IsBrushCompatible)
		{
			return _paintModeProvider.Brush.AlwaysAllowOverwrite;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the player should be prevented from overwriting decals that were added previously on the same click.
	/// </summary>
	protected override bool PreventSameClickOverwrite()
	{
		return !IsBrushCompatible;
	}

	/// <summary>
	/// Returns whether mirrored decals are allowed to overlap each other.
	/// </summary>
	protected override bool AllowOverlappingMirrors()
	{
		return IsBrushCompatible;
	}

	/// <summary>
	/// Returns whether the parts should be added on mouse release instead of mouse press.
	/// </summary>
	protected override bool ExecuteOnRelease()
	{
		if (_grabbedDecalLoc.HasValue)
		{
			Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				if (BaseSelectionState.GetPartLoc(ship.TransformPointFromWorld(Sim.WorldMouseLoc) + _mouseLocOffset, IntVector2.One) != _grabbedDecalLoc.Value)
				{
					_grabbedDecalLoc = new IntVector2(int.MinValue, int.MinValue);
					_isPressed = true;
					return true;
				}
				return false;
			}
		}
		if (IsBrushCompatible)
		{
			return _paintModeProvider.Brush.UseDragMode;
		}
		return false;
	}

	/// <summary>
	/// Returns whether decals should be added only on initial mouse press and not as the mouse is held.
	/// </summary>
	protected override bool ExecuteOnPressOnly()
	{
		if (IsBrushCompatible)
		{
			return _paintModeProvider.Brush.ExecuteOnPressOnly;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified tile is prohibited.
	/// </summary>
	/// <param name="inBounds">True if the tile is within the ship bounds, otherwise false.</param>
	bool TileBrush.IBrushable.IsProhibitedTile(Ship ship, IntVector2 tile, out bool inBounds)
	{
		inBounds = ship.Rules.MaxBorders.Inflate(1).Contains(in tile);
		if (!ship.Parts.HasPartAt(tile))
		{
			return !ship.Parts.HasPartAdjacentTo(new IntRect(in tile, in IntVector2.One), PartRectType.Normal, AdjacencyFlags.All);
		}
		return false;
	}

	/// <summary>
	/// Returns an object that can be used to represent the "type" of the specified tile.
	/// </summary>
	object? TileBrush.IBrushable.GetTileType(Ship ship, IntVector2 tile)
	{
		return ship.DecalLayers[_getLayer()][tile]?.ID;
	}
}

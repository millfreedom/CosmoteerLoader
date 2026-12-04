using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// The base class for states that add decals to ships.
/// </summary>
internal abstract class BaseAddDecalsState : BaseDecalState
{
	/// <summary>
	/// Stores buttons shared by all PartBrushState objects within a single game instance.
	/// </summary>
	protected class SharedContextButtons
	{
		public ImageButton RotateLeftBtn { get; }

		public ImageButton RotateRightBtn { get; }

		public ImageButton FlipXBtn { get; }

		public ImageButton FlipYBtn { get; }

		public ImageButton InvertBtn { get; }

		public DecalSizePickerButton SizePickerBtn { get; }

		/// <summary>
		/// Gets the rules for this ship design state.
		/// </summary>
		public static PaintGuiRules Rules => GameApp.Rules.Game.GameGui.Paint;

		public SharedContextButtons(GameRoot game)
		{
			RotateLeftBtn = new ImageButton(Rules.RotateLeftSprite);
			RotateLeftBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			RotateLeftBtn.Size = new IntVector2(50, 50);
			RotateLeftBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/RotateLeftTip");
			RotateLeftBtn.Hotkey = Inputs.Design.RotateLeft;
			RotateRightBtn = new ImageButton(Rules.RotateRightSprite);
			RotateRightBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			RotateRightBtn.Size = new IntVector2(50, 50);
			RotateRightBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/RotateRightTip");
			RotateRightBtn.Hotkey = Inputs.Design.RotateRight;
			FlipXBtn = new ImageButton(Rules.FlipHorizontalSprite);
			FlipXBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			FlipXBtn.Size = new IntVector2(50, 50);
			FlipXBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/FlipXTip");
			FlipXBtn.Hotkey = Inputs.Design.FlipX;
			FlipYBtn = new ImageButton(Rules.FlipVerticalSprite);
			FlipYBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			FlipYBtn.Size = new IntVector2(50, 50);
			FlipYBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/FlipYTip");
			FlipYBtn.Hotkey = Inputs.Design.FlipY;
			InvertBtn = new ImageButton(Rules.InvertSprite);
			InvertBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
			InvertBtn.Size = new IntVector2(50, 50);
			InvertBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/InvertTip");
			InvertBtn.Hotkey = Inputs.Design.Invert;
			SizePickerBtn = new DecalSizePickerButton(game.Gui);
		}
	}

	private static readonly ConditionalWeakTable<GameRoot, SharedContextButtons> s_sharedButtons = new ConditionalWeakTable<GameRoot, SharedContextButtons>();

	private readonly Func<Ship, Color> _getDecalColor;

	private TempHashSet<Decal>? _unmirroredDecals;

	private TempHashSet<Decal>? _decals;

	private PaintUpdateInfo? _pui;

	private TempList<IntRect>? _bounds;

	private bool _valid;

	private bool _forceRefresh;

	private MirrorAxis _prevMirror;

	private TempHashSet<IntRect>? _decalsAddedThisClick;

	protected bool _isPressed;

	/// <summary>
	/// Initializes a new BaseAddDecalsState.
	/// </summary>
	/// <param name="getDecalColor">A function that will be called to get the appropriate decal color for a particular ship.</param>
	/// <param name="getLayer">A function that will be called to get the layer that this BaseDecalState should modify.</param>
	protected BaseAddDecalsState(GameRoot game, IPaintModeProvider paintModeProvider, Func<Ship, Color> getDecalColor, Func<int> getLayer)
		: base(game, paintModeProvider, getLayer)
	{
		if (getDecalColor == null)
		{
			throw new ArgumentNullException("getDecalColor");
		}
		_getDecalColor = getDecalColor;
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	public sealed override void OnSelected()
	{
		_forceRefresh = true;
		OnSelected2();
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public sealed override void OnDeselected()
	{
		_unmirroredDecals?.Dispose();
		_unmirroredDecals = null;
		_decals?.Dispose();
		_decals = null;
		_pui?.Release();
		_pui = null;
		_bounds?.Dispose();
		_bounds = null;
		_decalsAddedThisClick?.Dispose();
		_decalsAddedThisClick = null;
		_isPressed = false;
		OnDeselected2();
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	protected virtual void OnSelected2()
	{
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	protected virtual void OnDeselected2()
	{
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	protected override void DrawOverlayImpl()
	{
		if ((Game.Gui.Reacted && !Game.Gui.ShipGui.PaintToolbox.IsMouseOverContextButtons) || !Refresh(out Ship ship, forceValidityRefresh: false, out string cursorText))
		{
			return;
		}
		using (App.Graphics.PushTransformMultiply(ship.WorldTransform))
		{
			if (Settings.ShowAutoRemovedDecals)
			{
				foreach (DecalInfo item in _pui.DecalsToRemove)
				{
					Decal d = item.Decal;
					DrawRemoveDecalXRect(d.GetRect(ship.Rules));
				}
			}
			foreach (Decal decal in _decals)
			{
				Rect rect = decal.GetRect(ship.Rules);
				BaseSelectionState.DrawRect(rect, Color.Zero, _valid ? new Color(0f, 0f, 0f, 0.5f) : new Color(1f, 0f, 0f, 0.5f));
			}
			Color col = _getDecalColor(ship);
			foreach (Decal d2 in _decals)
			{
				Rect rect2 = d2.GetRect(ship.Rules);
				RoofDecalInfo info = ship.Rules.Roofs.RoofDecals[d2.ID];
				Quad quad = new Quad(rect2, col, info.UVRect);
				d2.ModifyQuad(ref quad);
				App.Graphics.SetToMaterial(ship.Rules.Roofs.AtlasTextures[info.SubLayerIndex]);
				App.Graphics.Shader = ship.Rules.Roofs.DecalsShader;
				App.Graphics.Draw(in quad);
			}
			if (!string.IsNullOrEmpty(cursorText))
			{
				BaseSelectionState.DrawTextUnderCursor(cursorText);
			}
		}
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	protected override void InputImpl()
	{
		TempHashSet<IntRect> decalsAddedThisClick = _decalsAddedThisClick;
		if (decalsAddedThisClick != null && decalsAddedThisClick.Count > 0 && !Inputs.Game.UseTool)
		{
			_decalsAddedThisClick.Clear();
		}
		bool execOnRelease = ExecuteOnRelease();
		if (Inputs.Game.UseTool.WasPressed || (_isPressed && ((bool)Inputs.Game.UseTool || (execOnRelease && Inputs.Game.UseTool.WasReleased))))
		{
			if (!Refresh(out Ship _, forceValidityRefresh: true, out string _))
			{
				return;
			}
			if ((!execOnRelease || Inputs.Game.UseTool.WasReleased) && (!ExecuteOnPressOnly() || Inputs.Game.UseTool.WasPressed))
			{
				if (_decalsAddedThisClick == null)
				{
					_decalsAddedThisClick = TempHashSet<IntRect>.Alloc();
				}
				if (_valid && (!PreventSameClickOverwrite() || !_decalsAddedThisClick.Any((IntRect r) => _bounds.Any((IntRect ir) => r.IntersectsWith(in ir)))))
				{
					ApplyUpdate(_pui);
					if (_decalsAddedThisClick != null)
					{
						_decalsAddedThisClick.AddRange(_bounds);
					}
					_forceRefresh = true;
				}
				else if (_decalsAddedThisClick.Count == 0)
				{
					PlayErrorSound();
				}
			}
			_isPressed = Inputs.Game.UseTool;
		}
		else
		{
			_isPressed = false;
		}
	}

	/// <summary>
	/// Refreshes the state of this BaseAddDecalsState.
	/// </summary>
	/// <param name="ship">The ship being edited.</param>
	/// <returns>Whether we can edit the outputted ship.</returns>
	[MemberNotNullWhen(true, "_unmirroredDecals")]
	[MemberNotNullWhen(true, "_decals")]
	[MemberNotNullWhen(true, "_bounds")]
	[MemberNotNullWhen(true, "_pui")]
	private bool Refresh([MaybeNullWhen(false)] out Ship ship, bool forceValidityRefresh, out string? cursorText)
	{
		ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null || !CanEdit(ship))
		{
			cursorText = null;
			return false;
		}
		Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
		if (_unmirroredDecals == null)
		{
			_unmirroredDecals = TempHashSet<Decal>.Alloc();
		}
		if (_decals == null)
		{
			_decals = TempHashSet<Decal>.Alloc();
		}
		if (_bounds == null)
		{
			_bounds = TempList<IntRect>.Alloc();
		}
		if (_pui == null || _pui.Ship != ship)
		{
			_pui?.Release();
			_pui = PaintUpdateInfo.Alloc(ship);
			_forceRefresh = true;
		}
		if (_forceRefresh)
		{
			_unmirroredDecals.Clear();
		}
		bool updated = UpdateAddedDecals(ship, shipMouseLoc, _unmirroredDecals, _forceRefresh, out cursorText);
		MirrorAxis mirror = (ship.Metadata.PaintMirrorEnabled ? ship.Metadata.PaintMirrorAxis : ((MirrorAxis)0));
		if (((updated || _forceRefresh) | forceValidityRefresh) || mirror != _prevMirror)
		{
			_pui.Clear();
			_decals.Clear();
			_bounds.Clear();
			IntRect unmirroredBounds = IntRect.Zero;
			foreach (Decal d in _unmirroredDecals)
			{
				_decals.Add(d);
				IntRect r = d.GetRect(ship.Rules);
				unmirroredBounds = ((!(unmirroredBounds == IntRect.Zero)) ? IntRect.BoundRects(in unmirroredBounds, in r) : r);
			}
			_bounds.Add(unmirroredBounds);
			MirrorDecals(ship, _unmirroredDecals, unmirroredBounds, _decals, _bounds, mirror);
			_valid = true;
			bool tried = false;
			foreach (Decal d2 in _decals)
			{
				if (ship.Parts.HasPartAt(d2.GetRect(ship.Rules).Inflate(1, 1)))
				{
					_valid &= _pui.TryAddDecal(_getLayer(), d2, Settings.PaintAllowOverwrite, allowUnrendered: false);
					tried = true;
				}
			}
			_valid &= tried;
			_forceRefresh = false;
			_prevMirror = mirror;
		}
		return true;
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
	protected abstract bool UpdateAddedDecals(Ship ship, Vector2 shipMouseLoc, HashSet<Decal> decals, bool force, out string? cursorText);

	/// <summary>
	/// Mirrors the specified decals according to the specified mirror settings.
	/// </summary>
	private void MirrorDecals(Ship ship, HashSet<Decal> unmirroredDecals, IntRect unmirroredBounds, HashSet<Decal> mirroredDecals, List<IntRect> bounds, MirrorAxis mirror)
	{
		using TempHashSet<IntVector2> usedTiles = TempHashSet<IntVector2>.Alloc();
		foreach (Decal d in unmirroredDecals)
		{
			CheckAndMarkTileUsed(d, ship, usedTiles);
		}
		if ((mirror & MirrorAxis.Vertical) != 0)
		{
			IntRect mirroredBoundsX = MirrorBoundsX(unmirroredBounds, ship);
			if (AllowOverlappingMirrors() || !bounds.Any((IntRect b) => b.IntersectsWith(in mirroredBoundsX)))
			{
				MirrorDecalsX(unmirroredDecals, mirroredDecals, ship, usedTiles);
				bounds.Add(mirroredBoundsX);
			}
		}
		if ((mirror & MirrorAxis.Horizontal) != 0)
		{
			IntRect mirroredBoundsY = MirrorBoundsY(unmirroredBounds, ship);
			if (AllowOverlappingMirrors() || !bounds.Any((IntRect b) => b.IntersectsWith(in mirroredBoundsY)))
			{
				MirrorDecalsY(unmirroredDecals, mirroredDecals, ship, usedTiles);
				bounds.Add(mirroredBoundsY);
			}
		}
		if ((mirror & MirrorAxis.DiagonalNESW) != 0)
		{
			IntRect mirroredBoundsNESW = MirrorBoundsNESW(unmirroredBounds, ship);
			if (AllowOverlappingMirrors() || !bounds.Any((IntRect b) => b.IntersectsWith(in mirroredBoundsNESW)))
			{
				MirrorDecalsNESW(unmirroredDecals, mirroredDecals, ship, usedTiles);
				bounds.Add(mirroredBoundsNESW);
			}
		}
		if ((mirror & MirrorAxis.DiagonalNWSE) != 0)
		{
			IntRect mirroredBoundsNWSE = MirrorBoundsNWSE(unmirroredBounds, ship);
			if (AllowOverlappingMirrors() || !bounds.Any((IntRect b) => b.IntersectsWith(in mirroredBoundsNWSE)))
			{
				MirrorDecalsNWSE(unmirroredDecals, mirroredDecals, ship, usedTiles);
				bounds.Add(mirroredBoundsNWSE);
			}
		}
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's vertical centerline.
	/// </summary>
	private static IntRect MirrorBoundsX(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetPaintCenterlineX();
		return Ship.MirrorRectX(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's horizontal centerline.
	/// </summary>
	private static IntRect MirrorBoundsY(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetPaintCenterlineY();
		return Ship.MirrorRectY(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's diagonal NE/SW centerline.
	/// </summary>
	private static IntRect MirrorBoundsNESW(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetPaintCenterlineNESW();
		return Ship.MirrorRectNESW(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified bounds to the other side of the ship's diagonal NW/SE centerline.
	/// </summary>
	private static IntRect MirrorBoundsNWSE(IntRect unmirroredBounds, Ship ship)
	{
		Range<int> shipBounds = ship.Metadata.GetPaintCenterlineNWSE();
		return Ship.MirrorRectNWSE(unmirroredBounds, shipBounds);
	}

	/// <summary>
	/// Mirrors the specified decals to the other side of the ship's vertical centerline.
	/// </summary>
	private static void MirrorDecalsX(HashSet<Decal> unmirroredDecals, HashSet<Decal> mirroredDecals, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetPaintCenterlineX();
		using TempList<Decal> decalsToMirror = TempList<Decal>.Alloc();
		decalsToMirror.AddRange(unmirroredDecals);
		decalsToMirror.AddRange(mirroredDecals);
		foreach (Decal item in decalsToMirror)
		{
			Decal mirrored = item.MirrorX(ship.Rules, centerline);
			if (CheckAndMarkTileUsed(mirrored, ship, usedTiles))
			{
				mirroredDecals.Add(mirrored);
			}
		}
	}

	/// <summary>
	/// Mirrors the specified decals to the other side of the ship's horizontal centerline.
	/// </summary>
	private static void MirrorDecalsY(HashSet<Decal> unmirroredDecals, HashSet<Decal> mirroredDecals, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetPaintCenterlineY();
		using TempList<Decal> decalsToMirror = TempList<Decal>.Alloc();
		decalsToMirror.AddRange(unmirroredDecals);
		decalsToMirror.AddRange(mirroredDecals);
		foreach (Decal item in decalsToMirror)
		{
			Decal mirrored = item.MirrorY(ship.Rules, centerline);
			if (CheckAndMarkTileUsed(mirrored, ship, usedTiles))
			{
				mirroredDecals.Add(mirrored);
			}
		}
	}

	/// <summary>
	/// Mirrors the specified decals to the other side of the ship's diagonal NE/SW centerline.
	/// </summary>
	private static void MirrorDecalsNESW(HashSet<Decal> unmirroredDecals, HashSet<Decal> mirroredDecals, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetPaintCenterlineNESW();
		using TempList<Decal> decalsToMirror = TempList<Decal>.Alloc();
		decalsToMirror.AddRange(unmirroredDecals);
		decalsToMirror.AddRange(mirroredDecals);
		foreach (Decal item in decalsToMirror)
		{
			Decal mirrored = item.MirrorNESW(ship.Rules, centerline);
			if (CheckAndMarkTileUsed(mirrored, ship, usedTiles))
			{
				mirroredDecals.Add(mirrored);
			}
		}
	}

	/// <summary>
	/// Mirrors the specified decals to the other side of the ship's diagonal NW/SE centerline.
	/// </summary>
	private static void MirrorDecalsNWSE(HashSet<Decal> unmirroredDecals, HashSet<Decal> mirroredDecals, Ship ship, HashSet<IntVector2> usedTiles)
	{
		Range<int> centerline = ship.Metadata.GetPaintCenterlineNWSE();
		using TempList<Decal> decalsToMirror = TempList<Decal>.Alloc();
		decalsToMirror.AddRange(unmirroredDecals);
		decalsToMirror.AddRange(mirroredDecals);
		foreach (Decal item in decalsToMirror)
		{
			Decal mirrored = item.MirrorNWSE(ship.Rules, centerline);
			if (CheckAndMarkTileUsed(mirrored, ship, usedTiles))
			{
				mirroredDecals.Add(mirrored);
			}
		}
	}

	/// <summary>
	/// Checks to make sure the specified decal's tiles aren't being used, and if they are not, marks them as being used.
	/// </summary>
	/// <returns>Whether all of the decal's tiles are not already being used.</returns>
	private static bool CheckAndMarkTileUsed(Decal decal, Ship ship, HashSet<IntVector2> tiles)
	{
		IntRect rect = decal.GetRect(ship.Rules);
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				if (tiles.Contains(new IntVector2(x, y)))
				{
					return false;
				}
			}
		}
		for (int i = rect.Top; i < rect.Bottom; i++)
		{
			for (int j = rect.Left; j < rect.Right; j++)
			{
				tiles.Add(new IntVector2(j, i));
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether this state can edit the specified ship.
	/// </summary>
	protected virtual bool CanEdit(Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns whether overwrite mode should be forced to on even if disabled in the settings.
	/// </summary>
	protected virtual bool ForceAllowOverwrite()
	{
		return false;
	}

	/// <summary>
	/// Returns whether the player should be prevented from overwriting decals that were added previously on the same click.
	/// </summary>
	protected virtual bool PreventSameClickOverwrite()
	{
		return true;
	}

	/// <summary>
	/// Returns whether mirrored decals are allowed to overlap each other.
	/// </summary>
	protected virtual bool AllowOverlappingMirrors()
	{
		return false;
	}

	/// <summary>
	/// Returns whether the decals should be added on mouse release instead of mouse press.
	/// </summary>
	protected virtual bool ExecuteOnRelease()
	{
		return false;
	}

	/// <summary>
	/// Returns whether decals should be added only on initial mouse press and not as the mouse is held.
	/// </summary>
	protected virtual bool ExecuteOnPressOnly()
	{
		return false;
	}

	/// <summary>
	/// Gets an object containing the shared context buttons available to all subclass instances.
	/// </summary>
	protected SharedContextButtons GetSharedContextButtons()
	{
		return s_sharedButtons.GetValue(Game, (GameRoot g) => new SharedContextButtons(g));
	}

	/// <summary>
	/// Returns the current decal color.
	/// </summary>
	protected Color GetDecalColor()
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return Color.White;
		}
		return _getDecalColor(ship);
	}
}

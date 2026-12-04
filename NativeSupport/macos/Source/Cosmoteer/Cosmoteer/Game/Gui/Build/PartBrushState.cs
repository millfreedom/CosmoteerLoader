using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Toggles;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The state active when a specific part is selected to be "painted" onto the ship.
/// </summary>
internal class PartBrushState : BaseAddPartsState, TileBrush.IBrushable
{
	private class ToggleButtonModeToggle : IToggle
	{
		public BasePartBuildToggleButton Button { get; }

		public PartUIToggleRules ToggleRules { get; }

		public bool IsOn
		{
			get;
			private set
			{
				if (value != field)
				{
					field = value;
					IsOnChanged?.Invoke(this, EventArgs.Empty);
				}
			}
		}

		public event EventHandler<EventArgs>? IsOnChanged;

		public ToggleButtonModeToggle(BasePartBuildToggleButton button, PartUIToggleRules toggleRules)
		{
			Button = button;
			ToggleRules = toggleRules;
			Button.ModeChanged += OnButtonModeChanged;
		}

		private void OnButtonModeChanged(object? sender, EventArgs e)
		{
			IsOn = ToggleRules.ToggledOnChoices?.Contains(Button.Mode) ?? (Button.Mode != 0);
		}
	}

	private Vector2 _mouseLocOffset;

	private IntVector2? _grabbedPartLoc;

	private int _partRot;

	private bool _partFlipX;

	private IntVector2 _startPartLoc;

	private IntVector2? _appendStartPartLoc;

	private IntVector2? _prevPartLoc;

	private IntVector2? _prevStartPartLoc;

	private TileBrush? _prevBrush;

	private bool _prevRestrictShapeMode;

	private string? _cursorText;

	private List<BasePartBuildToggleButton>? _toggleButtons;

	private List<PartBuildColorPickerButton>? _colorButtons;

	private bool _firstFlipForSound = true;

	/// <summary>
	/// Gets the type of part painted by this PartBrushState.
	/// </summary>
	public PartRules Part { get; }

	public PartMetadata? Metadata { get; private set; }

	/// <summary>
	/// Gets the text to display in the heads-up-info area.
	/// </summary>
	public override string? HudInfo
	{
		get
		{
			Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
			if (ship == null || !CanEdit(ship))
			{
				return null;
			}
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				foreach (ID<PartCategory> category in Part.TypeCategories)
				{
					int max = Part.ShipRules.GetCategoryMax(category);
					if (max < int.MaxValue)
					{
						if (sb.Length != 0)
						{
							sb.AppendLine();
						}
						int cur = ship.BlueprintParts.GetPartsInCategory(category).Count;
						if (cur < max)
						{
							StringBuilder stringBuilder = sb;
							StringBuilder stringBuilder2 = stringBuilder;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(10, 3, stringBuilder);
							handler.AppendFormatted(Part.ShipRules.GetCategoryPluralNoun(category));
							handler.AppendLiteral(": <b>");
							handler.AppendFormatted(cur);
							handler.AppendLiteral("/");
							handler.AppendFormatted(max);
							handler.AppendLiteral("</b>");
							stringBuilder2.Append(ref handler);
						}
						else
						{
							StringBuilder stringBuilder = sb;
							StringBuilder stringBuilder3 = stringBuilder;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(21, 3, stringBuilder);
							handler.AppendLiteral("<bad>");
							handler.AppendFormatted(Part.ShipRules.GetCategoryPluralNoun(category));
							handler.AppendLiteral(": <b>");
							handler.AppendFormatted(cur);
							handler.AppendLiteral("/");
							handler.AppendFormatted(max);
							handler.AppendLiteral("</b></bad>");
							stringBuilder3.Append(ref handler);
						}
					}
				}
				return sb.ToString();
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
				return Part.IsBrushCompatible;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new PartBrushState for a particular part type.
	/// </summary>
	public PartBrushState(GameRoot game, GameGui gameGui, IBuildModeProvider buildModeProvider, PartRules part, int rotation = 0, bool flipX = false, Vector2 mouseLocOffset = default(Vector2), bool allowBrushes = true, IntVector2? grabbedPartLoc = null)
		: base(game, buildModeProvider)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Part = part;
		_partRot = rotation;
		_partFlipX = flipX;
		_mouseLocOffset = mouseLocOffset;
		IsBrushCompatible = allowBrushes;
		_grabbedPartLoc = grabbedPartLoc;
	}

	/// <summary>
	/// Adds any context buttons to be shown when this state is selected to the specified list.
	/// </summary>
	public override void GetContextButtons(List<Widget> btns)
	{
		base.GetContextButtons(btns);
		btns.AddRange(_toggleButtons ?? (_toggleButtons = CreateToggleButtons()));
		for (int i = 0; i < _toggleButtons.Count; i++)
		{
			SetAvailableChoices(_toggleButtons[i]);
		}
		btns.AddRange(_colorButtons ?? (_colorButtons = CreateColorButtons()));
		SharedContextButtons shared = GetSharedContextButtons();
		if (Part.IsRotateable)
		{
			btns.Add(shared.RotateLeftBtn);
			shared.RotateLeftBtn.InputStateController.AllowHotkeyPressed = !Game.Gui.Reacted;
			btns.Add(shared.RotateRightBtn);
			shared.RotateRightBtn.InputStateController.AllowHotkeyPressed = !Game.Gui.Reacted;
		}
		if (Part.IsFlippable || (Part.IsRotateable && Part.FlipHRotate[_partRot] != _partRot))
		{
			btns.Add(shared.FlipXBtn);
			shared.FlipXBtn.InputStateController.AllowHotkeyPressed = !Game.Gui.Reacted;
		}
		if (Part.IsFlippable || (Part.IsRotateable && Part.FlipVRotate[_partRot] != _partRot))
		{
			btns.Add(shared.FlipYBtn);
			shared.FlipYBtn.InputStateController.AllowHotkeyPressed = !Game.Gui.Reacted;
		}
	}

	/// <summary>
	/// Sets the metadata for the part(s) to be placed.
	/// </summary>
	public void SetPartMetadata(PartMetadata metadata)
	{
		if (metadata == null)
		{
			throw new ArgumentNullException("metadata");
		}
		Metadata = metadata;
		if (_toggleButtons == null)
		{
			_toggleButtons = CreateToggleButtons();
		}
		foreach (BasePartBuildToggleButton toggleBtn in _toggleButtons)
		{
			if (!metadata.UIToggles.TryGetValue(toggleBtn.Rules.ToggleID, out var mode))
			{
				mode = Part.UIToggleComponentsByID[toggleBtn.Rules.ToggleID].Default;
			}
			toggleBtn.Mode = mode;
		}
		if (_colorButtons == null)
		{
			_colorButtons = CreateColorButtons();
		}
		foreach (PartBuildColorPickerButton colorBtn in _colorButtons)
		{
			if (!metadata.UIColors.TryGetValue(colorBtn.Rules.ColorID, out var color))
			{
				color = Part.UIColorComponentsByID[colorBtn.Rules.ColorID].Default;
			}
			colorBtn.Color = color;
		}
	}

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	protected override void OnSelected2()
	{
		Metadata = null;
		SharedContextButtons shared = GetSharedContextButtons();
		if (Part.IsRotateable)
		{
			shared.RotateLeftBtn.Clicked += OnRotateLeftClicked;
			shared.RotateRightBtn.Clicked += OnRotateRightClicked;
		}
		if (Part.IsFlippable || Part.IsRotateable)
		{
			shared.FlipXBtn.Clicked += OnFlipXClicked;
		}
		if (Part.IsFlippable || Part.IsRotateable)
		{
			shared.FlipYBtn.Clicked += OnFlipYClicked;
		}
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	protected override void OnDeselected2()
	{
		SharedContextButtons shared = GetSharedContextButtons();
		if (Part.IsRotateable)
		{
			shared.RotateLeftBtn.Clicked -= OnRotateLeftClicked;
			shared.RotateLeftBtn.InputStateController.AllowHotkeyPressed = true;
			shared.RotateRightBtn.Clicked -= OnRotateRightClicked;
			shared.RotateRightBtn.InputStateController.AllowHotkeyPressed = true;
		}
		if (Part.IsFlippable || Part.IsRotateable)
		{
			shared.FlipXBtn.Clicked -= OnFlipXClicked;
			shared.FlipXBtn.InputStateController.AllowHotkeyPressed = true;
		}
		if (Part.IsFlippable || Part.IsRotateable)
		{
			shared.FlipYBtn.Clicked -= OnFlipYClicked;
			shared.FlipYBtn.InputStateController.AllowHotkeyPressed = true;
		}
	}

	/// <summary>
	/// Creates the part toggle buttons.
	/// </summary>
	private List<BasePartBuildToggleButton> CreateToggleButtons()
	{
		using TempList<(BasePartBuildToggleButton, PartUIToggleRules)> list = TempList<(BasePartBuildToggleButton, PartUIToggleRules)>.Alloc();
		foreach (PartUIToggleRules toggle in Part.Components.OfType<PartUIToggleRules>())
		{
			PartToggleGuiRules rules = Game.Rules.GameGui.ToggleGuisByID[toggle.ToggleID];
			if (rules.ShowInEditor)
			{
				BasePartBuildToggleButton btn = BasePartBuildToggleButton.Create(Game.Gui, rules);
				SetAvailableChoices(btn);
				list.Add((btn, toggle));
			}
		}
		foreach (var item in list)
		{
			BasePartBuildToggleButton button = item.Item1;
			PartUIToggleRules toggleRules = item.Item2;
			ID<PartComponentRules>? visibilityToggle = toggleRules.VisibilityToggle;
			if (visibilityToggle.HasValue)
			{
				ID<PartComponentRules> visibilityToggleID = visibilityToggle.GetValueOrDefault();
				if (list.TryFind(((BasePartBuildToggleButton Button, PartUIToggleRules Toggle) entry) => entry.Toggle.ID == visibilityToggleID, out var visibilityEntry))
				{
					button.ComponentToggles[button] = new ToggleButtonModeToggle(visibilityEntry.Item1, visibilityEntry.Item2);
				}
			}
		}
		return list.Select(((BasePartBuildToggleButton Button, PartUIToggleRules Toggle) i) => i.Button).ToList();
	}

	/// <summary>
	/// Sets the choices currently available for the specified toggle button.
	/// </summary>
	private void SetAvailableChoices(BasePartBuildToggleButton btn)
	{
		using TempHashSet<int> availableChoices = TempHashSet<int>.Alloc();
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (Part.UIToggleComponentsByID.TryGetValue(btn.Rules.ToggleID, out PartUIToggleRules toggleRules))
		{
			if (toggleRules.AvailableChoices != null)
			{
				for (int i = 0; i < toggleRules.AvailableChoices.Count; i++)
				{
					int choice = toggleRules.AvailableChoices[i];
					if (!Game.Mode.IsToggleChoiceLocked(Part, toggleRules.ToggleID, choice, ship))
					{
						availableChoices.Add(choice);
					}
				}
			}
			else
			{
				for (int j = 0; j < btn.Rules.Choices.Length; j++)
				{
					int choice2 = btn.Rules.Choices[j].ModeNum;
					if (!Game.Mode.IsToggleChoiceLocked(Part, toggleRules.ToggleID, choice2, ship))
					{
						availableChoices.Add(choice2);
					}
				}
			}
		}
		btn.SetAvailableChoices(availableChoices);
		btn.Mode = Game.Mode.GetValidToggleChoice(Part, btn.Rules.ToggleID, btn.Mode, ship);
		btn.SelfInputActive = availableChoices.Count > 1;
	}

	/// <summary>
	/// Creates the part color picker buttons.
	/// </summary>
	private List<PartBuildColorPickerButton> CreateColorButtons()
	{
		List<PartBuildColorPickerButton> list = new List<PartBuildColorPickerButton>();
		foreach (PartUIColorRules uiColor in Part.Components.OfType<PartUIColorRules>())
		{
			PartColorGuiRules rules = Game.Rules.GameGui.ColorGuisByID[uiColor.ColorID];
			if (rules.ShowInEditor)
			{
				list.Add(new PartBuildColorPickerButton(Game.Gui, rules));
			}
		}
		return list;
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
		TileBrush brush = _buildModeProvider.Brush;
		bool useBrush = IsBrushCompatible;
		int partRot = (Part.IsRotateable ? _partRot : 0);
		bool partFlipX = Part.IsFlippable && _partFlipX;
		IntVector2 partSelectionSize = Part.GetSize(partRot);
		Vector2 partLocOffset = Part.GetRect(IntVector2.Zero, partRot).Location - Part.GetRect(IntVector2.Zero, partRot).Location;
		if (useBrush)
		{
			partLocOffset += brush.CursorOffset;
		}
		IntVector2 partLoc = BaseSelectionState.GetPartLoc(shipMouseLoc + _mouseLocOffset + partLocOffset, partSelectionSize);
		if (Inputs.Game.UseTool.WasPressed || (!Inputs.Game.UseTool && !Inputs.Game.UseTool.WasReleased))
		{
			_startPartLoc = partLoc;
		}
		IntVector2 startPartLoc = ((!_appendStartPartLoc.HasValue || !Inputs.Design.AppendShapeMode) ? _startPartLoc : _appendStartPartLoc.Value);
		if (Inputs.Game.UseTool.WasReleased)
		{
			_appendStartPartLoc = partLoc;
		}
		bool ret;
		if (!force)
		{
			IntVector2 v = partLoc;
			IntVector2? prevPartLoc = _prevPartLoc;
			if (prevPartLoc.HasValue && !(v != prevPartLoc.GetValueOrDefault()))
			{
				v = startPartLoc;
				prevPartLoc = _prevStartPartLoc;
				if (prevPartLoc.HasValue && !(v != prevPartLoc.GetValueOrDefault()) && brush == _prevBrush && (bool)Inputs.Design.RestrictShapeMode == _prevRestrictShapeMode)
				{
					ret = false;
					goto IL_0410;
				}
			}
		}
		parts.Clear();
		doors.Clear();
		if (_toggleButtons == null)
		{
			_toggleButtons = CreateToggleButtons();
		}
		if (_toggleButtons.Count > 0)
		{
			PartMetadata partMetadata;
			if (Metadata == null)
			{
				partMetadata = (Metadata = new PartMetadata());
			}
			partMetadata = Metadata;
			if (partMetadata.UIToggles == null)
			{
				partMetadata.UIToggles = new Dictionary<ID<PartToggleGuiRules>, int>();
			}
			foreach (BasePartBuildToggleButton toggle in _toggleButtons)
			{
				Metadata.UIToggles[toggle.Rules.ToggleID] = toggle.Mode;
			}
		}
		if (_colorButtons == null)
		{
			_colorButtons = CreateColorButtons();
		}
		if (_colorButtons.Count > 0)
		{
			PartMetadata partMetadata;
			if (Metadata == null)
			{
				partMetadata = (Metadata = new PartMetadata());
			}
			partMetadata = Metadata;
			if (partMetadata.UIColors == null)
			{
				partMetadata.UIColors = new Dictionary<ID<PartColorGuiRules>, Color>();
			}
			foreach (PartBuildColorPickerButton uiColor in _colorButtons)
			{
				Metadata.UIColors[uiColor.Rules.ColorID] = uiColor.Color;
			}
		}
		if (useBrush)
		{
			using TempList<IntVector2> tiles = TempList<IntVector2>.Alloc();
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				brush.GetTiles(startPartLoc, partLoc, tiles, ship, this, sb);
				for (int i = 0; i < tiles.Count; i++)
				{
					parts.Add((new PartInfo(Part, tiles[i], partRot, partFlipX), Metadata));
				}
				_cursorText = sb.ToString();
			}
		}
		else
		{
			parts.Add((new PartInfo(Part, partLoc, partRot, partFlipX), Metadata));
			_cursorText = null;
		}
		_prevPartLoc = partLoc;
		_prevStartPartLoc = startPartLoc;
		_prevBrush = brush;
		_prevRestrictShapeMode = Inputs.Design.RestrictShapeMode;
		ret = true;
		goto IL_0410;
		IL_0410:
		cursorText = _cursorText;
		return ret;
	}

	/// <summary>
	/// Returns whether this state can edit the specified ship.
	/// </summary>
	protected override bool CanEdit(Ship ship)
	{
		return ship.Rules == Part.ShipRules;
	}

	/// <summary>
	/// Called when the rotate left button is clicked.
	/// </summary>
	private void OnRotateLeftClicked(object? sender, EventArgs e)
	{
		if (_partRot > 0)
		{
			_partRot--;
		}
		else
		{
			_partRot = 3;
		}
		_prevPartLoc = null;
		_mouseLocOffset = -_mouseLocOffset.Perp();
		App.Audio.Play(Rules.RotateLeftSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the rotate right button is clicked.
	/// </summary>
	private void OnRotateRightClicked(object? sender, EventArgs e)
	{
		if (_partRot < 3)
		{
			_partRot++;
		}
		else
		{
			_partRot = 0;
		}
		_prevPartLoc = null;
		_mouseLocOffset = _mouseLocOffset.Perp();
		App.Audio.Play(Rules.RotateRightSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the flip horizontally button is clicked.
	/// </summary>
	private void OnFlipXClicked(object? sender, EventArgs e)
	{
		if (Part.IsFlippable)
		{
			_partFlipX = !_partFlipX;
			switch (_partRot)
			{
			case 1:
				_partRot = 3;
				break;
			case 3:
				_partRot = 1;
				break;
			}
		}
		else
		{
			_partRot = Part.FlipHRotate[_partRot];
		}
		_prevPartLoc = null;
		App.Audio.Play(_firstFlipForSound ? Rules.ItemFlipFirstSound : Rules.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Called when the flip vertically button is clicked.
	/// </summary>
	private void OnFlipYClicked(object? sender, EventArgs e)
	{
		if (Part.IsFlippable)
		{
			_partFlipX = !_partFlipX;
			switch (_partRot)
			{
			case 0:
				_partRot = 2;
				break;
			case 2:
				_partRot = 0;
				break;
			}
		}
		else
		{
			_partRot = Part.FlipVRotate[_partRot];
		}
		_prevPartLoc = null;
		App.Audio.Play(_firstFlipForSound ? Rules.ItemFlipFirstSound : Rules.ItemFlipSecondSound, AudioGroups.Interface);
		_firstFlipForSound = !_firstFlipForSound;
	}

	/// <summary>
	/// Returns whether overwrite mode should be forced to on even if disabled in the settings.
	/// </summary>
	protected override bool ForceAllowOverwrite()
	{
		if (IsBrushCompatible)
		{
			return _buildModeProvider.Brush.AlwaysAllowOverwrite;
		}
		return false;
	}

	/// <summary>
	/// Returns whether algorithms that are expensive to run on large numbers of parts should be suppressed.
	/// </summary>
	protected override bool SuppressExpensiveAlgorithms()
	{
		if (IsBrushCompatible)
		{
			return _buildModeProvider.Brush.SuppressExpensiveAlgorithms;
		}
		return false;
	}

	/// <summary>
	/// Returns whether crew paths should be shown for the parts.
	/// </summary>
	protected override bool ShowCrewPaths()
	{
		if (IsBrushCompatible)
		{
			return _buildModeProvider.Brush.ShowCrewPaths;
		}
		return true;
	}

	/// <summary>
	/// Returns whether buffs should be shown for the parts.
	/// </summary>
	protected override bool ShowBuffs()
	{
		if (IsBrushCompatible)
		{
			return _buildModeProvider.Brush.ShowBuffs;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the player should be prevented from overwriting parts that were added previously on the same click.
	/// </summary>
	protected override bool PreventSameClickOverwrite()
	{
		return !IsBrushCompatible;
	}

	/// <summary>
	/// Returns whether mirrored parts are allowed to overlap each other.
	/// </summary>
	protected override bool AllowOverlappingMirrors()
	{
		return IsBrushCompatible;
	}

	/// <summary>
	/// Returns whether parts should be added only on initial mouse press and not as the mouse is held.
	/// </summary>
	protected override bool ExecuteOnPressOnly()
	{
		if (IsBrushCompatible)
		{
			return _buildModeProvider.Brush.ExecuteOnPressOnly;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the parts should be added on mouse release instead of mouse press.
	/// </summary>
	protected override bool ExecuteOnRelease()
	{
		if (_grabbedPartLoc.HasValue)
		{
			Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				Vector2 shipMouseLoc = ship.TransformPointFromWorld(Sim.WorldMouseLoc);
				if (BaseSelectionState.GetPartLoc(shipMouseLoc, IntVector2.One) != _grabbedPartLoc.Value)
				{
					_grabbedPartLoc = new IntVector2(int.MinValue, int.MinValue);
					_isPressed = true;
					return true;
				}
				return false;
			}
		}
		if (IsBrushCompatible)
		{
			return _buildModeProvider.Brush.UseDragMode;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified tile is prohibited.
	/// </summary>
	/// <param name="inBounds">True if the tile is within the ship bounds, otherwise false.</param>
	bool TileBrush.IBrushable.IsProhibitedTile(Ship ship, IntVector2 tile, out bool inBounds)
	{
		inBounds = ship.Rules.MaxBorders.Contains(in tile);
		if (!inBounds)
		{
			return true;
		}
		foreach (ID<ProhibitCategory> cat in Part.ProhibitedBy)
		{
			if (ship.BlueprintParts.IsProhibitedAt(cat, tile))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns an object that can be used to represent the "type" of the specified tile.
	/// </summary>
	object? TileBrush.IBrushable.GetTileType(Ship ship, IntVector2 tile)
	{
		return ship.BlueprintParts[tile]?.Rules;
	}
}

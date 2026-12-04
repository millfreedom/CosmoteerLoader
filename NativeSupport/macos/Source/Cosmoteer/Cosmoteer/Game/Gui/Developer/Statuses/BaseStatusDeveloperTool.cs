using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Game.Gui.Developer.Statuses;

internal abstract class BaseStatusDeveloperTool : BaseSelectionState, IStatusDeveloperTool
{
	protected LayoutBox ToolSettings;

	protected StatusOverlayRenderer OverlayRenderer;

	private readonly HashSet<IntVector2> _currentOperationAffectedCells = new HashSet<IntVector2>();

	private readonly HashSet<Part> _currentOperationAffectedParts = new HashSet<Part>();

	private bool _wasApplyingOnLastInput;

	public StatusDeveloperToolbox Toolbox { get; }

	public ISelectionState ToolState => this;

	Widget IStatusDeveloperTool.ToolSettings => ToolSettings;

	protected StatusType? SelectedStatusType { get; private set; }

	protected BaseStatusDeveloperTool(GameRoot game, StatusDeveloperToolbox toolbox)
		: base(game)
	{
		Toolbox = toolbox;
		OverlayRenderer = new StatusOverlayRenderer(game);
		ToolSettings = new LayoutBox();
		ToolSettings.AnchorRect = AnchorPresets.TopStretch;
		ToolSettings.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		ToolSettings.NineSlice.Flags = NineSliceFlags.None;
		ToolSettings.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		ToolSettings.SelfActivated += (object? sender, EventArgs args) =>
		{
			Toolbox.StatusList.SelfActive = true;
			Toolbox.StatusList.SelectionManager.MaxSelected = 1;
			Toolbox.StatusList.SelectionManager.WidgetSelected += _OnStatusListSelectionChanged;
			Toolbox.StatusList.SelectionManager.WidgetDeselected += _OnStatusListSelectionChanged;
		};
		ToolSettings.SelfDeactivated += (object? sender, EventArgs args) =>
		{
			Toolbox.StatusList.SelectionManager.WidgetSelected -= _OnStatusListSelectionChanged;
			Toolbox.StatusList.SelectionManager.WidgetDeselected -= _OnStatusListSelectionChanged;
		};
		SelectedStatusType = Toolbox.StatusList.SelectedWidget?.StatusType;
		void _OnStatusListSelectionChanged(object? sender, WidgetEventArgs e)
		{
			SelectedStatusType = Toolbox.StatusList.SelectedWidget?.StatusType;
			OverlayRenderer.StatusType = SelectedStatusType;
		}
	}

	public override void Input()
	{
		if (SelectedStatusType != null)
		{
			if ((bool)Inputs.Game.UseTool)
			{
				_wasApplyingOnLastInput = true;
				OnUseTool(SelectedStatusType);
			}
			else if (_wasApplyingOnLastInput)
			{
				_wasApplyingOnLastInput = false;
				_currentOperationAffectedCells.Clear();
				_currentOperationAffectedParts.Clear();
			}
		}
	}

	public override void OnSelected()
	{
		OverlayRenderer.IsActive = ShouldActivateOverlay();
	}

	public override void OnDeselected()
	{
		OverlayRenderer.IsActive = false;
	}

	protected virtual void OnUseTool(StatusType statusType)
	{
		Ship ship = Sim.PlayerInput.GetShipUnderCursor();
		if (ship == null)
		{
			return;
		}
		switch (statusType.Layer)
		{
		case StatusLayer.Tile:
		{
			if (IsOnValidCell(ship, out var cell))
			{
				ApplyToolToCell(ship, statusType, cell);
			}
			break;
		}
		case StatusLayer.Part:
		{
			if (IsOnValidPart(ship, out Part part))
			{
				ApplyToolToPart(ship, statusType, part);
			}
			break;
		}
		default:
			throw new InvalidEnumArgumentException("Layer");
		}
	}

	protected abstract void ApplyToolToCell(Ship ship, StatusType statusType, IntVector2 cell);

	protected abstract void ApplyToolToPart(Ship ship, StatusType statusType, Part part);

	protected virtual bool ShouldActivateOverlay()
	{
		return true;
	}

	private bool IsOnValidCell(Ship ship, out IntVector2 cell)
	{
		cell = GetCell(ship);
		return _currentOperationAffectedCells.Add(cell);
	}

	private bool IsOnValidPart(Ship ship, [NotNullWhen(true)] out Part? part)
	{
		part = GetPart(ship);
		if (part != null)
		{
			return _currentOperationAffectedParts.Add(part);
		}
		return false;
	}

	private IntVector2 GetCell(Ship ship)
	{
		Vector2 shipMouseLoc = ship.DetTransformPointFromWorld(Sim.WorldMouseLoc);
		return Ship.GetCellFromShipLoc(shipMouseLoc);
	}

	private Part? GetPart(Ship ship)
	{
		return Sim.PlayerInput.GetPartUnderCursor(ship);
	}

	protected void AddSetting(Widget widget, string label)
	{
		ToolSettings.AddChild(UITools.WrapInLabeledBox(widget, new SimpleTextProvider(label, null)));
	}
}

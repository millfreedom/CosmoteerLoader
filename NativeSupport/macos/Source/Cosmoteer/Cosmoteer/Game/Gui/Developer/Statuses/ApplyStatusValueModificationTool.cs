using System;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Game.Gui.Developer.Statuses;

internal class ApplyStatusValueModificationTool : BaseStatusDeveloperTool
{
	private readonly ToggleButton _singleStatusOnly;

	private readonly FloatEditField _targetValueField;

	private readonly FloatEditField _valueDeltaField;

	private readonly FloatEditField _valueDeltaPoolField;

	private readonly ToggleButton _overlayToggle;

	private StatusPickingMode _pickingMode;

	public ApplyStatusValueModificationTool(GameRoot game, StatusDeveloperToolbox toolbox)
		: base(game, toolbox)
	{
		DropList pickingModeList = new DropList();
		DataBinder<SelectableButton, StatusPickingMode> pickingModeBinding = pickingModeList.ListBox.Children.BindToData(Enum.GetValues<StatusPickingMode>(), _CreateBoundWidget);
		pickingModeList.SelectedWidget = pickingModeBinding.GetWidgetForData(StatusPickingMode.First);
		pickingModeList.ListBox.SelectionManager.WidgetSelected += delegate
		{
			_pickingMode = pickingModeBinding.GetDataForWidget(pickingModeList.SelectedWidget);
		};
		AddSetting(pickingModeList, "Status Picking Mode");
		_singleStatusOnly = new ToggleButton(ToggleButton.Style.Check);
		AddSetting(_singleStatusOnly, "Single Status Only");
		_targetValueField = new FloatEditField();
		_targetValueField.Value = 0f;
		_targetValueField.BlockOtherInputWhileFocused = true;
		AddSetting(_targetValueField, "Target Value");
		_valueDeltaField = new FloatEditField();
		_valueDeltaField.Value = 1f;
		_valueDeltaField.BlockOtherInputWhileFocused = true;
		AddSetting(_valueDeltaField, "Value Delta");
		_valueDeltaPoolField = new FloatEditField();
		_valueDeltaPoolField.Value = 0f;
		_valueDeltaPoolField.BlockOtherInputWhileFocused = true;
		AddSetting(_valueDeltaPoolField, "Value Delta Pool");
		_overlayToggle = new ToggleButton(WidgetRules.Instance.ToggleCheckButton);
		_overlayToggle.IsSelected = true;
		_overlayToggle.Selected += ActivateOverlay;
		_overlayToggle.Deselected += DeactivateOverlay;
		AddSetting(_overlayToggle, "Render Overlay");
		void ActivateOverlay(object? sender, EventArgs e)
		{
			OverlayRenderer.IsActive = true;
		}
		void DeactivateOverlay(object? sender, EventArgs e)
		{
			OverlayRenderer.IsActive = false;
		}
		static SelectableButton _CreateBoundWidget(StatusPickingMode mode)
		{
			ListItem listItem = new ListItem();
			ListItem listItem2 = listItem;
			listItem2.TextProvider = mode switch
			{
				StatusPickingMode.First => (ITextProvider?)new SimpleTextProvider("First", null), 
				StatusPickingMode.Last => new SimpleTextProvider("Last", null), 
				StatusPickingMode.MinValue => new SimpleTextProvider("Min Value", null), 
				StatusPickingMode.MaxValue => new SimpleTextProvider("Max Value", null), 
				StatusPickingMode.Random => new SimpleTextProvider("Random", null), 
				_ => throw new ArgumentOutOfRangeException("mode", mode, null), 
			};
			return listItem;
		}
	}

	protected override bool ShouldActivateOverlay()
	{
		return _overlayToggle.IsSelected;
	}

	protected override void ApplyToolToCell(Ship ship, StatusType statusType, IntVector2 cell)
	{
		if (ship.Statuses.TryGetTileHandler(statusType, out TileStatusHandler handler))
		{
			handler.ApplyValueModification(cell, GetData());
		}
	}

	protected override void ApplyToolToPart(Ship ship, StatusType statusType, Part part)
	{
		if (ship.Statuses.TryGetPartHandler(statusType, out PartStatusHandler handler))
		{
			handler.ApplyValueModification(part, GetData());
		}
	}

	private StatusValueModificationInput GetData()
	{
		StatusValueModificationInput result = new StatusValueModificationInput(_targetValueField.Value, _valueDeltaField.Value, _valueDeltaPoolField.Value, _pickingMode);
		result.SingleStatusOnly = _singleStatusOnly.IsSelected;
		return result;
	}
}

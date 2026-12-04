using System;
using Cosmoteer.Gui;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Statuses;
using Halfling.Geometry;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui.Developer.Statuses;

internal class ApplyStatusTool : BaseStatusDeveloperTool
{
	private readonly FloatEditField _durationField;

	private readonly FloatEditField _valueField;

	private readonly ToggleButton _valueAsPercentageToggle;

	private readonly ToggleButton _overlayToggle;

	public ApplyStatusTool(GameRoot game, StatusDeveloperToolbox toolbox)
		: base(game, toolbox)
	{
		_durationField = new FloatEditField();
		_durationField.Value = -1f;
		_durationField.BlockOtherInputWhileFocused = true;
		AddSetting(_durationField, "Duration");
		_valueField = new FloatEditField();
		_valueField.Value = 1f;
		_valueField.BlockOtherInputWhileFocused = true;
		AddSetting(_valueField, "Value");
		_valueAsPercentageToggle = new ToggleButton(WidgetRules.Instance.ToggleCheckButton);
		AddSetting(_valueAsPercentageToggle, "Value As %");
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
	}

	protected override bool ShouldActivateOverlay()
	{
		return _overlayToggle.IsSelected;
	}

	protected override void ApplyToolToCell(Ship ship, StatusType statusType, IntVector2 cell)
	{
		ship.Statuses.ApplyStatus(statusType, cell, _durationField.Value, GetValue(statusType), null, null, null);
	}

	protected override void ApplyToolToPart(Ship ship, StatusType statusType, Part part)
	{
		ship.Statuses.ApplyStatus(statusType, part, _durationField.Value, GetValue(statusType), null, null, null);
	}

	private float GetValue(StatusType statusType)
	{
		if (!_valueAsPercentageToggle.IsSelected)
		{
			return _valueField.Value;
		}
		return statusType.ConvertValueToRaw(_valueField.Value / 100f, StatusValueType.Interpolated);
	}
}

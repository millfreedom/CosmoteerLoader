using System;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui.Resources;

/// <summary>
/// A button that allows the player to toggle on and off the automatic delivery of resources to a ResourceConsumer.
/// </summary>
internal class ConsumptionToggleButton : ToggledImageButton
{
	private static Time _lastMouseOverTime;

	private readonly ResourceConsumer _consumer;

	/// <summary>
	/// Gets whether the mouse cursor is currently over any consumption toggle buttons.
	/// </summary>
	public static bool IsMouseOverAny => App.Clock.Time <= _lastMouseOverTime;

	/// <summary>
	/// Creates a new ConsumptionToggleButton for the specified ResourceConsumer.
	/// </summary>
	public ConsumptionToggleButton(ResourceConsumer consumer)
		: base(GameApp.Rules.Game.GameGui.Resources.ConsumptionToggleButton)
	{
		if (consumer == null)
		{
			throw new ArgumentNullException("consumer");
		}
		_consumer = consumer;
		SelectionController.EnableDeselect = true;
		InputBlockMode = InputBlockMode.Never;
		Clicked += OnClicked;
		Selected += OnSelectionChanged;
		Deselected += OnSelectionChanged;
		MouseEntered += OnMouseOver;
		MouseStayed += OnMouseOver;
		OnSelectionChanged(null, null);
	}

	/// <summary>
	/// Updates the state of this ConsumptionToggleButton.
	/// </summary>
	public void Update(Color colorScale, Rect uiGridRect)
	{
		RenderSettings.ColorScale = colorScale;
		SimRoot sim = _consumer.Sim;
		Ship ship = _consumer.Ship;
		Vector2 offset = _consumer.Part.TransformOffsetFromRules(_consumer.Rules.ConsumptionToggleButtonOffset.Value);
		float x = offset.X;
		float num;
		if (x < 0f)
		{
			num = uiGridRect.Left;
		}
		else
		{
			num = ((!(x > 0f)) ? (uiGridRect.X + uiGridRect.Width / 2f) : uiGridRect.Right);
		}
		float originX = num;
		float y = offset.Y;
		if (y < 0f)
		{
			num = uiGridRect.Top;
		}
		else
		{
			num = ((!(y > 0f)) ? (uiGridRect.Y + uiGridRect.Height / 2f) : uiGridRect.Bottom);
		}
		float originY = num;
		Vector2 shipLoc = new Vector2(originX, originY) + offset;
		Vector2 worldLoc = ship.TransformPointToWorld(shipLoc);
		Vector2 screenLoc = sim.Viewport.TransformScreenPointFromWorld(worldLoc);
		ScreenRect = Rect.CenteredOn(Root.TransformToUI(screenLoc), new Vector2(50f, 50f) * (1f / sim.Camera.WorldUniformScale));
		IsSelected = _consumer.IsConsumptionEnabled.Displayed;
	}

	/// <summary>
	/// Called when the player clicks to toggle consumption.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		if (_consumer.Ship == null || _consumer.Part == null)
		{
			return;
		}
		using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(_consumer.Ship);
		bool on = !_consumer.IsConsumptionEnabled.Displayed;
		rui.SetResourceConsumptionEnabled(_consumer, on);
		foreach (Part mirroredPart in _consumer.Ship.Parts.GetMirroredParts(_consumer.Part, MirrorClass.Build))
		{
			if (mirroredPart.TryGetComponent<ResourceConsumer>(_consumer.Rules.ID, out ResourceConsumer mirrored))
			{
				rui.SetResourceConsumptionEnabled(mirrored, on);
			}
		}
		_consumer.Ship.ResourcesHistory.RegisterUpdate(rui);
		_consumer.Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
		_consumer.Ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Called when the selection status of this button has been changed.
	/// </summary>
	private void OnSelectionChanged(object? sender, EventArgs? e)
	{
		ITextProvider name = _consumer.ResourceTypeRules.PluralNameKey ?? _consumer.ResourceTypeRules.NameKey;
		ToolTips.TextProvider = Strings.KeyStringFmt(IsSelected ? "ResourcesBox/ConsumptionOnTipFmt" : "ResourcesBox/ConsumptionOffTipFmt", name);
	}

	/// <summary>
	/// Called every frame while the mouse is over this button.
	/// </summary>
	private static void OnMouseOver(object? sender, EventArgs e)
	{
		_lastMouseOverTime = App.Clock.Time;
	}
}

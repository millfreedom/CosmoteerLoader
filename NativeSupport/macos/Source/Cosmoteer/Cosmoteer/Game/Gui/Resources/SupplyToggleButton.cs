using System;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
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
/// A button that allows the player to toggle on and off the automatic supply of resources from a storage.
/// </summary>
internal class SupplyToggleButton : ToggledImageButton
{
	private static Time _lastMouseOverTime;

	private readonly IToggledResourceSupplier _storage;

	/// <summary>
	/// Gets whether the mouse cursor is currently over any consumption toggle buttons.
	/// </summary>
	public static bool IsMouseOverAny => App.Clock.Time <= _lastMouseOverTime;

	/// <summary>
	/// Creates a new SupplyToggleButton for the specified storage.
	/// </summary>
	public SupplyToggleButton(IToggledResourceSupplier storage)
		: base(GameApp.Rules.Game.GameGui.Resources.SupplyToggleButton)
	{
		if (storage == null)
		{
			throw new ArgumentNullException("storage");
		}
		_storage = storage;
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
		SimRoot sim = _storage.Sim;
		Ship ship = _storage.Ship;
		Vector2 offset = _storage.Part.TransformOffsetFromRules(_storage.SupplyToggleButtonOffset.Value);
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
		IsSelected = _storage.IsAutomaticSupplyEnabled.Displayed;
	}

	/// <summary>
	/// Called when the player clicks to toggle supply.
	/// </summary>
	private void OnClicked(object? sender, EventArgs e)
	{
		if (_storage.Ship == null || _storage.Part == null)
		{
			return;
		}
		using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(_storage.Ship);
		bool on = !_storage.IsAutomaticSupplyEnabled.Displayed;
		rui.SetResourceSupplyEnabled(_storage, on);
		foreach (Part mirroredPart in _storage.Ship.Parts.GetMirroredParts(_storage.Part, MirrorClass.Build))
		{
			if (mirroredPart.TryGetComponent<IToggledResourceSupplier>(_storage.Rules.ID, out IToggledResourceSupplier mirrored))
			{
				rui.SetResourceSupplyEnabled(mirrored, on);
			}
		}
		_storage.Ship.ResourcesHistory.RegisterUpdate(rui);
		_storage.Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
		_storage.Ship.Metadata.HasUnsavedChanges = true;
	}

	/// <summary>
	/// Called when the selection status of this button has been changed.
	/// </summary>
	private void OnSelectionChanged(object? sender, EventArgs? e)
	{
		ITextProvider name = _storage.ResourceTypeRules.PluralNameKey ?? _storage.ResourceTypeRules.NameKey;
		ToolTips.TextProvider = Strings.KeyStringFmt(IsSelected ? "ResourcesBox/SupplyOnTipFmt" : "ResourcesBox/SupplyOffTipFmt", name);
	}

	/// <summary>
	/// Called every frame while the mouse is over this button.
	/// </summary>
	private static void OnMouseOver(object? sender, EventArgs e)
	{
		_lastMouseOverTime = App.Clock.Time;
	}
}

using Cosmoteer.Game.Gui;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the player to adjust the preferred range and firing arc of selected weapons.
/// </summary>
internal class AdjustWeaponCoverageState : BaseSelectionState
{
	private readonly WeaponCoverageEditor _coverageEditor;

	/// <summary>
	/// Gets whether the editor is currently dragging pointer input.
	/// </summary>
	public bool IsDragging => _coverageEditor.IsDragging;

	/// <summary>
	/// Gets whether this state permits normal player control.
	/// </summary>
	public override bool AllowPlayerControl => !IsDragging;

	/// <summary>
	/// Gets whether this state permits normal ship commands.
	/// </summary>
	public override bool AllowShipCommands => false;

	/// <summary>
	/// Hides tentative part selection overlays while the cursor is over a coverage handle, since clicking will grab the handle instead.
	/// </summary>
	public override bool DisableTentativePartSelectionOverlays => _coverageEditor.IsOverHandle;

	/// <summary>
	/// Gets the indicator interactions permitted by this state.
	/// </summary>
	public override IndicatorInteractionsMode AllowIndicatorInteractions => IndicatorInteractionsMode.Full;

	/// <summary>
	/// Creates a new AdjustWeaponCoverageState.
	/// </summary>
	public AdjustWeaponCoverageState(GameRoot game)
		: base(game)
	{
		_coverageEditor = new WeaponCoverageEditor(game);
	}

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	public override void OnDeselected()
	{
		_coverageEditor.Clear();
	}

	/// <summary>
	/// Draws the weapon coverage editor overlay and cursor readout.
	/// </summary>
	public override void DrawOverlay()
	{
		_coverageEditor.Draw();
		if (_coverageEditor.ReadoutText != null)
		{
			BaseSelectionState.DrawTextUnderCursor(_coverageEditor.ReadoutText);
		}
	}

	/// <summary>
	/// Updates the editor while world input is available.
	/// </summary>
	public override void Input()
	{
		UpdateEditor((Sim.PlayerInput.GetPartUnderCursor() != null) ? WeaponCoverageEditor.InteractionMode.PartObstructed : WeaponCoverageEditor.InteractionMode.Full);
	}

	/// <summary>
	/// Updates the editor while world input is disabled.
	/// </summary>
	public override void NoInput()
	{
		UpdateEditor(WeaponCoverageEditor.InteractionMode.Disabled);
	}

	/// <summary>
	/// Updates the shared editor for the current selection.
	/// </summary>
	private void UpdateEditor(WeaponCoverageEditor.InteractionMode interactionMode)
	{
		_coverageEditor.Update(Sim.PlayerInput.SelectedParts, interactionMode);
	}
}

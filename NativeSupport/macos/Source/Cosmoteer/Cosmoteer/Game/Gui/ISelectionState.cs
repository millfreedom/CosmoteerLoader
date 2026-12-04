namespace Cosmoteer.Game.Gui;

/// <summary>
/// The base interface for a U.I. mode that is selected by the player.
/// </summary>
internal interface ISelectionState
{
	/// <summary>
	/// Gets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	bool ClearOnEscape { get; }

	/// <summary>
	/// Gets whether this election state should be cleared when the right mouse button is pressed.
	/// </summary>
	bool ClearOnRightClick { get; }

	/// <summary>
	/// If true, clicking on the miniview shouldn't focus the main view on its tracked ship.
	/// </summary>
	bool DisableMiniviewClickToFocus { get; }

	/// <summary>
	/// Gets whether camera panning using keys should be disabled.
	/// </summary>
	bool DisablePanUsingKeys { get; }

	/// <summary>
	/// Gets whether camera panning using mouse should be disabled.
	/// </summary>
	bool DisablePanUsingMouse { get; }

	/// <summary>
	/// Gets whether camera rotating using keys should be disabled.
	/// </summary>
	bool DisableRotateUsingKeys { get; }

	/// <summary>
	/// Gets whether camera zoom should be disabled.
	/// </summary>
	bool DisableCameraZoom { get; }

	/// <summary>
	/// Gets whether left-clicking the minimap should be disabled.
	/// </summary>
	bool DisableMinimapClicking { get; }

	/// <summary>
	/// Gets whether pieces of ships that split off should be allowed to be selected.
	/// </summary>
	bool DisableSplitShipSelection { get; }

	/// <summary>
	/// Gets whether selection overlays for ships and parts should be disabled.
	/// </summary>
	bool DisableSelectionOverlays { get; }

	/// <summary>
	/// Gets whether overlays for tentatively selected parts (i.e. those under the cursor or selection rect) should be hidden.
	/// </summary>
	bool DisableTentativePartSelectionOverlays { get; }

	/// <summary>
	/// Gets whether this selection state permits normal player control.
	/// </summary>
	bool AllowPlayerControl { get; }

	/// <summary>
	/// Gets whether this selection state permits normal ship commands.
	/// </summary>
	bool AllowShipCommands { get; }

	/// <summary>
	/// Gets whether the player should be able to use hotkeys to select ships.
	/// </summary>
	bool AllowShipSelectionHotkeys { get; }

	/// <summary>
	/// Gets whether the player should be able to use hotkeys to select parts.
	/// </summary>
	bool AllowPartSelectionHotkeys { get; }

	/// <summary>
	/// Gets whether this state being active will still allow the player to be able to interact with the miniview in the standard ways.
	/// </summary>
	bool AllowStandardMiniviewInteraction { get; }

	/// <summary>
	/// Gets whether indicators should respond to user input.
	/// </summary>
	IndicatorInteractionsMode AllowIndicatorInteractions { get; }

	/// <summary>
	/// Gets whether the background grid should be hidden.
	/// </summary>
	bool HideBackgroundGrid { get; }

	/// <summary>
	/// Gets whether this selection state has been temporarily disabled and should be treated as if it is not active.
	/// </summary>
	bool IsTempDisabled { get; }

	/// <summary>
	/// Will be called when this selection state is selected.
	/// </summary>
	void OnSelected();

	/// <summary>
	/// Will be called when this selection state is deselected.
	/// </summary>
	void OnDeselected();

	/// <summary>
	/// Will be called when this selection state should be reset.
	/// </summary>
	/// <returns>
	/// True if there was anything to reset.
	/// </returns>
	bool TryReset();

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	void DrawUnderlay();

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	void DrawOverlay();

	/// <summary>
	/// Draws the state immediately after the gui is drawn.
	/// </summary>
	void DrawGuiOverlay();

	/// <summary>
	/// Draws the state immediately after the miniview scene is drawn.
	/// </summary>
	void DrawMiniviewOverlay();

	/// <summary>
	/// Draws the state immediately before the galaxy map is drawn (but on top of node connections).
	/// </summary>
	void DrawMapUnderlay(float scale);

	/// <summary>
	/// Draws the state immediately after the galaxy map is drawn.
	/// </summary>
	void DrawMapOverlay(float scale);

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	void Input();

	/// <summary>
	/// Handles user input for the miniview.
	/// </summary>
	void InputMiniview();
}

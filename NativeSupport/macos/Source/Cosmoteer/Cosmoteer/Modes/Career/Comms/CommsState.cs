using System;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Input;
using Cosmoteer.Ships;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// The selection state active when the player has the comms panel open.
/// </summary>
internal class CommsState : BaseSelectionState
{
	private readonly CommsToolbox _toolbox;

	/// <summary>
	/// Gets the CommsGuiRules.
	/// </summary>
	public CommsGuiRules Rules => GameApp.Rules.CareerMode.Gui.Comms;

	/// <summary>
	/// Gets the CareerSimModeManager.
	/// </summary>
	public CareerSimModeManager SimMode => (CareerSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets or sets whether this selection state should be cleared when the escape key is pressed.
	/// </summary>
	public override bool ClearOnEscape => false;

	/// <summary>
	/// Gets whether selection overlays for ships and parts should be disabled.
	/// </summary>
	public override bool DisableSelectionOverlays => true;

	/// <summary>
	/// Creates the CommsState.
	/// </summary>
	public CommsState(CommsToolbox toolbox)
		: base(toolbox.Game)
	{
		if (toolbox == null)
		{
			throw new ArgumentNullException("toolbox");
		}
		_toolbox = toolbox;
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		Ship target = _toolbox.GetTargetShip();
		if (target == null || _toolbox.GetBestCallerShip(target) == null)
		{
			return;
		}
		if (_toolbox.OverrideTargetShip == null)
		{
			Game.Cursor = ((target != null) ? Rules.CursorValid : Rules.CursorInvalid);
		}
		if (Inputs.Game.UseTool.WasPressed && target != null)
		{
			if (!SimMode.IsShipHailingLocalPlayer(target))
			{
				_toolbox.DoShipCall(target, target.IsLocalPlayerShip);
				return;
			}
			_toolbox.DoShipCall(target, skipHail: true);
			_toolbox.Game.NetManager.EnqueueInput(new CommsToolbox.MPRemoveHailerInput(target));
		}
	}
}

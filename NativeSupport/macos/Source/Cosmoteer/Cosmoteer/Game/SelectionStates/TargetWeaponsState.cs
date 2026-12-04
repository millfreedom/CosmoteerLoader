using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the player to target their weapons.
/// </summary>
internal class TargetWeaponsState : BaseSelectionState
{
	/// <summary>
	/// Creates a new TargetWeaponsState.
	/// </summary>
	public TargetWeaponsState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Handles user input immediately after the scene handles user input.
	/// </summary>
	public override void Input()
	{
		Game.Cursor = Game.Gui.Rules.TargetCursor;
		if (!Inputs.General.UIEitherClick.WasReleased)
		{
			return;
		}
		Part target = GetTarget();
		if (target == null)
		{
			return;
		}
		using TempList<Weapon> weapons = TempList<Weapon>.Alloc();
		Sim.PlayerInput.GetSelectedWeapons(weapons, (Weapon weapon) => IsWeaponValidForTarget(weapon, target));
		MPEnqueueTargetsInput mpInput = new MPEnqueueTargetsInput(Inputs.Game.AppendSelection, playLocalSound: true);
		foreach (Weapon w in weapons)
		{
			mpInput.Targets.Add((w, new WeaponTarget(w, target, w.Ship.Weapons.AllocLocalTargetID())));
		}
		Game.NetManager.EnqueueInput(mpInput);
		Game.Gui.StateSelectionManager.ClearSelected();
	}

	/// <summary>
	/// Draws the state immediately after the scene is drawn.
	/// </summary>
	public override void DrawOverlay()
	{
		Part target = GetTarget();
		if (target != null)
		{
			Rect r = Rect.CenteredOn(target.WorldCenter, target.WorldSize);
			GameApp.Rules.Commands.WeaponTarget.TentativeTargetNineSlice.Draw(r, target.Ship.Rotation, Settings.GetCurrentEnemyColor(), target.Ship.UniformScale);
			target.Sim.Overlays.DrawStatusBarsFor(target);
			if (Settings.PartToolTips)
			{
				Game.Gui.SetGameObjectForToolTip(target);
			}
		}
	}

	/// <summary>
	/// Returns the target under the mouse cursor, or null if there is no valid target.
	/// </summary>
	private Part? GetTarget()
	{
		Part target = Sim.PlayerInput.GetPartUnderCursor();
		if (target != null && Sim.PlayerInput.HasSelectedWeapons((Weapon w) => IsWeaponValidForTarget(w, target)))
		{
			return target;
		}
		return null;
	}

	/// <summary>
	/// Returns whether the specified weapon can shoot the specified target.
	/// </summary>
	private static bool IsWeaponValidForTarget(Weapon weapon, Part target)
	{
		if (weapon.Rules.CanBeGivenExplicitTarget && weapon.Rules.ShowTargetButtons && weapon.Part != target)
		{
			return target.Ship.CanBeAttackedBy(weapon.Ship, allowSelfTarget: true);
		}
		return false;
	}
}

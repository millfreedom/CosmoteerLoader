using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Manages the queue of explicit targets for a single weapon.
/// </summary>
internal class TargetManager : Weapon.ITargetManagerMembers, IEnumerable<WeaponTarget>, IEnumerable
{
	/// <summary>
	/// Exposes properties and methods for targets that should only be called by TargetManager.
	/// </summary>
	public interface IWeaponTarget
	{
		/// <summary>
		/// Gets or sets whether this target is "confirmed" and thus will have an effect on the simulation.
		/// </summary>
		bool IsConfirmed { get; set; }

		/// <summary>
		/// Gets or sets whether this target should be displayed to the player and be adjustable.
		/// </summary>
		bool IsDisplayed { get; set; }
	}

	/// <summary>
	/// Contains methods of WeaponManager that should only be called by TargetManager.
	/// </summary>
	public interface IWeaponManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY A WEAPON when a target is about to be inserted, either displayed or confirmed.
		/// </summary>
		void OnWeaponTargetInserting(WeaponTarget target);

		/// <summary>
		/// Should be called ONLY BY A WEAPON when it gains an explicit target.
		/// </summary>
		void OnWeaponGainedExplicitTargetDisplayed(Weapon w);

		/// <summary>
		/// Should be called ONLY BY A WEAPON when it no longer has any explicit targets.
		/// </summary>
		void OnWeaponLostExplicitTargetDisplayed(Weapon w);
	}

	private readonly List<WeaponTarget> _targets = new List<WeaponTarget>();

	private readonly Dictionary<CommandID, WeaponTarget> _targetsByID = new Dictionary<CommandID, WeaponTarget>();

	private bool _hasRetargetableExplicitTargetDisplayed;

	/// <summary>
	/// Gets the Weapon that uses this TargetManager.
	/// </summary>
	public Weapon Weapon { get; }

	/// <summary>
	/// Gets the ship that contains the weapon.
	/// </summary>
	public Ship? Ship => Weapon.Ship;

	/// <summary>
	/// Gets the SimRoot that contains the weapon.
	/// </summary>
	public SimRoot? Sim => Weapon.Sim;

	/// <summary>
	/// Gets the number of targets (both confirmed and displayed) in the queue.
	/// </summary>
	public int Count => _targets.Count;

	/// <summary>
	/// Gets the number of "confirmed" targets that can affect the simulation.
	/// </summary>
	public int ConfirmedCount => Enumerable.Count(_targets, (WeaponTarget t) => t.IsConfirmed);

	/// <summary>
	/// Gets the number of "displayed" targets that are shown to the player.
	/// </summary>
	public int DisplayedCount => Enumerable.Count(_targets, (WeaponTarget t) => t.IsDisplayed);

	/// <summary>
	/// Gets whether there are any "confirmed" targets that can affect the simulation.
	/// </summary>
	public bool HasConfirmed => _targets.Any((WeaponTarget t) => t.IsConfirmed);

	/// <summary>
	/// Gets whether there are any "displayed" targets that are shown to the player.
	/// </summary>
	public bool HasDisplayed => _targets.Any((WeaponTarget t) => t.IsDisplayed);

	/// <summary>
	/// Gets the target at the specified index in the queue of both confirmed and displayed targets.
	/// </summary>
	public WeaponTarget this[int index] => _targets[index];

	/// <summary>
	/// Gets the target matching the specified ID, or null if there is no such target in the queue.
	/// </summary>
	public WeaponTarget? this[CommandID id]
	{
		get
		{
			_targetsByID.TryGetValue(id, out WeaponTarget ret);
			return ret;
		}
	}

	/// <summary>
	/// Gets the weapon's current "confirmed" target that affects the simulation.
	/// </summary>
	public WeaponTarget? CurConfirmedTarget
	{
		get
		{
			for (int i = 0; i < _targets.Count; i++)
			{
				WeaponTarget wt = _targets[i];
				if (wt.IsConfirmed && wt.IsValid(Weapon, requireSight: true))
				{
					return wt;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets the weapon's current "displayed" target that is shown to and adjustable by the player.
	/// </summary>
	public WeaponTarget? CurDisplayedTarget
	{
		get
		{
			for (int i = 0; i < _targets.Count; i++)
			{
				WeaponTarget wt = _targets[i];
				if (wt.IsDisplayed && wt.IsValid(Weapon, requireSight: true))
				{
					return wt;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets all of the queued "confirmed" targets in order.
	/// </summary>
	public IEnumerable<WeaponTarget> ConfirmedTargets => _targets.Where((WeaponTarget t) => t.IsConfirmed);

	/// <summary>
	/// Gets all of the queued "displayed" targets in order.
	/// </summary>
	public IEnumerable<WeaponTarget> DisplayedTargets => _targets.Where((WeaponTarget t) => t.IsDisplayed);

	/// <summary>
	/// Creates a new TargetManager for the specified Weapon.
	/// </summary>
	public TargetManager(Weapon weapon)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		Weapon = weapon;
	}

	/// <summary>
	/// Puts the specified target into the queue.
	/// </summary>
	/// <param name="append">If true, the target will be appended to the current queue of targets instead of replacing the current queue.</param>
	/// <param name="confirmed">If true, the target should already be confirmed to effect the simulation. This also effects what existing targets are modified or removed if 'append' is true.</param>
	public void EnqueueTarget(WeaponTarget target, bool append, bool confirmed, bool refreshSelfTargetMetadata = true)
	{
		if (confirmed)
		{
			if (!append)
			{
				ClearConfirmed(refreshSelfTargetMetadata: false);
			}
			int insertIndex = _targets.FindLastIndex((WeaponTarget t) => t.IsConfirmed) + 1;
			InsertTarget(insertIndex, target, confirmed: true, refreshSelfTargetMetadata);
		}
		else
		{
			if (!append)
			{
				SetAllDisplayed(displayed: false);
			}
			InsertTarget(_targets.Count, target, confirmed: false, refreshSelfTargetMetadata);
		}
	}

	/// <summary>
	/// Inserts the specified target into the queue at the specified index.
	/// </summary>
	/// <param name="confirmed">Whether the target should already be confirmed to effect the simulation.</param>
	public void InsertTarget(int index, WeaponTarget target, bool confirmed, bool refreshSelfTargetMetadata = true)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		((IWeaponManagerMembers)(Ship?.Weapons))?.OnWeaponTargetInserting(target);
		_targets.Insert(index, target);
		_targetsByID.Add(target.UniqueID, target);
		((IWeaponTarget)target).IsDisplayed = true;
		((IWeaponTarget)target).IsConfirmed = confirmed;
		RefreshHasRetargetableExplicitTargetDisplayed();
		if (confirmed & refreshSelfTargetMetadata)
		{
			RefreshSelfTargetMetadata();
		}
	}

	/// <summary>
	/// Inserts the specified target into the queue before the specified target.
	/// </summary>
	public void InsertTargetBefore(WeaponTarget target, WeaponTarget beforeTarget, bool confirmed, bool refreshSelfTargetMetadata = true)
	{
		if (beforeTarget == null)
		{
			throw new ArgumentNullException("beforeTarget");
		}
		int index = _targets.IndexOf(beforeTarget);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified 'beforeTarget' is not in the target queue.");
		}
		InsertTarget(index, target, confirmed, refreshSelfTargetMetadata);
	}

	/// <summary>
	/// Inserts the specified target into the queue after the specified target.
	/// </summary>
	public void InsertTargetAfter(WeaponTarget target, WeaponTarget afterTarget, bool confirmed, bool refreshSelfTargetMetadata = true)
	{
		if (afterTarget == null)
		{
			throw new ArgumentNullException("afterTarget");
		}
		int index = _targets.IndexOf(afterTarget);
		if (index < 0)
		{
			throw new InvalidOperationException("The specified 'afterTarget' is not in the target queue.");
		}
		InsertTarget(index + 1, target, confirmed, refreshSelfTargetMetadata);
	}

	/// <summary>
	/// Removes the specified target from the queue.
	/// </summary>
	public void RemoveTarget(WeaponTarget target, bool refreshSelfTargetMetadata = true)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		_targets.Remove(target);
		_targetsByID.Remove(target.UniqueID);
		RefreshHasRetargetableExplicitTargetDisplayed();
		if (target.IsConfirmed & refreshSelfTargetMetadata)
		{
			RefreshSelfTargetMetadata();
		}
	}

	/// <summary>
	/// Removes the target with the specified ID from the queue.
	/// </summary>
	public void RemoveTarget(CommandID id, bool refreshSelfTargetMetadata = true)
	{
		RemoveTarget(_targetsByID[id], refreshSelfTargetMetadata);
	}

	/// <summary>
	/// Removes the specified target from the queue.
	/// </summary>
	public void RemoveTarget(Part target, bool refreshSelfTargetMetadata = true)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		WeaponTarget toRemove = _targets.First((WeaponTarget t) => t.Target == target);
		RemoveTarget(toRemove, refreshSelfTargetMetadata);
	}

	/// <summary>
	/// Removes all of the queued targets, both confirmed and displayed.
	/// </summary>
	public void Clear(bool refreshSelfTargetMetadata = true)
	{
		for (int i = _targets.Count - 1; i >= 0; i--)
		{
			RemoveTarget(_targets[i], refreshSelfTargetMetadata);
		}
	}

	/// <summary>
	/// Removes all of the confirmed targets, including those that are also displayed.
	/// </summary>
	public void ClearConfirmed(bool refreshSelfTargetMetadata = true)
	{
		for (int i = _targets.Count - 1; i >= 0; i--)
		{
			WeaponTarget t = _targets[i];
			if (t.IsConfirmed)
			{
				RemoveTarget(t, refreshSelfTargetMetadata);
			}
		}
	}

	/// <summary>
	/// Removes all displayed targets, including those that are also confirmed.
	/// </summary>
	public void ClearDisplayed()
	{
		for (int i = _targets.Count - 1; i >= 0; i--)
		{
			WeaponTarget t = _targets[i];
			if (t.IsDisplayed)
			{
				RemoveTarget(t);
			}
		}
	}

	/// <summary>
	/// Removes any invalid targets from the queue.
	/// </summary>
	public void CullInvalid()
	{
		for (int i = _targets.Count - 1; i >= 0; i--)
		{
			WeaponTarget target = _targets[i];
			if (!target.IsValid(Weapon, requireSight: false))
			{
				RemoveTarget(target, refreshSelfTargetMetadata: false);
			}
		}
	}

	/// <summary>
	/// Sets whether the specified target is "confirmed" to effect the simulation.
	/// </summary>
	public void SetConfirmed(WeaponTarget target, bool confirmed, bool refreshSelfTargetMetadata = true)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		((IWeaponTarget)target).IsConfirmed = confirmed;
		if (confirmed & refreshSelfTargetMetadata)
		{
			RefreshSelfTargetMetadata();
		}
	}

	/// <summary>
	/// Sets whether the specified target is "displayed to and adjustable by the player.
	/// </summary>
	public void SetDisplayed(WeaponTarget target, bool displayed)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		((IWeaponTarget)target).IsDisplayed = displayed;
		RefreshHasRetargetableExplicitTargetDisplayed();
	}

	/// <summary>
	/// Sets all targets in the queue as either "confirmed" or not confirmed to effect the simulation.
	/// </summary>
	public void SetAllConfirmed(bool confirmed)
	{
		for (int i = _targets.Count - 1; i >= 0; i--)
		{
			SetConfirmed(_targets[i], confirmed);
		}
	}

	/// <summary>
	/// Sets all targets in the queue as "displayed" or not displayed to the player.
	/// </summary>
	public void SetAllDisplayed(bool displayed)
	{
		for (int i = _targets.Count - 1; i >= 0; i--)
		{
			SetDisplayed(_targets[i], displayed);
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the queued targets, both confirmed and displayed.
	/// </summary>
	public IEnumerator<WeaponTarget> GetEnumerator()
	{
		return _targets.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the queued targets, both confirmed and displayed.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns whether the specified part is in the target queue.
	/// </summary>
	public bool HasTarget(Part target, bool requireValid)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		return _targets.Any((WeaponTarget t) => t.Target == target && (!requireValid || t.IsValid(Weapon, requireSight: true)));
	}

	/// <summary>
	/// Returns the WeaponTarget that matches the specified part.
	/// </summary>
	public WeaponTarget GetWeaponTarget(Part part, bool requireValid)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		return _targets.First((WeaponTarget t) => t.Target == part && (!requireValid || t.IsValid(Weapon, requireSight: true)));
	}

	/// <summary>
	/// Adds targets and target lines to the specified collections.
	/// </summary>
	/// <param name="isWholeShip">If true, the target info is being shown for the whole ship and not just for a selected part.</param>
	public void GetTargetInfo(Dictionary<TargetOverlayInfo, Time> targets, IDictionary<TargetLineOverlayInfo, Time> targetLines, bool isWholeShip)
	{
		if (!Weapon.Rules.ShowExplicitTarget)
		{
			return;
		}
		WeaponTarget prev = null;
		for (int i = 0; i < _targets.Count; i++)
		{
			WeaponTarget target = _targets[i];
			if (target.IsDisplayed && target.IsValid(Weapon, requireSight: true) && (!isWholeShip || !Weapon.Rules.IsShipWideExplicitTargetingSuppressed(Weapon.Ship, target.Target)))
			{
				ITarget? target2 = target.Target;
				NineSlice? nineSlice = Weapon.Rules.OverrideTargetNineSlice ?? GameApp.Rules.Commands.WeaponTarget.TargetNineSlice;
				CircleRenderer? circle = Weapon.Rules.OverrideTargetCircle ?? GameApp.Rules.Commands.WeaponTarget.TargetCircle;
				ISprite overrideReticleSprite = Weapon.Rules.OverrideReticleSprite;
				TargetOverlayInfo targetInfo = new TargetOverlayInfo(target2, nineSlice, circle, overrideReticleSprite ?? GameApp.Rules.Commands.WeaponTarget.ReticleSprite);
				if (!targets.TryGetValue(targetInfo, out var t) || target.PlayerTimeGiven > t)
				{
					targets[targetInfo] = target.PlayerTimeGiven;
				}
				Segment segment = ((prev == null) ? new Segment(Weapon.WorldLocation, target.Target.WorldCenter) : new Segment(prev.Target.WorldCenter, target.Target.WorldCenter));
				TargetLineOverlayInfo targetLineInfo = new TargetLineOverlayInfo(segment, Weapon.Rules.OverrideTargetLine ?? GameApp.Rules.Commands.WeaponTarget.TargetLine);
				if (!targetLines.TryGetValue(targetLineInfo, out var curTime) || target.PlayerTimeGiven > curTime)
				{
					targetLines[targetLineInfo] = target.PlayerTimeGiven;
				}
				prev = target;
			}
		}
	}

	/// <summary>
	/// Reads the current state of this TargetManager from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		WeaponTarget[] array = reader.Read<WeaponTarget[]>();
		foreach (WeaponTarget t in array)
		{
			if (t.Target != null)
			{
				EnqueueTarget(t, append: true, confirmed: true);
			}
		}
	}

	/// <summary>
	/// Writes the current state of this TargetManager to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		List<WeaponTarget> confirmedTargets = new List<WeaponTarget>(ConfirmedTargets);
		writer.Write(confirmedTargets);
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it is about to be attached to a ship.
	/// </summary>
	void Weapon.ITargetManagerMembers.OnPartAttaching(Ship ship)
	{
		if (Weapon.Rules.SaveSelfTargetPartCategories == null)
		{
			return;
		}
		(PartSaveData, ID<PartComponentRules>) key = (new PartSaveData(Weapon.Part), Weapon.Rules.ID);
		if (ship.Metadata.WeaponSelfTargets.TryGetValue(key, out var targetPsd))
		{
			Part target = ship.Parts.GetExactPart(targetPsd);
			if (target != null && target.Ship == ship && Weapon.Rules.ShouldSaveSelfTargetPartCategories(target))
			{
				WeaponTarget wt = new WeaponTarget(Weapon, target, new CommandID(null, int.MaxValue), true);
				EnqueueTarget(wt, append: false, confirmed: true);
			}
		}
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it has been attached to a ship.
	/// </summary>
	void Weapon.ITargetManagerMembers.OnPartAttached()
	{
		RefreshHasRetargetableExplicitTargetDisplayed();
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it is detached from a ship.
	/// </summary>
	void Weapon.ITargetManagerMembers.OnPartDetached(Ship ship)
	{
		if (_hasRetargetableExplicitTargetDisplayed)
		{
			((IWeaponManagerMembers)ship.Weapons).OnWeaponLostExplicitTargetDisplayed(Weapon);
			_hasRetargetableExplicitTargetDisplayed = false;
		}
	}

	/// <summary>
	/// Removes all targets aimed at the specified ship.
	/// returns true if we removed a target
	/// </summary>
	public bool RemoveAllTargetsAimedAtPlayerIndex(int playerIndex)
	{
		using TempList<WeaponTarget> targetsToRemove = TempList<WeaponTarget>.Alloc();
		targetsToRemove.AddRange(_targets.Where((WeaponTarget t) =>
		{
			ITarget? target2 = t.Target;
			return target2 != null && target2.Ship?.Metadata.PlayerIndex == playerIndex;
		}));
		foreach (WeaponTarget target in targetsToRemove)
		{
			RemoveTarget(target);
		}
		return targetsToRemove.Count > 0;
	}

	/// <summary>
	/// Refreshes whether there are any "displayed" targets that can be changed with ship-wide targeting commands.
	/// </summary>
	private void RefreshHasRetargetableExplicitTargetDisplayed()
	{
		WeaponTarget target = _targets.FirstOrDefault((WeaponTarget t) => t.IsDisplayed);
		bool has = Ship != null && target != null && !Weapon.Rules.IsShipWideExplicitTargetingSuppressed(Ship, target.Target);
		if (has == _hasRetargetableExplicitTargetDisplayed)
		{
			return;
		}
		_hasRetargetableExplicitTargetDisplayed = has;
		if (Ship != null)
		{
			if (has)
			{
				((IWeaponManagerMembers)Ship.Weapons).OnWeaponGainedExplicitTargetDisplayed(Weapon);
			}
			else
			{
				((IWeaponManagerMembers)Ship.Weapons).OnWeaponLostExplicitTargetDisplayed(Weapon);
			}
		}
	}

	/// <summary>
	/// Refreshes any same-ship targeting info stored in the ship's metadata.
	/// </summary>
	private void RefreshSelfTargetMetadata()
	{
		if (Ship != null)
		{
			(PartSaveData, ID<PartComponentRules>) key = (new PartSaveData(Weapon.Part), Weapon.Rules.ID);
			PartSaveData targetPsd;
			if (CurConfirmedTarget?.Target is Part target && target.Ship == Ship && Weapon.Rules.ShouldSaveSelfTargetPartCategories(target))
			{
				Ship.Metadata.WeaponSelfTargets[key] = new PartSaveData(target);
			}
			else if (Ship.Metadata.WeaponSelfTargets.TryGetValue(key, out targetPsd) && Ship.Parts.GetExactPart(targetPsd) != null)
			{
				Ship.Metadata.WeaponSelfTargets.Remove(key);
			}
		}
	}
}

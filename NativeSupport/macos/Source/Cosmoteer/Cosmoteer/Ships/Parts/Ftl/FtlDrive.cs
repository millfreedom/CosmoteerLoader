using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Ftl;

/// <summary>
/// Allows the ship to perform FTL jumps.
/// </summary>
internal class FtlDrive : OperationalPartComponent, IPartComponentToggle, IComponentToggleProvider, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Contains methods of FtlManager that should only be called by FtlDrive.
	/// </summary>
	public interface IFtlManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY AN FTL DRIVE when it becomes operational.
		/// </summary>
		void OnFtlDriveOperational(FtlDrive drive);

		/// <summary>
		/// Should be called  ONLY BY AN FTL DRIVE when it becomes non-operational.
		/// </summary>
		void OnFtlDriveNonOperational(FtlDrive drive);
	}

	private IResourceStorage? _powerStorage;

	private IResourceStorage? _fuelStorage;

	private float? _spinDown;

	private EventHandler<EventArgs>? _spinDownReduced;

	/// <summary>
	/// Gets the rules for this FTL drive component.
	/// </summary>
	public new FtlDriveRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<FtlDriveRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets whether the FTL drive is powered on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		set
		{
			if (value != field)
			{
				if (!value)
				{
					if (!_spinDown.HasValue && Ship != null)
					{
						Ship.Parts.RegisterFixedUpdateCallback(-21, OnSpinningDown);
					}
					_spinDown = ReadinessNumerator / ReadinessDenominator;
				}
				else if (_spinDown.HasValue)
				{
					_spinDown = null;
					if (Ship != null)
					{
						Ship.Parts.UnregisterFixedUpdateCallback(-21, OnSpinningDown);
					}
				}
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
			if (!value)
			{
				IResourceStorage powerStorage = _powerStorage;
				if (powerStorage != null && powerStorage.Resources > 0)
				{
					_powerStorage.Resources = 0;
				}
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Gets whether this FTL drive is currently ready to perform a jump.
	/// </summary>
	public bool IsReadyToJump
	{
		get
		{
			if (IsToggleOn)
			{
				if (_powerStorage != null)
				{
					return _powerStorage.Resources == _powerStorage.MaxResources;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the numerator for the readiness fraction.
	/// </summary>
	public float ReadinessNumerator
	{
		get
		{
			if (IsToggleOn)
			{
				return _powerStorage?.Resources ?? 1;
			}
			return 0f;
		}
	}

	/// <summary>
	/// Gets the denominator for the readiness fraction.
	/// </summary>
	public float ReadinessDenominator => _powerStorage?.MaxResources ?? 1;

	/// <summary>
	/// Gets the current factor.
	/// </summary>
	float IComponentValueProvider.Value => _spinDown ?? (ReadinessNumerator / ReadinessDenominator);

	/// <summary>
	/// Gets or sets the amount of fuel being stored by this FtlDrive.
	/// </summary>
	public int Fuel
	{
		get
		{
			return _fuelStorage?.Resources ?? 0;
		}
		set
		{
			if (value < 0 || value > MaxFuel)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			if (_fuelStorage != null)
			{
				_fuelStorage.Resources = value;
			}
		}
	}

	/// <summary>
	/// Gets or sets the maximum amount of fuel that can be stored by this FtlDrive.
	/// </summary>
	public int MaxFuel => _fuelStorage?.MaxResources ?? 0;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
			ToggleChanged += value;
			_spinDownReduced = (EventHandler<EventArgs>)Delegate.Combine(_spinDownReduced, value);
			if (_powerStorage != null)
			{
				_powerStorage.ResourcesChanged += value;
			}
		}
		remove
		{
			ToggleChanged -= value;
			_spinDownReduced = (EventHandler<EventArgs>)Delegate.Remove(_spinDownReduced, value);
			if (_powerStorage != null)
			{
				_powerStorage.ResourcesChanged -= value;
			}
		}
	}

	/// <summary>
	/// Creates a new FTL drive component.
	/// </summary>
	public FtlDrive(FtlDriveRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Plays the FTL jump-out media effects for this drive.
	/// </summary>
	public void PlayJumpOutMediaEffects(Ship gateShip)
	{
		if (gateShip == null)
		{
			throw new ArgumentNullException("gateShip");
		}
		PlayOneShotMediaEffects(Rules.JumpOutMediaEffects);
		if (Rules.JumpOutGateMediaEffects != null)
		{
			FtlGate gate = FtlGate.GetGate(gateShip);
			if (gate != null)
			{
				Vector2 sourceLoc = (gate.JumpEffectsSource.HasValue ? gateShip.TransformPointToWorld(gate.JumpEffectsSource.Value) : gateShip.WorldCenter);
				MultiMediaEffectRules? jumpOutGateMediaEffects = Rules.JumpOutGateMediaEffects;
				Vector2? sourceLoc2 = sourceLoc;
				PlayOneShotMediaEffects(jumpOutGateMediaEffects, 1f, anchored: false, parentToShip: false, default, default, sourceLoc2);
			}
		}
	}

	/// <summary>
	/// Plays the FTL jump-in media effects for this drive.
	/// </summary>
	public void PlayJumpInMediaEffects(Ship gateShip)
	{
		if (gateShip == null)
		{
			throw new ArgumentNullException("gateShip");
		}
		PlayOneShotMediaEffects(Rules.JumpInMediaEffects);
		if (Rules.JumpInGateMediaEffects != null)
		{
			FtlGate gate = FtlGate.GetGate(gateShip);
			if (gate != null)
			{
				Vector2 sourceLoc = (gate.JumpEffectsSource.HasValue ? gateShip.TransformPointToWorld(gate.JumpEffectsSource.Value) : gateShip.WorldCenter);
				MultiMediaEffectRules? jumpInGateMediaEffects = Rules.JumpInGateMediaEffects;
				Vector2? sourceLoc2 = sourceLoc;
				PlayOneShotMediaEffects(jumpInGateMediaEffects, 1f, anchored: false, parentToShip: false, default, default, sourceLoc2);
			}
		}
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_powerStorage, "PowerStorage");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_fuelStorage, "FuelStorage");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected override void OnAddedToPart2(Part part)
	{
		if (Rules.PowerStorage.HasValue)
		{
			_powerStorage = part.GetComponent<IResourceStorage>(Rules.PowerStorage.Value);
		}
		if (Rules.FuelStorage.HasValue)
		{
			_fuelStorage = part.GetComponent<IResourceStorage>(Rules.FuelStorage.Value);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart2(Part part)
	{
		_powerStorage = null;
		_fuelStorage = null;
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected override void OnPartAttached()
	{
		if (_spinDown.HasValue)
		{
			Ship.Parts.RegisterFixedUpdateCallback(-21, OnSpinningDown);
		}
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected override void OnPartDetached(Ship ship)
	{
		if (_spinDown.HasValue)
		{
			ship.Parts.UnregisterFixedUpdateCallback(-21, OnSpinningDown);
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected override void OnOperational()
	{
		((IFtlManagerMembers)Ship.Ftl).OnFtlDriveOperational(this);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected override void OnNonOperational()
	{
		((IFtlManagerMembers)Ship.Ftl).OnFtlDriveNonOperational(this);
		IsToggleOn = false;
	}

	/// <summary>
	/// Called as the drive is spinning down.
	/// </summary>
	private void OnSpinningDown(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_spinDown -= fixedUpdater.Interval / Rules.SpinDownDuration;
		if (_spinDown <= 0f)
		{
			_spinDown = null;
			Ship.Parts.UnregisterFixedUpdateCallback(-21, OnSpinningDown);
		}
		_spinDownReduced?.Invoke(this, EventArgs.Empty);
	}
}

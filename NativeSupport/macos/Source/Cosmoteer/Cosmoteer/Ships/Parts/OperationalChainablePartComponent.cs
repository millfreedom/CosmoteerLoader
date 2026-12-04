using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.Gui.Quick;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Extends the ChainablePartComponent base class to implement on/off "operational" functionality common to many components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class OperationalChainablePartComponent : ChainablePartComponent, ConstructionManager.IDeconstructionNotify
{
	private IPartComponentToggle? _operationalToggle;

	/// <summary>
	/// Gets the rules for this OperationalChainablePartComponent.
	/// </summary>
	public new OperationalChainablePartComponentRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<OperationalChainablePartComponentRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this component is currently operational.
	/// </summary>
	public bool IsOperational
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					OnOperational();
				}
				else
				{
					OnNonOperational();
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this component's OperationalToggle indicates that it should be operational.
	/// This can be true even if IsOperational is false if this component is not connected to a part or a ship.
	/// </summary>
	public bool ToggleOperational
	{
		get
		{
			if (_operationalToggle != null)
			{
				return _operationalToggle.IsToggleOn != Rules.InvertOperationalToggle;
			}
			return true;
		}
	}

	/// <summary>
	/// Initializes a new OperationalChainablePartComponent.
	/// </summary>
	protected OperationalChainablePartComponent(OperationalChainablePartComponentRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_operationalToggle, "OperationalToggle");
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.OperationalToggle.HasValue)
		{
			_operationalToggle = part.GetComponent<IPartComponentToggle>(Rules.OperationalToggle.Value);
			_operationalToggle.ToggleChanged += OnOperationalToggleChanged;
		}
		part.Activated += OnPartActivated;
		part.Deactivated += OnPartDeactivated;
		OnAddedToPart3(part);
		IsOperational = ShouldBeOperational(part);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected virtual void OnAddedToPart3(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		if (_operationalToggle != null)
		{
			_operationalToggle.ToggleChanged -= OnOperationalToggleChanged;
			_operationalToggle = null;
		}
		part.Activated -= OnPartActivated;
		part.Deactivated -= OnPartDeactivated;
		IsOperational = false;
		OnRemovedFromPart3(part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart3(Part part)
	{
	}

	/// <summary>
	/// Called when the operational toggle has changed state.
	/// </summary>
	private void OnOperationalToggleChanged(object? sender, EventArgs e)
	{
		IsOperational = ShouldBeOperational(Part);
	}

	/// <summary>
	/// Called when the attached part is activated.
	/// </summary>
	private void OnPartActivated(CommonBasePart part)
	{
		IsOperational = ShouldBeOperational(Part);
	}

	/// <summary>
	/// Called when the attached part is deactivated.
	/// </summary>
	private void OnPartDeactivated(CommonBasePart part)
	{
		IsOperational = false;
	}

	/// <summary>
	/// Will be called when the part is queued for deconstruction.
	/// </summary>
	void ConstructionManager.IDeconstructionNotify.OnDeconstructing()
	{
		if (Rules.DisableWhenDeconstructing)
		{
			IsOperational = false;
		}
	}

	/// <summary>
	/// Will be called when the part is no longer queued for deconstruction.
	/// </summary>
	void ConstructionManager.IDeconstructionNotify.OnNotDeconstructing()
	{
		if (Rules.DisableWhenDeconstructing)
		{
			IsOperational = ShouldBeOperational(Part);
		}
	}

	/// <summary>
	/// Returns whether this component should be operational.
	/// </summary>
	private bool ShouldBeOperational(Part? part)
	{
		if (part != null && part.IsActive && ToggleOperational)
		{
			if (Rules.DisableWhenDeconstructing)
			{
				Ship? ship = part.Ship;
				if (ship == null)
				{
					return true;
				}
				return ship.OptionalConstructionManager?.IsDeconstructionQueued(part, includeUnderlying: false) != true;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected virtual void OnOperational()
	{
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected virtual void OnNonOperational()
	{
	}
}

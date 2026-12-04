using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Halfling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores ion beam energy, where each beam contributes a smaller and smaller amount of energy to the total pool.
/// </summary>
internal class IonEnergyStorage : BaseResourceStorage
{
	[Serialize(Optional = true)]
	private readonly List<int> _resourceAdditions = new List<int>();

	private int _totalResources;

	/// <summary>
	/// Gets the rules for this IonEnergyStorage.
	/// </summary>
	public new IonEnergyStorageRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<IonEnergyStorageRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the amount of resources in this storage.
	/// </summary>
	public override int Resources
	{
		get
		{
			return _totalResources;
		}
		set
		{
			if (value < 0)
			{
				throw new ArgumentOutOfRangeException("value");
			}
			_resourceAdditions.Clear();
			if (value > 0)
			{
				_resourceAdditions.Add(value);
			}
			_totalResources = value;
		}
	}

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	public override int MaxResources => int.MaxValue;

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Invoked when the maximum amount of storable resources in this component has changed.
	/// </summary>
	public override event EventHandler<EventArgs>? MaxResourcesChanged
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Creates a new IonEnergyStorage component.
	/// </summary>
	public IonEnergyStorage(IonEnergyStorageRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_resourceAdditions.Count.GetIntegrityHash(iHash);
		if (_resourceAdditions.Count > 0)
		{
			_resourceAdditions[0].GetIntegrityHash(iHash);
			List<int> resourceAdditions = _resourceAdditions;
			resourceAdditions[resourceAdditions.Count - 1].GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Adds the specified amount of resources to this storage.
	/// Specify a negative number to remove resources.
	/// </summary>
	public override void AddResources(int amount)
	{
		if (amount > 0)
		{
			DoAddResources(amount);
		}
		else if (amount < 0)
		{
			DoSubtractResources(-amount);
		}
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		_totalResources = CalculateTotalResources();
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		part.Deactivated += OnPartDeactivated;
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected override void OnRemovedFromPart2(Part part)
	{
		part.Deactivated -= OnPartDeactivated;
	}

	/// <summary>
	/// Adds the specified amount of resources to the list of additions.
	/// </summary>
	private void DoAddResources(int amount)
	{
		int index = _resourceAdditions.BinarySearch(amount);
		if (index < 0)
		{
			index = ~index;
		}
		_resourceAdditions.Insert(index, amount);
		_totalResources = CalculateTotalResources();
		OnResourcesChanged();
	}

	/// <summary>
	/// Converts the added resources to a single pool of resources and then subtracts the specified amount.
	/// </summary>
	private void DoSubtractResources(int amount)
	{
		int prevResources = CalculateTotalResources();
		int newResources = (_totalResources = Mathx.Max(prevResources - amount, 0));
		_resourceAdditions.Clear();
		if (newResources > 0)
		{
			_resourceAdditions.Add(newResources);
		}
		OnResourcesChanged();
	}

	/// <summary>
	/// Calculates and returns the total effective resources across all additions since the last subtraction.
	/// </summary>
	private int CalculateTotalResources()
	{
		float total = 0f;
		for (int i = _resourceAdditions.Count - 1; i >= 0; i--)
		{
			int baseResources = _resourceAdditions[i];
			float newTotal = total * Rules.ReductionFactorPerBeam + (float)baseResources;
			if (!(newTotal > total))
			{
				break;
			}
			total = newTotal;
		}
		return (int)total;
	}

	/// <summary>
	/// Called when the attached part is deactivated.
	/// </summary>
	private void OnPartDeactivated(CommonBasePart part)
	{
		if (HasResources)
		{
			DoSubtractResources(Resources);
		}
	}
}

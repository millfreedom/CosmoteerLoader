using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Resources;
using Halfling.Collections;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// The base class for part sub-components that consume resources.
/// </summary>
internal abstract class BaseResourceConsumer : OperationalPartComponent
{
	private static readonly ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<Part, List<BaseResourceConsumer>>> s_partResourceConsumers = new ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<Part, List<BaseResourceConsumer>>>();

	private static readonly ConditionalWeakTable<Part, List<BaseResourceConsumer>> s_supplierTargets = new ConditionalWeakTable<Part, List<BaseResourceConsumer>>();

	private HashSet<Part>? _targetedSuppliers;

	/// <summary>
	/// Gets the type of resource consumed.
	/// </summary>
	public abstract ID<ResourceRules> ResourceType { get; }

	/// <summary>
	/// Gets the rules for the type of resource consumed.
	/// </summary>
	public ResourceRules ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Initializes a new BaseResourceConsumer.
	/// </summary>
	protected BaseResourceConsumer(OperationalPartComponentRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Adds the specified supplier part as a targeter of this resource consumer.
	/// </summary>
	public void AddSupplierTarget(Part supplierPart)
	{
		if (supplierPart == null)
		{
			throw new ArgumentNullException("supplierPart");
		}
		if (_targetedSuppliers == null)
		{
			_targetedSuppliers = new HashSet<Part>();
		}
		if (!_targetedSuppliers.Add(supplierPart))
		{
			throw new InvalidOperationException("The specified supplier part was already targeted.");
		}
		List<BaseResourceConsumer> targetedSuppliers = s_supplierTargets.GetOrCreateValue(supplierPart);
		targetedSuppliers.Add(this);
	}

	/// <summary>
	/// Removes the specified supplier part as a targeter of this resource consumer.
	/// </summary>
	public void RemoveSupplierTarget(Part supplierPart)
	{
		if (supplierPart == null)
		{
			throw new ArgumentNullException("supplierPart");
		}
		if (_targetedSuppliers == null || !_targetedSuppliers.Remove(supplierPart))
		{
			throw new InvalidOperationException("The specified supplier part was not being targeted.");
		}
		if (_targetedSuppliers.Count == 0)
		{
			_targetedSuppliers = null;
		}
		if (!s_supplierTargets.TryGetValue(supplierPart, out List<BaseResourceConsumer> list))
		{
			throw new InvalidOperationException("Internal error.");
		}
		list.Remove(this);
		if (list.Count == 0)
		{
			s_supplierTargets.Remove(supplierPart);
		}
	}

	/// <summary>
	/// Returns whether the specified supplier part is being targeted by this resource consumer.
	/// </summary>
	public bool IsTargetingSupplier(Part supplierPart)
	{
		if (_targetedSuppliers != null)
		{
			return _targetedSuppliers.Contains(supplierPart);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this resource consumer is targeting any suppliers of the specified type.
	/// </summary>
	public bool HasTarget(ID<ResourceRules> resourceType)
	{
		if (_targetedSuppliers == null)
		{
			return false;
		}
		foreach (Part sourcePart in _targetedSuppliers)
		{
			if (!sourcePart.HasPathTo(Part, allowAirlockTraversal: true))
			{
				continue;
			}
			foreach (ISimpleResourceStorage storage in BaseResourceStorage.GetAllSimpleStoragesOfTypeOnPart(resourceType, sourcePart))
			{
				if (((IResourceSource)storage).IsValidResourceSource)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the suppliers that are currently targeting this sink.
	/// </summary>
	public IEnumerable<Part> GetSupplierTargets()
	{
		IEnumerable<Part> targetedSuppliers = _targetedSuppliers;
		return targetedSuppliers ?? Enumerable.Empty<Part>();
	}

	/// <summary>
	/// Returns all of the BaseResourceConsumer components of the specified resource type that are attached to the specified part.
	/// </summary>
	public static IEnumerable<BaseResourceConsumer> GetAllOfTypeOnPart(ID<ResourceRules> resourceType, Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partResourceConsumers.TryGetValue(resourceType, out ConditionalWeakTable<Part, List<BaseResourceConsumer>> typeConsumers) && typeConsumers.TryGetValue(part, out var partResourceConsumers))
		{
			return partResourceConsumers;
		}
		return Enumerable.Empty<BaseResourceConsumer>();
	}

	/// <summary>
	/// Fills the specified collection with all of the targets of the specified supplier part.
	/// </summary>
	public static void GetSupplierTargets(Part supplier, ICollection<BaseResourceConsumer> targets)
	{
		if (supplier == null)
		{
			throw new ArgumentNullException("supplier");
		}
		if (targets == null)
		{
			throw new ArgumentNullException("targets");
		}
		if (s_supplierTargets.TryGetValue(supplier, out List<BaseResourceConsumer> list))
		{
			targets.AddRange(list);
		}
	}

	/// <summary>
	/// Returns whether the specified supplier is currently targeting the specified part.
	/// </summary>
	public static bool IsSupplierTargetingPart(Part supplier, Part target)
	{
		if (supplier == null)
		{
			throw new ArgumentNullException("supplier");
		}
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (s_supplierTargets.TryGetValue(supplier, out List<BaseResourceConsumer> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].Part == target)
				{
					return true;
				}
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified supplier has at least one target.
	/// </summary>
	public static bool DoesSupplierHaveTarget(Part supplier, ID<ResourceRules>? resourceType = null)
	{
		if (supplier == null)
		{
			throw new ArgumentNullException("supplier");
		}
		if (!s_supplierTargets.TryGetValue(supplier, out List<BaseResourceConsumer> list))
		{
			return false;
		}
		if (resourceType.HasValue)
		{
			ID<ResourceRules> rt = resourceType.GetValueOrDefault();
			for (int i = 0; i < list.Count; i++)
			{
				BaseResourceConsumer consumer = list[i];
				if (consumer is FlexResourceGrid frg && frg.HasTileThatCanStore(rt))
				{
					return true;
				}
				if (consumer.ResourceType == rt)
				{
					return true;
				}
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		_Associate(ResourceType);
		if (ResourceType != ResourceRules.Stackable && ResourceTypeRules.IsStackable)
		{
			_Associate(ResourceRules.Stackable);
		}
		OnAddedToPart3(part);
		void _Associate(ID<ResourceRules> type)
		{
			ConditionalWeakTable<Part, List<BaseResourceConsumer>> typeResourceConsumers = s_partResourceConsumers.GetOrAdd(type, (ID<ResourceRules> _) => new ConditionalWeakTable<Part, List<BaseResourceConsumer>>());
			List<BaseResourceConsumer> partResourceConsumers = typeResourceConsumers.GetValue(part, (Part _) => new List<BaseResourceConsumer>());
			partResourceConsumers.Add(this);
		}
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
		_Disassociate(ResourceType);
		if (ResourceType != ResourceRules.Stackable && ResourceTypeRules.IsStackable)
		{
			_Disassociate(ResourceRules.Stackable);
		}
		OnRemovedFromPart3(part);
		void _Disassociate(ID<ResourceRules> type)
		{
			if (!s_partResourceConsumers.TryGetValue(type, out ConditionalWeakTable<Part, List<BaseResourceConsumer>> typeResourceConsumers) || !typeResourceConsumers.TryGetValue(part, out var partResourceConsumers) || !partResourceConsumers.Remove(this))
			{
				throw new InvalidOperationException("Was not associated with part.");
			}
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart3(Part part)
	{
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		PartSaveData psd = new PartSaveData(Part);
		if (Ship.Metadata.ResourceSupplierTargets.TryGetKeys(psd, out IReadOnlyCollection<PartSaveData> supplierPsds))
		{
			foreach (PartSaveData supplierPsd in supplierPsds)
			{
				Part supplierPart = Ship.Parts.GetExactPart(supplierPsd);
				if (supplierPart != null && supplierPart.Rules.CanBeResourceSupplierForType(ResourceType))
				{
					AddSupplierTarget(supplierPart);
				}
			}
		}
		OnPartAttached2();
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected virtual void OnPartAttached2()
	{
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		while (true)
		{
			HashSet<Part> targetedSuppliers = _targetedSuppliers;
			if (targetedSuppliers == null || targetedSuppliers.Count <= 0)
			{
				break;
			}
			RemoveSupplierTarget(_targetedSuppliers.GetAnyItem());
		}
		OnPartDetaching2();
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected virtual void OnPartDetaching2()
	{
	}
}

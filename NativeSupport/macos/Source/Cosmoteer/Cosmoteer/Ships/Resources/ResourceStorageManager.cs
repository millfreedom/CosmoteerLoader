using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Resources;

internal class ResourceStorageManager : PermanentShipComponent
{
	private class StorageResourceTypeMap
	{
		[Serialize(Alias = "")]
		private Dictionary<ID<ResourceRules>, List<IManagedResourceComponent>> _storagesByResource = new Dictionary<ID<ResourceRules>, List<IManagedResourceComponent>>();

		public void AddStorage(IManagedResourceComponent storage)
		{
			ID<ResourceRules> resource = storage.ResourceType ?? throw new InvalidOperationException("Cannot operate on component with null resource type.");
			if (!_storagesByResource.TryGetValue(resource, out List<IManagedResourceComponent> storageList))
			{
				storageList = new List<IManagedResourceComponent>();
				_storagesByResource.Add(resource, storageList);
			}
			storageList.Add(storage);
		}

		public bool RemoveStorage(IManagedResourceComponent storage)
		{
			ID<ResourceRules> resource = storage.ResourceType ?? throw new InvalidOperationException("Cannot operate on component with null resource type.");
			if (_storagesByResource.TryGetValue(resource, out List<IManagedResourceComponent> storageList))
			{
				return storageList.Remove(storage);
			}
			return false;
		}

		public IEnumerable<IManagedResourceComponent> GetStorages(ID<ResourceRules> resourceType)
		{
			if (!_storagesByResource.TryGetValue(resourceType, out List<IManagedResourceComponent> storageList))
			{
				return new List<IManagedResourceComponent>();
			}
			return storageList;
		}
	}

	private readonly Dictionary<Part, StorageResourceTypeMap> _partStoragesByResourceType = new Dictionary<Part, StorageResourceTypeMap>();

	private readonly List<IManagedResourceComponent> _registeredComponents = new List<IManagedResourceComponent>();

	private readonly List<IManagedResourceComponent> _manualResourceSuppliers = new List<IManagedResourceComponent>();

	public IEnumerable<IManagedResourceComponent> RegisteredComponents => _registeredComponents;

	public IEnumerable<IManagedResourceComponent> ManualResourceSuppliers => _manualResourceSuppliers;

	public ResourceStorageManager(Ship ship)
		: base(ship)
	{
		ship.Parts.PartRemoved += OnShipPartRemoved;
	}

	public void Register(IManagedResourceComponent storage)
	{
		if (storage.Part == null)
		{
			throw new InvalidOperationException("Cannot register a resource storage with a null part");
		}
		_registeredComponents.Add(storage);
		if (storage.ResourceType.HasValue && storage.ResourceFlexibility == ResourceTypeFlexibility.None)
		{
			StorageResourceTypeMap storageMap = GetOrCreateStorageMap(storage.Part);
			storageMap.AddStorage(storage);
		}
		if (storage.IsManualResourceSupplier)
		{
			_manualResourceSuppliers.Add(storage);
		}
	}

	public void Deregister(IManagedResourceComponent storage)
	{
		if (storage.Part == null)
		{
			throw new InvalidOperationException("Cannot deregister a resource storage with a null part");
		}
		if (_registeredComponents.Remove(storage))
		{
			if (_partStoragesByResourceType.TryGetValue(storage.Part, out StorageResourceTypeMap storageMap))
			{
				storageMap.RemoveStorage(storage);
			}
			if (storage.IsManualResourceSupplier)
			{
				_manualResourceSuppliers.Remove(storage);
			}
		}
	}

	public IEnumerable<IManagedResourceComponent> GetPartStoragesOfType(ID<ResourceRules> resourceType, Part part)
	{
		if (!_partStoragesByResourceType.TryGetValue(part, out StorageResourceTypeMap storageMap))
		{
			yield break;
		}
		foreach (IManagedResourceComponent storage in storageMap.GetStorages(resourceType))
		{
			yield return storage;
		}
	}

	public void GetIntegrityHash(IntegrityHash iHash)
	{
	}

	private StorageResourceTypeMap GetOrCreateStorageMap(Part part)
	{
		if (!_partStoragesByResourceType.TryGetValue(part, out StorageResourceTypeMap storageMap))
		{
			storageMap = new StorageResourceTypeMap();
			_partStoragesByResourceType.Add(part, storageMap);
		}
		return storageMap;
	}

	private void OnShipPartRemoved(Part part)
	{
		_partStoragesByResourceType.Remove(part);
	}
}

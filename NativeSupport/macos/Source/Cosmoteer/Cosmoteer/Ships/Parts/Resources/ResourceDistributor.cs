using System;
using System.Collections.Generic;
using Halfling;
using Halfling.Pooling;
using Halfling.Random;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Provides different algorithms to calculate resource distributions across one or more containers. 
/// </summary>
internal static class ResourceDistributor
{
	public enum ContainerValue
	{
		TotalCapacity,
		RemainingCapacity,
		Resources
	}

	/// <summary>
	/// Calculates distribution of resources between containers depending on the <see cref="T:Cosmoteer.Ships.Parts.Resources.MultiResourceStorageMode" />.
	/// Returns any remainder as an absolute value.
	/// </summary>
	/// <param name="containers">The collection of containers to distribute between.</param>
	/// <param name="totalSignedDelta">The desired signed total change in resources. The sign indicates whether it is an additive or subtractive operation.</param>
	/// <param name="mode">Specifies the algorithm to use when calculating distribution.</param>
	/// <param name="distributionResults">The absolute distributed resources for each container.</param>
	/// <param name="getContainerValue">Delegate that returns a specific <see cref="T:Cosmoteer.Ships.Parts.Resources.ResourceDistributor.ContainerValue" /> for a container.</param>
	public static int Distribute<T>(List<T> containers, int totalSignedDelta, MultiResourceStorageMode mode, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue, Rand rand) where T : notnull
	{
		return mode switch
		{
			MultiResourceStorageMode.InOrder => (totalSignedDelta >= 0) ? DistributeInOrder(totalSignedDelta, containers, distributionResults, getContainerValue, ContainerValue.RemainingCapacity) : DistributeInOrder(-totalSignedDelta, containers, distributionResults, getContainerValue, ContainerValue.Resources), 
			MultiResourceStorageMode.InReverseOrder => (totalSignedDelta >= 0) ? DistributeInReverseOrder(totalSignedDelta, containers, distributionResults, getContainerValue, ContainerValue.RemainingCapacity) : DistributeInReverseOrder(-totalSignedDelta, containers, distributionResults, getContainerValue, ContainerValue.Resources), 
			MultiResourceStorageMode.PrioritizeMostEmptyCapacity => (totalSignedDelta >= 0) ? DistributeMostEmptyAdditive(totalSignedDelta, containers, distributionResults, getContainerValue) : DistributeMostEmptySubtractive(-totalSignedDelta, containers, distributionResults, getContainerValue), 
			MultiResourceStorageMode.PrioritizeLeastEmptyCapacity => (totalSignedDelta >= 0) ? DistributeLeastEmptyAdditive(totalSignedDelta, containers, distributionResults, getContainerValue) : DistributeLeastEmptySubtractive(-totalSignedDelta, containers, distributionResults, getContainerValue), 
			MultiResourceStorageMode.PrioritizeMostResources => (totalSignedDelta >= 0) ? DistributeMostResourcesAdditive(totalSignedDelta, containers, distributionResults, getContainerValue) : DistributeMostResourcesSubtractive(-totalSignedDelta, containers, distributionResults, getContainerValue), 
			MultiResourceStorageMode.PrioritizeLeastResources => (totalSignedDelta >= 0) ? DistributeLeastResourcesAdditive(totalSignedDelta, containers, distributionResults, getContainerValue) : DistributeLeastResourcesSubtractive(-totalSignedDelta, containers, distributionResults, getContainerValue), 
			MultiResourceStorageMode.DistributeEvenly => (totalSignedDelta >= 0) ? DistributeEvenly(totalSignedDelta, containers.Count, containers, distributionResults, getContainerValue, ContainerValue.RemainingCapacity) : DistributeEvenly(-totalSignedDelta, containers.Count, containers, distributionResults, getContainerValue, ContainerValue.Resources), 
			MultiResourceStorageMode.DistributeRandomly => (totalSignedDelta >= 0) ? DistributeRandomly(totalSignedDelta, containers, distributionResults, getContainerValue, ContainerValue.RemainingCapacity, rand) : DistributeRandomly(-totalSignedDelta, containers, distributionResults, getContainerValue, ContainerValue.Resources, rand), 
			MultiResourceStorageMode.DistributeProportionallyByAvailable => (totalSignedDelta >= 0) ? DistributeProportionally(totalSignedDelta, containers, containers.Count, distributionResults, getContainerValue, ContainerValue.RemainingCapacity, ContainerValue.RemainingCapacity) : DistributeProportionally(-totalSignedDelta, containers, containers.Count, distributionResults, getContainerValue, ContainerValue.Resources, ContainerValue.Resources), 
			MultiResourceStorageMode.DistributeProportionallyByCapacity => (totalSignedDelta >= 0) ? DistributeProportionally(totalSignedDelta, containers, containers.Count, distributionResults, getContainerValue, ContainerValue.RemainingCapacity, ContainerValue.TotalCapacity) : DistributeProportionally(-totalSignedDelta, containers, containers.Count, distributionResults, getContainerValue, ContainerValue.Resources, ContainerValue.TotalCapacity), 
			_ => throw new ArgumentOutOfRangeException("mode", mode, null), 
		};
	}

	public static int DistributeInOrder<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue, ContainerValue capacityType) where T : notnull
	{
		foreach (T container in containers)
		{
			AddQuantity(ref total, container, distributionResults, Mathx.Min(total, getContainerValue(container, capacityType)));
			if (total <= 0)
			{
				break;
			}
		}
		return total;
	}

	public static int DistributeInReverseOrder<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue, ContainerValue capacityType) where T : notnull
	{
		for (int i = containers.Count - 1; i >= 0; i--)
		{
			T container = containers[i];
			AddQuantity(ref total, container, distributionResults, Mathx.Min(total, getContainerValue(container, capacityType)));
			if (total <= 0)
			{
				break;
			}
		}
		return total;
	}

	public static int DistributeMostEmptyAdditive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byCapacity = GetSortedDescending(containers, getContainerValue, ContainerValue.RemainingCapacity);
		int lastCapacity = int.MaxValue;
		for (int i = 0; i < byCapacity.Count; i++)
		{
			int capacity = getContainerValue(byCapacity[i], ContainerValue.RemainingCapacity);
			if (capacity < lastCapacity)
			{
				total = DistributeEvenly(total, i, byCapacity, distributionResults, getContainerValue, ContainerValue.RemainingCapacity, lastCapacity - capacity);
				lastCapacity = capacity;
			}
		}
		return DistributeEvenly(total, byCapacity.Count, byCapacity, distributionResults, getContainerValue, ContainerValue.RemainingCapacity);
	}

	public static int DistributeLeastEmptyAdditive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byCapacity = GetSortedAscending(containers, getContainerValue, ContainerValue.RemainingCapacity);
		return DistributeInOrder(total, byCapacity, distributionResults, getContainerValue, ContainerValue.RemainingCapacity);
	}

	public static int DistributeMostEmptySubtractive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byCapacity = GetSortedDescending(containers, getContainerValue, ContainerValue.RemainingCapacity);
		return DistributeInOrder(total, byCapacity, distributionResults, getContainerValue, ContainerValue.Resources);
	}

	public static int DistributeLeastEmptySubtractive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byCapacity = GetSortedAscending(containers, getContainerValue, ContainerValue.RemainingCapacity);
		int lastCapacity = -1;
		for (int i = 0; i < byCapacity.Count; i++)
		{
			int capacity = getContainerValue(byCapacity[i], ContainerValue.RemainingCapacity);
			if (capacity > lastCapacity)
			{
				total = DistributeEvenly(total, i, byCapacity, distributionResults, getContainerValue, ContainerValue.Resources, capacity - lastCapacity);
				lastCapacity = capacity;
			}
		}
		return DistributeEvenly(total, byCapacity.Count, byCapacity, distributionResults, getContainerValue, ContainerValue.Resources);
	}

	public static int DistributeMostResourcesAdditive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byResources = GetSortedDescending(containers, getContainerValue, ContainerValue.Resources);
		return DistributeInOrder(total, byResources, distributionResults, getContainerValue, ContainerValue.RemainingCapacity);
	}

	public static int DistributeLeastResourcesAdditive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byResources = GetSortedAscending(containers, getContainerValue, ContainerValue.Resources);
		int lastResources = -1;
		for (int i = 0; i < byResources.Count; i++)
		{
			int resources = getContainerValue(byResources[i], ContainerValue.Resources);
			if (resources > lastResources)
			{
				total = DistributeEvenly(total, i, byResources, distributionResults, getContainerValue, ContainerValue.RemainingCapacity, resources - lastResources);
				lastResources = resources;
			}
		}
		return DistributeEvenly(total, byResources.Count, byResources, distributionResults, getContainerValue, ContainerValue.RemainingCapacity);
	}

	public static int DistributeMostResourcesSubtractive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byResources = GetSortedDescending(containers, getContainerValue, ContainerValue.Resources);
		int lastResources = int.MaxValue;
		for (int i = 0; i < byResources.Count; i++)
		{
			int resources = getContainerValue(byResources[i], ContainerValue.Resources);
			if (resources < lastResources)
			{
				total = DistributeEvenly(total, i, byResources, distributionResults, getContainerValue, ContainerValue.Resources, lastResources - resources);
				lastResources = resources;
			}
		}
		return DistributeEvenly(total, byResources.Count, byResources, distributionResults, getContainerValue, ContainerValue.Resources);
	}

	public static int DistributeLeastResourcesSubtractive<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue) where T : notnull
	{
		using TempList<T> byResources = GetSortedAscending(containers, getContainerValue, ContainerValue.Resources);
		return DistributeInOrder(total, byResources, distributionResults, getContainerValue, ContainerValue.Resources);
	}

	public static int DistributeEvenly<T>(int total, int containerCount, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue, ContainerValue capacityType, int maxPerStorage = int.MaxValue) where T : notnull
	{
		if (containerCount <= 0)
		{
			return total;
		}
		using TempList<T> hasCapacity = TempList<T>.Alloc();
		for (int i = 0; i < containerCount; i++)
		{
			T container = containers[i];
			if (getContainerValue(container, capacityType) > 0)
			{
				hasCapacity.Add(container);
			}
		}
		while (total > 0 && hasCapacity.Count > 0)
		{
			if (total > hasCapacity.Count)
			{
				int perStorage = total / hasCapacity.Count;
				for (int j = 0; j < hasCapacity.Count; j++)
				{
					T container2 = hasCapacity[j];
					distributionResults.TryGetValue(container2, out var added);
					int capacity = Mathx.Min(maxPerStorage, getContainerValue(container2, capacityType));
					int toAdd = Mathx.Min(perStorage, capacity - added);
					AddQuantity(ref total, container2, distributionResults, toAdd, added);
					if (added >= capacity)
					{
						hasCapacity.RemoveAt(j--);
					}
				}
				continue;
			}
			for (int k = 0; k < containers.Count; k++)
			{
				if (total <= 0)
				{
					break;
				}
				T container3 = hasCapacity[k];
				AddQuantity(ref total, container3, distributionResults, 1);
			}
		}
		return total;
	}

	public static int DistributeRandomly<T>(int total, List<T> containers, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue, ContainerValue valueType, Rand rand) where T : notnull
	{
		using TempList<T> randomized = TempList<T>.Alloc(containers);
		rand.RandomizeOrder(randomized);
		return DistributeInOrder(total, randomized, distributionResults, getContainerValue, valueType);
	}

	public static int DistributeProportionally<T>(int total, List<T> containers, int containerCount, Dictionary<T, int> distributionResults, Func<T, ContainerValue, int> getContainerValue, ContainerValue capacityType, ContainerValue proportionType) where T : notnull
	{
		if (containerCount <= 0)
		{
			return total;
		}
		while (total > 0)
		{
			long totalProportionCapacity = 0L;
			for (int i = 0; i < containerCount; i++)
			{
				totalProportionCapacity += getContainerValue(containers[i], proportionType);
			}
			int prevTotal = total;
			for (int j = 0; j < containerCount; j++)
			{
				T container = containers[j];
				int proportionCapacity = getContainerValue(container, proportionType);
				if (proportionCapacity > 0)
				{
					int actualCapacity = getContainerValue(container, capacityType);
					float proportion = (float)proportionCapacity / (float)totalProportionCapacity;
					int amount = Mathx.Min((int)Mathx.Ceiling((float)total * proportion), actualCapacity);
					if (amount > 0)
					{
						AddQuantity(ref total, container, distributionResults, amount);
					}
					totalProportionCapacity -= proportionCapacity;
					if (total <= 0 || totalProportionCapacity <= 0)
					{
						return total;
					}
				}
			}
			if (total >= prevTotal)
			{
				break;
			}
		}
		return total;
	}

	private static TempList<T> GetSortedAscending<T>(List<T> containers, Func<T, ContainerValue, int> getSortValue, ContainerValue valueType)
	{
		TempList<T> sorted = TempList<T>.Alloc(containers);
		sorted.Sort((T a, T b) => getSortValue(a, valueType).CompareTo(getSortValue(b, valueType)));
		return sorted;
	}

	private static TempList<T> GetSortedDescending<T>(List<T> containers, Func<T, ContainerValue, int> getSortValue, ContainerValue valueType)
	{
		TempList<T> sorted = TempList<T>.Alloc(containers);
		sorted.Sort((T a, T b) => getSortValue(b, valueType).CompareTo(getSortValue(a, valueType)));
		return sorted;
	}

	private static void AddQuantity<T>(ref int total, T container, Dictionary<T, int> results, int quantity) where T : notnull
	{
		results.TryGetValue(container, out var distributed);
		distributed += quantity;
		results[container] = distributed;
		total -= quantity;
	}

	private static void AddQuantity<T>(ref int total, T container, Dictionary<T, int> results, int quantity, int currentDistributed) where T : notnull
	{
		currentDistributed += quantity;
		results[container] = currentDistributed;
		total -= quantity;
	}
}

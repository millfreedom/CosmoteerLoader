using System.Collections.Concurrent;
using System.Collections.Generic;
using Cosmoteer.Data;
using Halfling.Collections;

namespace Cosmoteer.Resources;

/// <summary>
/// Compares resource IDs to produce the desired ordering of resources.
/// </summary>
internal class ResourceIDComparer : IComparer<ID<ResourceRules>>
{
	private static readonly ConcurrentDictionary<ID<ResourceRules>, int> s_idIndexes = new ConcurrentDictionary<ID<ResourceRules>, int>();

	public static readonly ResourceIDComparer Instance = new ResourceIDComparer();

	private ResourceIDComparer()
	{
	}

	/// <summary>
	/// Compares the specified resource IDs.
	/// </summary>
	public int Compare(ID<ResourceRules> x, ID<ResourceRules> y)
	{
		return _GetIndex(x).CompareTo(_GetIndex(y));
		static int _GetIndex(ID<ResourceRules> id)
		{
			if (!s_idIndexes.TryGetValue(id, out var index))
			{
				s_idIndexes.TryAdd(id, index = GameApp.Rules.Resources.FindIndex((ResourceRules rr) => rr.ID == id));
			}
			return index;
		}
	}
}

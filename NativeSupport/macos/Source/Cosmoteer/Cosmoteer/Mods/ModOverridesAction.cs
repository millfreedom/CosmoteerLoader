using System;
using System.Collections.Generic;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// Overrides multiple values in a single group node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Overrides")]
internal class ModOverridesAction : ModAction
{
	[Serialize]
	public string OverrideIn;

	[Serialize]
	public Dictionary<string, OTNode> Overrides;

	[Serialize(Optional = true)]
	public bool CreateIfNotExisting;

	[Serialize(Optional = true)]
	public bool IgnoreIfNotExisting;

	/// <summary>
	/// Applies this action to the game.
	/// </summary>
	public override void ApplyAction(OTFile rulesFile)
	{
		IOTNode n;
		if (CreateIfNotExisting)
		{
			if (!rulesFile.TryFindAtPath(OverrideIn, out n))
			{
				n = rulesFile.MakeAtPath(OverrideIn);
				if (n is OTFile)
				{
					throw new InvalidOperationException("CreateIfNotExisting cannot be used if the path is a file root.");
				}
				n = OTGroupNode.Replace(n, (string[]?)null, (string[]?)null);
			}
		}
		else if (IgnoreIfNotExisting)
		{
			if (!rulesFile.TryFindAtPath(OverrideIn, out n))
			{
				return;
			}
		}
		else
		{
			n = rulesFile.FindAtPath(OverrideIn);
		}
		if (!(n is OTGroupNode overrideInNode))
		{
			throw new InvalidOperationException($"The node at path '{n}' must be a {{}} \"group\" node or file to use an Overrides action on it.");
		}
		foreach (var (key, node) in Overrides)
		{
			if (overrideInNode.LocalChildren.TryGetNode(key, out IOTGroupedNode existingNode))
			{
				OTReferenceNode.Replace(existingNode, node);
				continue;
			}
			IOTNode addedNode = overrideInNode.LocalChildren.Add(key + ";")[0];
			OTReferenceNode.Replace(addedNode, node);
		}
	}
}

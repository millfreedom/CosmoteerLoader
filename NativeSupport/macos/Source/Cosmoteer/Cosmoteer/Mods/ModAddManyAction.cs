using System;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// Adds multiple values to the game rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AddMany")]
internal class ModAddManyAction : ModAction
{
	[Serialize]
	public string AddTo;

	[Serialize]
	private OTNode[] ManyToAdd;

	[Serialize(Optional = true)]
	public int? Index;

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
			if (!rulesFile.TryFindAtPath(AddTo, out n))
			{
				n = rulesFile.MakeAtPath(AddTo);
				if (n is OTFile)
				{
					throw new InvalidOperationException("CreateIfNotExisting cannot be used if the path is a file root.");
				}
				n = OTListNode.Replace(n, 0, (string[]?)null);
			}
		}
		else if (IgnoreIfNotExisting)
		{
			if (!rulesFile.TryFindAtPath(AddTo, out n))
			{
				return;
			}
		}
		else
		{
			n = rulesFile.FindAtPath(AddTo);
		}
		if (!(n is OTListNode parent))
		{
			throw new InvalidOperationException($"The node at path '{n}' must be a [] \"list\" node to use an AddMany action on it.");
		}
		if (Index.HasValue)
		{
			for (int i = 0; i < ManyToAdd.Length; i++)
			{
				OTNode toAdd = ManyToAdd[i];
				IOTNode addedNode = parent.LocalChildren.Insert(Index.Value + i, "?")[0];
				OTReferenceNode.Replace(addedNode, toAdd);
			}
		}
		else
		{
			for (int j = 0; j < ManyToAdd.Length; j++)
			{
				OTNode toAdd2 = ManyToAdd[j];
				IOTNode addedNode2 = parent.LocalChildren.Add("?")[0];
				OTReferenceNode.Replace(addedNode2, toAdd2);
			}
		}
	}
}

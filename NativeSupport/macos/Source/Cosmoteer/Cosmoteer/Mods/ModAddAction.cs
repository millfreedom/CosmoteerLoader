using System;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// Adds a single value to the game rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Add")]
internal class ModAddAction : ModAction
{
	[Serialize]
	public string AddTo;

	[Serialize]
	public OTNode ToAdd;

	[Serialize(Optional = true)]
	public string? Name;

	[Serialize(Optional = true)]
	public int? Index;

	[Serialize(Optional = true)]
	public bool CreateIfNotExisting;

	[Serialize(Optional = true)]
	public bool IgnoreIfNotExisting;

	[Serialize(Optional = true)]
	public bool OnlyIfNotExisting;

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
				n = ((Name == null) ? ((OTParentNode)OTListNode.Replace(n, 0, (string[]?)null)) : ((OTParentNode)OTGroupNode.Replace(n, (string[]?)null, (string[]?)null)));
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
		if (!(n is OTParentNode parent))
		{
			throw new InvalidOperationException($"The node at path '{n}' must be a file, {{}} \"group\" node, or [] \"list\" node to use an Add action on it.");
		}
		if (!(parent is OTListNode) && Name == null)
		{
			throw new InvalidOperationException("You must specify the 'Name' of the data field to add when using an Add action on a file or {} \"group\" node.");
		}
		if (!OnlyIfNotExisting || Name == null || !parent.LocalChildren.Contains(Name))
		{
			string voidText = ((Name != null) ? (Name + ";") : "?");
			IOTNode addedNode = ((!Index.HasValue) ? parent.LocalChildren.Add(voidText)[0] : parent.LocalChildren.Insert(Index.Value, voidText)[0]);
			OTReferenceNode.Replace(addedNode, ToAdd);
		}
	}
}

using System;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// Removes multiple values from the game rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RemoveMany")]
internal class RemoveManyAction : ModAction
{
	[Serialize]
	public string[] RemoveMany;

	[Serialize(Optional = true)]
	public bool IgnoreIfNotExisting;

	/// <summary>
	/// Applies this action to the game.
	/// </summary>
	public override void ApplyAction(OTFile rulesFile)
	{
		string[] removeMany = RemoveMany;
		foreach (string remove in removeMany)
		{
			IOTNode removeNode;
			if (IgnoreIfNotExisting)
			{
				if (!rulesFile.TryFindAtPath(remove, out removeNode, dereferenceFinalNode: false))
				{
					continue;
				}
			}
			else
			{
				removeNode = rulesFile.FindAtPath(remove, dereferenceFinalNode: false);
			}
			if (removeNode.Parent == null)
			{
				throw new Exception("Attempting to remove node at path " + remove + " but that node is the root of a file.");
			}
			removeNode.Parent.LocalChildren.Remove(removeNode);
		}
	}
}

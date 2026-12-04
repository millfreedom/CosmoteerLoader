using System;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// Removes a single value from the game rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Remove")]
internal class ModRemoveAction : ModAction
{
	[Serialize]
	public string Remove;

	[Serialize(Optional = true)]
	public bool IgnoreIfNotExisting;

	/// <summary>
	/// Applies this action to the game.
	/// </summary>
	public override void ApplyAction(OTFile rulesFile)
	{
		IOTNode removeNode;
		if (IgnoreIfNotExisting)
		{
			if (!rulesFile.TryFindAtPath(Remove, out removeNode, dereferenceFinalNode: false))
			{
				return;
			}
		}
		else
		{
			removeNode = rulesFile.FindAtPath(Remove, dereferenceFinalNode: false);
		}
		if (removeNode.Parent == null)
		{
			throw new Exception("Attempting to remove node at path " + Remove + " but that node is the root of a file.");
		}
		removeNode.Parent.LocalChildren.Remove(removeNode);
	}
}

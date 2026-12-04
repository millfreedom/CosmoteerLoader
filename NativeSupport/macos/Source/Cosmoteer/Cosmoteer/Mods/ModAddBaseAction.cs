using System;
using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// Adds a base group or list to the inheritance list of an existing group or list.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AddBase")]
internal class ModAddBaseAction : ModAction
{
	[Serialize]
	public string AddBaseTo;

	[Serialize]
	public OTNode BaseToAdd;

	[Serialize(Optional = true)]
	public int? Index;

	[Serialize(Optional = true)]
	public bool IgnoreIfNotExisting;

	/// <summary>
	/// Applies this action to the game.
	/// </summary>
	public override void ApplyAction(OTFile rulesFile)
	{
		IOTNode n;
		if (IgnoreIfNotExisting)
		{
			if (!rulesFile.TryFindAtPath(AddBaseTo, out n))
			{
				return;
			}
		}
		else
		{
			n = rulesFile.FindAtPath(AddBaseTo);
		}
		OTInheritanceListNode list = (n as OTGroupNodeEx)?.InheritanceList ?? (n as OTListNodeEx)?.InheritanceList;
		if (list == null)
		{
			throw new InvalidOperationException($"The node at path '{n}' must be a {{}} \"group\" node or [] \"list\" node.");
		}
		string text = BaseToAdd.PathWithFile;
		if (Index.HasValue)
		{
			list.LocalChildren.Insert(Index.Value, text);
		}
		else
		{
			list.LocalChildren.Add(text);
		}
	}
}

using Halfling.ObjectText;
using Halfling.Serialization;

namespace Cosmoteer.Mods;

/// <summary>
/// Replaces a single value in the game rules with a new value.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Replace")]
internal class ModReplaceAction : ModAction
{
	[Serialize]
	public string Replace;

	[Serialize]
	public OTNode With;

	[Serialize(Optional = true)]
	public bool IgnoreIfNotExisting;

	/// <summary>
	/// Applies this action to the game.
	/// </summary>
	public override void ApplyAction(OTFile rulesFile)
	{
		IOTNode replaceNode;
		if (IgnoreIfNotExisting)
		{
			if (!rulesFile.TryFindAtPath(Replace, out replaceNode, dereferenceFinalNode: false))
			{
				return;
			}
		}
		else
		{
			replaceNode = rulesFile.FindAtPath(Replace, dereferenceFinalNode: false);
		}
		OTReferenceNode.Replace(replaceNode, With);
	}
}

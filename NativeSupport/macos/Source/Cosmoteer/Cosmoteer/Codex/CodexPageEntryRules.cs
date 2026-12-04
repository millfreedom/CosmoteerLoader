using Cosmoteer.Localization;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Codex;

/// <summary>
/// Stores rules for a single text and/or image entry on a codex page.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CodexPageEntryRules
{
	[Serialize(Optional = true)]
	public ISprite? Image;

	[Serialize(Optional = true)]
	public KeyString? TextKey;
}

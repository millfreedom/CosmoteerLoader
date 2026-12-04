using System.Collections.Generic;
using System.Linq;
using Halfling.Audio;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Codex;

/// <summary>
/// Stores the rules for all of the game's codex.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CodexRules
{
	[Serialize]
	public CodexPageRules[] CodexPages;

	[Serialize]
	public ISoundEffect NewTutorialSound;

	[Serialize]
	public HashSet<string> TipsRequiredTutorials;

	public List<CodexPageRules> Tips { get; }

	[GenericConstructor]
	public CodexRules(GenericSerialReader reader, ProgressTracker pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		Tips = new List<CodexPageRules>(CodexPages.Where((CodexPageRules p) => p.IsTip));
	}
}

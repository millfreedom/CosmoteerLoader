using System;

namespace Cosmoteer.Resources;

/// <summary>
/// Flags that indicate the current state of a nugget.
/// </summary>
[Flags]
internal enum NuggetFlags
{
	None = 0,
	BelongsToPlayer = 1
}

using System;

namespace Cosmoteer.Codex;

/// <summary>
/// Describes the state of a particular codex page.
/// </summary>
[Flags]
internal enum CodexPageState
{
	/// <summary>
	/// The codex page has been shown to the player.
	/// </summary>
	Shown = 1,
	/// <summary>
	/// The codex page has been seen by the player.
	/// </summary>
	Seen = 2,
	/// <summary>
	/// The codex page has been hidden by the player.
	/// </summary>
	Hidden = 4,
	/// <summary>
	/// The codex page has had its on seen played
	/// </summary>
	OnSeenPlayed = 8,
	/// <summary>
	/// The codex page has not been seen, shown, or hidden.
	/// (This value is needed for backwards-compatibility with old settings files.)
	/// </summary>
	NotShown = 0
}

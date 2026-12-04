using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Scripting;
using Halfling.Serialization;

namespace Cosmoteer.Codex;

/// <summary>
/// Stores rules for a single codex page.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CodexPageRules
{
	[Serialize]
	public string ID;

	[Serialize]
	public KeyString TitleKey;

	[Serialize]
	public KeyString TabNameKey;

	[Serialize(Optional = true)]
	public ScriptFunc<CodexConditionContext, bool>? ShowCondition;

	[Serialize(Optional = true)]
	public ScriptFunc<CodexConditionContext, bool>? TempShowCondition;

	[Serialize(Optional = true)]
	public ScriptAction<CodexOnSeenContext>? OnSeen;

	[Serialize(Optional = true)]
	public bool AutoOpen;

	[Serialize(Optional = true)]
	public bool AutoPause;

	[Serialize(Optional = true)]
	public bool IsTip;

	[Serialize(Optional = true)]
	public bool CenterScreen;

	[Serialize]
	public CodexPageEntryRules[] Entries;

	/// <summary>
	/// Gets or sets whether this codex page has been shown to the player.
	/// </summary>
	public bool IsShown
	{
		get
		{
			if (Settings.CodexPageStates.TryGetValue(ID, out var tps))
			{
				return (tps & CodexPageState.Shown) != 0;
			}
			return false;
		}
		set
		{
			Settings.CodexPageStates.TryGetValue(ID, out var tps);
			tps = ((!value) ? (tps & ~CodexPageState.Shown) : (tps | CodexPageState.Shown));
			Settings.CodexPageStates[ID] = tps;
		}
	}

	/// <summary>
	/// Gets whether this codex page is being temporarily shown to the player.
	/// </summary>
	public bool IsTemporarilyShown { get; private set; }

	/// <summary>
	/// Gets or sets whether this codex page has been seen by the player.
	/// </summary>
	public bool IsSeen
	{
		get
		{
			if (Settings.CodexPageStates.TryGetValue(ID, out var tps))
			{
				return (tps & CodexPageState.Seen) != 0;
			}
			return false;
		}
		set
		{
			if (value)
			{
				TryCallOnSeenScript();
			}
			bool wasSeen = IsSeen;
			Settings.CodexPageStates.TryGetValue(ID, out var tps);
			tps = ((!value) ? (tps & ~CodexPageState.Seen) : (tps | CodexPageState.Seen));
			Settings.CodexPageStates[ID] = tps;
		}
	}

	/// <summary>
	/// Gets or sets whether this codex page has been hidden by the player.
	/// </summary>
	public bool IsHidden
	{
		get
		{
			if (Settings.CodexPageStates.TryGetValue(ID, out var tps))
			{
				return (tps & CodexPageState.Hidden) != 0;
			}
			return false;
		}
		set
		{
			Settings.CodexPageStates.TryGetValue(ID, out var tps);
			tps = ((!value) ? (tps & ~CodexPageState.Hidden) : (tps | CodexPageState.Hidden));
			Settings.CodexPageStates[ID] = tps;
			if (value)
			{
				TryCallOnSeenScript();
			}
		}
	}

	/// <summary>
	/// Gets whether a button for this codex page should be shown on the in-game GUI.
	/// </summary>
	public bool IsVisible
	{
		get
		{
			if (IsShown || IsTemporarilyShown)
			{
				return !IsHidden;
			}
			return false;
		}
	}

	/// <summary>
	/// Updates this codex page's state according to its condition and the state of the specified game.
	/// </summary>
	public void UpdateState(GameRoot? game)
	{
		if (game == null || IsShown || (ShowCondition == null && TempShowCondition == null))
		{
			return;
		}
		CodexConditionContext context = new CodexConditionContext(game);
		if (ShowCondition != null && ShowCondition.Invoke(context))
		{
			IsShown = true;
			if (AutoPause)
			{
				game.NetManager.EnqueueInput(new MPSetPausedInput(paused: true));
			}
		}
		if (TempShowCondition != null)
		{
			IsTemporarilyShown = TempShowCondition.Invoke(context);
		}
	}

	public void TryCallOnSeenScript()
	{
		Settings.CodexPageStates.TryGetValue(ID, out var tps);
		if ((tps & CodexPageState.OnSeenPlayed) == 0 && OnSeen != null)
		{
			if ((tps & CodexPageState.Seen) == 0)
			{
				OnSeen.Invoke(default);
			}
			tps |= CodexPageState.OnSeenPlayed;
		}
	}
}

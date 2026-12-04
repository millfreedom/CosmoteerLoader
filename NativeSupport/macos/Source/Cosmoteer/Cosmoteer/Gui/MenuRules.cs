using System;
using Cosmoteer.Generators.Names;
using Cosmoteer.Ships;
using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Gui;

/// <summary>
/// Stores general menu rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MenuRules
{
	[Serialize]
	public MenuBackgroundRules[] MainMenuBackgrounds;

	[Serialize]
	public MenuBackgroundRules CreditsBackground;

	[Serialize]
	public ShipFile LogoShip;

	[Serialize]
	public Sound MasterVolumeAdjustSound;

	[Serialize]
	public Sound EffectsVolumeAdjustSound;

	[Serialize]
	public Sound InterfaceVolumeAdjustSound;

	[Serialize]
	public ISoundEffect CountdownBeepSound;

	[Serialize]
	public ISoundEffect ChatMessageSound;

	[Serialize(Optional = true)]
	public ISoundEffect? LogoShipFlyInSound;

	[Serialize(Optional = true)]
	public ISoundEffect? LogoShipFlyOutSound;

	[Serialize]
	public ISoundEffect MultiplayerJoinedSound;

	[Serialize]
	public ISoundEffect MultiplayerLeftSound;

	[Serialize]
	public float LogoShipFlyOutDelay;

	[Serialize]
	public ISprite ShipColorSprite;

	[Serialize]
	public ISprite PlayerInGameSprite;

	[Serialize]
	public ISprite ContinueGameIcon;

	[Serialize]
	public ISprite NewGameIcon;

	[Serialize]
	public ISprite LoadGameIcon;

	[Serialize]
	public ISprite MultiplayerIcon;

	[Serialize]
	public ISprite ExitIcon;

	[Serialize]
	public ISprite NewsIcon;

	[Serialize]
	public ISprite SettingsIcon;

	[Serialize]
	public ISprite ModsIcon;

	[Serialize]
	public ISprite ShipLibraryIcon;

	[Serialize]
	public ISprite CodexIcon;

	[Serialize]
	public ISprite RoadmapIcon;

	[Serialize]
	public ISprite CommunityIcon;

	[Serialize]
	public ISprite FeedbackIcon;

	[Serialize]
	public ISprite CreditsIcon;

	[Serialize]
	public ISprite DiscordIcon;

	[Serialize]
	public ISprite SteamIcon;

	[Serialize]
	public ISprite RedditIcon;

	[Serialize]
	public ISprite BackIcon;

	[Serialize]
	public ISprite OnlineIcon;

	[Serialize]
	public ISprite LanIcon;

	[Serialize]
	public ISprite DirectConnectIcon;

	[Serialize]
	public ISprite SearchIcon;

	[Serialize]
	public ISprite LockIcon;

	[Serialize]
	public ISprite HostIcon;

	[Serialize]
	public ISprite AiIcon;

	[Serialize]
	public ISprite ObserverIcon;

	[Serialize]
	public ISprite DisconnectedIcon;

	[Serialize]
	public ISprite WaitingIcon;

	[Serialize]
	public ISprite RefreshIcon;

	[Serialize]
	public ISprite InCommsIcon;

	[Serialize]
	public ISprite Spinner;

	[Serialize]
	public Angle SpinnerSpeed;

	[Serialize]
	public LatencyLevel[] LatencyLevels;

	[Serialize]
	public NameGenerator LobbyNameGenerator;

	/// <summary>
	/// Returns the LatencyLevel that corresponds to the specified latency.
	/// </summary>
	public LatencyLevel GetLatencyLevel(Time latency)
	{
		LatencyLevel[] latencyLevels = LatencyLevels;
		foreach (LatencyLevel ll in latencyLevels)
		{
			if (latency <= ll.MaxLatency)
			{
				return ll;
			}
		}
		throw new Exception("Unable to determine latency level.");
	}
}

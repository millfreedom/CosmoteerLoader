using System;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;

namespace Cosmoteer.Modes;

/// <summary>
/// An attribute that should be attached to MPModeConfigGui sub-classes so that they are listed
/// as options in the multiplayer game setup screen.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
internal class MPGameModeConfigAttribute : Attribute
{
	/// <summary>
	/// Gets or sets the ID of this game mode.
	/// </summary>
	public string ID { get; }

	/// <summary>
	/// Gets the name of the game mode.
	/// </summary>
	public KeyString NameKey { get; }

	/// <summary>
	/// Gets the description of the game mode.
	/// </summary>
	public KeyString DescriptionKey { get; }

	/// <summary>
	/// Gets or sets the order in which this mode should be sorted with the other modes
	/// </summary>
	public int SortOrder { get; set; }

	/// <summary>
	/// Gets or sets the lobby type that this game mode falls under
	/// </summary>
	public LobbyType LobbyType { get; set; }

	/// <summary>
	/// Creates a MPGameModeConfigAttribute.
	/// </summary>
	public MPGameModeConfigAttribute(string id, string nameKey, string descriptionKey, LobbyType lobbyType)
	{
		ID = id;
		NameKey = new KeyString(nameKey);
		DescriptionKey = new KeyString(descriptionKey);
		LobbyType = lobbyType;
	}
}

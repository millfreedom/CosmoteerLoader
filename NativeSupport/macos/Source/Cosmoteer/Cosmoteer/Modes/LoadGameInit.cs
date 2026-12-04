using System;
using System.Collections.Generic;
using System.IO;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling;
using Halfling.IO;
using Halfling.Serialization;

namespace Cosmoteer.Modes;

/// <summary>
/// Contains initialization data for loading a game from an array of bytes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "LoadGame")]
internal class LoadGameInit : GameInit
{
	private readonly AbsolutePath? LoadGamePath;

	[Serialize]
	public byte[]? GameData;

	/// <summary>
	/// Gets whether this is a team-based game.
	/// </summary>
	public override bool HasTeams => false;

	/// <summary>
	/// Initializes a new MPLoadGameInit.
	/// </summary>
	public LoadGameInit(List<MPPlayerInit>? mpPlayers, byte[] gameData, AbsolutePath? loadGamePath = null)
		: base(mpPlayers, 0uL)
	{
		if (gameData == null)
		{
			throw new ArgumentNullException("gameData");
		}
		GameData = gameData;
		LoadGamePath = loadGamePath;
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public override GameRoot CreateGame(NetManagerFactory netManager)
	{
		MemoryStream ms = new MemoryStream(GameData);
		GameRoot ret;
		using (DataStack.PushStackFrame((GameInit)this))
		{
			ret = GameRoot.Load(ms, netManager, paused: true, LoadGamePath);
			ret.Pushing += _OnPushing;
			return ret;
		}
		void _OnPushing(object? sender, EventArgs eventArgs)
		{
			GameData = null;
			ret.Pushing -= _OnPushing;
		}
	}
}

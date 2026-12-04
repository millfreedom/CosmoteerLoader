using Cosmoteer.GalaxyMap;
using Halfling;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Sets the current destination map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "SetDestinationMapNode")]
internal class MPSetDestinationMapNodeInput : MPInput
{
	/// <summary>
	/// The new destination map node, or null if there should be no destination.
	/// </summary>
	[Serialize]
	public MapNode? Node { get; private set; }

	/// <summary>
	/// Gets or sets whether a sound effect will be played on the local computer when this input is enqueued. The sound will be the first command's issue sound.
	/// </summary>
	public bool PlayLocalSound { get; }

	/// <summary>
	/// Creates a new MPSetDestinationMapNodeInput.
	/// </summary>
	public MPSetDestinationMapNodeInput(MapNode? node, bool playLocalSound)
	{
		Node = node;
		PlayLocalSound = playLocalSound;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		game.DestinationMapNode = new MPValue<MapNode>(Node, game.DestinationMapNode.Confirmed);
		if (PlayLocalSound)
		{
			App.Audio.Play(GameApp.Rules.Game.GameGui.PlotCourseGalaxySound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		game.DestinationMapNode = new MPValue<MapNode>(Node);
	}
}

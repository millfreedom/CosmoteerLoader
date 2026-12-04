using Halfling.Audio;
using Halfling.ObjectText;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.ObjectText;
using Halfling.Timing;

namespace Cosmoteer.Music;

/// <summary>
/// Stores rules related to the game music.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class MusicRules
{
	[Serialize]
	public MusicTrackRules RootTrack;

	[Serialize]
	public Time BufferTime;

	[Serialize]
	public float MenuZoom;

	[Serialize]
	public int ChannelCount;

	[Serialize]
	public int Frequency;

	public readonly string DeserializePath;

	/// <summary>
	/// Reads the MusicRules from the specified node.
	/// </summary>
	[ObjectTextConstructor]
	public MusicRules(ObjectTextSerializer s, IOTNode node, ProgressTracker? pt)
	{
		DeserializePath = node.PathWithFile;
		SoundStream.SetFactoryForExtension("music", (string path) => new OggVorbisSoundStream(path));
		ThreadedTaskQueue taskQueue = new ThreadedTaskQueue(1);
		using (SerialState state = SerialState.BeginOperation())
		{
			state.SetCustomObject(taskQueue);
			s.ReflectiveRead(node, this, forceNoOption: false, pt);
		}
		taskQueue.Post((ThreadedTaskQueue tq) =>
		{
			tq.Dispose(wait: false);
		});
	}
}

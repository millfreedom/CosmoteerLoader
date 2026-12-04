using System.Threading.Tasks;
using Halfling.Audio;
using Halfling.IO;
using Halfling.Performance;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Music;

/// <summary>
/// Stores rules for a music track that simply reads from a single audio file.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "File")]
[TrackMultipleReferences]
internal class MusicFileTrackRules : MusicTrackRules
{
	private readonly Task<long> _byteLength;

	[Serialize]
	public AbsolutePath File;

	/// <summary>
	/// Gets the length of the audio in bytes.
	/// Use this instead of the stream length because computing the length can take a "long" time and cause hitches.
	/// </summary>
	public long ByteLength => _byteLength.Result;

	/// <summary>
	/// Reads a MusicFileTrackRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public MusicFileTrackRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
		SoundStream stream = SoundStream.FromFile(File);
		_byteLength = SerialState.CurrentOperation.GetCustomObject<ThreadedTaskQueue>().Run((ThreadedTaskQueue _) =>
		{
			long length = stream.Length;
			stream.Close();
			return length;
		});
	}

	/// <summary>
	/// Creates a MusicTrack instance that uses these rules.
	/// </summary>
	public override MusicTrack CreateMusicTrack(MusicParameters parameters, int channelCount, int frequency)
	{
		return new MusicFileTrack(this, channelCount, frequency);
	}

	/// <summary>
	/// Returns the default name to display in the music debugger if this track does not specified a name.
	/// </summary>
	public override string GetDefaultDebugName()
	{
		return File.Filename;
	}
}

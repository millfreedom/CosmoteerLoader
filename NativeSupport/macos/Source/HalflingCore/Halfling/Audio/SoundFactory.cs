using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Halfling.Collections;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Audio;

/// <summary>
/// Creates, loads, and tracks all of the Sound objects.
/// </summary>
public abstract class SoundFactory : IEnumerable<Sound>, IEnumerable, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// The key used to lookup sounds within the _sounds dictionary.
	/// </summary>
	private readonly struct SoundKey : IEquatable<SoundKey>
	{
		private readonly AbsolutePath? _filePath;

		private readonly StreamingMode _streamingMode;

		public SoundKey(AbsolutePath filePath, StreamingMode streamingMode)
		{
			_filePath = filePath;
			_streamingMode = streamingMode;
		}

		public SoundKey(Sound sound)
		{
			_filePath = sound.CreateParams.FilePath;
			_streamingMode = sound.CreateParams.StreamingMode;
		}

		public bool Equals(SoundKey other)
		{
			if (object.Equals(_filePath, other._filePath))
			{
				return _streamingMode == other._streamingMode;
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is SoundKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(_filePath, (int)_streamingMode);
		}
	}

	private readonly Dictionary<SoundKey, WeakCollection<Sound>> _sounds = new Dictionary<SoundKey, WeakCollection<Sound>>();

	/// <summary>
	/// Gets or sets the default streaming mode to use when the 'streamingMode' parameter is null.
	/// </summary>
	public StreamingMode DefaultStreamingMode { get; set; }

	/// <summary>
	/// Gets or sets the default streaming configuration to use when the 'streamingConfig' parameter is null.
	/// </summary>
	public StreamingSoundConfig DefaultStreamingConfig { get; set; } = new StreamingSoundConfig(1f, 4);

	/// <summary>
	/// Gets or sets the default value to use when the 'useExisting' parameter of SoundFactory.Load() is null.
	/// </summary>
	public bool DefaultUseExisting { get; set; } = true;

	/// <summary>
	/// Gets or sets the default value to use when the 'hotReload' parameter of SoundFactory.Load() is null.
	/// </summary>
	public bool DefaultHotReload { get; set; }

	/// <summary>
	/// Gets or sets the CustomSoundLoader delegate that, if not null, will be used to load sounds from files.
	/// </summary>
	public CustomSoundLoader? CustomSoundLoader { get; set; }

	/// <summary>
	/// Loads a sound from the file at the specified path.
	/// </summary>
	/// <param name="streamingMode">Whether the sound should be streamed as it is played rather than loaded into memory in its entirety.</param>
	/// <param name="streamingConfig">The configuration info for sound streaming, or null to use the default configuration. (Not applicable if the sound is not a streaming sound.)</param>
	/// <param name="useExisting">If true and there is an existing sound loaded with identical parameters, that existing sound will be returned instead of loading a new one.</param>
	[return: NotNullIfNotNull("filepath")]
	public Sound? Load(string? filepath, StreamingMode? streamingMode = null, StreamingSoundConfig? streamingConfig = null, bool? useExisting = null, bool? hotReload = null)
	{
		StreamingMode mode = streamingMode ?? DefaultStreamingMode;
		if (!Enum.IsDefined(mode))
		{
			throw new InvalidEnumArgumentException("streamingMode", (int)mode, typeof(StreamingMode));
		}
		if (filepath == null)
		{
			return null;
		}
		AbsolutePath path = new AbsolutePath(filepath);
		WeakCollection<Sound> collection;
		lock (_sounds)
		{
			SoundKey key = new SoundKey(path, mode);
			if (!_sounds.TryGetValue(key, out collection))
			{
				_sounds.Add(key, collection = new WeakCollection<Sound>());
			}
		}
		lock (collection)
		{
			if (useExisting ?? DefaultUseExisting)
			{
				Sound existing = collection.FirstOrDefault();
				if (existing != null)
				{
					return existing;
				}
			}
			SoundStream stream = CustomSoundLoader?.Invoke(filepath) ?? SoundStream.FromFile(filepath);
			Sound ret = CreateSound(stream, ownsStream: true, path, ref mode, streamingConfig ?? DefaultStreamingConfig);
			if ((hotReload ?? DefaultHotReload) && ret.CreateParams.FilePath != null && mode == StreamingMode.None)
			{
				SetupHotReloading(ret);
			}
			collection.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Creates a Sound from the specified SoundStream.
	/// </summary>
	/// <param name="stream">The stream from which the sound waveform data will be read. If the sound is a streaming sound, then this stream must not be closed as long as there are any sound instances of it playing.</param>
	/// <param name="ownsStream">If true, the returned sound will close the specified stream once the stream is no longer needed.</param>
	/// <param name="streamingMode">Whether the sound should be streamed as it is played rather than loaded into memory in its entirety.</param>
	/// <param name="streamingConfig">The configuration info for sound streaming, or null to use the default configuration. (Not applicable if the sound is not a streaming sound.)</param>
	[return: NotNullIfNotNull("stream")]
	public Sound? Create(SoundStream? stream, bool ownsStream, StreamingMode? streamingMode = null, StreamingSoundConfig? streamingConfig = null)
	{
		StreamingMode mode = streamingMode ?? DefaultStreamingMode;
		if (!Enum.IsDefined(mode))
		{
			throw new InvalidEnumArgumentException("streamingMode", (int)mode, typeof(StreamingMode));
		}
		if (stream == null)
		{
			return null;
		}
		Sound ret = CreateSound(stream, ownsStream, null, ref mode, streamingConfig ?? DefaultStreamingConfig);
		WeakCollection<Sound> collection;
		lock (_sounds)
		{
			SoundKey key = new SoundKey(ret);
			if (!_sounds.TryGetValue(key, out collection))
			{
				_sounds.Add(key, collection = new WeakCollection<Sound>());
			}
		}
		lock (collection)
		{
			collection.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing sounds.
	/// Note that this SoundFactory does not keep strong references to sounds
	/// and thus sounds may be garbage collected if not referenced anywhere else.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing sounds.
	/// Note that this SoundFactory does not keep strong references to sounds
	/// and thus sounds may be garbage collected if not referenced anywhere else.
	/// </summary>
	public IEnumerator<Sound> GetEnumerator()
	{
		lock (_sounds)
		{
			TempList<SoundKey> toRemove = null;
			foreach (var (key, collection) in _sounds)
			{
				bool empty = true;
				lock (collection)
				{
					foreach (Sound item in collection)
					{
						yield return item;
						empty = false;
					}
					if (empty)
					{
						collection.Dispose();
						if (toRemove == null)
						{
							toRemove = TempList<SoundKey>.Alloc();
						}
						toRemove.Add(key);
					}
				}
			}
			if (toRemove == null)
			{
				yield break;
			}
			foreach (SoundKey key2 in toRemove)
			{
				_sounds.Remove(key2);
			}
			toRemove.Dispose();
		}
	}

	/// <summary>
	/// Gets whether this SoundManager can serialize the specified type.
	/// </summary>
	bool IBaseSerializer<ObjectTextSerializer, IOTNode>.CanWrite(Type type)
	{
		return typeof(Sound).IsAssignableFrom(type);
	}

	/// <summary>
	/// Writes the specified Sound to the specified ObjectText node.
	/// </summary>
	void IBaseSerializer<ObjectTextSerializer, IOTNode>.Write(ObjectTextSerializer s, IOTNode node, object? obj, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		Sound so = (Sound)obj;
		string path = ((so != null) ? ((string?)so.CreateParams.FilePath) : "");
		if (path == null)
		{
			throw new SerializeException("Cannot serialize the path of a sound that was not originally created from a file.");
		}
		if (node is OTFieldNode && (so == null || so.CreateParams.StreamingMode == StreamingMode.Auto))
		{
			s.Write(node, (FilePath?)path);
			return;
		}
		OTGroupNode g = (node as OTGroupNode) ?? OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		if (path != "" || s.HasPath(g, "File"))
		{
			s.WriteToPath(g, "File", (FilePath?)path);
		}
		if (so != null && (so.CreateParams.StreamingMode != StreamingMode.Auto || s.HasPath(g, "StreamingMode")))
		{
			s.WriteToPath(g, "StreamingMode", so.CreateParams.StreamingMode);
		}
	}

	/// <summary>
	/// Gets whether this SoundManager can deserialize the specified type.
	/// </summary>
	bool IBaseDeserializer<ObjectTextSerializer, IOTNode>.CanRead(Type type)
	{
		return type == typeof(Sound);
	}

	/// <summary>
	/// Deserializes a Sound from an ObjectText node.
	/// </summary>
	object? IBaseDeserializer<ObjectTextSerializer, IOTNode>.Read(ObjectTextSerializer s, IOTNode node, Type type, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (s == null)
		{
			throw new ArgumentNullException("s");
		}
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		AbsolutePath path = null;
		StreamingMode? streamingMode = null;
		if (node is OTFieldNode)
		{
			string str = s.Read<string>(node);
			if (str != "")
			{
				path = s.Read<AbsolutePath>(node);
			}
		}
		else
		{
			OTGroupNode g = (OTGroupNode)node;
			if (s.TryReadFromPath<string>(g, "File", out var file) && file != "")
			{
				path = s.ReadFromPath<AbsolutePath>(g, "File");
			}
			s.TryReadFromPath<StreamingMode?>(g, "StreamingMode", out streamingMode);
		}
		return Load(path, streamingMode);
	}

	/// <summary>
	/// Creates a Sound from the specified SoundStream.
	/// </summary>
	protected abstract Sound CreateSound(SoundStream stream, bool ownsStream, AbsolutePath? filepath, ref StreamingMode streamingMode, StreamingSoundConfig streamingConfig);

	/// <summary>
	/// Sets up source sound modification detection and reloading for the specified sound.
	/// </summary>
	private void SetupHotReloading(Sound sound)
	{
		WeakReference<Sound> wr = new WeakReference<Sound>(sound);
		AbsolutePath path = sound.CreateParams.FilePath;
		AbsolutePath watchPath = new AbsolutePath(App.Platform?.ResolveAssetPath(path) ?? path);
		FileChangeWatcher.Subscribe(watchPath, _OnHotReloadChangeDetected);
		void _OnHotReloadChangeDetected(object sender, FileSystemEventArgs e)
		{
			if (!wr.TryGetTarget(out Sound s))
			{
				FileChangeWatcher.Unsubscribe(watchPath, _OnHotReloadChangeDetected);
			}
			else
			{
				Thread.Sleep(500);
				App.Director.ExecuteOnMainThread(() =>
				{
					while (App.Director.PeekState() is OneButtonDialog oneButtonDialog && oneButtonDialog.RootWidget.UserData == s)
					{
						App.Director.PopState(oneButtonDialog);
					}
					SoundStream soundStream = null;
					try
					{
						soundStream = CustomSoundLoader?.Invoke(path) ?? SoundStream.FromFile(path);
					}
					catch (Exception ex)
					{
						OneButtonDialog oneButtonDialog2 = new OneButtonDialog(ex.Message);
						oneButtonDialog2.RootWidget.UserData = s;
						App.Director.PushState(oneButtonDialog2);
					}
					if (soundStream != null)
					{
						s.Reload(soundStream);
					}
				});
			}
		}
	}
}

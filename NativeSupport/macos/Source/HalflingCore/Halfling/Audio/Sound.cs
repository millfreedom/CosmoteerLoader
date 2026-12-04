using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// Represents a sound in memory that can be played back to the user.
/// </summary>
[TrackMultipleReferences]
public abstract class Sound : ISoundEffect, IDisposable, IEditable, IReadOnlyList<Sound>, IEnumerable<Sound>, IEnumerable, IReadOnlyCollection<Sound>
{
	/// <summary>
	/// Stores the parameters that were passed in to the sound during creation.
	/// </summary>
	public class CreationParameters : IEquatable<CreationParameters>
	{
		/// <summary>
		/// Gets the file path from which this Sound was loaded.
		/// Returns null if the sound was not created from a file.
		/// </summary>
		public AbsolutePath? FilePath { get; }

		/// <summary>
		/// Gets the streaming mode that was specified when this sound was created.
		/// </summary>
		public StreamingMode StreamingMode { get; }

		/// <summary>
		/// Creates a new CreationParameters object.
		/// </summary>
		public CreationParameters(AbsolutePath? filePath, StreamingMode streamingMode)
		{
			FilePath = filePath;
			StreamingMode = streamingMode;
		}

		/// <summary>
		/// Returns whether this this CreationParameters is equal to the specified other CreationParameters.
		/// </summary>
		public bool Equals(CreationParameters? other)
		{
			if ((object)other == null)
			{
				return false;
			}
			if ((object)this == other)
			{
				return true;
			}
			if (object.Equals(FilePath, other.FilePath))
			{
				return StreamingMode == other.StreamingMode;
			}
			return false;
		}

		/// <summary>
		/// Returns whether this this CreationParameters is equal to the specified object.
		/// </summary>
		public override bool Equals(object? obj)
		{
			if (obj == null)
			{
				return false;
			}
			if (this == obj)
			{
				return true;
			}
			if (obj.GetType() != GetType())
			{
				return false;
			}
			return Equals((CreationParameters)obj);
		}

		/// <summary>
		/// Returns the hash code for this CreationParameters object.
		/// </summary>
		public override int GetHashCode()
		{
			return ((FilePath?.GetHashCode() ?? 0) * 397) ^ (int)StreamingMode;
		}

		/// <summary>
		/// Returns whether the specified CreationParameters objects are equal.
		/// </summary>
		public static bool operator ==(CreationParameters? left, CreationParameters? right)
		{
			return object.Equals(left, right);
		}

		/// <summary>
		/// Returns whether the specified CreationParameters objects are equal.
		/// </summary>
		public static bool operator !=(CreationParameters? left, CreationParameters? right)
		{
			return !object.Equals(left, right);
		}
	}

	/// <summary>
	/// Gets a collection containing this Sound.
	/// </summary>
	IReadOnlyList<Sound> ISoundEffect.Sounds => this;

	/// <summary>
	/// Returns 1.0.
	/// </summary>
	Range<float> ISoundEffect.VolumeRange => 1f;

	/// <summary>
	/// Returns 1.0.
	/// </summary>
	Range<float> ISoundEffect.SpeedRange => 1f;

	/// <summary>
	/// Returns 0.0.
	/// </summary>
	Range<Time> ISoundEffect.StartRange => Time.Zero;

	/// <summary>
	/// Returns null.
	/// </summary>
	FilterParams? ISoundEffect.Filter => null;

	/// <summary>
	/// Gets the duration of this sound.
	/// </summary>
	public abstract Time Duration { get; }

	/// <summary>
	/// Gets the parameters that were used to create this Sound.
	/// </summary>
	public CreationParameters CreateParams { get; }

	int IReadOnlyCollection<Sound>.Count => 1;

	Sound IReadOnlyList<Sound>.this[int index] => this;

	/// <summary>
	/// Initializes this Sound.
	/// </summary>
	protected Sound(CreationParameters createParams)
	{
		if (createParams == null)
		{
			throw new ArgumentNullException("createParams");
		}
		CreateParams = createParams;
	}

	/// <summary>
	/// Releases the audio memory allocated by this Sound.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	/// <summary>
	/// Releases the audio memory allocated by this Sound.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Reloads the sound data from the specified stream.
	/// </summary>
	public abstract void Reload(SoundStream stream);

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.ExpandableBelowOrPopout;
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		using (gui.InlineLabelLayout("Duration"))
		{
			gui.Label($"{Duration:.00} seconds", QuickWidgetModifiers.TextAlignLeft);
		}
		if (gui.Button("PREVIEW"))
		{
			App.Audio.Play(this);
		}
		return this;
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		yield return this;
	}

	IEnumerator<Sound> IEnumerable<Sound>.GetEnumerator()
	{
		yield return this;
	}
}

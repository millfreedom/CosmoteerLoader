using System;
using System.Collections.Generic;
using Halfling.Collections;
using Halfling.Developer.Editing;

namespace Halfling.Audio;

/// <summary>
/// Contains a list of currently-playing sound instances as well as adjustements and commands that affect all of those instances.
/// </summary>
[ReflectiveEditing(Explicit = true)]
public abstract class AudioGroup : IDisposable, IAudioFilterable
{
	private readonly WeakCollection<AudioGroup> _subGroupsThreaded = new WeakCollection<AudioGroup>();

	private readonly List<SoundInstance> _instancesThreaded = new List<SoundInstance>();

	/// <summary>
	/// Gets or sets the name of this AudioGroup.
	/// </summary>
	[Editable]
	public string? Name { get; set; }

	/// <summary>
	/// Gets the parent group whose adjustements are inherited by this group.
	/// </summary>
	[Editable]
	public AudioGroup? ParentGroup { get; private set; }

	/// <summary>
	/// Gets the direct sub-groups of this group.
	/// Note that this AudioGroup does not have strong references to its child groups, and so this property
	/// may return fewer groups than expected if any of those groups have been garbage collected.
	/// </summary>
	[Editable]
	public IEnumerable<AudioGroup> SubGroups
	{
		get
		{
			lock (_subGroupsThreaded)
			{
				foreach (AudioGroup item in _subGroupsThreaded)
				{
					yield return item;
				}
			}
		}
	}

	/// <summary>
	/// Gets a collection of all the currently-playing sound instances in this group, excluding those in any sub-groups.
	/// </summary>
	[Editable]
	public IReadOnlyCollection<SoundInstance> Instances { get; }

	/// <summary>
	/// Gets all of the currently-playing sound instances in this group and all direct-and-indirect sub-groups.
	/// </summary>
	[Editable]
	public IEnumerable<SoundInstance> AllInstances
	{
		get
		{
			lock (_instancesThreaded)
			{
				foreach (SoundInstance item in _instancesThreaded)
				{
					yield return item;
				}
			}
			foreach (AudioGroup subGroup in SubGroups)
			{
				foreach (SoundInstance allInstance in subGroup.AllInstances)
				{
					yield return allInstance;
				}
			}
		}
	}

	/// <summary>
	/// Gets the total number of currently-playing sound instances in this group and all direct-and-indirect sub-groups.
	/// </summary>
	public int AllInstancesCount
	{
		get
		{
			int total = _instancesThreaded.Count;
			foreach (AudioGroup subGroup in SubGroups)
			{
				total += subGroup.AllInstancesCount;
			}
			return total;
		}
	}

	/// <summary>
	/// Gets or sets the volume of this AudioGroup.
	/// The total volume of this group will be this value multiplied by the volume of each of the parent groups up the tree.
	/// </summary>
	[Editable]
	[Ranged(0.0, 5.0, HasSlider = true)]
	public abstract float Volume { get; set; }

	/// <summary>
	/// Gets or sets hte speed of this AudioGroup.
	/// The total speed of this group will be this value multiplied by the speed of each of the parent groups up the tree.
	/// </summary>
	[Editable]
	[Ranged(0.0, 5.0, HasSlider = true)]
	public abstract float Speed { get; set; }

	/// <summary>
	/// Gets or sets the parameters for the audio filter that should be applied to all audio played through this AudioGroup,
	/// or null to disable filtering. This will filter any child groups as well.
	/// </summary>
	[Editable(Nullable = true)]
	public abstract FilterParams? Filter { get; set; }

	/// <summary>
	/// Creates a new AudioGroup with the specified group as its parent from which this group will inherit adjustments.
	/// </summary>
	protected AudioGroup(string? name, AudioGroup? parent)
	{
		Name = name;
		Instances = _instancesThreaded.AsReadOnly();
		if (parent != null)
		{
			ParentGroup = parent;
			lock (ParentGroup._subGroupsThreaded)
			{
				ParentGroup._subGroupsThreaded.Add(this);
			}
		}
	}

	/// <summary>
	/// Stops all instances in this group (including those in sub-groups) and disconnects this group from its parent.
	/// </summary>
	public void Dispose()
	{
		foreach (AudioGroup group in new List<AudioGroup>(SubGroups))
		{
			group.Dispose();
		}
		lock (_instancesThreaded)
		{
			foreach (SoundInstance instance in new List<SoundInstance>(_instancesThreaded))
			{
				instance.Stop();
			}
		}
		if (ParentGroup != null)
		{
			lock (ParentGroup._subGroupsThreaded)
			{
				ParentGroup._subGroupsThreaded.Remove(this);
			}
			ParentGroup = null;
		}
		Dispose(disposing: true);
		GC.SuppressFinalize(this);
	}

	/// <summary>
	/// Releases the audio memory allocated by this AudioGroup.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
	}

	/// <summary>
	/// Pauses all sound instances in this group and its sub-groups.
	/// </summary>
	[Invokable(Name = "Pause All")]
	public void PauseAll()
	{
		foreach (SoundInstance instance in AllInstances)
		{
			instance.Paused = true;
		}
	}

	/// <summary>
	/// Resumes all sound instances in this group and its sub-groups.
	/// </summary>
	[Invokable(Name = "Resume All")]
	public void ResumeAll()
	{
		foreach (SoundInstance instance in AllInstances)
		{
			instance.Paused = false;
		}
	}

	/// <summary>
	/// Permanently stops all sound instances in this group and its sub-groups.
	/// </summary>
	[Invokable(Name = "Stop All")]
	public void StopAll()
	{
		foreach (SoundInstance instance in new List<SoundInstance>(AllInstances))
		{
			instance.Stop();
		}
	}

	/// <summary>
	/// Returns the string representation of this AudioGroup.
	/// </summary>
	public override string ToString()
	{
		return "AudioGroup {" + Name + "}";
	}

	/// <summary>
	/// Adds a SoundInstance to this group.
	/// </summary>
	protected void AddInstance(SoundInstance instance)
	{
		lock (_instancesThreaded)
		{
			_instancesThreaded.Add(instance);
		}
	}

	/// <summary>
	/// Removes a SoundInstance from this group.
	/// </summary>
	protected void RemoveInstance(SoundInstance instance)
	{
		lock (_instancesThreaded)
		{
			_instancesThreaded.Remove(instance);
		}
	}
}

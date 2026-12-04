using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Halfling.Developer.Editing;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Halfling.Particles;

/// <summary>
/// Identifies a particular set of particle data.
/// </summary>
public readonly struct ParticleDataID : IEquatable<ParticleDataID>, IComparable<ParticleDataID>, IEditable, IGenericSerializable
{
	/// <summary>
	/// Efficiently implements the IComparer interface for comparing ParticleDataIDs.
	/// </summary>
	private class ParticleDataIDComparer : IEqualityComparer<ParticleDataID>, IComparer<ParticleDataID>
	{
		public static readonly ParticleDataIDComparer Instance = new ParticleDataIDComparer();

		public bool Equals(ParticleDataID x, ParticleDataID y)
		{
			return x._id == y._id;
		}

		public int GetHashCode(ParticleDataID obj)
		{
			return (int)obj._id;
		}

		public int Compare(ParticleDataID x, ParticleDataID y)
		{
			return (int)(x._id - y._id);
		}
	}

	private static readonly Lock s_lockObj = new Lock();

	private static readonly ConcurrentDictionary<string, uint> s_idsByName = new ConcurrentDictionary<string, uint>();

	private static readonly ConcurrentDictionary<uint, string> s_namesByID = new ConcurrentDictionary<uint, string>();

	private static uint s_nextID;

	private readonly uint _id;

	/// <summary>
	/// A very fast IEqualityComparer that can be used to compare ParticleDataIDs.
	/// </summary>
	public static IEqualityComparer<ParticleDataID> EqualityComparer => ParticleDataIDComparer.Instance;

	/// <summary>
	/// A very fast IComparer that can be used to compare ParticleDataIDs.
	/// </summary>
	public static IComparer<ParticleDataID> Comparer => ParticleDataIDComparer.Instance;

	/// <summary>
	/// Gets the name of this ParticleDataID.
	/// </summary>
	public string Name => s_namesByID[_id];

	/// <summary>
	/// Creates a new ParticleDataID whose underlying ID is the specified integer.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public ParticleDataID(uint id)
	{
		_id = id;
	}

	/// <summary>
	/// Returns whether this ParticleDataID is equal to the specified other ParticleDataID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public bool Equals(ParticleDataID other)
	{
		return _id == other._id;
	}

	/// <summary>
	/// Returns whether this ParticleDataID is equal to the specified object.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override bool Equals(object? obj)
	{
		if (obj is ParticleDataID scid)
		{
			return Equals(scid);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this ParticleDataID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override int GetHashCode()
	{
		return (int)_id;
	}

	/// <summary>
	/// Compares this ParticleDataID to the specified other ParticleDataID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int CompareTo(ParticleDataID other)
	{
		return (int)(_id - other._id);
	}

	/// <summary>
	/// Returns the string representation of this ParticleDataID.
	/// This is the string representation of the underlying ID number, *not* the name of the constant.
	/// Use the GetConstantName() method to get the name of the referred constant.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public override string ToString()
	{
		return $"{Name} ({_id})";
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.Write(Name, WriteFlags.None, progressTracker, member);
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return EditorFormFactor.Inline;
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
		string curName = Name;
		string newName = gui.TextEditField(TextEditField.Style.SingleLine, curName, EditorHelpers.ReadOnly(flags));
		if (newName != curName)
		{
			return Allocate(newName);
		}
		return this;
	}

	/// <summary>
	/// Returns the ParticleDataID corresponding to the specified name.
	/// </summary>
	public static ParticleDataID Lookup(string name)
	{
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		if (!s_idsByName.TryGetValue(name, out var id))
		{
			throw new KeyNotFoundException("No loaded particle data ID named '" + name + "'.");
		}
		return new ParticleDataID(id);
	}

	/// <summary>
	/// Attempts to retrieve the ParticleDataID corresponding to the specified name.
	/// Returns false if no such ID has been allocated.
	/// </summary>
	public static bool TryLookup(string name, out ParticleDataID id)
	{
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		if (s_idsByName.TryGetValue(name, out var num))
		{
			id = new ParticleDataID(num);
			return true;
		}
		id = default;
		return false;
	}

	/// <summary>
	/// Allocates and returns a new ParticleDataID corresponding to the specified name.
	/// If there is already an existing ID for the name, the existing ID will be returned.
	/// </summary>
	public static ParticleDataID Allocate(string name)
	{
		using (s_lockObj.EnterScope())
		{
			if (!s_idsByName.TryGetValue(name, out var id))
			{
				id = s_nextID++;
				if (!s_idsByName.TryAdd(name, id))
				{
					throw new Exception("Internal error.");
				}
				if (!s_namesByID.TryAdd(id, name))
				{
					throw new Exception("Internal error.");
				}
			}
			return new ParticleDataID(id);
		}
	}

	/// <summary>
	/// Reads a new ParticleDataID from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private static ParticleDataID ReadFrom(GenericSerialReader reader, MemberInfo member)
	{
		string name = reader.Read<string>(ReadFlags.None, null, member);
		return Allocate(name);
	}

	/// <summary>
	/// Returns whether the specified ParticleDataIDs are equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator ==(ParticleDataID scid1, ParticleDataID scid2)
	{
		return scid1._id == scid2._id;
	}

	/// <summary>
	/// Returns whether the specified ParticleDataIDs are not equal.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool operator !=(ParticleDataID scid1, ParticleDataID scid2)
	{
		return scid1._id != scid2._id;
	}

	/// <summary>
	/// Implicitly converts the specified ParticleDataID to its underlying integer ID.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static implicit operator uint(ParticleDataID scid)
	{
		return scid._id;
	}
}

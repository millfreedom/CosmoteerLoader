using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Windows;

/// <summary>
/// Creates, loads, and manages all of the mouse Cursor objects. Also handles setting the current mouse cursor.
/// </summary>
public abstract class CursorManager : IEnumerable<Cursor>, IEnumerable, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	private readonly Dictionary<OSCursor, Cursor> _osCursors = new Dictionary<OSCursor, Cursor>();

	private readonly WeakCollection<Cursor> _cursors = new WeakCollection<Cursor>();

	/// <summary>
	/// Gets or sets the Cursor shown when over the window.
	/// </summary>
	public abstract Cursor CurrentCursor { get; set; }

	/// <summary>
	/// Gets or sets whether the mouse cursor should be shown when over the window.
	/// </summary>
	public abstract bool ShowCursor { get; set; }

	/// <summary>
	/// Gets or sets the scaling of bitmap mouse cursors. Does not apply to cursors retrieved via GetOSCursor().
	/// </summary>
	public abstract float CursorScale { get; set; }

	/// <summary>
	/// Returns a Cursor defined by the operating system.
	/// </summary>
	public Cursor GetOSCursor(OSCursor osCursor)
	{
		if (!Enum.IsDefined(osCursor))
		{
			throw new InvalidEnumArgumentException("osCursor", (int)osCursor, typeof(OSCursor));
		}
		if (!_osCursors.TryGetValue(osCursor, out Cursor ret))
		{
			_osCursors.Add(osCursor, ret = CreateOSCursor(osCursor));
		}
		return ret;
	}

	/// <summary>
	/// Loads a Cursor from the image at the specified file path.
	/// </summary>
	/// <param name="hotSpot">The pixel location on the cursor that determines where the cursor is rendered relative to the exact mouse location.</param>
	/// <param name="scale">The factor by which the cursor bitmap should be scaled.</param>
	/// <param name="useExisting">If true and there is an existing cursor loaded with identical parameters, that existing cursor will be returned instead of loading a new one.</param>
	public Cursor Load(string filepath, IntVector2 hotSpot = default(IntVector2), float scale = 1f, bool useExisting = true)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		if (useExisting)
		{
			Cursor existing = this.FirstOrDefault((Cursor c) => c.CreateParams.FilePath == filepath && c.CreateParams.HotSpot == hotSpot);
			if (existing != null)
			{
				return existing;
			}
		}
		TextureData data = TextureData.LoadFrom(filepath);
		Cursor ret = CreateCursor(data, ownsData: true, new AbsolutePath(filepath), hotSpot, scale);
		_cursors.Add(ret);
		return ret;
	}

	/// <summary>
	/// Loads a Cursor from the specified Stream.
	/// </summary>
	/// <param name="hotSpot">The pixel location on the cursor that determines where the cursor is rendered relative to the exact mouse location.</param>
	/// <param name="scale">The factor by which the cursor bitmap should be scaled.</param>
	public Cursor Load(Stream stream, IntVector2 hotSpot = default(IntVector2), float scale = 1f)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		TextureData data = TextureData.LoadFrom(stream);
		Cursor ret = CreateCursor(data, ownsData: true, null, hotSpot, scale);
		_cursors.Add(ret);
		return ret;
	}

	/// <summary>
	/// Creates a Cursor from the specified TextureData object.
	/// </summary>
	/// <param name="hotSpot">The pixel location on the cursor that determines where the cursor is rendered relative to the exact mouse location.</param>
	/// <param name="scale">The factor by which the cursor bitmap should be scaled.</param>
	public Cursor Create(TextureData data, IntVector2 hotSpot = default(IntVector2), float scale = 1f)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (data.Format != TextureFormat.B8G8R8A8)
		{
			throw new InvalidOperationException("Cannot create a Cursor from a compressed TextureData.");
		}
		Cursor ret = CreateCursor(data, ownsData: false, null, hotSpot, scale);
		_cursors.Add(ret);
		return ret;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing cursors.
	/// Note that this CursorManager does not keep strong references to cursors
	/// and thus cursors may be garbage collected if not referenced anywhere else.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing cursors.
	/// Note that this CursorManager does not keep strong references to cursors
	/// and thus cursors may be garbage collected if not referenced anywhere else.
	/// </summary>
	public IEnumerator<Cursor> GetEnumerator()
	{
		foreach (Cursor value in _osCursors.Values)
		{
			yield return value;
		}
		foreach (Cursor cursor in _cursors)
		{
			yield return cursor;
		}
	}

	/// <summary>
	/// Returns whether this object can write an object of the specified type.
	/// </summary>
	bool IBaseSerializer<ObjectTextSerializer, IOTNode>.CanWrite(Type type)
	{
		return typeof(Cursor).IsAssignableFrom(type);
	}

	/// <summary>
	/// Writes the specified object to the specified ObjectText node.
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
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		Cursor cursor = (Cursor)obj;
		if (node is OTFieldNode && cursor.CreateParams.FilePath != null && cursor.CreateParams.HotSpot != IntVector2.Zero)
		{
			s.Write(node, cursor.CreateParams.FilePath);
			return;
		}
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		if (cursor.CreateParams.FilePath != null)
		{
			if (g.LocalChildren.Contains("OSCursor"))
			{
				g.LocalChildren.Remove("OSCursor");
			}
			s.WriteToPath(g, "File", cursor.CreateParams.FilePath);
			if (cursor.CreateParams.HotSpot != IntVector2.Zero || s.HasPath(g, "HotSpot"))
			{
				s.WriteToPath(g, "HotSpot", cursor.CreateParams.HotSpot);
			}
			if (!cursor.CreateParams.Scale.Equals(1f) || s.HasPath(g, "Scale"))
			{
				s.WriteToPath(g, "Scale", cursor.CreateParams.Scale);
			}
		}
		else
		{
			if (!cursor.CreateParams.OSCursor.HasValue)
			{
				throw new SerializeException("Cannot serialize a Cursor that was neither loaded from a file or is not a system cursor.");
			}
			if (g.LocalChildren.Contains("File"))
			{
				g.LocalChildren.Remove("File");
			}
			s.WriteToPath(g, "OSCursor", cursor.CreateParams.OSCursor.Value);
		}
	}

	/// <summary>
	/// Returns whether this object can read an object of the specified type.
	/// </summary>
	bool IBaseDeserializer<ObjectTextSerializer, IOTNode>.CanRead(Type type)
	{
		return type == typeof(Cursor);
	}

	/// <summary>
	/// Reads an object of the specified type from the specified ObjectText node.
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
		if (node is OTFieldNode)
		{
			AbsolutePath filepath = s.Read<AbsolutePath>(node);
			return Load(filepath);
		}
		OTGroupNode g = (OTGroupNode)node;
		if (s.TryReadFromPath<AbsolutePath>(g, "File", out var filepath2))
		{
			IntVector2 hotSpot = s.ReadOptionalFromPath(g, "HotSpot", IntVector2.Zero);
			float scale = s.ReadOptionalFromPath(g, "Scale", 1f);
			return Load(filepath2, hotSpot, scale);
		}
		if (s.TryReadFromPath<OSCursor>(g, "OSCursor", out var osc))
		{
			return GetOSCursor(osc);
		}
		throw new DeserializeException("Cannot deserialize a cursor from a node that contains neither a File or an OSCursor field.");
	}

	/// <summary>
	/// Creates a Cursor from the specified Bitmap.
	/// </summary>
	/// <param name="ownsData">If true, the caller is done with the data and the cursor can use it directly without making a copy first.</param>
	/// <param name="hotSpot">The pixel location on the cursor that determines where the cursor is rendered relative to the exact mouse location.</param>
	/// <param name="scale">The factor by which the cursor bitmap should be scaled.</param>
	protected abstract Cursor CreateCursor(TextureData data, bool ownsData, AbsolutePath? filepath, IntVector2 hotSpot, float scale);

	/// <summary>
	/// Creates a cursor defined by the operating system.
	/// </summary>
	protected abstract Cursor CreateOSCursor(OSCursor osCursor);
}

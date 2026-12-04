using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Halfling.Collections;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics.Text;

/// <summary>
/// Creates, loads, and tracks all of the Font objects.
/// </summary>
public abstract class FontFactory : IEnumerable<Font>, IEnumerable, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	private readonly WeakCollection<Font> _fonts = new WeakCollection<Font>();

	/// <summary>
	/// Loads a Font from an existing font file.
	/// </summary>
	[return: NotNullIfNotNull("file")]
	public Font? Load(string? file)
	{
		if (file == null)
		{
			return null;
		}
		Font font = LoadImpl(file);
		lock (_fonts)
		{
			_fonts.Add(font);
			return font;
		}
	}

	/// <summary>
	/// Loads a Font from a set of existing font files.
	/// </summary>
	[return: NotNullIfNotNull("files")]
	public Font? Load(params string[]? files)
	{
		if (files == null)
		{
			return null;
		}
		if (files.Length == 0)
		{
			throw new ArgumentException("Value cannot be an empty collection.", "files");
		}
		Font font = LoadImpl(files);
		lock (_fonts)
		{
			_fonts.Add(font);
			return font;
		}
	}

	/// <summary>
	/// Loads a Font from an existing font file.
	/// </summary>
	/// <param name="renderPasses">The FontRenderPass objects that will apply special render pass effects to the font.</param>
	[return: NotNullIfNotNull("file")]
	public Font? Load(string? file, IEnumerable<FontRenderPass> renderPasses)
	{
		if (renderPasses == null)
		{
			throw new ArgumentNullException("renderPasses");
		}
		if (file == null)
		{
			return null;
		}
		Font font = Load(file);
		foreach (FontRenderPass frp in renderPasses)
		{
			font.Passes.Add(frp);
		}
		return font;
	}

	/// <summary>
	/// Loads a Font from a set of existing font files.
	/// </summary>
	/// <param name="renderPasses">The FontRenderPass objects that will apply special render pass effects to the font.</param>
	[return: NotNullIfNotNull("files")]
	public Font? Load(string[]? files, IEnumerable<FontRenderPass> renderPasses)
	{
		if (files == null)
		{
			return null;
		}
		if (renderPasses == null)
		{
			throw new ArgumentNullException("renderPasses");
		}
		Font font = Load(files);
		foreach (FontRenderPass frp in renderPasses)
		{
			font.Passes.Add(frp);
		}
		return font;
	}

	/// <summary>
	/// Creates a generic font using the operating system's default font.
	/// </summary>
	public Font CreateGeneric()
	{
		Font font = CreateGenericImpl();
		lock (_fonts)
		{
			_fonts.Add(font);
			return font;
		}
	}

	/// <summary>
	/// Creates a generic font using the operating system's default font.
	/// </summary>
	/// <param name="renderPasses">The FontRenderPass objects that will apply special render pass effects to the font.</param>
	public Font CreateGeneric(IEnumerable<FontRenderPass> renderPasses)
	{
		if (renderPasses == null)
		{
			throw new ArgumentNullException("renderPasses");
		}
		Font font = CreateGeneric();
		foreach (FontRenderPass frp in renderPasses)
		{
			font.Passes.Add(frp);
		}
		return font;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing fonts.
	/// Note that this FontFactory does not keep strong references to fonts and
	/// thus fonts may be garbage collected if not referenced anywhere else.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing fonts.
	/// Note that this FontFactory does not keep strong references to fonts and
	/// thus fonts may be garbage collected if not referenced anywhere else.
	/// </summary>
	public IEnumerator<Font> GetEnumerator()
	{
		lock (_fonts)
		{
			foreach (Font font in _fonts)
			{
				yield return font;
			}
		}
	}

	/// <summary>
	/// Gets whether this factory can deserialize the specified type.
	/// </summary>
	bool IBaseDeserializer<ObjectTextSerializer, IOTNode>.CanRead(Type type)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return type == typeof(Font);
	}

	/// <summary>
	/// Deserializes a Font from an ObjectText node.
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
		Font font;
		if (s.TryReadFromPath<AbsolutePath[]>(node, "Files", out var paths))
		{
			font = Load(((IEnumerable<AbsolutePath>)paths).Select((Func<AbsolutePath, string>)((AbsolutePath p) => p)).ToArray());
		}
		else
		{
			AbsolutePath path = s.ReadFromPath<AbsolutePath>(node, "File");
			font = Load(path);
		}
		s.TryReadContentFromPath(node, "Passes", font.Passes);
		if (s.TryReadFromPath<(string, string)>(node, "ForceSameWidths", out var map))
		{
			if (map.Item1.Length != map.Item2.Length)
			{
				throw new DeserializeException("The number of 'key' characters must match the number of 'value' characters in ForceSameWidths.");
			}
			for (int i = 0; i < map.Item1.Length; i++)
			{
				font.ForceSameWidths.Add(map.Item1[i], map.Item2[i]);
			}
		}
		if (s.TryReadFromPath<int>(node, "AntialiasQuality", out var quality))
		{
			font.AntialiasQuality = quality;
		}
		return font;
	}

	/// <summary>
	/// Loads a Font from an existing font file.
	/// </summary>
	protected abstract Font LoadImpl(params string[] files);

	/// <summary>
	/// Creates a generic font using the operating system's default font.
	/// </summary>
	protected abstract Font CreateGenericImpl();
}

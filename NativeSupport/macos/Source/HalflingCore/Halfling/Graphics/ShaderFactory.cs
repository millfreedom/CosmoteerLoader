using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Halfling.Collections;
using Halfling.IO;
using Halfling.ObjectText;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Graphics;

/// <summary>
/// Creates, loads, and tracks all of the Shader objects.
/// </summary>
public abstract class ShaderFactory : IEnumerable<Shader>, IEnumerable, IObjectTextSerializer, IBaseSerializer<ObjectTextSerializer, IOTNode>, IObjectTextDeserializer, IBaseDeserializer<ObjectTextSerializer, IOTNode>
{
	/// <summary>
	/// The key used to lookup shaders within the _shaders dictionary.
	/// </summary>
	private readonly struct ShaderKey : IEquatable<ShaderKey>
	{
		private readonly AbsolutePath? _filePath;

		private readonly string _vertEntryPoint;

		private readonly string _pixEntryPoint;

		private readonly string _geomEntryPoint;

		public ShaderKey(AbsolutePath? filePath, string vertEntryPoint, string pixEntryPoint, string geomEntryPoint)
		{
			_filePath = filePath;
			_vertEntryPoint = vertEntryPoint;
			_pixEntryPoint = pixEntryPoint;
			_geomEntryPoint = geomEntryPoint ?? string.Empty;
		}

		public ShaderKey(Shader shader)
			: this(shader.CreateParams.FilePath, shader.CreateParams.VertexEntryPoint,
				shader.CreateParams.PixelEntryPoint, shader.CreateParams.GeometryEntryPoint)
		{
		}

		public bool Equals(ShaderKey other)
		{
			return object.Equals(_filePath, other._filePath) && _vertEntryPoint == other._vertEntryPoint &&
				_pixEntryPoint == other._pixEntryPoint && _geomEntryPoint == other._geomEntryPoint;
		}

		public override bool Equals(object? obj)
		{
			if (obj is ShaderKey other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(_filePath, _vertEntryPoint, _pixEntryPoint, _geomEntryPoint);
		}
	}

	private readonly Dictionary<ShaderKey, WeakCollection<Shader>> _shaders = new Dictionary<ShaderKey, WeakCollection<Shader>>();

	/// <summary>
	/// Gets or sets the object that manages the cache of compiled shaders.
	/// </summary>
	public IShaderCache? ShaderCache { get; set; }

	/// <summary>
	/// Gets or sets the default value to use when the 'useExisting' parameter of ShaderFactory.Load() is null.
	/// </summary>
	public bool DefaultUseExisting { get; set; } = true;

	/// <summary>
	/// Gets or sets the default value to use when the 'hotReload' parameter of ShaderFactory.Load() is null.
	/// </summary>
	public bool DefaultHotReload { get; set; }

	/// <summary>
	/// Loads vertex and pixel Shader by compiling it from the specified source file.
	/// </summary>
	/// <param name="filepath">The source code file from which the shaders will be compiled.</param>
	/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
	/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
	/// <param name="useExisting">If true and there is an existing shader loaded with identical parameters, that existing shader will be returned instead of loading a new one.</param>
	/// <param name="hotReload">If true, changes to the shader's source file will be automatically detected and cause the shader to be automatically reloaded.</param>
	[return: NotNullIfNotNull("filepath")]
	public Shader? Load(string? filepath, string vertexEntryPoint = "vert", string pixelEntryPoint = "pix", string geometryEntryPoint = "geom", bool? useExisting = null, bool? hotReload = null)
	{
		if (vertexEntryPoint == null)
		{
			throw new ArgumentNullException("vertexEntryPoint");
		}
		if (pixelEntryPoint == null)
		{
			throw new ArgumentNullException("pixelEntryPoint");
		}
		if (filepath == null)
		{
			return null;
		}
		AbsolutePath path = new AbsolutePath(filepath);
		WeakCollection<Shader> collection;
		lock (_shaders)
		{
			ShaderKey key = new ShaderKey(path, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint);
			if (!_shaders.TryGetValue(key, out collection))
			{
				_shaders.Add(key, collection = new WeakCollection<Shader>());
			}
		}
		lock (collection)
		{
			if (useExisting ?? DefaultUseExisting)
			{
				Shader existing = collection.FirstOrDefault();
				if (existing != null)
				{
					return existing;
				}
			}
			Shader ret = LoadShader(path, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint, hotReload ?? DefaultHotReload);
			collection.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Creates a new vertex and pixel Shader by compiling it from the source code text.
	/// </summary>
	/// <param name="textBytes">The text bytes that will be interpreted as the shader's source code.</param>
	/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
	/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
	[return: NotNullIfNotNull("textBytes")]
	public Shader? Create(byte[]? textBytes, string vertexEntryPoint = "vert", string pixelEntryPoint = "pix", string geometryEntryPoint = "geom")
	{
		if (vertexEntryPoint == null)
		{
			throw new ArgumentNullException("vertexEntryPoint");
		}
		if (pixelEntryPoint == null)
		{
			throw new ArgumentNullException("pixelEntryPoint");
		}
		if (textBytes == null)
		{
			return null;
		}
		Shader ret = CreateShader(textBytes, vertexEntryPoint, pixelEntryPoint, geometryEntryPoint);
		WeakCollection<Shader> collection;
		lock (_shaders)
		{
			ShaderKey key = new ShaderKey(ret);
			if (!_shaders.TryGetValue(key, out collection))
			{
				_shaders.Add(key, collection = new WeakCollection<Shader>());
			}
		}
		lock (collection)
		{
			collection.Add(ret);
			return ret;
		}
	}

	/// <summary>
	/// Creates a new vertex and pixel Shader by compiling it from the source code text.
	/// </summary>
	/// <param name="text">The source code text from which the shader will be compiled.</param>
	/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
	/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
	[return: NotNullIfNotNull("text")]
	public Shader? Create(string? text, string vertexEntryPoint = "vert", string pixelEntryPoint = "pix")
	{
		if (text == null)
		{
			return null;
		}
		byte[] bytes = Encoding.ASCII.GetBytes(text);
		return Create(bytes, vertexEntryPoint, pixelEntryPoint);
	}

	/// <summary>
	/// Creates a new vertex and pixel Shader by compiling it from the source code text.
	/// </summary>
	/// <param name="reader">The source code text from which the shader will be compiled.</param>
	/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
	/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
	[return: NotNullIfNotNull("reader")]
	public Shader? Create(TextReader? reader, string vertexEntryPoint = "vert", string pixelEntryPoint = "pix")
	{
		if (reader == null)
		{
			return null;
		}
		return Create(reader.ReadToEnd(), vertexEntryPoint, pixelEntryPoint);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing shaders.
	/// Note that this ShaderFactory does not keep strong references to shaders
	/// and thus shaders may be garbage collected if not referenced anywhere else.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all currently-existing shaders.
	/// Note that this ShaderFactory does not keep strong references to shaders
	/// and thus shaders may be garbage collected if not referenced anywhere else.
	/// </summary>
	public IEnumerator<Shader> GetEnumerator()
	{
		lock (_shaders)
		{
			TempList<ShaderKey> toRemove = null;
			foreach (var (key, collection) in _shaders)
			{
				bool empty = true;
				lock (collection)
				{
					foreach (Shader item in collection)
					{
						yield return item;
						empty = false;
					}
					if (empty)
					{
						collection.Dispose();
						if (toRemove == null)
						{
							toRemove = TempList<ShaderKey>.Alloc();
						}
						toRemove.Add(key);
					}
				}
			}
			if (toRemove == null)
			{
				yield break;
			}
			foreach (ShaderKey key2 in toRemove)
			{
				_shaders.Remove(key2);
			}
			toRemove.Dispose();
		}
	}

	/// <summary>
	/// Gets whether this factory can deserialize the specified type.
	/// </summary>
	bool IBaseSerializer<ObjectTextSerializer, IOTNode>.CanWrite(Type type)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		return typeof(Shader).IsAssignableFrom(type);
	}

	/// <summary>
	/// Writes the specified Texture to the specified ObjectText node.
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
		Shader shader = (Shader)obj;
		string path = ((shader != null) ? ((string?)shader.CreateParams.FilePath) : "");
		if (path == null)
		{
			throw new SerializeException("Cannot serialize the path of a Shader that was not originally created from a file.");
		}
		if (node is OTFieldNode && (shader == null || (shader.CreateParams.VertexEntryPoint == Shader.DefaultVertexEntryPoint &&
			shader.CreateParams.PixelEntryPoint == Shader.DefaultPixelEntryPoint &&
			shader.CreateParams.GeometryEntryPoint == Shader.DefaultGeometryEntryPoint)))
		{
			s.Write(node, (FilePath?)path);
			return;
		}
		OTGroupNode g = node as OTGroupNode;
		if (g == null)
		{
			g = OTGroupNode.Replace(node, Array.Empty<string>(), Array.Empty<string>());
		}
		if (path != "" || s.HasPath(g, "File"))
		{
			s.WriteToPath(g, "File", (FilePath?)path);
		}
		if (shader != null)
		{
			if (shader.CreateParams.VertexEntryPoint != Shader.DefaultVertexEntryPoint || s.HasPath(g, "VertexEntryPoint"))
			{
				s.WriteToPath(g, "VertexEntryPoint", shader.CreateParams.VertexEntryPoint);
			}
			if (shader.CreateParams.PixelEntryPoint != Shader.DefaultPixelEntryPoint || s.HasPath(g, "PixelEntryPoint"))
			{
				s.WriteToPath(g, "PixelEntryPoint", shader.CreateParams.PixelEntryPoint);
			}
			if (shader.CreateParams.GeometryEntryPoint != Shader.DefaultGeometryEntryPoint || s.HasPath(g, "GeometryEntryPoint"))
			{
				s.WriteToPath(g, "GeometryEntryPoint", shader.CreateParams.GeometryEntryPoint);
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
		return type == typeof(Shader);
	}

	/// <summary>
	/// Deserializes a Texture from a ObjectText node.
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
		string vertEntryPoint = Shader.DefaultVertexEntryPoint;
		string pixEntryPoint = Shader.DefaultPixelEntryPoint;
		string geomEntryPoint = Shader.DefaultGeometryEntryPoint;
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
			if (s.TryReadFromPath<string>(g, "VertexEntryPoint", out var vep))
			{
				vertEntryPoint = vep;
			}
			if (s.TryReadFromPath<string>(g, "PixelEntryPoint", out var pep))
			{
				pixEntryPoint = pep;
			}
			if (s.TryReadFromPath<string>(g, "GeometryEntryPoint", out var gep))
			{
				geomEntryPoint = gep;
			}
		}
		return Load(path, vertEntryPoint, pixEntryPoint, geomEntryPoint);
	}

	/// <summary>
	/// Creates a new vertex and pixel Shader by compiling it from the specified source file.
	/// </summary>
	/// <param name="filepath">The source code file from which the shaders will be compiled.</param>
	/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
	/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
	/// <param name="hotReload">If true, changes to the shader's source file will be automatically detected and cause the shader to be automatically reloaded.</param>
	protected abstract Shader LoadShader(AbsolutePath filepath, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint, bool hotReload);

	/// <summary>
	/// Creates a new vertex and pixel Shader by compiling it from the source code text.
	/// </summary>
	/// <param name="textBytes">The text bytes that will be interpreted as the shader's source code.</param>
	/// <param name="vertexEntryPoint">The name of the entry-point function for the vertex shader.</param>
	/// <param name="pixelEntryPoint">The name of the entry-point function for the pixel shader.</param>
	protected abstract Shader CreateShader(byte[] textBytes, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint);
}

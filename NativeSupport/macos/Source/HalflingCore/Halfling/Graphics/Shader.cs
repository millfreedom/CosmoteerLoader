using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Developer.Editing;
using Halfling.IO;
using Halfling.Serialization;

namespace Halfling.Graphics;

/// <summary>
/// Stores compiled vertex and pixel shaders in video memory.
/// </summary>
[TrackMultipleReferences]
[ReflectiveEditing(Explicit = true)]
public abstract class Shader : IDisposable
{
	/// <summary>
	/// Stores the parameters that were passed in to the Shader during creation.
	/// </summary>
	public class CreationParameters : IEquatable<CreationParameters>
	{
		/// <summary>
		/// Gets the file path from which the Shader was originally loaded or null if it was not loaded from a file.
		/// </summary>
		[Editable]
		public AbsolutePath? FilePath { get; }

		/// <summary>
		/// Gets the name of the entry-point to the vertex shader, or null if it was not compiled from source code.
		/// </summary>
		[Editable(MultiLine = false)]
		public string VertexEntryPoint { get; }

		/// <summary>
		/// Gets the name of the entry-point to the pixel shader, or null if it was not compiled from source code.
		/// </summary>
		[Editable(MultiLine = false)]
		public string PixelEntryPoint { get; }

		/// <summary>
		/// Gets the name of the entry-point to the geometry shader, or null if it was not compiled from source code.
		/// </summary>
		[Editable(MultiLine = false)]
		public string GeometryEntryPoint { get; }

		/// <summary>
		/// Creates a new CreationParameters object.
		/// </summary>
		public CreationParameters(AbsolutePath? filepath, string vertexEntryPoint, string pixelEntryPoint, string geometryEntryPoint)
		{
			FilePath = filepath;
			VertexEntryPoint = vertexEntryPoint;
			PixelEntryPoint = pixelEntryPoint;
			GeometryEntryPoint = geometryEntryPoint ?? string.Empty;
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
			return object.Equals(FilePath, other.FilePath) && VertexEntryPoint == other.VertexEntryPoint &&
				PixelEntryPoint == other.PixelEntryPoint && GeometryEntryPoint == other.GeometryEntryPoint;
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
			return HashCode.Combine(FilePath, VertexEntryPoint, PixelEntryPoint, GeometryEntryPoint);
		}

		/// <summary>
		/// Returns whether the specified CreationParameters objects are equal.
		/// </summary>
		public static bool operator ==(CreationParameters? cp1, CreationParameters? cp2)
		{
			return object.Equals(cp1, cp2);
		}

		/// <summary>
		/// Returns whether the specified CreationParameters objects are equal.
		/// </summary>
		public static bool operator !=(CreationParameters? cp1, CreationParameters? cp2)
		{
			return !object.Equals(cp1, cp2);
		}
	}

	public const string DefaultVertexEntryPoint = "vert";

	public const string DefaultPixelEntryPoint = "pix";

	public const string DefaultGeometryEntryPoint = "geom";

	/// <summary>
	/// Gets the constants available to be set for this Shader.
	/// </summary>
	[Editable]
	public abstract IReadOnlyList<ShaderConstant> Constants { get; }

	/// <summary>
	/// Gets the parameters that were used to create this Shader.
	/// </summary>
	public CreationParameters CreateParams { get; }

	/// <summary>
	/// Gets or sets the debug name for this shader. May be useful to identify the shader in graphics debugging tools.
	/// </summary>
	public abstract string? DebugName { get; set; }

	/// <summary>
	/// Initializes a new Shader with the specified initial values.
	/// </summary>
	protected Shader(CreationParameters createParams)
	{
		if (createParams == null)
		{
			throw new ArgumentNullException("createParams");
		}
		CreateParams = createParams;
	}

	/// <summary>
	/// Releases the video memory allocated by this Shader.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the video memory allocated by this Shader.
	/// </summary>
	protected virtual void Dispose(bool disposing)
	{
		if (disposing)
		{
			GraphicsManager gfx = GetGraphicsManager();
			if (gfx.Shader == this)
			{
				gfx.Shader = null;
			}
		}
	}

	/// <summary>
	/// Returns the constant matching the specified name and type.
	/// </summary>
	public ShaderConstant GetConstant(string name, ShaderConstantType type)
	{
		return GetConstant(ShaderConstantID.Lookup(name, type), type);
	}

	/// <summary>
	/// Returns the constant matching the specified ID and type.
	/// </summary>
	public abstract ShaderConstant GetConstant(ShaderConstantID id, ShaderConstantType type);

	/// <summary>
	/// Attempts to retrieve the constant matching the specified name and type.
	/// </summary>
	public bool TryGetConstant(string name, ShaderConstantType type, [MaybeNullWhen(false)] out ShaderConstant sc)
	{
		if (!ShaderConstantID.TryLookup(name, type, out var id))
		{
			sc = null;
			return false;
		}
		return TryGetConstant(id, type, out sc);
	}

	/// <summary>
	/// Attempts to retrieve the constant matching the specified ID and type.
	/// </summary>
	public abstract bool TryGetConstant(ShaderConstantID id, ShaderConstantType type, [MaybeNullWhen(false)] out ShaderConstant sc);

	/// <summary>
	/// Returns whether this Shader defines a constant of the specified name and type.
	/// </summary>
	public bool DefinesConstant(string name, ShaderConstantType type)
	{
		if (!ShaderConstantID.TryLookup(name, type, out var id))
		{
			return false;
		}
		return DefinesConstant(id, type);
	}

	/// <summary>
	/// Returns whether this Shader defines a constant of the specified ID and type.
	/// </summary>
	public abstract bool DefinesConstant(ShaderConstantID id, ShaderConstantType type);

	/// <summary>
	/// Returns the GraphicsManager that owns this Shader.
	/// </summary>
	protected abstract GraphicsManager GetGraphicsManager();
}

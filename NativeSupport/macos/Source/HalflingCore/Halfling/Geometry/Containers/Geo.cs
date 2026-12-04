using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Serialization;

namespace Halfling.Geometry.Containers;

/// <summary>
/// Stores an object reference, its position, and a layer mask.
/// </summary>
[ReflectiveSerialization(Explicit = true, InvokeDefaultConstructor = false)]
public struct Geo<TObj, TPos> : IEquatable<Geo<TObj, TPos>>
{
	private int _layer;

	/// <summary>
	/// Gets or sets the object associated with the position.
	/// </summary>
	[Serialize(InheritMember = true)]
	public TObj Object { get; set; }

	/// <summary>
	/// Gets or sets the position associated with the object.
	/// </summary>
	[Serialize(InheritMember = true)]
	public TPos Position { get; set; }

	/// <summary>
	/// Gets or sets the layer on which the object exists.
	/// Must be between 0 and 31, inclusive.
	/// </summary>
	[Serialize(Optional = true, InheritMember = true)]
	public int Layer
	{
		readonly get
		{
			return _layer;
		}
		set
		{
			if (value < 0 || value > 31)
			{
				throw new ArgumentOutOfRangeException("value", "The specified layer must be between 0 and 31, inclusive.");
			}
			_layer = value;
		}
	}

	/// <summary>
	/// Creates a new Geo.
	/// </summary>
	/// <param name="obj">The object associated with the position.</param>
	/// <param name="pos">The position associated with the object.</param>
	/// <param name="layer">The layer on which the object exists. Must be between 0 and 31, inclusive.</param>
	public Geo(TObj obj, TPos pos, int layer = 0)
	{
		if (layer < 0 || layer > 31)
		{
			throw new ArgumentOutOfRangeException("layer", "The specified layer must be between 0 and 31, inclusive.");
		}
		Object = obj;
		Position = pos;
		_layer = layer;
	}

	/// <summary>
	/// Deconstructs this Geo into its constituent Object and Position fields.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out TObj obj, out TPos pos)
	{
		obj = Object;
		pos = Position;
	}

	/// <summary>
	/// Deconstructs this Geo into its constituent Object, Position, and Layer fields.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public readonly void Deconstruct(out TObj obj, out TPos pos, out int layer)
	{
		obj = Object;
		pos = Position;
		layer = Layer;
	}

	/// <summary>
	/// Returns whether this Geo is equal to the specified object.
	/// </summary>
	public bool Equals(Geo<TObj, TPos> other)
	{
		if (_layer == other._layer && EqualityComparer<TObj>.Default.Equals(Object, other.Object))
		{
			return EqualityComparer<TPos>.Default.Equals(Position, other.Position);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this Geo is equal to the specified Geo.
	/// </summary>
	public override bool Equals(object? obj)
	{
		if (obj is Geo<TObj, TPos> other)
		{
			return Equals(other);
		}
		return false;
	}

	/// <summary>
	/// Returns the hash code for this Geo.
	/// </summary>
	public override int GetHashCode()
	{
		return HashCode.Combine(_layer, Object, Position);
	}

	/// <summary>
	/// Returns the string representation of this Geo.
	/// </summary>
	public override readonly string ToString()
	{
		return $"{{Object={Object}, Position={Position}}}";
	}

	/// <summary>
	/// Returns whether this Geo's Layer matches the specified bitwise layer mask.
	/// </summary>
	public readonly bool MatchesLayerMask(uint layerMask)
	{
		return ((1 << _layer) & layerMask) != 0;
	}
}

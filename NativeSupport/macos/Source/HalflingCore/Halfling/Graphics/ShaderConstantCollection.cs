using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Collections;
using Halfling.Geometry;

namespace Halfling.Graphics;

/// <summary>
/// Stores a collection of shader name-type pairs mapped to constant values.
/// </summary>
public class ShaderConstantCollection : DictionaryBase<(ShaderConstantID ID, ShaderConstantType Type), object?>
{
	/// <summary>
	/// A dictionary mapping ShaderConstantIDs to shader constants. Has events that are fired when constants are added, removed, or modified.
	/// </summary>
	public sealed class ShaderConstantDictionary<T> : DictionaryBase<ShaderConstantID, T>
	{
		public readonly struct FastEnumerableProxy(ShaderConstantDictionary<T> scd) : IEnumerable<KeyValuePair<ShaderConstantID, T>>, IEnumerable
		{
			private readonly ShaderConstantDictionary<T> _scd = scd;

			public Dictionary<ShaderConstantID, T>.Enumerator GetEnumerator()
			{
				return _scd._dict.GetEnumerator();
			}

			IEnumerator<KeyValuePair<ShaderConstantID, T>> IEnumerable<KeyValuePair<ShaderConstantID, T>>.GetEnumerator()
			{
				return _scd._dict.GetEnumerator();
			}

			IEnumerator IEnumerable.GetEnumerator()
			{
				return _scd._dict.GetEnumerator();
			}
		}

		private readonly ShaderConstantType _type;

		private readonly Dictionary<ShaderConstantID, T> _dict;

		/// <summary>
		/// Gets the number of shader constants defined in this dictionary.
		/// </summary>
		public override int Count => _dict.Count;

		/// <summary>
		/// Gets or sets the value of the specified constant.
		/// </summary>
		public override T this[ShaderConstantID id]
		{
			get
			{
				return _dict[id];
			}
			set
			{
				if (_dict.TryGetValue(id, out var cur))
				{
					if (!EqualityComparer<T>.Default.Equals(value, cur))
					{
						_dict[id] = value;
						ConstantModified?.Invoke(this, new ShaderConstantEventArgs(id, _type));
					}
				}
				else
				{
					_dict.Add(id, value);
					ConstantAdded?.Invoke(this, new ShaderConstantEventArgs(id, _type));
				}
			}
		}

		/// <summary>
		/// Gets an object that can enumerate this ShaderConstantDictionary without allocating any data on the heap.
		/// </summary>
		public FastEnumerableProxy FastEnumerable => new FastEnumerableProxy(this);

		/// <summary>
		/// Invoked when a shader constant is added to this dictionary.
		/// </summary>
		public event EventHandler<ShaderConstantEventArgs>? ConstantAdded;

		/// <summary>
		/// Invoked when a shader constant is removed from this dictionary.
		/// </summary>
		public event EventHandler<ShaderConstantEventArgs>? ConstantRemoved;

		/// <summary>
		/// Invoked when a shader constant already existing in this dictionary is modified.
		/// </summary>
		public event EventHandler<ShaderConstantEventArgs>? ConstantModified;

		/// <summary>
		/// Creates a new ShaderConstantDictionary.
		/// </summary>
		public ShaderConstantDictionary(ShaderConstantType type)
		{
			_type = type;
			_dict = new Dictionary<ShaderConstantID, T>(ShaderConstantID.EqualityComparer);
		}

		/// <summary>
		/// Removes the constant of the specified ID.
		/// </summary>
		public override bool Remove(ShaderConstantID id)
		{
			if (_dict.Remove(id))
			{
				ConstantRemoved?.Invoke(this, new ShaderConstantEventArgs(id, _type));
				return true;
			}
			return false;
		}

		/// <summary>
		/// Removes all constants from this dictionary.
		/// </summary>
		public override void Clear()
		{
			foreach (ShaderConstantID id in new List<ShaderConstantID>(_dict.Keys))
			{
				Remove(id);
			}
		}

		/// <summary>
		/// Attempts to retrieve the value of the specified constant.
		/// </summary>
		public override bool TryGetValue(ShaderConstantID id, [MaybeNullWhen(false)] out T value)
		{
			return _dict.TryGetValue(id, out value);
		}

		/// <summary>
		/// Returns an enumerator that iterates through all the key-value pairs in this dictionary.
		/// </summary>
		public override IEnumerator<KeyValuePair<ShaderConstantID, T>> GetEnumerator()
		{
			return _dict.GetEnumerator();
		}
	}

	/// <summary>
	/// Gets the Bool-type constants.
	/// </summary>
	public ShaderConstantDictionary<bool> BoolConstants { get; } = new ShaderConstantDictionary<bool>(ShaderConstantType.Bool);

	/// <summary>
	/// Gets the Int-type constants.
	/// </summary>
	public ShaderConstantDictionary<int> IntConstants { get; } = new ShaderConstantDictionary<int>(ShaderConstantType.Int);

	/// <summary>
	/// Gets the Float-type constants.
	/// </summary>
	public ShaderConstantDictionary<float> FloatConstants { get; } = new ShaderConstantDictionary<float>(ShaderConstantType.Float);

	/// <summary>
	/// Gets the Vector2-type constants.
	/// </summary>
	public ShaderConstantDictionary<Vector2> Vector2Constants { get; } = new ShaderConstantDictionary<Vector2>(ShaderConstantType.Vector2);

	/// <summary>
	/// Gets the Vector3-type constants.
	/// </summary>
	public ShaderConstantDictionary<Vector3> Vector3Constants { get; } = new ShaderConstantDictionary<Vector3>(ShaderConstantType.Vector3);

	/// <summary>
	/// Gets the Vector4-type constants.
	/// </summary>
	public ShaderConstantDictionary<Vector4> Vector4Constants { get; } = new ShaderConstantDictionary<Vector4>(ShaderConstantType.Vector4);

	/// <summary>
	/// Gets the Color-type constants.
	/// </summary>
	public ShaderConstantDictionary<Color> ColorConstants { get; } = new ShaderConstantDictionary<Color>(ShaderConstantType.Color);

	/// <summary>
	/// Gets the Matrix-type constants.
	/// </summary>
	public ShaderConstantDictionary<Matrix> MatrixConstants { get; } = new ShaderConstantDictionary<Matrix>(ShaderConstantType.Matrix);

	/// <summary>
	/// Gets the Texture-type constants.
	/// </summary>
	public ShaderConstantDictionary<Texture?> TextureConstants { get; } = new ShaderConstantDictionary<Texture>(ShaderConstantType.Texture);

	/// <summary>
	/// Gets the total number of constants of all types in this ShaderConstantCollection.
	/// </summary>
	public override int Count => BoolConstants.Count + IntConstants.Count + FloatConstants.Count + Vector2Constants.Count + Vector3Constants.Count + Vector4Constants.Count + ColorConstants.Count + MatrixConstants.Count + TextureConstants.Count;

	/// <summary>
	/// Gets or sets the specified constant value.
	/// </summary>
	public object? this[ShaderConstantID id, ShaderConstantType type]
	{
		get
		{
			return type switch
			{
				ShaderConstantType.Bool => (object?)BoolConstants[id], 
				ShaderConstantType.Int => IntConstants[id], 
				ShaderConstantType.Float => FloatConstants[id], 
				ShaderConstantType.Vector2 => Vector2Constants[id], 
				ShaderConstantType.Vector3 => Vector3Constants[id], 
				ShaderConstantType.Vector4 => Vector4Constants[id], 
				ShaderConstantType.Color => ColorConstants[id], 
				ShaderConstantType.Matrix => MatrixConstants[id], 
				ShaderConstantType.Texture => TextureConstants[id], 
				_ => throw new ArgumentException($"Unknown ShaderConstantType '{type}'.", "type"), 
			};
		}
		set
		{
			switch (type)
			{
			case ShaderConstantType.Bool:
				BoolConstants[id] = (bool)value;
				return;
			case ShaderConstantType.Int:
				IntConstants[id] = (int)value;
				return;
			case ShaderConstantType.Float:
				FloatConstants[id] = (float)value;
				return;
			case ShaderConstantType.Vector2:
				Vector2Constants[id] = (Vector2)value;
				return;
			case ShaderConstantType.Vector3:
				Vector3Constants[id] = (Vector3)value;
				return;
			case ShaderConstantType.Vector4:
				Vector4Constants[id] = (Vector4)value;
				return;
			case ShaderConstantType.Color:
				ColorConstants[id] = (Color)value;
				return;
			case ShaderConstantType.Matrix:
				MatrixConstants[id] = (Matrix)value;
				return;
			case ShaderConstantType.Texture:
				TextureConstants[id] = (Texture)value;
				return;
			}
			throw new ArgumentException($"Unknown ShaderConstantType '{type}'.", "type");
		}
	}

	/// <summary>
	/// Gets or sets the specified constant value.
	/// </summary>
	public override object? this[(ShaderConstantID ID, ShaderConstantType Type) key]
	{
		get
		{
			return this[key.ID, key.Type];
		}
		set
		{
			this[key.ID, key.Type] = value;
		}
	}

	/// <summary>
	/// Invoked when a shader constant is added to this collection.
	/// </summary>
	public event EventHandler<ShaderConstantEventArgs>? ConstantAdded
	{
		add
		{
			BoolConstants.ConstantAdded += value;
			IntConstants.ConstantAdded += value;
			FloatConstants.ConstantAdded += value;
			Vector2Constants.ConstantAdded += value;
			Vector3Constants.ConstantAdded += value;
			Vector4Constants.ConstantAdded += value;
			ColorConstants.ConstantAdded += value;
			MatrixConstants.ConstantAdded += value;
			TextureConstants.ConstantAdded += value;
		}
		remove
		{
			BoolConstants.ConstantAdded -= value;
			IntConstants.ConstantAdded -= value;
			FloatConstants.ConstantAdded -= value;
			Vector2Constants.ConstantAdded -= value;
			Vector3Constants.ConstantAdded -= value;
			Vector4Constants.ConstantAdded -= value;
			ColorConstants.ConstantAdded -= value;
			MatrixConstants.ConstantAdded -= value;
			TextureConstants.ConstantAdded -= value;
		}
	}

	/// <summary>
	/// Invoked when a shader constant is removed from this collection.
	/// </summary>
	public event EventHandler<ShaderConstantEventArgs>? ConstantRemoved
	{
		add
		{
			BoolConstants.ConstantRemoved += value;
			IntConstants.ConstantRemoved += value;
			FloatConstants.ConstantRemoved += value;
			Vector2Constants.ConstantRemoved += value;
			Vector3Constants.ConstantRemoved += value;
			Vector4Constants.ConstantRemoved += value;
			ColorConstants.ConstantRemoved += value;
			MatrixConstants.ConstantRemoved += value;
			TextureConstants.ConstantRemoved += value;
		}
		remove
		{
			BoolConstants.ConstantRemoved -= value;
			IntConstants.ConstantRemoved -= value;
			FloatConstants.ConstantRemoved -= value;
			Vector2Constants.ConstantRemoved -= value;
			Vector3Constants.ConstantRemoved -= value;
			Vector4Constants.ConstantRemoved -= value;
			ColorConstants.ConstantRemoved -= value;
			MatrixConstants.ConstantRemoved -= value;
			TextureConstants.ConstantRemoved -= value;
		}
	}

	/// <summary>
	/// Invoked when a shader constant already existing in this collection is modified.
	/// </summary>
	public event EventHandler<ShaderConstantEventArgs>? ConstantModified
	{
		add
		{
			BoolConstants.ConstantModified += value;
			IntConstants.ConstantModified += value;
			FloatConstants.ConstantModified += value;
			Vector2Constants.ConstantModified += value;
			Vector3Constants.ConstantModified += value;
			Vector4Constants.ConstantModified += value;
			MatrixConstants.ConstantModified += value;
			TextureConstants.ConstantModified += value;
		}
		remove
		{
			BoolConstants.ConstantModified -= value;
			IntConstants.ConstantModified -= value;
			FloatConstants.ConstantModified -= value;
			Vector2Constants.ConstantModified -= value;
			Vector3Constants.ConstantModified -= value;
			Vector4Constants.ConstantModified -= value;
			MatrixConstants.ConstantModified -= value;
			TextureConstants.ConstantModified -= value;
		}
	}

	/// <summary>
	/// Creates a new, empty ShaderConstantCollection.
	/// </summary>
	public ShaderConstantCollection()
	{
	}

	/// <summary>
	/// Creates a new ShaderConstantCollection initialized to the specified dictionary of constant values.
	/// </summary>
	public ShaderConstantCollection(IEnumerable<KeyValuePair<(ShaderConstantID ID, ShaderConstantType Type), object?>> dictionary)
	{
		if (dictionary == null)
		{
			throw new ArgumentNullException("dictionary");
		}
		AddRange(dictionary);
	}

	/// <summary>
	/// Adds the specified constant to this ShaderConstantCollection.
	/// </summary>
	public void Add(ShaderConstantID id, ShaderConstantType type, object? value)
	{
		switch (type)
		{
		case ShaderConstantType.Bool:
			BoolConstants.Add(id, (bool)value);
			return;
		case ShaderConstantType.Int:
			IntConstants.Add(id, (int)value);
			return;
		case ShaderConstantType.Float:
			FloatConstants.Add(id, (float)value);
			return;
		case ShaderConstantType.Vector2:
			Vector2Constants.Add(id, (Vector2)value);
			return;
		case ShaderConstantType.Vector3:
			Vector3Constants.Add(id, (Vector3)value);
			return;
		case ShaderConstantType.Vector4:
			Vector4Constants.Add(id, (Vector4)value);
			return;
		case ShaderConstantType.Color:
			ColorConstants.Add(id, (Color)value);
			return;
		case ShaderConstantType.Matrix:
			MatrixConstants.Add(id, (Matrix)value);
			return;
		case ShaderConstantType.Texture:
			TextureConstants.Add(id, (Texture)value);
			return;
		}
		throw new ArgumentException($"Unknown ShaderConstantType '{type}'.", "type");
	}

	/// <summary>
	/// Removes the specified constant from this ShaderConstantCollection.
	/// </summary>
	public bool Remove(ShaderConstantID id, ShaderConstantType type)
	{
		return type switch
		{
			ShaderConstantType.Bool => BoolConstants.Remove(id), 
			ShaderConstantType.Int => IntConstants.Remove(id), 
			ShaderConstantType.Float => FloatConstants.Remove(id), 
			ShaderConstantType.Vector2 => Vector2Constants.Remove(id), 
			ShaderConstantType.Vector3 => Vector3Constants.Remove(id), 
			ShaderConstantType.Vector4 => Vector4Constants.Remove(id), 
			ShaderConstantType.Color => ColorConstants.Remove(id), 
			ShaderConstantType.Matrix => MatrixConstants.Remove(id), 
			ShaderConstantType.Texture => TextureConstants.Remove(id), 
			_ => throw new ArgumentException($"Unknown ShaderConstantType '{type}'.", "type"), 
		};
	}

	/// <summary>
	/// Removes the specified constant from this ShaderConstantCollection.
	/// </summary>
	public override bool Remove((ShaderConstantID ID, ShaderConstantType Type) key)
	{
		return Remove(key.ID, key.Type);
	}

	/// <summary>
	/// Removes all constants from this ShaderConstantCollection.
	/// </summary>
	public override void Clear()
	{
		BoolConstants.Clear();
		IntConstants.Clear();
		FloatConstants.Clear();
		Vector2Constants.Clear();
		Vector3Constants.Clear();
		Vector4Constants.Clear();
		ColorConstants.Clear();
		MatrixConstants.Clear();
		TextureConstants.Clear();
	}

	/// <summary>
	/// Attempts to retrieve the value of the specified constant.
	/// </summary>
	public bool TryGetValue(ShaderConstantID id, ShaderConstantType type, out object? value)
	{
		bool ret;
		switch (type)
		{
		case ShaderConstantType.Bool:
		{
			ret = BoolConstants.TryGetValue(id, out var boolVal);
			value = boolVal;
			break;
		}
		case ShaderConstantType.Int:
		{
			ret = IntConstants.TryGetValue(id, out var intVal);
			value = intVal;
			break;
		}
		case ShaderConstantType.Float:
		{
			ret = FloatConstants.TryGetValue(id, out var floatVal);
			value = floatVal;
			break;
		}
		case ShaderConstantType.Vector2:
		{
			ret = Vector2Constants.TryGetValue(id, out var float2Val);
			value = float2Val;
			break;
		}
		case ShaderConstantType.Vector3:
		{
			ret = Vector3Constants.TryGetValue(id, out var float3Val);
			value = float3Val;
			break;
		}
		case ShaderConstantType.Vector4:
		{
			ret = Vector4Constants.TryGetValue(id, out var float4Val);
			value = float4Val;
			break;
		}
		case ShaderConstantType.Color:
		{
			ret = ColorConstants.TryGetValue(id, out var colorVal);
			value = colorVal;
			break;
		}
		case ShaderConstantType.Matrix:
		{
			ret = MatrixConstants.TryGetValue(id, out var float4x4Val);
			value = float4x4Val;
			break;
		}
		case ShaderConstantType.Texture:
		{
			ret = TextureConstants.TryGetValue(id, out Texture sampler2DVal);
			value = sampler2DVal;
			break;
		}
		default:
			throw new ArgumentException($"Unknown ShaderConstantType '{type}'.", "type");
		}
		return ret;
	}

	/// <summary>
	/// Attempts to retrieve the value of the specified constant.
	/// </summary>
	public override bool TryGetValue((ShaderConstantID ID, ShaderConstantType Type) key, out object? value)
	{
		return TryGetValue(key.ID, key.Type, out value);
	}

	/// <summary>
	/// Returns whether this ShaderConstantCollection contains a value corresponding to the specified ID and type.
	/// </summary>
	public bool ContainsKey(ShaderConstantID id, ShaderConstantType type)
	{
		return ContainsKey((id, type));
	}

	/// <summary>
	/// Returns whether this ShaderConstantCollection contains the specified value.
	/// </summary>
	public bool Contains(ShaderConstantID id, ShaderConstantType type, object? value)
	{
		return Contains(new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((id, type), value));
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the items in this ShaderConstantCollection.
	/// </summary>
	public override IEnumerator<KeyValuePair<(ShaderConstantID ID, ShaderConstantType Type), object?>> GetEnumerator()
	{
		foreach (KeyValuePair<ShaderConstantID, bool> kvp in BoolConstants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp.Key, ShaderConstantType.Bool), kvp.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, int> kvp2 in IntConstants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp2.Key, ShaderConstantType.Int), kvp2.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, float> kvp3 in FloatConstants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp3.Key, ShaderConstantType.Float), kvp3.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, Vector2> kvp4 in Vector2Constants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp4.Key, ShaderConstantType.Vector2), kvp4.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, Vector3> kvp5 in Vector3Constants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp5.Key, ShaderConstantType.Vector3), kvp5.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, Vector4> kvp6 in Vector4Constants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp6.Key, ShaderConstantType.Vector4), kvp6.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, Color> kvp7 in ColorConstants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp7.Key, ShaderConstantType.Color), kvp7.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, Matrix> kvp8 in MatrixConstants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp8.Key, ShaderConstantType.Matrix), kvp8.Value);
		}
		foreach (KeyValuePair<ShaderConstantID, Texture> kvp9 in TextureConstants.FastEnumerable)
		{
			yield return new KeyValuePair<(ShaderConstantID, ShaderConstantType), object>((kvp9.Key, ShaderConstantType.Texture), kvp9.Value);
		}
	}
}

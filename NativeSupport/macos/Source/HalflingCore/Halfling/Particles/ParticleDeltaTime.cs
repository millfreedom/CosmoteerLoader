using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Halfling.Pooling;
using Halfling.Timing;

namespace Halfling.Particles;

/// <summary>
/// Stores either a single delta-time for all particles or a different delta-time for each particle.
/// </summary>
public readonly struct ParticleDeltaTime : IDisposable
{
	private readonly float[] _dtArray;

	private readonly TempArray<float> _tempArray;

	private readonly int _indexFactor;

	/// <summary>
	/// Gets the delta-time for the particle at the specified index.
	/// </summary>
	public ref float this[int index]
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
		get
		{
			return ref _dtArray[index * _indexFactor];
		}
	}

	/// <summary>
	/// Gets the same delta-time to be applied to all particles, or null if particles may have different delta-times.
	/// </summary>
	public float? UniformDT
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
		get
		{
			if (_indexFactor != 0)
			{
				return null;
			}
			return _dtArray[0];
		}
	}

	/// <summary>
	/// Creates a ParticleDeltaTime that can store deltas for the specified range of particles.
	/// </summary>
	public ParticleDeltaTime(int count)
	{
		_tempArray = TempArray<float>.AllocMin(count);
		_dtArray = _tempArray.Array;
		_indexFactor = ((count > 1) ? 1 : 0);
	}

	/// <summary>
	/// Creates a ParticleDeltaTime that stores a single delta-time value for all particles.
	/// This still needs to be disposed.
	/// </summary>
	/// <param name="dt"></param>
	public ParticleDeltaTime(Time dt)
		: this(1)
	{
		_dtArray[0] = dt;
	}

	/// <summary>
	/// Returns the internal array back to the object pool.
	/// </summary>
	public void Dispose()
	{
		_tempArray.Dispose();
	}

	/// <summary>
	/// Reinterprets the delta times as an array of Vector2s and returns the Vector2 at the specified index.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	public unsafe ref Vector2 GetVector2(int i)
	{
		void* ptr = Unsafe.AsPointer(in this[i]);
		return ref Unsafe.AsRef<Vector2>(ptr);
	}

	/// <summary>
	/// Reinterprets the delta times as an array of Vector3s and returns the Vector3 at the specified index.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	public unsafe ref Vector3 GetVector3(int i)
	{
		void* ptr = Unsafe.AsPointer(in this[i]);
		return ref Unsafe.AsRef<Vector3>(ptr);
	}

	/// <summary>
	/// Reinterprets the delta times as an array of Vector4s and returns the Vector4 at the specified index.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
	public unsafe ref Vector4 GetVector4(int i)
	{
		void* ptr = Unsafe.AsPointer(in this[i]);
		return ref Unsafe.AsRef<Vector4>(ptr);
	}
}

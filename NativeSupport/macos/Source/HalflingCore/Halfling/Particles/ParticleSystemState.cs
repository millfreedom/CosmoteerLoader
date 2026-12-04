using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Halfling.Particles;

/// <summary>
/// Manages the state of a single particle system.
/// </summary>
public class ParticleSystemState : IDisposable
{
	/// <summary>
	/// Manages the allocation and deallocation of a single array of particle data.
	/// </summary>
	private class ParticleData : IDisposable
	{
		private const int ALIGNMENT = 16;

		/// <summary>
		/// Gets the type of data stored in this object.
		/// </summary>
		public ParticleDataType Type { get; }

		/// <summary>
		/// Gets the unique ID for this data within its type.
		/// </summary>
		public ParticleDataID ID { get; }

		/// <summary>
		/// Gets the pointer to the actual particle data.
		/// </summary>
		public unsafe byte* Pointer { get; private set; }

		/// <summary>
		/// Gets or sets a flag indicating whether this ParticleData has been used since the last call to DeallocUnused().
		/// </summary>
		public bool UsedFlag { get; set; }

		/// <summary>
		/// Allocates particle data of the specified initial capacity and type.
		/// </summary>
		public unsafe ParticleData(ParticleDataType type, ParticleDataID id, int capacity)
		{
			if (!Enum.IsDefined(type))
			{
				throw new InvalidEnumArgumentException("type", (int)type, typeof(ParticleDataType));
			}
			if (capacity <= 0)
			{
				throw new ArgumentOutOfRangeException("capacity");
			}
			Type = type;
			ID = id;
			int bytesToAlloc = type.SizeInBytes() * capacity;
			Pointer = (byte*)NativeMemory.AlignedAlloc((nuint)bytesToAlloc, 16u);
			Unsafe.InitBlock(Pointer, 0, (uint)bytesToAlloc);
		}

		/// <summary>
		/// Finalizer.
		/// </summary>
		~ParticleData()
		{
			Dispose(disposing: false);
		}

		/// <summary>
		/// Releases the memory allocated for the stored particle data.
		/// </summary>
		public void Dispose()
		{
			Dispose(disposing: true);
		}

		/// <summary>
		/// Releases the memory allocated for the stored particle data.
		/// </summary>
		private unsafe void Dispose(bool disposing)
		{
			if (disposing)
			{
				GC.SuppressFinalize(this);
			}
			NativeMemory.AlignedFree(Pointer);
			Pointer = null;
		}

		/// <summary>
		/// Enlarges the current capacity to the specified capacity.
		/// </summary>
		/// <param name="newCapacity">The new capacity.</param>
		public unsafe void ChangeCapacity(int newCapacity)
		{
			int bytesPerParticle = Type.SizeInBytes();
			int totalBytes = bytesPerParticle * newCapacity;
			Pointer = (byte*)NativeMemory.AlignedRealloc(Pointer, (nuint)totalBytes, 16u);
		}

		/// <summary>
		/// Initializes the data for the specified particles.
		/// </summary>
		public unsafe void InitData(int startIndex, int count)
		{
			int bytesPerParticle = Type.SizeInBytes();
			int bytesToInit = count * bytesPerParticle;
			byte* ptr = Pointer + startIndex * bytesPerParticle;
			Unsafe.InitBlock(ptr, 0, (uint)bytesToInit);
		}

		/// <summary>
		/// Deletes a range of particle data.
		/// </summary>
		public unsafe void DeleteRange(int startIndex, int numToDelete, int totalParticles)
		{
			int particlesToCopy = totalParticles - startIndex - numToDelete;
			if (particlesToCopy > 0)
			{
				int bytesPerParticle = Type.SizeInBytes();
				int bytesToCopy = particlesToCopy * bytesPerParticle;
				byte* toPtr = Pointer + startIndex * bytesPerParticle;
				byte* fromPtr = Pointer + (startIndex + numToDelete) * bytesPerParticle;
				Unsafe.CopyBlock(toPtr, fromPtr, (uint)bytesToCopy);
			}
		}

		/// <summary>
		/// Deletes a range of particle data by copying data from the end over top
		/// of the deleted data. This is typically faster than the regular
		/// DeleteRange() method, but it causes the order of particles to be changed.
		/// </summary>
		public unsafe void FastDeleteRange(int startIndex, int numToDelete, int totalParticles)
		{
			int particlesToCopy = Mathx.Min(totalParticles - startIndex - numToDelete, numToDelete);
			if (particlesToCopy > 0)
			{
				int bytesPerParticle = Type.SizeInBytes();
				int bytesToCopy = particlesToCopy * bytesPerParticle;
				byte* toPtr = Pointer + startIndex * bytesPerParticle;
				byte* fromPtr = Pointer + (totalParticles - particlesToCopy) * bytesPerParticle;
				Unsafe.CopyBlock(toPtr, fromPtr, (uint)bytesToCopy);
			}
		}
	}

	private static readonly int TYPE_COUNT = Enum.GetValues(typeof(ParticleDataType)).Length;

	private readonly ParticleData?[]?[] _d = new ParticleData[TYPE_COUNT][];

	private readonly List<ParticleData> _allDatas = new List<ParticleData>();

	private int _capacity;

	private bool _usedFlag;

	/// <summary>
	/// Gets the number of particles whose data is currently being stored.
	/// </summary>
	public int ParticleCount { get; private set; }

	/// <summary>
	/// Gets or sets the method used to delete particle data.
	/// </summary>
	public ParticleDeleteMode DeleteMode { get; set; }

	/// <summary>
	/// Invoked when a range of particles have been allocated.
	/// </summary>
	public event ParticlesAllocatedCallback? ParticlesAllocated;

	/// <summary>
	/// Invoked when a range of particles have been deleted.
	/// </summary>
	public event ParticlesDeletedCallback? ParticlesDeleted;

	/// <summary>
	/// Creates a new ParticleSystemState with the specified initial particle capacity.
	/// </summary>
	public ParticleSystemState(int initCapacity)
	{
		if (initCapacity <= 0)
		{
			throw new ArgumentOutOfRangeException("initCapacity");
		}
		_capacity = initCapacity;
	}

	/// <summary>
	/// Releases the memory allocated for the particles.
	/// </summary>
	public void Dispose()
	{
		for (int i = 0; i < _allDatas.Count; i++)
		{
			_allDatas[i].Dispose();
		}
	}

	/// <summary>
	/// Allocates memory for the specified number of particles.
	/// </summary>
	/// <returns>The starting index of the newly-allocated particles.</returns>
	public int AllocParticles(int count)
	{
		int oldCount = ParticleCount;
		ParticleCount += count;
		if (ParticleCount > _capacity)
		{
			_capacity = ParticleCount * 2;
			for (int i = 0; i < _allDatas.Count; i++)
			{
				_allDatas[i].ChangeCapacity(_capacity);
			}
		}
		for (int j = 0; j < _allDatas.Count; j++)
		{
			_allDatas[j].InitData(oldCount, count);
		}
		ParticlesAllocated?.Invoke(this, count);
		return oldCount;
	}

	/// <summary>
	/// Deletes the specified range of particles.
	/// </summary>
	public void DeleteParticles(int startIndex, int count)
	{
		switch (DeleteMode)
		{
		case ParticleDeleteMode.Fast:
		{
			for (int j = 0; j < _allDatas.Count; j++)
			{
				_allDatas[j].FastDeleteRange(startIndex, count, ParticleCount);
			}
			break;
		}
		case ParticleDeleteMode.KeepOrder:
		{
			for (int i = 0; i < _allDatas.Count; i++)
			{
				_allDatas[i].DeleteRange(startIndex, count, ParticleCount);
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
		}
		ParticleCount -= count;
		ParticlesDeleted?.Invoke(this, startIndex, count);
	}

	/// <summary>
	/// Returns a pointer to the particle data matching the specified ID.
	/// If necessary, the data will be allocated with sufficient size for the specified type.
	/// </summary>
	public unsafe void* GetParticleData(ParticleDataID id, ParticleDataType type)
	{
		switch (type)
		{
		case ParticleDataType.Angle:
			type = ParticleDataType.Float;
			break;
		case ParticleDataType.Color:
			type = ParticleDataType.Vector4;
			break;
		}
		lock (_d)
		{
			ParticleData[] arr = _d[(int)type];
			uint index = id;
			if (arr == null)
			{
				uint length = Mathx.Max(index * 2, 8u);
				arr = new ParticleData[length];
				_d[(int)type] = arr;
			}
			else if (index >= arr.Length)
			{
				uint newLength = index * 2;
				ParticleData[] newArr = new ParticleData[newLength];
				Array.Copy(arr, newArr, arr.Length);
				arr = newArr;
				_d[(int)type] = arr;
			}
			ParticleData pd = arr[index];
			if (pd == null)
			{
				pd = (arr[index] = new ParticleData(type, id, _capacity));
				_allDatas.Add(pd);
			}
			pd.UsedFlag = _usedFlag;
			return pd.Pointer;
		}
	}

	/// <summary>
	/// Deallocates the memory for any sets of particle data that haven't been used since the last call to DeallocUnused().
	/// </summary>
	public void DeallocUnused()
	{
		_allDatas.RemoveAll((ParticleData pd) =>
		{
			if (pd.UsedFlag != _usedFlag)
			{
				_d[(int)pd.Type][(uint)pd.ID].Dispose();
				_d[(int)pd.Type][(uint)pd.ID] = null;
				return true;
			}
			_d[(int)pd.Type][(uint)pd.ID].UsedFlag = !_usedFlag;
			return false;
		});
		_usedFlag = !_usedFlag;
	}
}

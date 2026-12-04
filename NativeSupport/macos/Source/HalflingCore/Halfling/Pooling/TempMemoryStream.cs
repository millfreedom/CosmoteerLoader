using System.IO;

namespace Halfling.Pooling;

/// <summary>
/// A MemoryStream that is only used for short duration and then recycled for reuse later.
/// Call TempMemoryStream.Alloc() to get a temporary MemoryStream, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempMemoryStream : MemoryStream
{
	/// <summary>
	/// Gets a BinaryWriter which can be used to write to this TempMemoryStream.
	/// </summary>
	public BinaryWriter Writer { get; }

	/// <summary>
	/// Gets a BinaryReader which can be used to read from this TempMemoryStream.
	/// </summary>
	public BinaryReader Reader { get; }

	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempMemoryStream()
	{
		ObjectPool<TempMemoryStream>.Allocator = () => new TempMemoryStream();
		ObjectPool<TempMemoryStream>.Deinitializer = (TempMemoryStream obj) =>
		{
			obj.Position = 0L;
			obj.SetLength(0L);
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempMemoryStream()
	{
		Writer = new BinaryWriter(this);
		Reader = new BinaryReader(this);
	}

	/// <summary>
	/// Returns a new TempMemoryStream, allocating it if necessary.
	/// </summary>
	public static TempMemoryStream Alloc()
	{
		return ObjectPool<TempMemoryStream>.Alloc();
	}

	/// <summary>
	/// Clears this TempMemoryStream and then marks it for later reuse.
	/// </summary>
	/// <param name="disposing"></param>
	protected override void Dispose(bool disposing)
	{
		ObjectPool<TempMemoryStream>.Recycle(this);
	}
}

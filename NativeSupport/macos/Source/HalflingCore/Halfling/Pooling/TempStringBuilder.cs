using System;
using System.Text;

namespace Halfling.Pooling;

/// <summary>
/// A StringBuilder that is used only for short durations and then recycled for reuse later.
/// Call TempStringBuilder.Alloc() to get a temporary StringBuilder, and then call Dispose() to free it
/// for later reuse.
/// </summary>
public class TempStringBuilder : IDisposable
{
	/// <summary>
	/// The StringBuilder class is sealed (not inheritible), so this provides access to the StringBuilder instance.
	/// </summary>
	public StringBuilder StringBuilder { get; } = new StringBuilder();

	/// <summary>
	/// Initializes the ObjectPool.
	/// </summary>
	static TempStringBuilder()
	{
		ObjectPool<TempStringBuilder>.Allocator = () => new TempStringBuilder();
		ObjectPool<TempStringBuilder>.Deinitializer = (TempStringBuilder obj) =>
		{
			obj.StringBuilder.Clear();
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc() call.
	/// </summary>
	private TempStringBuilder()
	{
	}

	/// <summary>
	/// Returns a new TempStringBuilder, allocating it if necessary.
	/// </summary>
	public static TempStringBuilder Alloc()
	{
		return ObjectPool<TempStringBuilder>.Alloc();
	}

	/// <summary>
	/// Returns a new TempStringBuilder, allocating it if necessary.
	/// Initializes it with the specified string.
	/// </summary>
	public static TempStringBuilder Alloc(string str)
	{
		TempStringBuilder tsb = Alloc();
		tsb.StringBuilder.Append(str);
		return tsb;
	}

	/// <summary>
	/// Returns a new TempStringBuilder, allocating it if necessary.
	/// </summary>
	/// <param name="sb">The actual wrapped StringBuild object.</param>
	public static TempStringBuilder Alloc(out StringBuilder sb)
	{
		TempStringBuilder ret = ObjectPool<TempStringBuilder>.Alloc();
		sb = ret.StringBuilder;
		return ret;
	}

	/// <summary>
	/// Returns a new TempStringBuilder, allocating it if necessary.
	/// Initializes it with the specified string.
	/// </summary>
	/// <param name="sb">The actual wrapped StringBuild object.</param>
	public static TempStringBuilder Alloc(string str, out StringBuilder sb)
	{
		TempStringBuilder tsb = Alloc();
		sb = tsb.StringBuilder;
		sb.Append(str);
		return tsb;
	}

	/// <summary>
	/// Clears this TempStringBuilder and then marks it for later reuse.
	/// </summary>
	public void Dispose()
	{
		ObjectPool<TempStringBuilder>.Recycle(this);
	}

	/// <summary>
	/// Returns the string built by the contained StringBuilder.
	/// </summary>
	public override string ToString()
	{
		return StringBuilder.ToString();
	}

	/// <summary>
	/// Implicitly casts a TempStringBuilder to its internal StringBuilder object.
	/// </summary>
	public static implicit operator StringBuilder(TempStringBuilder tsb)
	{
		return tsb.StringBuilder;
	}
}

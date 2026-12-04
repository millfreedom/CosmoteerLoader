using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;

namespace Halfling;

/// <summary>
/// Contains miscellaneous extension methods.
/// </summary>
public static class Extensions
{
	private static readonly ThreadLocal<byte[]> s_buf = new ThreadLocal<byte[]>(() => new byte[1024]);

	/// <summary>
	/// Returns whether this Type is a subclass of the specified, possibly incomplete-generic, Type.
	/// <param name="includeInterfaces">If true, this will return true even if 'generic' is an interface so long as 'toCheck' implements that interface.</param>
	/// </summary>
	public static bool IsSubclassOfRawGeneric(this Type toCheck, Type generic, bool includeInterfaces)
	{
		if (toCheck == null)
		{
			throw new ArgumentNullException("toCheck");
		}
		if (generic == null)
		{
			throw new ArgumentNullException("generic");
		}
		Type t = toCheck;
		while (t != null && t != typeof(object))
		{
			Type cur = (t.IsGenericType ? t.GetGenericTypeDefinition() : toCheck);
			if (generic == cur)
			{
				return true;
			}
			t = t.BaseType;
		}
		return false;
	}

	/// <summary>
	/// Returns the MethodInfo for a fully-defined generic method with the specified generic type arguments and parameter types, or null if no such method could be found.
	/// </summary>
	public static MethodInfo? GetGenericMethod(this Type type, string methodName, BindingFlags bindingFlags, Type[] genericTypeArguments, Type[] parameterTypes)
	{
		if (type == null)
		{
			throw new ArgumentNullException("type");
		}
		if (methodName == null)
		{
			throw new ArgumentNullException("methodName");
		}
		if (genericTypeArguments == null)
		{
			throw new ArgumentNullException("genericTypeArguments");
		}
		if (parameterTypes == null)
		{
			throw new ArgumentNullException("parameterTypes");
		}
		MethodInfo[] methods = type.GetMethods(bindingFlags);
		MethodInfo[] array = methods;
		foreach (MethodInfo method in array)
		{
			if (!(method.Name != methodName) && method.GetGenericArguments().Length == genericTypeArguments.Length)
			{
				MethodInfo genericMethod = ((genericTypeArguments.Length != 0) ? method.MakeGenericMethod(genericTypeArguments) : method);
				ParameterInfo[] parameters = genericMethod.GetParameters();
				if (parameters.Length == parameterTypes.Length && parameterTypes.SequenceEqual(parameters.Select((ParameterInfo pi) => pi.ParameterType)))
				{
					return genericMethod;
				}
			}
		}
		return null;
	}

	/// <summary>
	/// Returns all of the types in this assembly, except for the ones that couldn't be loaded.
	/// </summary>
	public static IEnumerable<Type> GetLoadableTypes(this Assembly assembly)
	{
		if (assembly == null)
		{
			throw new ArgumentNullException("assembly");
		}
		try
		{
			return assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			return ex.Types.Where((Type t) => t != null);
		}
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Squared(this byte num)
	{
		return (byte)(num * num);
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Squared(this sbyte num)
	{
		return (sbyte)(num * num);
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Squared(this short num)
	{
		return (short)(num * num);
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Squared(this ushort num)
	{
		return (ushort)(num * num);
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Squared(this int num)
	{
		return num * num;
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Squared(this uint num)
	{
		return num * num;
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Squared(this long num)
	{
		return num * num;
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Squared(this ulong num)
	{
		return num * num;
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Squared(this float num)
	{
		return num * num;
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Squared(this double num)
	{
		return num * num;
	}

	/// <summary>
	/// Returns the square of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static decimal Squared(this decimal num)
	{
		return num * num;
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static byte Cubed(this byte num)
	{
		return (byte)(num * num * num);
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static sbyte Cubed(this sbyte num)
	{
		return (sbyte)(num * num * num);
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static short Cubed(this short num)
	{
		return (short)(num * num * num);
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ushort Cubed(this ushort num)
	{
		return (ushort)(num * num * num);
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static int Cubed(this int num)
	{
		return num * num * num;
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static uint Cubed(this uint num)
	{
		return num * num * num;
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static long Cubed(this long num)
	{
		return num * num * num;
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ulong Cubed(this ulong num)
	{
		return num * num * num;
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static float Cubed(this float num)
	{
		return num * num * num;
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static double Cubed(this double num)
	{
		return num * num * num;
	}

	/// <summary>
	/// Returns the cube of this number.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static decimal Cubed(this decimal num)
	{
		return num * num * num;
	}

	/// <summary>
	/// Returns whether this nullable value type is equal to the specified other nullable value type.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Equals<T>(this T? self, T? other) where T : struct, IEquatable<T>
	{
		if (!self.HasValue)
		{
			return !other.HasValue;
		}
		if (!other.HasValue)
		{
			return false;
		}
		return self.Value.Equals(other.Value);
	}

	/// <summary>
	/// Returns whether this value type is equal to the specified other nullable value type.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Equals<T>(this T self, T? other) where T : struct, IEquatable<T>
	{
		if (!other.HasValue)
		{
			return false;
		}
		return self.Equals(other.Value);
	}

	/// <summary>
	/// Returns whether this nullable value type is equal to the specified other value type.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static bool Equals<T>(this T? self, T other) where T : struct, IEquatable<T>
	{
		if (!self.HasValue)
		{
			return false;
		}
		return self.Value.Equals(other);
	}

	/// <summary>
	/// Returns the result of truncating this string so that it is no longer than the specified length.
	/// </summary>
	public static string Truncate(this string str, int maxLength)
	{
		if (str.Length > maxLength)
		{
			return str.Substring(0, maxLength);
		}
		return str;
	}

	/// <summary>
	/// Removes all of the characters from this string that match the specified predicate.
	/// </summary>
	public static string RemoveCharacters(this string str, Predicate<char> test)
	{
		if (test == null)
		{
			throw new ArgumentNullException("test");
		}
		StringBuilder sb = null;
		for (int i = 0; i < str.Length; i++)
		{
			char c = str[i];
			if (test(c))
			{
				if (sb == null)
				{
					sb = new StringBuilder(str, 0, i, str.Length);
				}
			}
			else
			{
				sb?.Append(c);
			}
		}
		return sb?.ToString() ?? str;
	}

	/// <summary>
	/// Writes the specified number of bytes at the specified memory address into this Stream.
	/// </summary>
	public unsafe static void Write(this Stream stream, byte* ptr, int bytes)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		byte[] buf = s_buf.Value;
		fixed (byte* bufPtr = buf)
		{
			while (bytes > 0)
			{
				int count = Mathx.Min(bytes, buf.Length);
				Unsafe.CopyBlock(bufPtr, ptr, (uint)count);
				stream.Write(buf, 0, count);
				ptr += count;
				bytes -= count;
			}
		}
	}

	/// <summary>
	/// Reads up to the specified number of bytes into the specified memory address from this Stream.
	/// </summary>
	/// <returns>The number of bytes that were able to be read before reaching the end of the stream.</returns>
	public unsafe static int Read(this Stream stream, byte* ptr, int bytes)
	{
		if (stream == null)
		{
			throw new ArgumentNullException("stream");
		}
		byte[] buf = s_buf.Value;
		int total = 0;
		fixed (byte* bufPtr = buf)
		{
			while (bytes > 0)
			{
				int count = Mathx.Min(bytes, buf.Length);
				int read = stream.Read(buf, 0, count);
				total += read;
				Unsafe.CopyBlock(ptr, bufPtr, (uint)read);
				if (read < count)
				{
					break;
				}
				ptr += read;
				bytes -= read;
			}
		}
		return total;
	}

	/// <summary>
	/// Writes the specified number of bytes at the specified memory address into this BinaryWriter.
	/// </summary>
	public unsafe static void Write(this BinaryWriter writer, byte* ptr, int bytes)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.BaseStream.Write(ptr, bytes);
	}

	/// <summary>
	/// Reads up to the specified number of bytes into the specified memory address from this BinaryReader.
	/// </summary>
	/// <returns>The number of bytes that were able to be read before reaching the end of the stream.</returns>
	public unsafe static int Read(this BinaryReader reader, byte* ptr, int bytes)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		return reader.BaseStream.Read(ptr, bytes);
	}
}

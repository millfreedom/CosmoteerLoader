using System;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Represents a primitive pair managed by an <see cref="T:Cosmoteer.Ships.Rendering.AtlasPrimitiveManager`2" />.
/// </summary>
/// <typeparam name="T1">The first primitive data type.</typeparam>
/// <typeparam name="T2">The second primitive data type.</typeparam>
internal interface IManagedAtlasPrimitive<T1, T2> : IDisposable where T1 : unmanaged where T2 : unmanaged
{
	/// <summary>
	/// The <see cref="T:Cosmoteer.Ships.Rendering.AtlasPrimitiveManager`2" /> that manages this primitive pair.
	/// </summary>
	AtlasPrimitiveManager<T1, T2>? Manager { get; }

	/// <summary>
	/// The first primitive data.
	/// </summary>
	T1 Data1 { get; set; }

	/// <summary>
	/// The second primitive data.
	/// </summary>
	T2 Data2 { get; set; }
}

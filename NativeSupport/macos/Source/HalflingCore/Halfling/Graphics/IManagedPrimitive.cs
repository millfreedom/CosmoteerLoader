using System;

namespace Halfling.Graphics;

public interface IManagedPrimitive<T1, T2> : IDisposable where T1 : unmanaged where T2 : unmanaged
{
	PrimitiveManager<T1, T2>? Manager { get; }

	T1 Data1 { get; set; }

	T2 Data2 { get; set; }

	int Index { get; }
}

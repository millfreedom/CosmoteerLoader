using System;

namespace Halfling.Scene2D;

/// <summary>
/// Contains bitwise mask flags for each of the 32 layers.
/// </summary>
[Flags]
public enum MaskFlags : uint
{
	None = 0u,
	Layer0 = 1u,
	Layer1 = 2u,
	Layer2 = 4u,
	Layer3 = 8u,
	Layer4 = 0x10u,
	Layer5 = 0x20u,
	Layer6 = 0x40u,
	Layer7 = 0x80u,
	Layer8 = 0x100u,
	Layer9 = 0x200u,
	Layer10 = 0x400u,
	Layer11 = 0x800u,
	Layer12 = 0x1000u,
	Layer13 = 0x2000u,
	Layer14 = 0x4000u,
	Layer15 = 0x8000u,
	Layer16 = 0x10000u,
	Layer17 = 0x20000u,
	Layer18 = 0x40000u,
	Layer19 = 0x80000u,
	Layer20 = 0x100000u,
	Layer21 = 0x200000u,
	Layer22 = 0x400000u,
	Layer23 = 0x800000u,
	Layer24 = 0x1000000u,
	Layer25 = 0x2000000u,
	Layer26 = 0x4000000u,
	Layer27 = 0x8000000u,
	Layer28 = 0x10000000u,
	Layer29 = 0x20000000u,
	Layer30 = 0x40000000u,
	Layer31 = 0x80000000u,
	All = Layer0 | Layer1 | Layer2 | Layer3 | Layer4 | Layer5 | Layer6 | Layer7 | Layer8 | Layer9 | Layer10 | Layer11 | Layer12 | Layer13 | Layer14 | Layer15 | Layer16 | Layer17 | Layer18 | Layer19 | Layer20 | Layer21 | Layer22 | Layer23 | Layer24 | Layer25 | Layer26 | Layer27 | Layer28 | Layer29 | Layer30 | Layer31
}

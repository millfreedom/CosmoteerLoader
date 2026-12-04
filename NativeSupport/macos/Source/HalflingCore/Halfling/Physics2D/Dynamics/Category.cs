using System;

namespace Halfling.Physics2D.Dynamics;

[Flags]
public enum Category
{
	None = 0,
	Cat1 = 1,
	Cat2 = 2,
	Cat3 = 4,
	Cat4 = 8,
	Cat5 = 0x10,
	Cat6 = 0x20,
	Cat7 = 0x40,
	Cat8 = 0x80,
	Cat9 = 0x100,
	Cat10 = 0x200,
	Cat11 = 0x400,
	Cat12 = 0x800,
	Cat13 = 0x1000,
	Cat14 = 0x2000,
	Cat15 = 0x4000,
	Cat16 = 0x8000,
	Cat17 = 0x10000,
	Cat18 = 0x20000,
	Cat19 = 0x40000,
	Cat20 = 0x80000,
	Cat21 = 0x100000,
	Cat22 = 0x200000,
	Cat23 = 0x400000,
	Cat24 = 0x800000,
	Cat25 = 0x1000000,
	Cat26 = 0x2000000,
	Cat27 = 0x4000000,
	Cat28 = 0x8000000,
	Cat29 = 0x10000000,
	Cat30 = 0x20000000,
	Cat31 = 0x40000000,
	All = Cat1 | Cat2 | Cat3 | Cat4 | Cat5 | Cat6 | Cat7 | Cat8 | Cat9 | Cat10 | Cat11 | Cat12 | Cat13 | Cat14 | Cat15 | Cat16 | Cat17 | Cat18 | Cat19 | Cat20 | Cat21 | Cat22 | Cat23 | Cat24 | Cat25 | Cat26 | Cat27 | Cat28 | Cat29 | Cat30 | Cat31
}

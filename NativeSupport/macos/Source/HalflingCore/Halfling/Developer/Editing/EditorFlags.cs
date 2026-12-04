using System;

namespace Halfling.Developer.Editing;

/// <summary>
/// Specifies options for how an editor allows a particular type to be edited.
/// </summary>
[Flags]
public enum EditorFlags
{
	None = 0,
	/// <summary>
	/// The reference or value should not be modified, but the members inside the object may be modified so long as MembersReadOnly isn't set.
	/// </summary>
	ReadOnly = 1,
	/// <summary>
	/// The object may be replaced will a null reference. (Assuming it is not ReferenceReadOnly.)
	/// </summary>
	Nullable = 2,
	/// <summary>
	/// The elements contained in the array or collection may be replaced with null references. (Assuming it is not MembersReadOnly.)
	/// </summary>
	ElementsNullable = 4,
	/// <summary>
	/// The object should be edited as its actual runtime type instead of the declared type.
	/// </summary>
	Polymorphic = 8,
	/// <summary>
	/// The elements contained in the array or collection should be edited as their individual runtime types instead of the declared element type.
	/// </summary>
	ElementsPolymorphic = 0x10
}

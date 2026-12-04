namespace Halfling.Collections;

/// <summary>
/// Describes what to do if a key is already in the tree when doing an
/// insertion.
/// </summary>
internal enum DuplicatePolicy
{
	InsertFirst,
	InsertLast,
	ReplaceFirst,
	ReplaceLast,
	DoNothing
}

using System;

namespace Halfling.Developer.Editing;

/// <summary>
/// If an editor has an opportunity to allocate a new class, struct, or interface of the attributed type,
/// then an option will be given to allocate one of its subclasses instead.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface)]
public class EditorInstantiateSubclassesAttribute : Attribute
{
}

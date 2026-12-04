using System;

namespace Cosmoteer.Scripting;

/// <summary>
/// Marks a class whose public instance properties and methods (declared directly on that class) can be accessed by rules scripts.
/// </summary>
/// <remarks>
/// Every public instance member declared on a class with this attribute is exposed to (potentially malicious) mods,
/// so such classes should only expose read-only data or carefully-vetted operations.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class ScriptAccessibleAttribute : Attribute
{
}

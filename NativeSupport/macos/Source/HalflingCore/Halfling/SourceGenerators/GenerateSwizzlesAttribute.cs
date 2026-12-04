using System;

namespace Halfling.SourceGenerators;

/// <summary>
/// Instructs the SwizzlesGenerator to generate swizzles code for the attributed type.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true)]
public class GenerateSwizzlesAttribute : Attribute
{
	/// <summary>
	/// Gets an array of our members to be swizzled from.
	/// </summary>
	public string[] FromMembers { get; }

	/// <summary>
	/// Gets the type of object to which our members will be swizzled from.
	/// </summary>
	public string ToType { get; }

	/// <summary>
	/// Gets an array of ToType's members to which 'FromMembers' will be swizzled.
	/// </summary>
	public string[] ToMembers { get; }

	/// <summary>
	/// Creates a new GenerateSwizzlesAttribute.
	/// </summary>
	public GenerateSwizzlesAttribute(string[] fromMembers, string toType, string[] toMembers)
	{
		FromMembers = fromMembers;
		ToType = toType;
		ToMembers = toMembers;
	}
}

using System;
using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Outputs a value chosen at random from a range of values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetRandom")]
public class ParticleSetRandom : BaseParticleDataUpdater, IEditable
{
	public override string TypeName => "Random";

	/// <summary>
	/// Gets or sets the data that will received the lerped values.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Data (Out)")]
	public ParticleDataID DataOut { get; set; } = ParticleDataID.Allocate("a");

	/// <summary>
	/// Gets or sets the range of values that will be lerped through.
	/// </summary>
	[Serialize(Alias = "", Optional = true)]
	public FlexRange Range { get; set; }

	/// <summary>
	/// Updates the data for a number of particles.
	/// </summary>
	/// <param name="state">The ParticleSystemState object containing the particle data to be updated.</param>
	/// <param name="dt">The current delta-time.</param>
	/// <param name="startIndex">The index of the first particle to update.</param>
	/// <param name="count">The number of particles to update.</param>
	/// <param name="rand">A thread-safe random number generator that can be used to generate random numbers as-needed.</param>
	protected override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		switch (Range.Type)
		{
		case ParticleDataType.Float:
		case ParticleDataType.Angle:
			DoFloat(state, rand, startIndex, count);
			break;
		case ParticleDataType.Vector2:
			DoVector2(state, rand, startIndex, count);
			break;
		case ParticleDataType.Vector3:
			DoVector3(state, rand, startIndex, count);
			break;
		case ParticleDataType.Vector4:
		case ParticleDataType.Color:
			DoVector4Color(state, rand, startIndex, count);
			break;
		case ParticleDataType.Int:
			DoInt(state, rand, startIndex, count);
			break;
		case ParticleDataType.IntVector2:
			DoIntVector2(state, rand, startIndex, count);
			break;
		case ParticleDataType.IntVector3:
			DoIntVector3(state, rand, startIndex, count);
			break;
		case ParticleDataType.IntVector4:
			DoIntVector4(state, rand, startIndex, count);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to float data.
	/// </summary>
	private unsafe void DoFloat(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		float* data = (float*)state.GetParticleData(DataOut, ParticleDataType.Float) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.Single(Range.FloatRange);
		}
	}

	/// <summary>
	/// Applies the operator to Vector2 data.
	/// </summary>
	private unsafe void DoVector2(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		Vector2* data = (Vector2*)state.GetParticleData(DataOut, ParticleDataType.Vector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.Vector2(Range.Vector2Range);
		}
	}

	/// <summary>
	/// Applies the operator to Vector3 data.
	/// </summary>
	private unsafe void DoVector3(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		Vector3* data = (Vector3*)state.GetParticleData(DataOut, ParticleDataType.Vector3) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.Vector3(Range.Vector3Range);
		}
	}

	/// <summary>
	/// Applies the operator to Vector4/Color data.
	/// </summary>
	private unsafe void DoVector4Color(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		Vector4* data = (Vector4*)state.GetParticleData(DataOut, ParticleDataType.Vector4) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.Vector4(Range.Vector4Range);
		}
	}

	/// <summary>
	/// Applies the operator to int data.
	/// </summary>
	private unsafe void DoInt(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		int* data = (int*)state.GetParticleData(DataOut, ParticleDataType.Int) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.Int32(Range.IntRange);
		}
	}

	/// <summary>
	/// Applies the operator to IntVector2 data.
	/// </summary>
	private unsafe void DoIntVector2(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		IntVector2* data = (IntVector2*)state.GetParticleData(DataOut, ParticleDataType.IntVector2) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.IntVector2(Range.IntVector2Range);
		}
	}

	/// <summary>
	/// Applies the operator to IntVector3 data.
	/// </summary>
	private unsafe void DoIntVector3(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		IntVector3* data = (IntVector3*)state.GetParticleData(DataOut, ParticleDataType.IntVector3) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.IntVector3(Range.IntVector3Range);
		}
	}

	/// <summary>
	/// Applies the operator to IntVector4 data.
	/// </summary>
	private unsafe void DoIntVector4(ParticleSystemState state, Rand r, int startIndex, int count)
	{
		IntVector4* data = (IntVector4*)state.GetParticleData(DataOut, ParticleDataType.IntVector4) + startIndex;
		for (int i = 0; i < count; i++)
		{
			data[i] = r.IntVector4(Range.IntVector4Range);
		}
	}

	/// <summary>
	/// Returns the EditorFormFactor which indicates how the GUI created by OnEditorGui should be inserted into its parent GUI.
	/// </summary>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	EditorFormFactor IEditable.GetEditorFormFactor(EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		return ef.GetEditorFormFactor(GetType(), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
	}

	/// <summary>
	/// Uses the passed QuickGui object to create an editor GUI for this object.
	/// </summary>
	/// <param name="gui">The QuickGui object used to create the GUI.</param>
	/// <param name="ef">The EditorFactory making the call.</param>
	/// <param name="member">The MemberInfo for the field or property being edited. May be null if the object being edited isn't from a field or property.</param>
	/// <param name="curPath">The current path of the value being edited. Useful for creating uniquely-named variables.</param>
	/// <param name="flags">Flags indicating what modifications should be allowed on the object.</param>
	/// <returns>The new object value as edited by the user.</returns>
	object? IEditable.OnEditorGui(QuickGui gui, EditorFactory ef, MemberInfo? member, string curPath, EditorFlags flags)
	{
		CreateQuickGuiTypeNameLabel(gui);
		Range = (FlexRange)ef.OnEditorGui(gui, typeof(FlexValue), null, Range, curPath + "/Range", flags);
		ef.OnEditorGui(gui, GetType(), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
		return this;
	}
}

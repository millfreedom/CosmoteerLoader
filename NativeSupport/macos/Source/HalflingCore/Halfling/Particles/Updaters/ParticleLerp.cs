using System;
using System.Numerics;
using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Outputs a value linearly-interpolated based on an input float and constant values.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "Lerp")]
public class ParticleLerp : BaseParticleDataUpdater, IEditable
{
	public override string TypeName => "Lerp";

	/// <summary>
	/// Gets or sets the data that stores the T values used for the lerp.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Lerp (In, Float)")]
	public ParticleDataID LerpIn { get; set; } = ParticleDataID.Allocate("t");

	/// <summary>
	/// Gets or sets the data that will received the lerped values.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Data (Out)")]
	public ParticleDataID DataOut { get; set; } = ParticleDataID.Allocate("a");

	/// <summary>
	/// Gets or sets whether the LerpIn value should be inverted.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Invert { get; set; }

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
	protected unsafe override void UpdateParticles(ParticleSystemState state, in ParticleDeltaTime dt, int startIndex, int count, Rand rand)
	{
		float* t = (float*)state.GetParticleData(LerpIn, ParticleDataType.Float) + startIndex;
		switch (Range.Type)
		{
		case ParticleDataType.Float:
		case ParticleDataType.Angle:
			DoFloat(state, t, startIndex, count);
			break;
		case ParticleDataType.Vector2:
			DoVector2(state, t, startIndex, count);
			break;
		case ParticleDataType.Vector3:
			DoVector3(state, t, startIndex, count);
			break;
		case ParticleDataType.Vector4:
		case ParticleDataType.Color:
			DoVector4Color(state, t, startIndex, count);
			break;
		case ParticleDataType.Int:
			DoInt(state, t, startIndex, count);
			break;
		case ParticleDataType.IntVector2:
			DoIntVector2(state, t, startIndex, count);
			break;
		case ParticleDataType.IntVector3:
			DoIntVector3(state, t, startIndex, count);
			break;
		case ParticleDataType.IntVector4:
			DoIntVector4(state, t, startIndex, count);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Applies the operator to float data.
	/// </summary>
	private unsafe void DoFloat(ParticleSystemState state, float* t, int startIndex, int count)
	{
		float* data = (float*)state.GetParticleData(DataOut, ParticleDataType.Float) + startIndex;
		float from;
		float delta;
		if (Invert)
		{
			from = Range.FloatRange.Max;
			delta = Range.FloatRange.Min - Range.FloatRange.Max;
		}
		else
		{
			from = Range.FloatRange.Min;
			delta = Range.FloatRange.Max - Range.FloatRange.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + delta * t[i];
		}
	}

	/// <summary>
	/// Applies the operator to Vector2 data.
	/// </summary>
	private unsafe void DoVector2(ParticleSystemState state, float* t, int startIndex, int count)
	{
		System.Numerics.Vector2* data = (System.Numerics.Vector2*)state.GetParticleData(DataOut, ParticleDataType.Vector2) + startIndex;
		System.Numerics.Vector2 from;
		System.Numerics.Vector2 delta;
		if (Invert)
		{
			FlexRange range = Range;
			from = range.Vector2Range.Max;
			range = Range;
			ref Halfling.Geometry.Vector2 min = ref range.Vector2Range.Min;
			FlexRange range2 = Range;
			delta = min - range2.Vector2Range.Max;
		}
		else
		{
			FlexRange range = Range;
			from = range.Vector2Range.Min;
			range = Range;
			ref Halfling.Geometry.Vector2 max = ref range.Vector2Range.Max;
			FlexRange range2 = Range;
			delta = max - range2.Vector2Range.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + delta * t[i];
		}
	}

	/// <summary>
	/// Applies the operator to Vector3 data.
	/// </summary>
	private unsafe void DoVector3(ParticleSystemState state, float* t, int startIndex, int count)
	{
		System.Numerics.Vector3* data = (System.Numerics.Vector3*)state.GetParticleData(DataOut, ParticleDataType.Vector3) + startIndex;
		System.Numerics.Vector3 from;
		System.Numerics.Vector3 delta;
		if (Invert)
		{
			FlexRange range = Range;
			from = range.Vector3Range.Max;
			range = Range;
			ref Halfling.Geometry.Vector3 min = ref range.Vector3Range.Min;
			FlexRange range2 = Range;
			delta = min - range2.Vector3Range.Max;
		}
		else
		{
			FlexRange range = Range;
			from = range.Vector3Range.Min;
			range = Range;
			ref Halfling.Geometry.Vector3 max = ref range.Vector3Range.Max;
			FlexRange range2 = Range;
			delta = max - range2.Vector3Range.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + delta * t[i];
		}
	}

	/// <summary>
	/// Applies the operator to Vector4/Color data.
	/// </summary>
	private unsafe void DoVector4Color(ParticleSystemState state, float* t, int startIndex, int count)
	{
		System.Numerics.Vector4* data = (System.Numerics.Vector4*)state.GetParticleData(DataOut, ParticleDataType.Vector4) + startIndex;
		System.Numerics.Vector4 from;
		System.Numerics.Vector4 delta;
		if (Invert)
		{
			FlexRange range = Range;
			from = range.Vector4Range.Max;
			range = Range;
			ref Halfling.Geometry.Vector4 min = ref range.Vector4Range.Min;
			FlexRange range2 = Range;
			delta = min - range2.Vector4Range.Max;
		}
		else
		{
			FlexRange range = Range;
			from = range.Vector4Range.Min;
			range = Range;
			ref Halfling.Geometry.Vector4 max = ref range.Vector4Range.Max;
			FlexRange range2 = Range;
			delta = max - range2.Vector4Range.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + delta * t[i];
		}
	}

	/// <summary>
	/// Applies the operator to int data.
	/// </summary>
	private unsafe void DoInt(ParticleSystemState state, float* t, int startIndex, int count)
	{
		int* data = (int*)state.GetParticleData(DataOut, ParticleDataType.Int) + startIndex;
		int from;
		int delta;
		if (Invert)
		{
			from = Range.IntRange.Max;
			delta = Range.IntRange.Min - Range.IntRange.Max;
		}
		else
		{
			from = Range.IntRange.Min;
			delta = Range.IntRange.Max - Range.IntRange.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + (int)((float)delta * t[i]);
		}
	}

	/// <summary>
	/// Applies the operator to IntVector2 data.
	/// </summary>
	private unsafe void DoIntVector2(ParticleSystemState state, float* t, int startIndex, int count)
	{
		IntVector2* data = (IntVector2*)state.GetParticleData(DataOut, ParticleDataType.IntVector2) + startIndex;
		IntVector2 from;
		IntVector2 delta;
		if (Invert)
		{
			from = Range.IntVector2Range.Max;
			FlexRange range = Range;
			ref IntVector2 min = ref range.IntVector2Range.Min;
			FlexRange range2 = Range;
			delta = min - range2.IntVector2Range.Max;
		}
		else
		{
			from = Range.IntVector2Range.Min;
			FlexRange range = Range;
			ref IntVector2 max = ref range.IntVector2Range.Max;
			FlexRange range2 = Range;
			delta = max - range2.IntVector2Range.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + (IntVector2)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector2)delta * t[i]);
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Applies the operator to IntVector3 data.
	/// </summary>
	private unsafe void DoIntVector3(ParticleSystemState state, float* t, int startIndex, int count)
	{
		IntVector3* data = (IntVector3*)state.GetParticleData(DataOut, ParticleDataType.IntVector3) + startIndex;
		IntVector3 from;
		IntVector3 delta;
		if (Invert)
		{
			from = Range.IntVector3Range.Max;
			FlexRange range = Range;
			ref IntVector3 min = ref range.IntVector3Range.Min;
			FlexRange range2 = Range;
			delta = min - range2.IntVector3Range.Max;
		}
		else
		{
			from = Range.IntVector3Range.Min;
			FlexRange range = Range;
			ref IntVector3 max = ref range.IntVector3Range.Max;
			FlexRange range2 = Range;
			delta = max - range2.IntVector3Range.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + (IntVector3)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector3)delta * t[i]);
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Applies the operator to IntVector4 data.
	/// </summary>
	private unsafe void DoIntVector4(ParticleSystemState state, float* t, int startIndex, int count)
	{
		IntVector4* data = (IntVector4*)state.GetParticleData(DataOut, ParticleDataType.IntVector4) + startIndex;
		IntVector4 from;
		IntVector4 delta;
		if (Invert)
		{
			from = Range.IntVector4Range.Max;
			FlexRange range = Range;
			ref IntVector4 min = ref range.IntVector4Range.Min;
			FlexRange range2 = Range;
			delta = min - range2.IntVector4Range.Max;
		}
		else
		{
			from = Range.IntVector4Range.Min;
			FlexRange range = Range;
			ref IntVector4 max = ref range.IntVector4Range.Max;
			FlexRange range2 = Range;
			delta = max - range2.IntVector4Range.Min;
		}
		for (int i = 0; i < count; i++)
		{
			data[i] = from + (IntVector4)ILSpyHelper_AsRefReadOnly((Halfling.Geometry.Vector4)delta * t[i]);
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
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

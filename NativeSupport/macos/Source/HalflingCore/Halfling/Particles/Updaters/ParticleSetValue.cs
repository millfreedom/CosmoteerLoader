using System;
using System.Reflection;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Initializes particle data to a constant value.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "SetValue")]
public class ParticleSetValue : BaseParticleDataUpdater, IEditable
{
	public override string TypeName => "Set Value";

	/// <summary>
	/// Gets or sets the data that will be initialized to the value.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Data (Out)")]
	public ParticleDataID DataOut { get; set; } = ParticleDataID.Allocate("a");

	/// <summary>
	/// Gets or sets the type of data and value to which it will be set.
	/// </summary>
	[Serialize(Alias = "", Optional = true)]
	public FlexValue Value { get; set; }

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
		switch (Value.Type)
		{
		case ParticleDataType.Float:
		case ParticleDataType.Angle:
		{
			float* floatData = (float*)state.GetParticleData(DataOut, ParticleDataType.Float) + startIndex;
			for (int num2 = 0; num2 < count; num2++)
			{
				floatData[num2] = Value.FloatValue;
			}
			break;
		}
		case ParticleDataType.Vector2:
		{
			Vector2* float2Data = (Vector2*)state.GetParticleData(DataOut, ParticleDataType.Vector2) + startIndex;
			for (int l = 0; l < count; l++)
			{
				float2Data[l] = Value.Vector2Value;
			}
			break;
		}
		case ParticleDataType.Vector3:
		{
			Vector3* float3Data = (Vector3*)state.GetParticleData(DataOut, ParticleDataType.Vector3) + startIndex;
			for (int n = 0; n < count; n++)
			{
				float3Data[n] = Value.Vector3Value;
			}
			break;
		}
		case ParticleDataType.Vector4:
		case ParticleDataType.Color:
		{
			Vector4* float4Data = (Vector4*)state.GetParticleData(DataOut, ParticleDataType.Vector4) + startIndex;
			for (int j = 0; j < count; j++)
			{
				float4Data[j] = Value.Vector4Value;
			}
			break;
		}
		case ParticleDataType.Int:
		{
			int* intData = (int*)state.GetParticleData(DataOut, ParticleDataType.Int) + startIndex;
			for (int num = 0; num < count; num++)
			{
				intData[num] = Value.IntValue;
			}
			break;
		}
		case ParticleDataType.IntVector2:
		{
			IntVector2* int2Data = (IntVector2*)state.GetParticleData(DataOut, ParticleDataType.IntVector2) + startIndex;
			for (int m = 0; m < count; m++)
			{
				int2Data[m] = Value.IntVector2Value;
			}
			break;
		}
		case ParticleDataType.IntVector3:
		{
			IntVector3* int3Data = (IntVector3*)state.GetParticleData(DataOut, ParticleDataType.IntVector3) + startIndex;
			for (int k = 0; k < count; k++)
			{
				int3Data[k] = Value.IntVector3Value;
			}
			break;
		}
		case ParticleDataType.IntVector4:
		{
			IntVector4* int4Data = (IntVector4*)state.GetParticleData(DataOut, ParticleDataType.IntVector4) + startIndex;
			for (int i = 0; i < count; i++)
			{
				int4Data[i] = Value.IntVector4Value;
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException();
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
		Value = (FlexValue)ef.OnEditorGui(gui, typeof(FlexValue), null, Value, curPath + "/Value", flags);
		ef.OnEditorGui(gui, GetType(), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
		return this;
	}
}

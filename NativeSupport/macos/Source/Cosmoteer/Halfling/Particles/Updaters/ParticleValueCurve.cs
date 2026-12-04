using System.Reflection;
using Cosmoteer.Gui;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Random;
using Halfling.Serialization;

namespace Halfling.Particles.Updaters;

/// <summary>
/// Outputs a value based on a curve defined by an array of points.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[SerialDerivedType(TypeName = "ValueCurve")]
public class ParticleValueCurve : BaseParticleDataUpdater, IEditable
{
	public override string TypeName => "Value Curve";

	/// <summary>
	/// Gets or sets the minimum output value.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Min (float)")]
	public float MinValue { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the maximum output value.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Max (float)")]
	public float MaxValue { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the data that stores the T values used for the lerp.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Lerp (In, Float)")]
	public ParticleDataID LerpIn { get; set; } = ParticleDataID.Allocate("t");

	/// <summary>
	/// Gets or sets the data that will received the lerped colors.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(Name = "Curve Sample (Out, Float)")]
	public ParticleDataID CurveOut { get; set; } = ParticleDataID.Allocate("curve");

	/// <summary>
	/// Gets or sets whether the LerpIn value should be inverted.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Invert { get; set; }

	/// <summary>
	/// Gets or sets the array of points from which the output value will be interpolated.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public float[] Points { get; set; } = new float[1] { 1f };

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
		float* tData = (float*)state.GetParticleData(LerpIn, ParticleDataType.Float) + startIndex;
		float* curveData = (float*)state.GetParticleData(CurveOut, ParticleDataType.Float) + startIndex;
		fixed (float* ptr = Points)
		{
			if (Invert)
			{
				for (int i = 0; i < count; i++)
				{
					float t = 1f - tData[i];
					t *= (float)(Points.Length - 1);
					int iLow = (int)t;
					int iHigh = iLow + 1;
					t -= (float)iLow;
					curveData[i] = Mathx.Lerp(MinValue, MaxValue, Mathx.UnclampedLerp(ptr[iLow], ptr[iHigh], t));
				}
			}
			else
			{
				for (int j = 0; j < count; j++)
				{
					float t2 = tData[j];
					t2 *= (float)(Points.Length - 1);
					int iLow2 = (int)t2;
					int iHigh2 = iLow2 + 1;
					t2 -= (float)iLow2;
					curveData[j] = Mathx.Lerp(MinValue, MaxValue, Mathx.UnclampedLerp(ptr[iLow2], ptr[iHigh2], t2));
				}
			}
		}
	}

	/// <summary>
	/// Loads the curve points from the specified filepath.
	/// </summary>
	private void LoadPointsFrom(string filepath)
	{
		using TextureData tex = TextureData.LoadFrom(filepath);
		Points = new float[tex.PixelSize.X];
		for (int i = 0; i < tex.PixelSize.X; i++)
		{
			Points[i] = (float)(int)tex[i, 0].R / 255f;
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
		return ef.GetEditorFormFactor(GetType(), member, this, curPath, flags);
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
		ef.OnEditorGui(gui, GetType(), member, this, curPath, flags, skipCustomEditor: false, skipSelfEditor: true);
		if (gui.Button("Load Points From PNG"))
		{
			string? selectedPath = DesktopFileDialog.Open("PNG image files (*.png)|*.png", restoreDirectory: true);
			if (selectedPath != null)
			{
				LoadPointsFrom(selectedPath);
			}
		}
		return this;
	}
}

namespace Halfling.Graphics;

/// <summary>
/// Specifies how a source or destination color or alpha value will be multiplied
/// before being combined using the BlendOperator.
/// </summary>
public enum BlendFactor : byte
{
	/// <summary>
	/// The color or alpha value will be zeroed.
	/// </summary>
	Zero,
	/// <summary>
	/// The color or alpha value will be sent to the BlendOperator unchanged.
	/// </summary>
	One,
	/// <summary>
	/// Each channel of the RGB color value will be multiplied with the corresponding
	/// color channel of the source color.
	/// This flag cannot be used with SourceAlphaFactor or DestAlphaFactor.
	/// </summary>
	SourceColor,
	/// <summary>
	/// Each channel of the RGB color value will be multiplied with the inverse of the
	/// corresponding color channel of the source color. The inverse is defined as 1
	/// minus the normalized (0-1) channel value.
	/// This flag cannot be used with SourceAlphaFactor or DestAlphaFactor.
	/// </summary>
	InverseSourceColor,
	/// <summary>
	/// Each channel of the RGB color or alpha value will be multiplied with the
	/// alpha value of the source color.
	/// </summary>
	SourceAlpha,
	/// <summary>
	/// Each channel of the RGB color or alpha value will be multiplied with the
	/// inverse of the alpha value of the source color. The inverse is defined as 1
	/// minus the normalized (0-1) channel value.
	/// </summary>
	InverseSourceAlpha,
	/// <summary>
	/// Each channel of the RGB color value will be multiplied with the corresponding
	/// color channel of the existing destination color.
	/// This flag cannot be used with SourceAlphaFactor or DestAlphaFactor.
	/// </summary>
	DestColor,
	/// <summary>
	/// Each channel of the RGB color value will be multiplied with the inverse of the
	/// corresponding color channel of the existing destination color. The inverse is defined as 1
	/// minus the normalized (0-1) channel value.
	/// This flag cannot be used with SourceAlphaFactor or DestAlphaFactor.
	/// </summary>
	InverseDestColor,
	/// <summary>
	/// Each channel of the RGB color or alpha value will be multiplied with the
	/// alpha value of the existing destination color.
	/// </summary>
	DestAlpha,
	/// <summary>
	/// Each channel of the RGB color or alpha value will be multiplied with the
	/// inverse of the alpha value of the existing destination color. The inverse is defined as 1
	/// minus the normalized (0-1) channel value.
	/// </summary>
	InverseDestAlpha
}

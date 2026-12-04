using Halfling.Graphics;

namespace Cosmoteer;

/// <summary>
/// Contains all of shader constant IDs pre-defined by Cosmoteer.
/// </summary>
internal static class ShaderConstantIDs
{
	public static readonly ShaderConstantID T;

	public static readonly ShaderConstantID ZoomT;

	public static readonly ShaderConstantID NormalsTexture;

	public static readonly ShaderConstantID NormalsTexture2;

	public static readonly ShaderConstantID NormalsXYTexture;

	public static readonly ShaderConstantID NormalsZATexture;

	public static readonly ShaderConstantID SightTarget;

	public static readonly ShaderConstantID StencilTarget;

	public static readonly ShaderConstantID NormalsTarget;

	public static readonly ShaderConstantID DiffuseTarget;

	public static readonly ShaderConstantID CamScale;

	public static readonly ShaderConstantID CamRotMatrix;

	public static readonly ShaderConstantID ViewportScale;

	public static readonly ShaderConstantID PercentScale;

	public static readonly ShaderConstantID ParallaxLoc;

	public static readonly ShaderConstantID InvShipRotMatrix;

	public static readonly ShaderConstantID Intensity;

	public static readonly ShaderConstantID CrewTime;

	public static readonly ShaderConstantID RoofBaseColor;

	public static readonly ShaderConstantID RoofBaseAlpha;

	public static readonly ShaderConstantID RoofBaseTexture;

	public static readonly ShaderConstantID RoofBaseTextureScale;

	public static readonly ShaderConstantID RoofDecalsTarget;

	public static readonly ShaderConstantID RoofOpacity;

	public static readonly ShaderConstantID[] RoofDecalColors;

	public static readonly ShaderConstantID ShipBounds;

	public static readonly ShaderConstantID CircleCenter;

	public static readonly ShaderConstantID CircleRadius;

	public static readonly ShaderConstantID CircleInnerRadius;

	public static readonly ShaderConstantID Spin;

	public static readonly ShaderConstantID LightNormal;

	public static readonly ShaderConstantID WorldLightSource;

	public static readonly ShaderConstantID GlobalAmbientLight;

	public static readonly ShaderConstantID GlobalDiffuseLight;

	public static readonly ShaderConstantID GlobalMinDiffuseLight;

	public static readonly ShaderConstantID GlobalSpecularLight;

	public static readonly ShaderConstantID DiffuseDarkness;

	public static readonly ShaderConstantID DiffuseDarknessExponent;

	public static readonly ShaderConstantID SpecularStrength;

	public static readonly ShaderConstantID SpecularShine;

	public static readonly ShaderConstantID HaloInnerWidth;

	public static readonly ShaderConstantID HaloOuterWidth;

	public static readonly ShaderConstantID HaloAnimateSpeed;

	public static readonly ShaderConstantID RingWidth;

	public static readonly ShaderConstantID SinTilt;

	public static readonly ShaderConstantID CosTilt;

	public static readonly ShaderConstantID ShadowSphereRadius;

	public static readonly ShaderConstantID ShadowLightRadius;

	public static readonly ShaderConstantID PlanetTime;

	public static readonly ShaderConstantID WaveT1;

	public static readonly ShaderConstantID WaveT2;

	public static readonly ShaderConstantID FtlBackground;

	public static readonly ShaderConstantID WarpTexture;

	public static readonly ShaderConstantID HighlightTime;

	public static readonly ShaderConstantID UnhighlightTime;

	public static readonly ShaderConstantID ClickTime;

	public static readonly ShaderConstantID CapturedBackBuffer;

	public static readonly ShaderConstantID PointLightSource;

	public static readonly ShaderConstantID LerpFrom;

	public static readonly ShaderConstantID LerpTo;

	public static readonly ShaderConstantID CropLoc;

	public static readonly ShaderConstantID CropShipSize;

	public static readonly ShaderConstantID JumpDirNormal;

	public static readonly ShaderConstantID MouseLoc;

	public static readonly ShaderConstantID ShirtColor;

	public static readonly ShaderConstantID SkinColor;

	public static readonly ShaderConstantID HairColor;

	public static readonly ShaderConstantID RadioFromLoc;

	public static readonly ShaderConstantID RadioFromRadius;

	public static readonly ShaderConstantID RadioToLoc;

	public static readonly ShaderConstantID RadioToRadius;

	public static readonly ShaderConstantID RadioDist;

	public static readonly ShaderConstantID TransferDirection;

	public static readonly ShaderConstantID Mask;

	public static readonly ShaderConstantID BlurDirection;

	public static readonly ShaderConstantID TextureSize;

	public static readonly ShaderConstantID FlickerTime;

	public static readonly ShaderConstantID FluctuationTime;

	public static readonly ShaderConstantID UnexploredTexture;

	public static readonly ShaderConstantID UnexploredWorldToUVTransform;

	public static readonly ShaderConstantID PivotRotate;

	public static readonly ShaderConstantID PivotScale;

	public static readonly ShaderConstantID CamRotation;

	static ShaderConstantIDs()
	{
		T = ShaderConstantID.Allocate("_t", ShaderConstantType.Float);
		ZoomT = ShaderConstantID.Allocate("_zoomT", ShaderConstantType.Float);
		NormalsTexture = ShaderConstantID.Allocate("_normalsTexture", ShaderConstantType.Texture);
		NormalsTexture2 = ShaderConstantID.Allocate("_normalsTexture2", ShaderConstantType.Texture);
		NormalsXYTexture = ShaderConstantID.Allocate("_normalsXYTexture", ShaderConstantType.Texture);
		NormalsZATexture = ShaderConstantID.Allocate("_normalsZATexture", ShaderConstantType.Texture);
		SightTarget = ShaderConstantID.Allocate("_sightTarget", ShaderConstantType.Texture);
		StencilTarget = ShaderConstantID.Allocate("_stencilTarget", ShaderConstantType.Texture);
		NormalsTarget = ShaderConstantID.Allocate("_normalsTarget", ShaderConstantType.Texture);
		DiffuseTarget = ShaderConstantID.Allocate("_diffuseTarget", ShaderConstantType.Texture);
		CamScale = ShaderConstantID.Allocate("_camScale", ShaderConstantType.Float);
		CamRotMatrix = ShaderConstantID.Allocate("_camRotMatrix", ShaderConstantType.Matrix);
		ViewportScale = ShaderConstantID.Allocate("_viewportScale", ShaderConstantType.Vector2);
		PercentScale = ShaderConstantID.Allocate("_percentScale", ShaderConstantType.Float);
		ParallaxLoc = ShaderConstantID.Allocate("_parallaxLoc", ShaderConstantType.Vector2);
		InvShipRotMatrix = ShaderConstantID.Allocate("_invShipRotMatrix", ShaderConstantType.Matrix);
		Intensity = ShaderConstantID.Allocate("_intensity", ShaderConstantType.Float);
		CrewTime = ShaderConstantID.Allocate("_crewTime", ShaderConstantType.Float);
		RoofBaseColor = ShaderConstantID.Allocate("_roofBaseColor", ShaderConstantType.Color);
		RoofBaseAlpha = ShaderConstantID.Allocate("_roofBaseAlpha", ShaderConstantType.Float);
		RoofBaseTexture = ShaderConstantID.Allocate("_roofBaseTexture", ShaderConstantType.Texture);
		RoofBaseTextureScale = ShaderConstantID.Allocate("_roofBaseTextureScale", ShaderConstantType.Vector2);
		RoofDecalsTarget = ShaderConstantID.Allocate("_roofDecalsTarget", ShaderConstantType.Texture);
		RoofOpacity = ShaderConstantID.Allocate("_roofOpacity", ShaderConstantType.Float);
		RoofDecalColors = new ShaderConstantID[3];
		ShipBounds = ShaderConstantID.Allocate("_shipBounds", ShaderConstantType.Vector4);
		CircleCenter = ShaderConstantID.Allocate("_circleCenter", ShaderConstantType.Vector2);
		CircleRadius = ShaderConstantID.Allocate("_circleRadius", ShaderConstantType.Float);
		CircleInnerRadius = ShaderConstantID.Allocate("_circleInnerRadius", ShaderConstantType.Float);
		Spin = ShaderConstantID.Allocate("_spin", ShaderConstantType.Float);
		LightNormal = ShaderConstantID.Allocate("_lightNormal", ShaderConstantType.Vector3);
		WorldLightSource = ShaderConstantID.Allocate("_worldLightSource", ShaderConstantType.Vector3);
		GlobalAmbientLight = ShaderConstantID.Allocate("_globalAmbientLight", ShaderConstantType.Vector3);
		GlobalDiffuseLight = ShaderConstantID.Allocate("_globalDiffuseLight", ShaderConstantType.Vector3);
		GlobalMinDiffuseLight = ShaderConstantID.Allocate("_globalMinDiffuseLight", ShaderConstantType.Vector3);
		GlobalSpecularLight = ShaderConstantID.Allocate("_globalSpecularLight", ShaderConstantType.Vector3);
		DiffuseDarkness = ShaderConstantID.Allocate("_diffuseDarkness", ShaderConstantType.Float);
		DiffuseDarknessExponent = ShaderConstantID.Allocate("_diffuseDarknessExponent", ShaderConstantType.Float);
		SpecularStrength = ShaderConstantID.Allocate("_specularStrength", ShaderConstantType.Float);
		SpecularShine = ShaderConstantID.Allocate("_specularShine", ShaderConstantType.Float);
		HaloInnerWidth = ShaderConstantID.Allocate("_haloInnerWidth", ShaderConstantType.Float);
		HaloOuterWidth = ShaderConstantID.Allocate("_haloOuterWidth", ShaderConstantType.Float);
		HaloAnimateSpeed = ShaderConstantID.Allocate("_haloAnimateSpeed", ShaderConstantType.Float);
		RingWidth = ShaderConstantID.Allocate("_ringWidth", ShaderConstantType.Float);
		SinTilt = ShaderConstantID.Allocate("_sinTilt", ShaderConstantType.Float);
		CosTilt = ShaderConstantID.Allocate("_cosTilt", ShaderConstantType.Float);
		ShadowSphereRadius = ShaderConstantID.Allocate("_shadowSphereRadius", ShaderConstantType.Float);
		ShadowLightRadius = ShaderConstantID.Allocate("_shadowLightRadius", ShaderConstantType.Float);
		PlanetTime = ShaderConstantID.Allocate("_planetTime", ShaderConstantType.Float);
		WaveT1 = ShaderConstantID.Allocate("_waveT1", ShaderConstantType.Float);
		WaveT2 = ShaderConstantID.Allocate("_waveT2", ShaderConstantType.Float);
		FtlBackground = ShaderConstantID.Allocate("_ftlBackground", ShaderConstantType.Texture);
		WarpTexture = ShaderConstantID.Allocate("_warpTexture", ShaderConstantType.Texture);
		HighlightTime = ShaderConstantID.Allocate("_highlightTime", ShaderConstantType.Float);
		UnhighlightTime = ShaderConstantID.Allocate("_unhighlightTime", ShaderConstantType.Float);
		ClickTime = ShaderConstantID.Allocate("_clickTime", ShaderConstantType.Float);
		CapturedBackBuffer = ShaderConstantID.Allocate("_capturedBackBuffer", ShaderConstantType.Texture);
		PointLightSource = ShaderConstantID.Allocate("_pointLightSource", ShaderConstantType.Vector3);
		LerpFrom = ShaderConstantID.Allocate("_lerpFrom", ShaderConstantType.Float);
		LerpTo = ShaderConstantID.Allocate("_lerpTo", ShaderConstantType.Float);
		CropLoc = ShaderConstantID.Allocate("_cropLoc", ShaderConstantType.Float);
		CropShipSize = ShaderConstantID.Allocate("_cropShipSize", ShaderConstantType.Float);
		JumpDirNormal = ShaderConstantID.Allocate("_jumpDirNormal", ShaderConstantType.Vector2);
		MouseLoc = ShaderConstantID.Allocate("_mouseLoc", ShaderConstantType.Vector2);
		ShirtColor = ShaderConstantID.Allocate("_shirtColor", ShaderConstantType.Color);
		SkinColor = ShaderConstantID.Allocate("_skinColor", ShaderConstantType.Color);
		HairColor = ShaderConstantID.Allocate("_hairColor", ShaderConstantType.Color);
		RadioFromLoc = ShaderConstantID.Allocate("_radioFromLoc", ShaderConstantType.Vector2);
		RadioFromRadius = ShaderConstantID.Allocate("_radioFromRadius", ShaderConstantType.Float);
		RadioToLoc = ShaderConstantID.Allocate("_radioToLoc", ShaderConstantType.Vector2);
		RadioToRadius = ShaderConstantID.Allocate("_radioToRadius", ShaderConstantType.Float);
		RadioDist = ShaderConstantID.Allocate("_radioDist", ShaderConstantType.Float);
		TransferDirection = ShaderConstantID.Allocate("_transferDir", ShaderConstantType.Float);
		Mask = ShaderConstantID.Allocate("_mask", ShaderConstantType.Texture);
		BlurDirection = ShaderConstantID.Allocate("_blurDirection", ShaderConstantType.Vector2);
		TextureSize = ShaderConstantID.Allocate("_textureSize", ShaderConstantType.Vector2);
		FlickerTime = ShaderConstantID.Allocate("_flickerTime", ShaderConstantType.Float);
		FluctuationTime = ShaderConstantID.Allocate("_fluctuationTime", ShaderConstantType.Float);
		UnexploredTexture = ShaderConstantID.Allocate("_unexploredTexture", ShaderConstantType.Texture);
		UnexploredWorldToUVTransform = ShaderConstantID.Allocate("_unexploredWorldToUVTransform", ShaderConstantType.Matrix);
		PivotRotate = ShaderConstantID.Allocate("_pivotRotate", ShaderConstantType.Float);
		PivotScale = ShaderConstantID.Allocate("_pivotScale", ShaderConstantType.Float);
		CamRotation = ShaderConstantID.Allocate("_camRotation", ShaderConstantType.Float);
		for (int layer = 0; layer < RoofDecalColors.Length; layer++)
		{
			RoofDecalColors[layer] = ShaderConstantID.Allocate($"_roofDecalColor{layer + 1}", ShaderConstantType.Color);
		}
	}
}

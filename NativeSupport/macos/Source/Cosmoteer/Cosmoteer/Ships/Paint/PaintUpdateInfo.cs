using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Paint;

/// <summary>
/// Contains information about changes made to a single ship's paint.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class PaintUpdateInfo : ReferenceCounted, ICloneable<PaintUpdateInfo>, ICloneable
{
	[Serialize]
	public readonly HashSet<DecalInfo> DecalsToAdd = new HashSet<DecalInfo>();

	[Serialize]
	public readonly HashSet<DecalInfo> DecalsToRemove = new HashSet<DecalInfo>();

	[Serialize]
	public readonly HashSet<TextureChange> RoofBaseTexturesToSet = new HashSet<TextureChange>();

	[Serialize]
	public readonly HashSet<ColorChange> RoofBaseColorsToSet = new HashSet<ColorChange>();

	[Serialize]
	public readonly HashSet<(int Layer, ColorChange Change)> RoofDecalColorsToSet = new HashSet<(int, ColorChange)>();

	[Serialize(Alias = "Ship")]
	private Ship? p_ship;

	/// <summary>
	/// Gets the Ship associated with this PaintUpdateInfo, or throws an exception if it is not associated with a ship.
	/// </summary>
	public Ship Ship => p_ship ?? throw new InvalidOperationException("PaintUpdateInfo isn't associated with a ship.");

	/// <summary>
	/// Gets whether this PaintUpdateInfo is associated with a ship.
	/// </summary>
	[MemberNotNullWhen(true, "p_ship")]
	public bool HasShip
	{
		[MemberNotNullWhen(true, "p_ship")]
		get
		{
			return p_ship != null;
		}
	}

	/// <summary>
	/// Gets whether this PaintUpdateInfo will make any modifications.
	/// </summary>
	public bool HasModifications
	{
		get
		{
			if (DecalsToAdd.Count <= 0 && DecalsToRemove.Count <= 0 && RoofBaseTexturesToSet.Count <= 0 && RoofBaseColorsToSet.Count <= 0)
			{
				return RoofDecalColorsToSet.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Sets up the recycler to work with PaintUpdateInfo.
	/// </summary>
	static PaintUpdateInfo()
	{
		ObjectPool<PaintUpdateInfo>.Allocator = () => new PaintUpdateInfo();
		ObjectPool<PaintUpdateInfo>.Initializer = delegate(ref PaintUpdateInfo pui)
		{
			pui._refCount = 1;
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc/Release pattern.
	/// </summary>
	private PaintUpdateInfo()
	{
	}

	/// <summary>
	/// Returns whether the updates of this PaintUpdateInfo exactly match those in the specified other PaintUpdateInfo.
	/// </summary>
	public bool MatchesUpdates(PaintUpdateInfo other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (Ship == other.Ship && DecalsToAdd.SetEquals(other.DecalsToAdd) && DecalsToRemove.SetEquals(other.DecalsToRemove) && RoofBaseTexturesToSet.SetEquals(other.RoofBaseTexturesToSet) && RoofBaseColorsToSet.SetEquals(other.RoofBaseColorsToSet))
		{
			return RoofDecalColorsToSet.SetEquals(other.RoofDecalColorsToSet);
		}
		return false;
	}

	/// <summary>
	/// Creates a copy of this PaintUpdateInfo.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Creates a copy of this PaintUpdateInfo.
	/// </summary>
	public PaintUpdateInfo Clone()
	{
		PaintUpdateInfo ret = Alloc(Ship);
		ret.DecalsToAdd.AddRange(DecalsToAdd);
		ret.DecalsToRemove.AddRange(DecalsToRemove);
		ret.RoofBaseTexturesToSet.AddRange(RoofBaseTexturesToSet);
		ret.RoofBaseColorsToSet.AddRange(RoofBaseColorsToSet);
		ret.RoofDecalColorsToSet.AddRange(RoofDecalColorsToSet);
		return ret;
	}

	/// <summary>
	/// Removes all of the data from this PaintUpdateInfo.
	/// </summary>
	public void Clear()
	{
		DecalsToAdd.Clear();
		DecalsToRemove.Clear();
		RoofBaseTexturesToSet.Clear();
		RoofBaseColorsToSet.Clear();
		RoofDecalColorsToSet.Clear();
	}

	/// <summary>
	/// Returns a PaintUpdateInfo that will revert the changes made by this PaintUpdateInfo.
	/// The caller will be responsible for releasing the returned PaintUpdateInfo.
	/// </summary>
	public PaintUpdateInfo Reverse()
	{
		PaintUpdateInfo ret = Alloc(Ship);
		foreach (DecalInfo di in DecalsToRemove)
		{
			ret.DecalsToAdd.Add(di);
		}
		foreach (DecalInfo di2 in DecalsToAdd)
		{
			ret.DecalsToRemove.Add(di2);
		}
		foreach (TextureChange ti in RoofBaseTexturesToSet)
		{
			ret.RoofBaseTexturesToSet.Add(ti.Reverse());
		}
		foreach (ColorChange ci in RoofBaseColorsToSet)
		{
			ret.RoofBaseColorsToSet.Add(ci.Reverse());
		}
		foreach (var (layer, ci2) in RoofDecalColorsToSet)
		{
			ret.RoofDecalColorsToSet.Add((layer, ci2.Reverse()));
		}
		return ret;
	}

	/// <summary>
	/// Returns whether the updates in this PaintUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApply()
	{
		foreach (DecalInfo di in DecalsToAdd)
		{
			if (Ship.DecalLayers[di.Layer].HasDecalAt(di.Decal.GetRect(Ship.Rules), (Decal d) => !DecalsToRemove.Contains(new DecalInfo(di.Layer, d))))
			{
				return false;
			}
		}
		foreach (DecalInfo di2 in DecalsToRemove)
		{
			if (!Ship.DecalLayers[di2.Layer].HasExactDecal(di2.Decal))
			{
				return false;
			}
		}
		foreach (TextureChange ti in RoofBaseTexturesToSet)
		{
			if (Ship.Metadata.RoofBaseTexture != Ship.Rules.Roofs.GetRoofTexture(ti.FromTexture))
			{
				return false;
			}
		}
		foreach (ColorChange item in RoofBaseColorsToSet)
		{
			ColorChange ci = item;
			if (Ship.Metadata.RoofBaseColor != ci.FromColor)
			{
				return false;
			}
		}
		foreach (var item2 in RoofDecalColorsToSet)
		{
			var (layer, ci2) = item2;
			if (Ship.Metadata.RoofDecalColors[layer] != ci2.FromColor)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Applies the modifications of this update to the ship that it affects.
	/// </summary>
	public void Apply()
	{
		foreach (DecalInfo di in DecalsToRemove)
		{
			Ship.DecalLayers[di.Layer].RemoveDecal(di.Decal.Location);
		}
		foreach (DecalInfo di2 in DecalsToAdd)
		{
			Ship.DecalLayers[di2.Layer].AddDecal(di2.Decal);
		}
		foreach (TextureChange ti in RoofBaseTexturesToSet)
		{
			Ship.Metadata.RoofBaseTexture = Ship.Rules.Roofs.GetRoofTexture(ti.ToTexture);
		}
		foreach (ColorChange ci in RoofBaseColorsToSet)
		{
			Ship.Metadata.RoofBaseColor = ci.ToColor;
		}
		foreach (var (layer, ci2) in RoofDecalColorsToSet)
		{
			Ship.Metadata.RoofDecalColors[layer] = ci2.ToColor;
		}
	}

	/// <summary>
	/// Adds the necessary info to add the specified decal to the specified decal layer.
	/// </summary>
	/// <param name="layer">The layer to which the decal will be added.</param>
	/// <param name="decal">The decal to add.</param>
	/// <param name="allowOverwrite">If true, existing decals may be overwritten by the new decal.</param>
	/// <param name="allowUnrendered">If true, the specified decal may be placed in a location that is not currently being rendered.</param>
	/// <param name="force">If true, this will always succeed even if the specified decal is currently illegal for addition.</param>
	/// <returns>False if the decal cannot be added.</returns>
	public bool TryAddDecal(int layer, Decal decal, bool allowOverwrite, bool allowUnrendered, bool force = false)
	{
		RoofDecalInfo info = Ship.Rules.Roofs.RoofDecals[decal.ID];
		IntRect rect = new IntRect(in decal.Location, info.GetSize(decal.Rot0Size, decal.Rotation));
		if (!force && !allowUnrendered && !Ship.Parts.HasPartAt(rect.Inflate(1, 1)))
		{
			return false;
		}
		DecalsManager decals = Ship.DecalLayers[layer];
		if (allowOverwrite && decals[decal.Location] == decal)
		{
			return true;
		}
		if (allowOverwrite || !force)
		{
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				for (int x = rect.Left; x < rect.Right; x++)
				{
					Decal? existing = decals[x, y];
					if (existing.HasValue)
					{
						if (!allowOverwrite)
						{
							return false;
						}
						DecalsToRemove.Add(new DecalInfo(layer, existing.Value));
					}
				}
			}
		}
		DecalsToAdd.Add(new DecalInfo(layer, decal));
		return true;
	}

	/// <summary>
	/// Adds the necessary info to remove the specified decal from the ship decal layer.
	/// </summary>
	/// <param name="layer">The layer from which the decal will be removed.</param>
	/// <param name="decal">The decal to remove.</param>
	/// <param name="allowUnrendered">If true, the specified decal may be removed even if it's in a location that is not currently being rendered.</param>
	/// <param name="force">If true, this will always succeed even if the specified decal is currently illegal for removal.</param>
	/// <returns>False if the decal cannot be removed.</returns>
	public bool TryRemoveDecal(int layer, Decal decal, bool allowUnrendered = false, bool force = false)
	{
		if (!force && Ship.DecalLayers[layer][decal.Location] != decal)
		{
			return false;
		}
		if (!force && !allowUnrendered)
		{
			RoofDecalInfo info = Ship.Rules.Roofs.RoofDecals[decal.ID];
			IntRect rect = new IntRect(in decal.Location, info.GetSize(decal.Rot0Size, decal.Rotation));
			if (!Ship.Parts.HasPartAt(rect.Inflate(1, 1)))
			{
				return false;
			}
		}
		DecalsToRemove.Add(new DecalInfo(layer, decal));
		return true;
	}

	/// <summary>
	/// Adds the necessary info to remove the specified decal from the ship decal layer.
	/// </summary>
	/// <param name="layer">The layer from which the decal will be removed.</param>
	/// <param name="decalLoc">The location of the decal to remove.</param>
	/// <param name="decal">The decal that will be removed, if any.</param>
	/// <param name="allowUnrendered">If true, the specified decal may be removed even if it's in a location that is not currently being rendered.</param>
	/// <returns>False if the decal cannot be removed.</returns>
	public bool TryRemoveDecal(int layer, IntVector2 decalLoc, out Decal decal, bool allowUnrendered = false)
	{
		Decal? existing = Ship.DecalLayers[layer][decalLoc];
		if (existing.HasValue)
		{
			decal = existing.Value;
			return TryRemoveDecal(layer, existing.Value, allowUnrendered);
		}
		decal = default;
		return false;
	}

	/// <summary>
	/// Adds the necessary info to remove the specified decal from the ship decal layer.
	/// </summary>
	/// <param name="layer">The layer from which the decal will be removed.</param>
	/// <param name="decalLoc">The location of the decal to remove.</param>
	/// <param name="allowUnrendered">If true, the specified decal may be removed even if it's in a location that is not currently being rendered.</param>
	/// <returns>False if the decal cannot be removed.</returns>
	public bool TryRemoveDecal(int layer, IntVector2 decalLoc, bool allowUnrendered = false)
	{
		Decal decal;
		return TryRemoveDecal(layer, decalLoc, out decal, allowUnrendered);
	}

	/// <summary>
	/// Adds the necessary info to set the ship's base roof texture to the specified texture.
	/// </summary>
	public void SetRoofBaseTexture(Texture? texture)
	{
		if (texture != Ship.Metadata.RoofBaseTexture)
		{
			ID<RoofTexture>? fromTex = Ship.Rules.Roofs.GetRoofTextureID(Ship.Metadata.RoofBaseTexture);
			ID<RoofTexture>? toTex = Ship.Rules.Roofs.GetRoofTextureID(texture);
			RoofBaseTexturesToSet.Add(new TextureChange(fromTex, toTex));
		}
	}

	/// <summary>
	/// Adds the necessary info to set the ship's base roof color to the specified texture.
	/// </summary>
	public void SetRoofBaseColor(Color color)
	{
		ShipRoofRules srr = Ship.Rules.Roofs;
		color = color.Clamp(srr.BaseColorSRange, srr.BaseColorVRange, srr.BaseTextureARange);
		if (!color.Equals(Ship.Metadata.RoofBaseColor))
		{
			RoofBaseColorsToSet.Add(new ColorChange(Ship.Metadata.RoofBaseColor, color));
		}
	}

	/// <summary>
	/// Adds the necessary info to set the color of the ship's specified decal layer.
	/// </summary>
	public void SetRoofDecalColor(int layer, Color color)
	{
		ShipRoofRules srr = Ship.Rules.Roofs;
		float a = ((color.A > 0f) ? 1 : 0);
		color = color.Clamp(srr.DecalsSRange, srr.DecalsSRange, a);
		if (!color.Equals(in Ship.Metadata.RoofDecalColors[layer]))
		{
			RoofDecalColorsToSet.Add((layer, new ColorChange(Ship.Metadata.RoofDecalColors[layer], color)));
		}
	}

	/// <summary>
	/// Adds the necessary info to remove all decals from the specified layer.
	/// </summary>
	public void ClearDecals(int layer)
	{
		foreach (Decal d in Ship.DecalLayers[layer])
		{
			DecalsToRemove.Add(new DecalInfo(layer, d));
		}
	}

	/// <summary>
	/// Adds the necessary info to remove all decals from the specified layer.
	/// </summary>
	public void ClearAllDecals()
	{
		for (int layer = 0; layer < Ship.DecalLayers.Length; layer++)
		{
			ClearDecals(layer);
		}
	}

	/// <summary>
	/// Copies the decals from the specified layer of the specified ship to the specified layer of the updated ship.
	/// </summary>
	public void CopyDecalsFrom(Ship fromShip, int fromLayer, int toLayer, bool copyColor)
	{
		if (fromShip == null)
		{
			throw new ArgumentNullException("fromShip");
		}
		ClearDecals(toLayer);
		foreach (Decal d in fromShip.DecalLayers[fromLayer])
		{
			IntRect rect = d.GetRect(Ship.Rules).Inflate(1);
			if (Ship.Parts.HasPartAt(rect) || Ship.BlueprintParts.HasPartAt(rect))
			{
				DecalsToAdd.Add(new DecalInfo(toLayer, d));
			}
		}
		if (copyColor)
		{
			SetRoofDecalColor(toLayer, fromShip.Metadata.RoofDecalColors[fromLayer]);
		}
	}

	/// <summary>
	/// Copies the decals from the specified ship.
	/// </summary>
	public void CopyDecalsFrom(Ship fromShip, bool copyColor)
	{
		if (fromShip == null)
		{
			throw new ArgumentNullException("fromShip");
		}
		for (int layer = 0; layer < Ship.DecalLayers.Length; layer++)
		{
			CopyDecalsFrom(fromShip, layer, layer, copyColor);
		}
	}

	/// <summary>
	/// Copies all of the decals and other aesthetics of 'fromShip' to the current ship.
	/// The existing decals will be cleared first.
	/// </summary>
	public void CopyAestheticsFromShip(Ship fromShip)
	{
		if (fromShip == null)
		{
			throw new ArgumentNullException("fromShip");
		}
		SetRoofBaseTexture(fromShip.Metadata.RoofBaseTexture);
		SetRoofBaseColor(fromShip.Metadata.RoofBaseColor);
		CopyDecalsFrom(fromShip, copyColor: true);
	}

	/// <summary>
	/// Swaps the specified decal layers.
	/// </summary>
	public void SwapLayers(int layer1, int layer2, bool copyColor)
	{
		if (layer1 != layer2)
		{
			CopyDecalsFrom(Ship, layer1, layer2, copyColor);
			CopyDecalsFrom(Ship, layer2, layer1, copyColor);
		}
	}

	/// <summary>
	/// Moves the specified layer to a new layer index.
	/// </summary>
	public void MoveLayer(int fromLayer, int toLayer, bool moveColor)
	{
		if (toLayer > fromLayer)
		{
			for (int i = fromLayer; i < toLayer; i++)
			{
				CopyDecalsFrom(Ship, i + 1, i, moveColor);
			}
			CopyDecalsFrom(Ship, fromLayer, toLayer, moveColor);
		}
		else if (fromLayer > toLayer)
		{
			for (int i2 = fromLayer; i2 > toLayer; i2--)
			{
				CopyDecalsFrom(Ship, i2 - 1, i2, moveColor);
			}
			CopyDecalsFrom(Ship, fromLayer, toLayer, moveColor);
		}
	}

	/// <summary>
	/// Adds the necessary info to create decals from the specified save data.
	/// The existing decals will be cleared first.
	/// </summary>
	public void LoadDecals(int layer, Decal[] decals, IntVector2 offset = default(IntVector2))
	{
		if (decals == null)
		{
			throw new ArgumentNullException("decals");
		}
		foreach (Decal d in Ship.DecalLayers[layer])
		{
			DecalsToRemove.Add(new DecalInfo(layer, d));
		}
		foreach (Decal d2 in decals)
		{
			Decal d3 = d2;
			d3.Location += offset;
			DecalsToAdd.Add(new DecalInfo(layer, d3));
		}
	}

	/// <summary>
	/// Adds the necessary info to load the specified PaintScheme into the ship.
	/// </summary>
	public void LoadPaintScheme(PaintScheme ps)
	{
		SetRoofBaseColor(ps.RoofBaseColor);
		SetRoofBaseTexture(Ship.Rules.Roofs.GetRoofTexture(ps.RoofBaseTexture));
		for (int layer = 0; layer < ps.RoofDecalColors.Length; layer++)
		{
			SetRoofDecalColor(layer, ps.RoofDecalColors[layer]);
		}
	}

	/// <summary>
	/// Returns an unused PaintUpdateInfo, taking one from the unused list or returning a brand new one if there are no unused.
	/// </summary>
	public static PaintUpdateInfo Alloc(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		PaintUpdateInfo ret = ObjectPool<PaintUpdateInfo>.Alloc();
		ret.p_ship = ship;
		return ret;
	}

	/// <summary>
	/// Reads a PaintUpdateInfo from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public static PaintUpdateInfo ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		PaintUpdateInfo ret = ObjectPool<PaintUpdateInfo>.Alloc();
		reader.ReadContent(ret);
		return ret;
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		Clear();
		p_ship = null;
		ObjectPool<PaintUpdateInfo>.Recycle(this);
	}
}

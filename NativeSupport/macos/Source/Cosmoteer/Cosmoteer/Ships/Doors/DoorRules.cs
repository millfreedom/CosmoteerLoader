using System;
using System.Collections.Generic;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Input;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// Stores rules for the doors on a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class DoorRules : IRefundable
{
	private ITextProvider? _toolTipText;

	[Serialize]
	public KeyString NameKey;

	[Serialize(Optional = true)]
	public KeyString? IconNameKey;

	[Serialize]
	[PortableHash]
	public ID<DoorRules> ID;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<DoorRules>[]? OtherIDs;

	[Serialize]
	[PortableHash]
	public (ID<ResourceRules> Type, int Quantity)[] Resources;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsBuildable = true;

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	[Serialize]
	public ID<ShipRenderLayerRules> StencilLayer;

	[Serialize(Optional = true)]
	public KeyString? DescriptionKey;

	public ID<EditorGroupRules>[]? EditorGroups;

	[Serialize(Optional = true)]
	public ViKey[]? DefaultEditorHotkey;

	[Serialize]
	public ISprite EditorIcon;

	[Serialize]
	public AtlasSprite HorizontalOpenSprite;

	[Serialize]
	public AtlasSprite VerticalOpenSprite;

	[Serialize]
	public AtlasSprite HorizontalClosedSprite;

	[Serialize]
	public AtlasSprite VerticalClosedSprite;

	[Serialize]
	public AtlasSprite HorizontalStencilSprite;

	[Serialize]
	public AtlasSprite VerticalStencilSprite;

	[Serialize]
	public AtlasSprite HorizontalBlueprintSprite;

	[Serialize]
	public AtlasSprite VerticalBlueprintSprite;

	[Serialize]
	public Vector2 HorizontalDoorSize;

	[Serialize]
	public Vector2 VerticalDoorSize;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ConstructionFinishedMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? DeconstructionFinishedMediaEffects;

	public ShipRules ShipRules;

	public int Cost { get; }

	[Serialize(Optional = true)]
	[PortableHash]
	public float FractionalNonPlayerRefund { get; set; } = 0.25f;

	/// <summary>
	/// Deserializes a DoorRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private DoorRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		int dotIndex = ID.ToString().IndexOf('.');
		if (dotIndex < 1 || dotIndex >= ID.ToString().Length - 1)
		{
			throw new Exception($"Door ID '{ID}' must be in the form of 'author_name.part_name'.");
		}
		(ID<ResourceRules>, int)[] resources = Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			(ID<ResourceRules>, int) tuple = resources[i];
			ID<ResourceRules> id = tuple.Item1;
			int quantity = tuple.Item2;
			Cost += id.GetResourceRules().BuyPrice * quantity;
		}
		ID<EditorGroupRules> editorGroup;
		if (reader.TryReadFromPath<ID<EditorGroupRules>[]>("EditorGroups", out var editorGroups))
		{
			EditorGroups = editorGroups;
		}
		else if (reader.TryReadFromPath<ID<EditorGroupRules>>("EditorGroup", out editorGroup))
		{
			EditorGroups = new ID<EditorGroupRules>[1] { editorGroup };
		}
	}

	/// <summary>
	/// Returns all of the IDs by which this door can be referenced.
	/// </summary>
	public IEnumerable<ID<DoorRules>> GetAllIDs()
	{
		yield return ID;
		if (OtherIDs != null)
		{
			ID<DoorRules>[] otherIDs = OtherIDs;
			for (int i = 0; i < otherIDs.Length; i++)
			{
				yield return otherIDs[i];
			}
		}
	}

	/// <summary>
	/// Returns all the door atlas sprites for the specified layer.
	/// </summary>
	public IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (Layer == layerID)
		{
			yield return HorizontalOpenSprite;
			yield return VerticalOpenSprite;
			yield return HorizontalClosedSprite;
			yield return VerticalClosedSprite;
		}
		if (StencilLayer == layerID)
		{
			yield return HorizontalStencilSprite;
			yield return VerticalStencilSprite;
		}
	}

	/// <summary>
	/// Returns all of the door atlas sprites for the blueprints atlas.
	/// </summary>
	public IEnumerable<AtlasSprite> GetBlueprintsAtlasSprites()
	{
		yield return HorizontalBlueprintSprite;
		yield return VerticalBlueprintSprite;
	}

	/// <summary>
	/// Returns the atlas sprite for the specified orientation.
	/// </summary>
	public AtlasSprite GetAtlasSprite(DoorOrientation orientation, bool open)
	{
		switch (orientation)
		{
		case DoorOrientation.Horizontal:
			if (!open)
			{
				return HorizontalClosedSprite;
			}
			return HorizontalOpenSprite;
		case DoorOrientation.Vertical:
			if (!open)
			{
				return VerticalClosedSprite;
			}
			return VerticalOpenSprite;
		default:
			throw new NotSupportedException($"Unknown DoorOrientation '{orientation}'.");
		}
	}

	/// <summary>
	/// Returns the blueprints atlas sprite for the specified orientation.
	/// </summary>
	public AtlasSprite GetBlueprintAtlasSprite(DoorOrientation orientation)
	{
		return orientation switch
		{
			DoorOrientation.Horizontal => HorizontalBlueprintSprite, 
			DoorOrientation.Vertical => VerticalBlueprintSprite, 
			_ => throw new NotSupportedException($"Unknown DoorOrientation '{orientation}'."), 
		};
	}

	/// <summary>
	/// Returns the stencil atlas sprite for the specified orientation.
	/// </summary>
	public AtlasSprite GetStencilAtlasSprite(DoorOrientation orientation)
	{
		return orientation switch
		{
			DoorOrientation.Horizontal => HorizontalStencilSprite, 
			DoorOrientation.Vertical => VerticalStencilSprite, 
			_ => throw new NotSupportedException($"Unknown DoorOrientation '{orientation}'."), 
		};
	}

	/// <summary>
	/// Returns the door size for the specified orientation.
	/// </summary>
	public Vector2 GetDoorSize(DoorOrientation orientation)
	{
		return orientation switch
		{
			DoorOrientation.Horizontal => HorizontalDoorSize, 
			DoorOrientation.Vertical => VerticalDoorSize, 
			_ => throw new NotSupportedException($"Unknown DoorOrientation '{orientation}'."), 
		};
	}

	/// <summary>
	/// Draws a door blueprint to the specified location.
	/// </summary>
	public void DrawBlueprint(Vector2 center, float radians, DoorOrientation orientation, Color color, bool valid)
	{
		AtlasSprite sprite = GetBlueprintAtlasSprite(orientation);
		Rect rect = Rect.CenteredOn(center + sprite.Offset, sprite.Size);
		AtlasQuad quad = new AtlasQuad(rect, radians, 1f, sprite.GetAnimationStartTime(null), sprite, ShipRules.ShipScale);
		quad.MultiplyColor(color);
		App.Graphics.SetToMaterial(valid ? ShipRules.Blueprints.Material : ShipRules.Blueprints.InvalidMaterial);
		GraphicsManager graphics = App.Graphics;
		Texture[]? atlasTextures = ShipRules.Blueprints.AtlasTextures;
		graphics.Texture = ((atlasTextures != null) ? atlasTextures[sprite.SubLayerIndex] : null);
		App.Graphics.Draw(in quad);
	}

	/// <summary>
	/// Returns the tooltip text for this door.
	/// </summary>
	public ITextProvider GetTooltipText()
	{
		if (_toolTipText == null)
		{
			_toolTipText = new ReloadableFuncString(() =>
			{
				StringBuilder sb;
				using (TempStringBuilder.Alloc(out sb))
				{
					StringBuilder stringBuilder = sb;
					StringBuilder stringBuilder2 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
					handler.AppendLiteral("<b>");
					handler.AppendFormatted(StringTools.EscapeForXml(NameKey.Text));
					handler.AppendLiteral("</b>");
					stringBuilder2.Append(ref handler);
					if (Resources.Length != 0 && Resources.Length != 0)
					{
						sb.Append('\n');
						sb.Append(ShipCost.GetCostEquation(Resources, Cost));
					}
					if (!string.IsNullOrEmpty(DescriptionKey?.Text))
					{
						stringBuilder = sb;
						StringBuilder stringBuilder3 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
						handler.AppendLiteral("\n\n");
						handler.AppendFormatted(DescriptionKey.Text);
						stringBuilder3.Append(ref handler);
					}
					CustomInput doorHotkey = Inputs.GetDoorHotkey(this);
					CustomInputInfo customInputInfo = doorHotkey.Primary ?? doorHotkey.Secondary;
					if (customInputInfo != null)
					{
						stringBuilder = sb;
						StringBuilder stringBuilder4 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
						handler.AppendLiteral("\n\n");
						handler.AppendFormatted(Strings.FormatText("BuildBox/PartHotkeyFmt", customInputInfo));
						stringBuilder4.Append(ref handler);
					}
					return sb.ToString();
				}
			});
		}
		return _toolTipText;
	}
}

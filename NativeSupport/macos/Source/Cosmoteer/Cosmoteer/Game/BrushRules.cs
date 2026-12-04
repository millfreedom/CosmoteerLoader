using System.Text;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Input;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Game;

/// <summary>
/// Stores the rules for a single part or decal brush/
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class BrushRules
{
	[Serialize]
	public string ID;

	[Serialize(Alias = "")]
	public TileBrush Brush;

	[Serialize]
	public KeyString NameKey;

	[Serialize(Optional = true)]
	public KeyString? IconNameKey;

	[Serialize(Optional = true)]
	public KeyString? TipKey;

	[Serialize]
	public ISprite Icon;

	[Serialize(Optional = true)]
	public ViKey[]? DefaultEditorHotkey;

	private ReloadableFuncString? _toolTipText;

	/// <summary>
	/// Returns the tooltip text for this brush.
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
					if (!string.IsNullOrEmpty(TipKey?.Text))
					{
						stringBuilder = sb;
						StringBuilder stringBuilder3 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
						handler.AppendLiteral("\n\n");
						handler.AppendFormatted(TipKey.Text);
						stringBuilder3.Append(ref handler);
					}
					CustomInput brushHotkey = Inputs.GetBrushHotkey(this);
					CustomInputInfo customInputInfo = brushHotkey.Primary ?? brushHotkey.Secondary;
					if (customInputInfo != null)
					{
						stringBuilder = sb;
						StringBuilder stringBuilder4 = stringBuilder;
						handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
						handler.AppendLiteral("\n\n");
						handler.AppendFormatted(Strings.FormatText("BuildBox/BrushHotkeyFmt", customInputInfo));
						stringBuilder4.Append(ref handler);
					}
					return sb.ToString();
				}
			});
		}
		return _toolTipText;
	}
}

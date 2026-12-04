using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Pvp.Elimination;

/// <summary>
/// The base class for PvP elimination-style game modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "EliminationMode")]
internal class EliminationGameModeManager : PvpGameModeManager
{
	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new EliminationModeRules Rules => GameApp.Rules.EliminationMode;

	/// <summary>
	/// Gets the EliminationSimModeManager for the current simulation.
	/// </summary>
	public new EliminationSimModeManager SimMode => (EliminationSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new EliminationInit Init => (EliminationInit)base.Init;

	/// <summary>
	/// Creates a new EliminationGameModeManager for the specified GameRoot.
	/// </summary>
	public EliminationGameModeManager(GameRoot game, EliminationInit init)
		: base(game, init)
	{
	}

	/// <summary>
	/// Creates a new EliminationGameModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected EliminationGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Creates a SimModeManager for the simulation that will also be created for the specified MapNode.
	/// </summary>
	public override SimModeManager CreateSimMode(SimRoot sim, MapNode mapNode)
	{
		return new EliminationSimModeManager(sim);
	}

	/// <summary>
	/// Returns whether the specified player has been defeated.
	/// </summary>
	public override bool IsPlayerDefeated(int playerIndex)
	{
		if (!base.IsPlayerDefeated(playerIndex))
		{
			if (Sim != null)
			{
				return Sim.Ships.All((Ship s) => s.Metadata.PlayerIndex != playerIndex);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		base.CreateModeSpecificGui();
		int teamIndex = 0;
		foreach (int team in Teams)
		{
			HorizontalFillMode fillMode = ((teamIndex % 2 != 0) ? HorizontalFillMode.LeftToRight : HorizontalFillMode.RightToLeft);
			Rect rect;
			if (Teams.Count > 2)
			{
				float x = (teamIndex % 4) switch
				{
					0 => -200f, 
					1 => 50f, 
					2 => -360f, 
					3 => 210f, 
					_ => throw new Exception("Internal error."), 
				};
				float y = 10 + teamIndex / 4 * 40;
				rect = new Rect(x, y, 150f, 15f);
			}
			else
			{
				rect = (teamIndex % 2) switch
				{
					0 => new Rect(-350f, 10f, 300f, 20f), 
					1 => new Rect(50f, 10f, 300f, 20f), 
					_ => throw new Exception("Internal error."), 
				};
			}
			CreateTeamHealthBar(team, rect, fillMode);
			teamIndex++;
		}
	}

	/// <summary>
	/// Creates the health bar for the specified team.
	/// </summary>
	protected void CreateTeamHealthBar(int team, Rect rect, HorizontalFillMode fillMode)
	{
		ProgressBar bar = new ProgressBar(WidgetRules.Instance.ProgressBarWhite);
		bar.AnchorRect = AnchorPresets.TopCenter;
		bar.Rect = rect;
		bar.Fill.HorizontalFillMode = fillMode;
		bar.ToolTips.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/TeamStrengthTip");
		bar.ToolTipDisplay = Game.Gui.ToolTipBelow;
		Game.Gui.RootWidget.Children.Insert(0, bar);
		Game.Gui.IndicatorBlockers.Add(bar);
		Label nameLbl = new Label();
		nameLbl.AnchorRect = AnchorPresets.TopCenter;
		nameLbl.Rect = new Rect(rect.X, rect.Bottom, rect.Width, 0f);
		nameLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		nameLbl.TextProvider = GetTeamName(team);
		nameLbl.TextRenderer.HAlignment = HAlignment.Center;
		nameLbl.TextRenderer.VAlignment = VAlignment.Top;
		nameLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		Game.Gui.RootWidget.Children.Insert(1, nameLbl);
		Game.Gui.IndicatorBlockers.Add(nameLbl);
		bar.BeforeDrawWhileActive(delegate
		{
			float num = SimMode.CalculateTeamValueFraction(team);
			bar.Value = num;
			bar.EmptyValue = ((Init.DestructionGoal > 0f) ? (1f - Init.DestructionGoal) : 0f);
			Color vertexColor = Color.LerpHSVA(in Rules.ZeroHealthColor, in Rules.FullHealthColor, num);
			bar.ProgressNineSlice.TopLeftSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.TopSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.TopRightSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.LeftSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.CenterSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.RightSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.BottomLeftSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.BottomSprite.VertexColor = vertexColor;
			bar.ProgressNineSlice.BottomRightSprite.VertexColor = vertexColor;
		});
	}

	/// <summary>
	/// Fills the specified list with the information for each scoreboard column.
	/// </summary>
	protected override void GetScoreboardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetScoreboardColumns(columns);
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/Health"), (MessengerID playerID) => SimMode.CalculatePlayerValueFraction(GetPlayerIndex(playerID)), (int team) => SimMode.CalculateTeamValueFraction(team))
		{
			FormatValue = (float value) => (int)(value * 100f) + "%"
		});
	}

	/// <summary>
	/// Returns the rules for this game mode.
	/// </summary>
	protected sealed override PvpModeRules GetPvpModeRules()
	{
		return Rules;
	}

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected override string GetKeyStringGroup()
	{
		return "EliminationMode";
	}
}

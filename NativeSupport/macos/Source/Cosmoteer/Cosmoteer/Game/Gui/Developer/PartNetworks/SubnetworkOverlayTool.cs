using System;
using System.Diagnostics;
using System.Linq;
using Cosmoteer.Gui;
using Cosmoteer.Ships.Networks;
using Cosmoteer.Ships.Parts;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Developer.PartNetworks;

internal class SubnetworkOverlayTool : LayoutBox
{
	private readonly ListBox _subnetworksList;

	private readonly Label _noSubnetworksLabel;

	private readonly SubnetworkOverlayRenderer _overlayRenderer;

	private Part? _selectedPart;

	public GameRoot Game { get; }

	public SubnetworkOverlayTool(GameRoot game, PartNetworkDeveloperToolbox toolbox)
	{
		Game = game;
		_overlayRenderer = new SubnetworkOverlayRenderer(game);
		AnchorRect = AnchorPresets.TopStretch;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		NineSlice.Flags = NineSliceFlags.None;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_subnetworksList = new ListBox(WidgetRules.Instance.ListBox);
		_subnetworksList.DockMode = DockMode.Top;
		_subnetworksList.Height = 200f;
		_subnetworksList.SelectionManager.MaxSelectedMode = MaxSelectedMode.DeselectPrevious;
		_subnetworksList.SelfActive = false;
		DockedChildren.Add(_subnetworksList);
		_noSubnetworksLabel = new Label(WidgetRules.Instance.Label);
		_noSubnetworksLabel.TextRenderer.HAlignment = HAlignment.Center;
		_noSubnetworksLabel.Text = "UNSET";
		_noSubnetworksLabel.SelfActive = true;
		AddChild(_noSubnetworksLabel);
		Deactivated += OnDeactivated;
		Activated += OnActivated;
		this.BeforeInputWhileActive(UpdateGui);
		RefreshGuiForSelectedPart();
	}

	private void UpdateGui(object? _, EventArgs __)
	{
		Part part = Game.Sim.PlayerInput.SelectedParts.FirstOrDefault();
		UpdateSelectedPart(part);
	}

	private void UpdateSelectedPart(Part? part)
	{
		if (part != _selectedPart)
		{
			_selectedPart = part;
			RefreshGuiForSelectedPart();
		}
	}

	private void RefreshGuiForSelectedPart()
	{
		if (_selectedPart == null)
		{
			_subnetworksList.SelfActive = false;
			_noSubnetworksLabel.Text = "No part selected.";
			_noSubnetworksLabel.SelfActive = true;
			_overlayRenderer.IsActive = false;
			return;
		}
		using TempList<(PartComponent, PartSubnetwork<Part, PartComponent>)> subnetworks = GetSubnetworks(_selectedPart);
		if (subnetworks == null || subnetworks.Count <= 0)
		{
			_subnetworksList.SelfActive = false;
			_noSubnetworksLabel.Text = "No Subnets on part.";
			_noSubnetworksLabel.SelfActive = true;
			_overlayRenderer.IsActive = false;
			return;
		}
		_subnetworksList.Children.Clear();
		foreach (var item in subnetworks)
		{
			PartComponent component = item.Item1;
			PartSubnetwork<Part, PartComponent> subnet = item.Item2;
			ListItem listItem = new ListItem(WidgetRules.Instance.ListItem);
			listItem.UserData = subnet;
			listItem.Text = $"{component.Rules.ID} ({component.Rules.TypeID})";
			listItem.Selected += OnSubnetworkSelected;
			_subnetworksList.Children.Add(listItem);
		}
		_subnetworksList.Children[0].IsSelected = true;
		_subnetworksList.SelfActive = true;
		_noSubnetworksLabel.SelfActive = false;
		_overlayRenderer.IsActive = true;
	}

	private void OnSubnetworkSelected(object? sender, EventArgs e)
	{
		if (sender is WidgetComponent widgetComponent)
		{
			Widget widget = widgetComponent.Widget;
			if (widget is ListItem && widget.UserData is PartSubnetwork<Part, PartComponent> subnet)
			{
				_overlayRenderer.Subnetwork = subnet;
				return;
			}
		}
		throw new UnreachableException();
	}

	private static TempList<(PartComponent component, PartSubnetwork<Part, PartComponent> subnet)>? GetSubnetworks(Part part)
	{
		if (part.Ship == null || !part.Ship.PartNetworks.TryGetNode(part, out PartNode<Part, PartComponent> partNode))
		{
			return null;
		}
		TempList<(PartComponent, PartSubnetwork<Part, PartComponent>)> results = null;
		using TempHashSet<PartSubnetwork<Part, PartComponent>> seenSubnets = TempHashSet<PartSubnetwork<Part, PartComponent>>.Alloc();
		foreach (ComponentNode<Part, PartComponent> componentNode in partNode)
		{
			if (componentNode.Subnetwork != null && !seenSubnets.Contains(componentNode.Subnetwork))
			{
				if (results == null)
				{
					results = TempList<(PartComponent, PartSubnetwork<Part, PartComponent>)>.Alloc();
				}
				results.Add((componentNode.Component, componentNode.Subnetwork));
				seenSubnets.Add(componentNode.Subnetwork);
			}
		}
		return results;
	}

	private void OnDeactivated(object? sender, EventArgs e)
	{
		_overlayRenderer.IsActive = false;
	}

	private void OnActivated(object? sender, EventArgs e)
	{
		_overlayRenderer.IsActive = _selectedPart != null;
	}
}

using Godot;
using System;

public partial class SuperWeedWhackerShop : Control
{
    [Signal]
    public delegate void ClosedEventHandler();

	[Export] private GridContainer _grid;
	[Export] private PackedScene _storeCardScene;
    [Export] private Button _closeButton;

    private ToolInventory _inventory;

    public void Initialize(ToolInventory inventory)
    {
        _inventory = inventory;
        PopulateShop();
        RefreshAffordability(Gamemanager.CurrentMoney);
    }

	public override void _Ready()
	{
        if (_closeButton != null)
        {
            _closeButton.Pressed += OnClosePressed;
        }

        EventBus.Instance.CurrentMoney += RefreshAffordability;

        RefreshAffordability(Gamemanager.CurrentMoney);
	}

    public void PopulateShop()
    {
        foreach (Node child in _grid.GetChildren())
        {
            child.QueueFree();
        }

        if (_inventory?.AllTools == null)
            return;

        Tools[] tools = _inventory.AllTools;
        for (int i = 0; i < tools.Length; i++)
        {
            Tools tool = tools[i];
            if (tool == null || tool.ShopData == null)
                continue;

            var card = _storeCardScene.Instantiate<StoreItemCard>();
            _grid.AddChild(card);
            card.SetupCard(i, tool.ShopData, Gamemanager.CurrentMoney, tool.IsOwned);
        }
    }

    public void RefreshAffordability(float money)
    {
        foreach (Node child in _grid.GetChildren())
        {
            if (child is StoreItemCard card)
            {
                card.CanAfford(money);
            }
        }
    }

    private void OnClosePressed()
    {
        EmitSignal(SignalName.Closed);
    }

    public override void _ExitTree()
	{
		if (EventBus.Instance != null)
		{
			EventBus.Instance.CurrentMoney -= RefreshAffordability;
		}
	}
}

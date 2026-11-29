using Godot;
using System;

public partial class SuperWeedWhackerShop : Control
{
    [Signal]
    public delegate void ClosedEventHandler();

	[Export] private GridContainer _grid;
	[Export] private PackedScene _storeCardScene;
    [Export] private Button _closeButton;

    private Player _player;

    public void Initialize(Player player)
    {
        _player = player;
        PopulateShop();
        RefreshAffordability(Gamemanager.CurrentMoney);
    }

	public override void _Ready()
	{
        if (_closeButton != null)
        {
            _closeButton.Pressed += OnClosePressed;
        }

        RefreshAffordability(Gamemanager.CurrentMoney);
	}

    public void PopulateShop()
    {
        foreach (Node child in _grid.GetChildren())
        {
            child.QueueFree();
        }

        if (_player?.OwnedTools == null)
            return;

        Tools[] tools = _player.OwnedTools;
        for (int i = 0; i < tools.Length; i++)
        {
            Tools tool = tools[i];
            if (tool == null || tool.IsOwned || tool.ShopData == null)
                continue;

            var card = _storeCardScene.Instantiate<StoreItemCard>();
            _grid.AddChild(card);
            card.SetupCard(i, tool.ShopData, Gamemanager.CurrentMoney);
            card.Purchased += OnToolPurchased;
        }
    }

    private void OnToolPurchased(int toolIndex)
    {
        if (_player == null || !GodotObject.IsInstanceValid(_player))
            return;

        _player.UnlockTool(toolIndex);
        _player.SelectTool(toolIndex);

        PopulateShop();
        RefreshAffordability(Gamemanager.CurrentMoney);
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
}

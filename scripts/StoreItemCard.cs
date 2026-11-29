using Godot;
using System;

public partial class StoreItemCard : MarginContainer
{
    private int _toolIndex = -1;
    private float _itemCost;
    private bool _isBought = false;
    private Texture2D _itemImage;
    private string _itemTitle, _itemDesc, _itemStats;

    [Export] private Label ItemTitleLabel, ItemDescLabel, ItemStatsLabel;
	[Export] private TextureRect ItemImageRect;
	[Export] private Button _buyButton;
	[Export] private ColorRect _bought;

	public override void _Ready()
	{
		if (_buyButton != null)
		{
			_buyButton.Pressed += Buy;
		}
	}
	public void SetupCard(int toolIndex, ToolShopData data, float currentMoney, bool isOwned)
	{
        _toolIndex = toolIndex;
		_itemTitle = data.Title;
		_itemDesc = data.Description;
		_itemStats = data.Stats;
		_itemCost = data.Cost;
		_itemImage = !string.IsNullOrEmpty(data.IconPath) ? GD.Load<Texture2D>(data.IconPath) : null;
		_isBought = isOwned;

		PopulateCard();
		CanAfford(currentMoney);
	}
	public override void _ExitTree()
	{
		// Always unsubscribe from Autoload signals when the card is destroyed
		if (EventBus.Instance != null)
		{
			EventBus.Instance.CurrentMoney -= CanAfford;
		}
	}

	protected void PopulateCard()
	{
	    if (ItemTitleLabel != null) ItemTitleLabel.Text = _itemTitle;
		if (ItemDescLabel != null) ItemDescLabel.Text = _itemDesc;
		if (ItemStatsLabel != null) ItemStatsLabel.Text = _itemStats;
		if (_buyButton != null) _buyButton.Text = _itemCost.ToString() + " coins";
		if (ItemImageRect != null) ItemImageRect.Texture = _itemImage;
		if (_bought != null) _bought.Visible = _isBought;	
	}
	private void Buy()
	{
		if (_isBought || Gamemanager.CurrentMoney < _itemCost) return;

		_isBought = true;
	    if (_bought != null) _bought.Visible = true;
		if (_buyButton != null) _buyButton.Disabled = true;	

		// Emit a purchase signal on your EventBus so your currency manager subtracts `cost`
		EventBus.Instance.EmitSignal(EventBus.SignalName.UpdateMoney, -_itemCost);
        EventBus.Instance.EmitSignal(EventBus.SignalName.ToolPurchased, _toolIndex);
	}

	public void CanAfford(float money)
	{
        if (_buyButton == null) return;
		if (_isBought)
		{
			_buyButton.Disabled = true;
			return;
		}

		_buyButton.Disabled = money < _itemCost;
	}
}

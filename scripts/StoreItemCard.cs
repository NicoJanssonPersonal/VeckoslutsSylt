using Godot;

public partial class StoreItemCard : MarginContainer
{
	protected Texture2D ItemImage;
	protected string ItemTitle, ItemDesc, ItemStats;
	protected float ItemCost;
	private bool _isBought = false;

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
		EventBus.Instance.currentMoney += CanAfford;
        CanAfford(Gamemanager.CurrentMoney);
	}
	public void SetupCard(string title, string desc, string stats, string imagePath, float cost)
	{
		ItemTitle = title;
		ItemDesc = desc;
		ItemStats = stats;
		ItemImage = GD.Load<Texture2D>(imagePath);
		ItemCost = cost;

		PopulateCard();
        CanAfford(Gamemanager.CurrentMoney);
	}
	public override void _ExitTree()
	{
		// Always unsubscribe from Autoload signals when the card is destroyed
		if (EventBus.Instance != null)
		{
			EventBus.Instance.currentMoney -= CanAfford;
		}
	}

	protected void PopulateCard()
	{
		ItemTitleLabel.Text = ItemTitle;
		ItemDescLabel.Text = ItemDesc;
		ItemStatsLabel.Text = ItemStats;
		_buyButton.Text = ItemCost.ToString() + "coins";

		ItemImageRect.Texture = ItemImage;
	}
	private void Buy()
	{
		if (_isBought || Gamemanager.CurrentMoney < ItemCost) return;

		_isBought = true;
		_bought.Visible = true;
		_buyButton.Disabled = true;

		// Emit a purchase signal on your EventBus so your currency manager subtracts `cost`
		EventBus.Instance.EmitSignal(EventBus.SignalName.UpdateMoney, -ItemCost);
	}

	public void CanAfford(float money)
	{
		if (_isBought)
		{
			_buyButton.Disabled = true;
			return;
		}

		_buyButton.Disabled = money < ItemCost;
	}
}

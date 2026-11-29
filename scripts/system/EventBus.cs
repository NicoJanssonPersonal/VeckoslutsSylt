using Godot;

public partial class EventBus : Node
{
    public static EventBus Instance { get; private set; }

    [Signal]
    public delegate void UpdateMoneyEventHandler(float moneyToAdd);

    [Signal]
    public delegate void WeedPickedEventHandler();

    [Signal]
    public delegate void ReOpenMainMenuEventHandler();

    [Signal]
    public delegate void CurrentMoneyEventHandler(float money);

    [Signal]
    public delegate void ToolPurchasedEventHandler(int toolIndex);

    [Signal]
    public delegate void PoisonerEventHandler(float poisonLevel);
    
    [Signal]
    public delegate void PoopLandedEventHandler(Vector3 PoopPos, int FertilazationAmount);

    [Signal]
    public delegate void TotalMoneyEarntAndWeedsCutEventHandler(float money, int weedsCut);
    public override void _EnterTree()
    {
        Instance = this;
    }
}

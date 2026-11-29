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
    
    
    public override void _EnterTree()
    {
        Instance = this;
    }
}

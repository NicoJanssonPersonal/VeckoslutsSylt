using Godot;
using System.Linq;

public partial class ToolInventory : RayCast3D
{
	public Tools[] AllTools { get; private set; }
	private Tools _currentTool;
	private int _currentIndex;

	public override void _Ready()
	{
		AllTools = GetChildren().OfType<Tools>().ToArray();
		_currentIndex = 0;

		if (AllTools.Length > 0 && !AllTools[_currentIndex].IsOwned)
			Cycle(1);
		else
			Select(_currentIndex);

		EventBus.Instance.ToolPurchased += OnToolPurchased;
	}

	public override void _ExitTree()
	{
		if (EventBus.Instance != null)
			EventBus.Instance.ToolPurchased -= OnToolPurchased;
	}

	public void UseCurrent() => _currentTool?.useTool();
	public void StopUsingCurrent() => _currentTool?.stopUsingTool();

	public void Cycle(int step)
	{
		if (AllTools == null || AllTools.Length == 0)
			return;

		int count = AllTools.Length;
		int candidate = _currentIndex;

		for (int i = 0; i < count; i++)
		{
			candidate = ((candidate + step) % count + count) % count;
			if (AllTools[candidate].IsOwned)
			{
				Select(candidate);
				return;
			}
		}
	}

	public void Select(int index)
	{
		if (AllTools == null || index < 0 || index >= AllTools.Length)
			return;

		for (int i = 0; i < AllTools.Length; i++)
			AllTools[i].Visible = (i == index);

		_currentIndex = index;
		_currentTool = AllTools[index];
	}

	private void OnToolPurchased(int toolIndex)
	{
		if (AllTools == null || toolIndex < 0 || toolIndex >= AllTools.Length)
			return;

		AllTools[toolIndex].Unlock();
		Select(toolIndex);
	}
}

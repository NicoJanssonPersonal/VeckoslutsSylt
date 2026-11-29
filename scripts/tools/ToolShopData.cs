using Godot;

[GlobalClass]
public partial class ToolShopData : Resource
{
	[Export] public string Title { get; set; } = "";
	[Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
	[Export(PropertyHint.MultilineText)] public string Stats { get; set; } = "";
	[Export] public float Cost { get; set; } = 0f;
	[Export(PropertyHint.File, "*.png,*.jpg,*.webp,*.svg")] public string IconPath { get; set; } = "";
}

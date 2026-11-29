using Godot;
using System;
using System.Collections.Generic;

public partial class EnviromentAndPoisonController : Node
{
    [Export] private MeshInstance3D Lawn;
    [Export] private Lawn GrassMultiMesh;
    [Export] public float PatchSize { get; set; } = 8.0f;
    [Export] public Control endscreen;
    private List<MeshInstance3D> plants = new();
    Gradient LawnGradient = new Gradient();
    Gradient poisonGradient = new Gradient();
    private ShaderMaterial lawnShaderMat;

    public static bool keepPlaying = false;

    public override void _ExitTree()
	{
		if (EventBus.Instance != null)
		{
			// Replace <SignalName> with the exact signal name connected to poisonDebug
			EventBus.Instance.Poisoner -= poisonDebug;
		}
	}
    public override void _Ready()
    {
        endscreen.Visible = false;
        foreach (Node child in GetChildren())
        {
            foreach (Node grandChild in child.GetChildren())
            {
                foreach (Node grandGrandChild in grandChild.GetChildren())
                {
                    if (grandGrandChild is MeshInstance3D bushNode && bushNode.Name.ToString().StartsWith("bush", StringComparison.OrdinalIgnoreCase))
                    {
                        //GD.Print($"Found: {bushNode.Name} inside {grandChild.Name}");
                        plants.Add(bushNode);
                    }
                    if (grandGrandChild is MeshInstance3D hedgeNode && hedgeNode.Name.ToString().StartsWith("hedge", StringComparison.OrdinalIgnoreCase))
                    {
                        //GD.Print($"Found: {hedgeNode.Name} inside {grandChild.Name}");
                        plants.Add(hedgeNode);
                    }
                }
            }
        }
        EventBus.Instance.Poisoner += poisonDebug;


        poisonGradient.SetColor(0, Colors.ForestGreen); // Start (0.0)
        poisonGradient.SetColor(1, Colors.DarkViolet);  // End (1.0)
        poisonGradient.AddPoint(0.5f, Colors.YellowGreen); // Middle (0.5)

        LawnGradient.SetColor(0, Colors.ForestGreen); // Start (0.0)
        LawnGradient.SetColor(1, Colors.SaddleBrown);  // End (1.0)
        LawnGradient.AddPoint(0.5f, Colors.YellowGreen); // Middle (0.5)

        var noise = new FastNoiseLite();
        noise.NoiseType = FastNoiseLite.NoiseTypeEnum.Simplex;
        noise.Seed = (int)GD.Randi();
        noise.Frequency = 0.05f;

        var noiseTex = new NoiseTexture2D();
        noiseTex.Noise = noise;
        noiseTex.Seamless = true;

        // Wrap your existing LawnGradient into a GradientTexture1D
        var gradientTex = new GradientTexture1D();
        gradientTex.Gradient = LawnGradient;

        lawnShaderMat = new ShaderMaterial();
        lawnShaderMat.Shader = GD.Load<Shader>("res://shaders/lawnShader.gdshader");
        lawnShaderMat.SetShaderParameter("lawn_gradient", gradientTex);
        lawnShaderMat.SetShaderParameter("patch_size", PatchSize);
        Lawn.MaterialOverride = lawnShaderMat;

        GrassMultiMesh?.SetupGradient(gradientTex);
        GrassMultiMesh?.SetPatchSize(PatchSize);

        //GD.Print($"Total bushes found: {plants.Count}");
        PoisionEnviroment(0f);
    }
    private float currentPoisonLevel = 0;
    private void poisonDebug(float poisonLevel)
    {
        //GD.Print(poisonLevel);
        currentPoisonLevel += poisonLevel;
        //GD.Print(currentPoisonLevel);
        PoisionEnviroment(currentPoisonLevel);
    }

    private void PoisionEnviroment(float poisionAmount)
    {
        float clampedPoison = Mathf.Clamp(poisionAmount, 0f, 1f);
        Color plantDeathinessColor = poisonGradient.Sample(Mathf.Clamp(poisionAmount, 0f, 0.75f));

        foreach (MeshInstance3D plant in plants)
        {
            if (plant.GetActiveMaterial(0) is StandardMaterial3D material)
            {
                material.AlbedoColor = plantDeathinessColor;
            }
        }

        // Update the shader's poison_amount parameter directly
        lawnShaderMat?.SetShaderParameter("poison_amount", clampedPoison);
        GrassMultiMesh?.SetPoisonAmount(clampedPoison);

        if (poisionAmount >= 1 && !keepPlaying)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
            endscreen.Visible = true;
            GetTree().Paused = true;
        }
    }
}

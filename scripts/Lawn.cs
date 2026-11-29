using Godot;
using System;

[Tool]
public partial class Lawn : MultiMeshInstance3D
{
    [Export] public MeshInstance3D LawnMesh { get; set; }
    [Export] public Mesh BladeMesh { get; set; }
    [Export] public ShaderMaterial GrassMaterial { get; set; } 

    [Export] public int BladeCount { get; set; }
    [Export] public float TiltAmount { get; set; } = 0.3f;
    [Export] public float MinScale { get; set; } = 0.08f;
    [Export] public float MaxScale { get; set; } = 0.15f;

    [Export]
    public bool PreviewInEditor
    {
        get => _previewInEditor;
        set
        {
            _previewInEditor = value;
            if (Engine.IsEditorHint())
                GrassMaterial?.SetShaderParameter("has_noise", _previewInEditor);
        }
    }
    private bool _previewInEditor = true;

    [Export]
    public bool GenerateNow
    {
        get => false;
        set
        {
            if (value && Engine.IsEditorHint())
                BakeFullGridInEditor();
        }
    }

    public override void _Ready()
    {
        if (GrassMaterial == null)
            return;

        MaterialOverride = GrassMaterial;

        if (BladeMesh != null)
        {
            Aabb bladeAabb = BladeMesh.GetAabb();
            Vector3 center = bladeAabb.GetCenter();
            GrassMaterial.SetShaderParameter("max_blade_height", bladeAabb.Size.Y);
            GrassMaterial.SetShaderParameter("blade_xz_offset", new Vector2(center.X, center.Z));
        }
        GrassMaterial.SetShaderParameter("use_gradient", false);
        GrassMaterial.SetShaderParameter("has_noise", Engine.IsEditorHint() && _previewInEditor);

    }

    public void SetPatchSize(float patchSize)
    {
        GrassMaterial?.SetShaderParameter("patch_size", patchSize);
    }

    public void SetPoisonAmount(float poisonAmount)
    {
       if (GrassMaterial == null)
            return;

        GrassMaterial.SetShaderParameter("poison_amount", Mathf.Clamp(poisonAmount, 0f, 1f));
        GrassMaterial.SetShaderParameter("has_noise", true); 
    }

    public void SetupGradient(Texture2D gradientTex)
    {
        if (GrassMaterial == null || gradientTex == null)
            return;

        GrassMaterial.SetShaderParameter("lawn_gradient", gradientTex);
        GrassMaterial.SetShaderParameter("use_gradient", true);
        GrassMaterial.SetShaderParameter("has_noise", true); 
    }

    private void BakeFullGridInEditor()
    {
        if (LawnMesh == null || BladeMesh == null || BladeCount <= 0)
        {
            GD.PushWarning("Lawn: Assign LawnMesh, BladeMesh, and BladeCount before baking.");
            return;
        }

        CastShadow = ShadowCastingSetting.Off;
        LodBias = 128.0f;

        Aabb aabb = LawnMesh.GetAabb();
        Vector3 worldSize = aabb.Size * LawnMesh.Scale;
        float aspect = worldSize.X / Mathf.Max(worldSize.Z, 0.001f);

        int rows = Mathf.Max(1, Mathf.RoundToInt(Mathf.Sqrt(BladeCount / aspect)));
        int cols = Mathf.Max(1, Mathf.RoundToInt(rows * aspect));
        int totalInstances = rows * cols;

        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = BladeMesh,
            InstanceCount = totalInstances
        };

        int index = 0;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                float u = (c + (float)GD.RandRange(0.15, 0.85)) / cols;
                float v = (r + (float)GD.RandRange(0.15, 0.85)) / rows;

                float localX = Mathf.Lerp(aabb.Position.X, aabb.End.X, u);
                float localZ = Mathf.Lerp(aabb.Position.Z, aabb.End.Z, v);

                Vector3 lawnLocalPoint = new Vector3(localX, aabb.Position.Y, localZ);
                Vector3 spawnPos = ToLocal(LawnMesh.ToGlobal(lawnLocalPoint));

                float tiltX = (float)GD.RandRange(-TiltAmount, TiltAmount);
                float tiltZ = (float)GD.RandRange(-TiltAmount, TiltAmount);
                var basis = Basis.FromEuler(new Vector3(tiltX, GD.Randf() * Mathf.Tau, tiltZ));

                float scale = (float)GD.RandRange(MinScale, MaxScale);
                basis = basis.Scaled(new Vector3(scale * 1.4f, scale, scale * 1.4f));

                mm.SetInstanceTransform(index++, new Transform3D(basis, spawnPos));
            }
        }

        Multimesh = mm;

        Vector3 minCorner = ToLocal(LawnMesh.ToGlobal(aabb.Position));
        Vector3 maxCorner = ToLocal(LawnMesh.ToGlobal(aabb.End + Vector3.Up * 2f));
        CustomAabb = new Aabb(minCorner, maxCorner - minCorner).Abs();

        if (GrassMaterial != null)
        {
            MaterialOverride = GrassMaterial;
            GrassMaterial.SetShaderParameter("max_blade_height", BladeMesh.GetAabb().Size.Y);
        }

        GD.Print($"Lawn baked {totalInstances} blades.");
    }
}

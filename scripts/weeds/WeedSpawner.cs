using Godot;
using System.Collections.Generic;

[Tool]
public partial class WeedSpawner : Node
{
    [Export]
    public SpawnTable Table { get; set; }
    [Export] public CollisionShape3D SpawnShape { get; set; }

    [ExportGroup("Debug")]
    [Export] public bool ShowDebugRings { get; set; } = true;

    [ExportGroup("Spawning Speed")]
    [Export(PropertyHint.Range, "0.5,60.0,0.5")]
    public float NewPatchInterval {get; set;} = 5.0f;

    [Export(PropertyHint.Range, "0.5,30.0,0.5")]
    public float BasePatchDuration { get; set; } = 6.0f;

    [Export(PropertyHint.Range, "0.2,20.0,0.1")]
    public float BaseWeedsPerSecond {get; set;} = 2.0f;

    [ExportGroup("Patch Radius & Limits")]
    [Export] public float MinPatchRadius { get; set; } = 1.5f;
    [Export] public float MaxPatchRadius { get; set; } = 5.0f;
    [Export] public int MaxActivePatches { get; set; } = 4;

    [ExportGroup("Poop Settings")]
    [Export] public float FertilizeExpansionSpeedBonus { get; set; } = 0.25f;
    [Export] public float FertilizeDensityPerSize { get; set; } = 1.5f;
    [Export] public float FertilizeRadiusBonusPerSize { get; set; } = 0.75f;

    private class WeedPatch
    {
        public Vector3 LocalCenter;
        public float CurrentRadius;
        public float TargetRadius;
        public float Elapsed;
        public float Duration;
        public float WeedsPerSecond;
        public float SpawnAccumulator;
        public bool IsFertilized;
    }

    private Timer _spawnTimer;
    private readonly RandomNumberGenerator _rng = new();
    private readonly List<WeedPatch> _activePatches = new();

    private MeshInstance3D _debugMeshInstance;
    private ImmediateMesh _debugMesh;

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        _rng.Randomize();
        _spawnTimer = GetNode<Timer>("SpawnTimer");

        if (Engine.IsEditorHint())
        {
            _spawnTimer.Stop();
            return;
        }
        SetupDebugDrawer();

        _spawnTimer.WaitTime = NewPatchInterval;
        _spawnTimer.Timeout += OnNewPatchTimerTimeout;
        _spawnTimer.Start();

        EventBus.Instance.PoopLanded += FertilizeGround;
    }

    public override void _ExitTree()
    {
        if (!Engine.IsEditorHint() && EventBus.Instance != null)
            EventBus.Instance.PoopLanded -= FertilizeGround;
    }

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint() || _activePatches.Count == 0)
            return;

        float dt = (float)delta;

        for (int i = _activePatches.Count - 1; i >= 0; i--)
        {
            WeedPatch patch = _activePatches[i];
            patch.Elapsed += dt;

            float progress = Mathf.Clamp(patch.Elapsed / patch.Duration, 0f, 1f);
            float startRadius = Mathf.Min(0.2f, patch.TargetRadius * 0.25f);
            patch.CurrentRadius = Mathf.Lerp(startRadius, patch.TargetRadius, progress);

            patch.SpawnAccumulator += dt * patch.WeedsPerSecond;
            while (patch.SpawnAccumulator >= 1.0f)
            {
                patch.SpawnAccumulator -= 1.0f;
                SpawnWeedInPatch(patch.LocalCenter, patch.CurrentRadius);
            }

            if (patch.Elapsed >= patch.Duration)
            {
                _activePatches.RemoveAt(i);
            }
        }

        UpdateDebugRings();
    }

    private void OnNewPatchTimerTimeout()
    {
        if (!Mathf.IsEqualApprox((float)_spawnTimer.WaitTime, NewPatchInterval))
            _spawnTimer.WaitTime = NewPatchInterval;

        if (_activePatches.Count >= MaxActivePatches)
            return;

        if (SpawnShape?.Shape is not BoxShape3D box)
            return;

        Vector2 scaleXZ = GetShapeScaleXZ();
        float effectiveMin = Mathf.Min(MinPatchRadius, MaxPatchRadius);

        Vector3 half = box.Size * 0.5f;
        float safeHalfX = Mathf.Max(0f, half.X - (effectiveMin / scaleXZ.X));
        float safeHalfZ = Mathf.Max(0f, half.Z - (effectiveMin / scaleXZ.Y));

        var randomCenter = new Vector3(
            _rng.RandfRange(-safeHalfX, safeHalfX),
            -half.Y,
            _rng.RandfRange(-safeHalfZ, safeHalfZ)
        );

        _activePatches.Add(CreatePatchAt(
            box,
            randomCenter,
            expansionSpeedMult: 1.0f,
            densityMult: 1.0f,
            radiusBonus: 0f,
            isFertilized: false
        ));
    }

    private void FertilizeGround(Vector3 landingPos, int poopSize)
    {
        if (SpawnShape?.Shape is not BoxShape3D box)
            return;

        Vector2 scaleXZ = GetShapeScaleXZ();
        float effectiveMin = Mathf.Min(MinPatchRadius, MaxPatchRadius);

        Vector3 localPos = SpawnShape.GlobalTransform.AffineInverse() * landingPos;
        Vector3 half = box.Size * 0.5f;

        float safeHalfX = Mathf.Max(0f, half.X - (effectiveMin / scaleXZ.X));
        float safeHalfZ = Mathf.Max(0f, half.Z - (effectiveMin / scaleXZ.Y));

        var clampedCenter = new Vector3(
            Mathf.Clamp(localPos.X, -safeHalfX, safeHalfX),
            -half.Y,
            Mathf.Clamp(localPos.Z, -safeHalfZ, safeHalfZ)
        );

        int size = Mathf.Clamp(poopSize, 1, 3);
        float expansionSpeedMult = 1.0f + (size * FertilizeExpansionSpeedBonus);
        float densityMult = 1.0f + (size * FertilizeDensityPerSize);
        float radiusBonus = (size - 1) * FertilizeRadiusBonusPerSize;

        WeedPatch patch = CreatePatchAt(box, clampedCenter, expansionSpeedMult, densityMult, radiusBonus, isFertilized: true);

        _activePatches.Add(patch);

        // GD.Print($"[WeedSpawner] Fertilized patch (Size {size}): Radius={patch.TargetRadius:F1}m, Rate={patch.WeedsPerSecond:F1}/s, Duration={patch.Duration:F1}s");
    }

    private WeedPatch CreatePatchAt(
            BoxShape3D box, 
            Vector3 localCenter,
            float expansionSpeedMult,
            float densityMult, 
            float radiusBonus,
            bool isFertilized)
    {
        Vector2 scaleXZ = GetShapeScaleXZ();
        Vector3 half = box.Size * 0.5f;

        float distToEdgeX = (half.X - Mathf.Abs(localCenter.X)) * scaleXZ.X;
        float distToEdgeZ = (half.Z - Mathf.Abs(localCenter.Z)) * scaleXZ.Y;
        float maxAllowedRadius = Mathf.Min(MaxPatchRadius + radiusBonus, Mathf.Min(distToEdgeX, distToEdgeZ));
        
        float effectiveMin = Mathf.Min(MinPatchRadius, MaxPatchRadius);
        float minRadius = Mathf.Min(MinPatchRadius, maxAllowedRadius);
        float randomTargetRadius = _rng.RandfRange(minRadius, maxAllowedRadius);
        

        return new WeedPatch
        {
            LocalCenter = localCenter,
            CurrentRadius = Mathf.Min(0.2f, randomTargetRadius * 0.25f),
            TargetRadius = randomTargetRadius,
            Elapsed = 0f,
            Duration = BasePatchDuration / expansionSpeedMult,
            WeedsPerSecond = BaseWeedsPerSecond * densityMult,
            SpawnAccumulator = 1.0f, // Immediately spawns 1 weed on creation
            IsFertilized = isFertilized
        };
    }

    private void SpawnWeedInPatch(Vector3 localCenter, float currentRadius)
    {
        PackedScene scene = SpawnRandom();
        if (scene == null)
            return;

        var instance = scene.Instantiate<Node3D>();
        Vector2 scaleXZ = GetShapeScaleXZ();

        float angle = _rng.Randf() * Mathf.Tau;
        float dist = Mathf.Sqrt(_rng.Randf()) * currentRadius;
        var localOffset = new Vector3(
            (Mathf.Cos(angle) * dist) / scaleXZ.X,
            0f,
            (Mathf.Sin(angle) * dist) / scaleXZ.Y
        ); 

        AddChild(instance);
        instance.GlobalPosition = SpawnShape.GlobalTransform * (localCenter + localOffset);
        instance.Rotation = new Vector3(0f, _rng.Randf() * Mathf.Tau, 0f);

        float targetScale = _rng.RandfRange(0.8f, 2.0f);
        instance.Scale = Vector3.One * 0.01f;
        Tween tween = instance.CreateTween();
        tween.TweenProperty(instance, "scale", new Vector3(targetScale, targetScale, targetScale), 0.25f)
             .SetTrans(Tween.TransitionType.Back)
             .SetEase(Tween.EaseType.Out);
    }
            
    private Vector2 GetShapeScaleXZ()
    {
        if (SpawnShape == null)
            return Vector2.One;

        Vector3 s = SpawnShape.GlobalBasis.Scale;
        return new Vector2(
            Mathf.Max(0.0001f, Mathf.Abs(s.X)),
            Mathf.Max(0.0001f, Mathf.Abs(s.Z))
        );
    }

    private void SetupDebugDrawer()
    {
        _debugMesh = new ImmediateMesh();
        _debugMeshInstance = new MeshInstance3D
        {
            Mesh = _debugMesh,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                NoDepthTest = true
            }
        };
        AddChild(_debugMeshInstance);
    }

    private void UpdateDebugRings()
    {
        if (_debugMesh == null)
            return;

        _debugMesh.ClearSurfaces();

        if (!ShowDebugRings || _activePatches.Count == 0 || SpawnShape == null)
            return;

        Vector2 scaleXZ = GetShapeScaleXZ();
        _debugMeshInstance.GlobalTransform = SpawnShape.GlobalTransform;
        _debugMesh.SurfaceBegin(Mesh.PrimitiveType.Lines);

        foreach (WeedPatch patch in _activePatches)
        {
            Color activeColor = patch.IsFertilized ? Colors.Gold : Colors.LimeGreen;
            Color targetColor = patch.IsFertilized ? new Color(1f, 0.5f, 0f, 0.5f) : new Color(0f, 1f, 0f, 0.35f);

            DrawCircle(_debugMesh, patch.LocalCenter + Vector3.Up * 0.05f, patch.CurrentRadius, scaleXZ, activeColor, 32);
            DrawCircle(_debugMesh, patch.LocalCenter + Vector3.Up * 0.05f, patch.TargetRadius, scaleXZ, targetColor, 32);
        }

        _debugMesh.SurfaceEnd();
    } 

    private static void DrawCircle(ImmediateMesh mesh, Vector3 center, float radius, Vector2 scaleXZ, Color color, int segments)
    {
        float step = Mathf.Tau / segments;
        for (int i = 0; i < segments; i++)
        {
            float a1 = i * step;
            float a2 = (i + 1) * step;

            mesh.SurfaceSetColor(color);
            mesh.SurfaceAddVertex(center + new Vector3((Mathf.Cos(a1) * radius) / scaleXZ.X, 0f, (Mathf.Sin(a1) * radius) / scaleXZ.Y));

            mesh.SurfaceSetColor(color);
            mesh.SurfaceAddVertex(center + new Vector3((Mathf.Cos(a2) * radius) / scaleXZ.X, 0f, (Mathf.Sin(a2) * radius) / scaleXZ.Y));
        }
    }

    public PackedScene SpawnRandom()
    {
        if (Table == null)
            return null;

        float total = 0f;

        foreach (SpawnEntry entry in Table.Entries)
        {
            if (entry?.Scene != null && entry.Chance > 0f)
                total += entry.Chance;
        }

        if (total <= 0f)
            return null;

        float roll = _rng.Randf() * total;
        SpawnEntry lastValidEntry = null;

        foreach (SpawnEntry entry in Table.Entries)
        {
            if (entry?.Scene == null || entry.Chance <= 0f)
                continue;

            lastValidEntry = entry;

            if (roll < entry.Chance)
            {
                return entry.Scene;
            }

            roll -= entry.Chance;
        }

        // Handles the rare edge case where floating-point rounding reaches the end.
        return lastValidEntry?.Scene;
    }
}

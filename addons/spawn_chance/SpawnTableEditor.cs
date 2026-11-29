#if TOOLS
using System.Collections.Generic;
using Godot;

[Tool]
public partial class SpawnTableEditor : EditorProperty
{
    private sealed class RowControls
    {
        public HSlider Slider;
        public SpinBox PercentBox;
        public Button LockButton;
    }

    private readonly VBoxContainer _rows = new();
    private readonly List<RowControls> _rowControls = new();
    private readonly HashSet<int> _lockedIndices = new();
    
    private Label _totalLabel;
    private SpawnTable _renderedTable;
    private int _renderedCount = -1;
    private bool _updating;

    public SpawnTableEditor()
    {
        AddChild(_rows);
        SetBottomEditor(_rows);
    }

    public override void _UpdateProperty()
    {
        if (_updating)
            return;

        SpawnTable table = ReadTable();

        // Only rebuild controls if the table or entry count changed; otherwise sync in-place
        if (table == _renderedTable && (table?.Entries.Count ?? -1) == _renderedCount)
        {
            SyncControls(table);
            return;
        }

        RebuildRows(table);
    }

    private SpawnTable ReadTable()
    {
        Variant value = GetEditedObject().Get(GetEditedProperty());
        return value.AsGodotObject() as SpawnTable;
    }

    private void SyncControls(SpawnTable table)
    {
        if (table == null)
            return;

        _updating = true;
        try
        {
            float total = 0f;
            for (int i = 0; i < _rowControls.Count && i < table.Entries.Count; i++)
            {
                float chance = table.Entries[i]?.Chance ?? 0f;
                total += chance;

                RowControls controls = _rowControls[i];
                controls.Slider.SetValueNoSignal(chance);
                controls.PercentBox.SetValueNoSignal(chance * 100.0);

                bool locked = _lockedIndices.Contains(i);
                controls.LockButton.SetPressedNoSignal(locked);
                controls.LockButton.Text = locked ? "🔒" : "🔓";
            }

            if (_totalLabel != null)
            {
                _totalLabel.Text = $"Total: {total * 100f:0.##}%";
            }
        }
        finally
        {
            _updating = false;
        }
    }

    private void RebuildRows(SpawnTable table)
    {
        _updating = true;
        _rowControls.Clear();

        if (table != _renderedTable)
            _lockedIndices.Clear();

        _renderedTable = table;
        _renderedCount = table?.Entries.Count ?? -1;

        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        if (table == null)
        {
            _rows.AddChild(new Label { Text = "Assign a SpawnTable resource below." });
            _updating = false;
            return;
        }

        float total = 0f;

        for (int i = 0; i < table.Entries.Count; i++)
        {
            int index = i;
            SpawnEntry entry = table.Entries[index];

            if (entry == null)
            {
                entry = new SpawnEntry { Chance = table.Entries.Count == 1 ? 1f : 0f };
                table.Entries[index] = entry;
            }

            total += entry.Chance;
            bool isLocked = _lockedIndices.Contains(index);

            var row = new HBoxContainer();

            var picker = new EditorResourcePicker
            {
                BaseType = nameof(PackedScene),
                EditedResource = entry.Scene,
                CustomMinimumSize = new Vector2(110, 0),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            picker.ResourceChanged += res =>
            {
                entry.Scene = res as PackedScene;
                NotifyChanged(table);
            };

            var slider = new HSlider
            {
                MinValue = 0.0,
                MaxValue = 1.0,
                Step = 0.005,
                Value = entry.Chance,
                CustomMinimumSize = new Vector2(60, 0),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };

            var percentBox = new SpinBox
            {
                MinValue = 0.0,
                MaxValue = 100.0,
                Step = 0.1,
                Value = entry.Chance * 100.0,
                Suffix = "%",
                CustomMinimumSize = new Vector2(82, 0)
            };

            var lockButton = new Button
            {
                ToggleMode = true,
                ButtonPressed = isLocked,
                Text = isLocked ? "🔒" : "🔓",
                TooltipText = "Lock this percentage so adjusting other entries won't change it",
                CustomMinimumSize = new Vector2(28, 0)
            };

            var removeButton = new Button
            {
                Text = "×",
                TooltipText = "Remove entry",
                CustomMinimumSize = new Vector2(26, 0)
            };

            slider.ValueChanged += value =>
            {
                if (!_updating)
                    ApplyChance(index, (float)value);
            };

            percentBox.ValueChanged += value =>
            {
                if (!_updating)
                    ApplyChance(index, (float)(value / 100.0));
            };

            lockButton.Toggled += pressed =>
            {
                if (pressed)
                    _lockedIndices.Add(index);
                else
                    _lockedIndices.Remove(index);

                lockButton.Text = pressed ? "🔒" : "🔓";
            };

            removeButton.Pressed += () => RemoveEntryAt(index);

            AddFocusable(slider);
            AddFocusable(percentBox);

            row.AddChild(picker);
            row.AddChild(slider);
            row.AddChild(percentBox);
            row.AddChild(lockButton);
            row.AddChild(removeButton);


            _rows.AddChild(row);
            _rowControls.Add(new RowControls
            {
                Slider = slider,
                PercentBox = percentBox,
                LockButton = lockButton
            });
        }
        
        var footer = new HBoxContainer();

        var addButton = new Button
        {
            Text = "+ Add Entry",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        addButton.Pressed += () =>
        {
            table.Entries.Add(new SpawnEntry { Chance = table.Entries.Count == 0 ? 1f : 0f });
            NotifyChanged(table);
            RebuildRows(table);
        };

        _totalLabel = new Label
        {
            Text = $"Total: {total * 100f:0.##}%",
            HorizontalAlignment = HorizontalAlignment.Right,
            CustomMinimumSize = new Vector2(85, 0)
        };

        footer.AddChild(addButton);
        footer.AddChild(_totalLabel);
        _rows.AddChild(footer);

        _updating = false;
    }
    
    private void ApplyChance(int changedIndex, float desiredChance)
    {
        SpawnTable current = ReadTable();
        if (current == null || changedIndex < 0 || changedIndex >= current.Entries.Count)
            return;

        _updating = true;
        try
        {
            // Sum all OTHER locked entries so we never steal percentage from them
            float lockedSum = 0f;
            for (int i = 0; i < current.Entries.Count; i++)
            {
                if (i != changedIndex && _lockedIndices.Contains(i))
                    lockedSum += current.Entries[i]?.Chance ?? 0f;
            }

            float maxAllowed = Mathf.Max(0f, 1f - lockedSum);
            float clampedChance = RoundChance(Mathf.Clamp(desiredChance, 0f, maxAllowed));
            current.Entries[changedIndex].Chance = clampedChance;

            // Gather all OTHER unlocked entries to absorb the remaining percentage
            var unlockedOthers = new List<int>();
            float unlockedOthersSum = 0f;
            for (int i = 0; i < current.Entries.Count; i++)
            {
                if (i == changedIndex || _lockedIndices.Contains(i))
                    continue;

                unlockedOthers.Add(i);
                unlockedOthersSum += current.Entries[i]?.Chance ?? 0f;
            }

            float remaining = Mathf.Max(0f, 1f - lockedSum - clampedChance);

            if (unlockedOthers.Count > 0)
            {
                if (unlockedOthersSum > 0.0001f)
                {
                    foreach (int idx in unlockedOthers)
                    {
                        float ratio = (current.Entries[idx]?.Chance ?? 0f) / unlockedOthersSum;
                        current.Entries[idx].Chance = RoundChance(ratio * remaining);
                    }
                }
                else
                {
                    float equalShare = RoundChance(remaining / unlockedOthers.Count);
                    foreach (int idx in unlockedOthers)
                    {
                        current.Entries[idx].Chance = equalShare;
                    }
                }
            }

            SyncControls(current);
            NotifyChanged(current);
        }
        finally
        {
            _updating = false;
        }
    }

    private void RemoveEntryAt(int removeIndex)
    {
        SpawnTable current = ReadTable();
        if (current == null || removeIndex < 0 || removeIndex >= current.Entries.Count)
            return;

        float freedChance = current.Entries[removeIndex]?.Chance ?? 0f;
        current.Entries.RemoveAt(removeIndex);

        // Shift locked indices down to match the removed item
        var updatedLocks = new HashSet<int>();
        foreach (int idx in _lockedIndices)
        {
            if (idx < removeIndex)
                updatedLocks.Add(idx);
            else if (idx > removeIndex)
                updatedLocks.Add(idx - 1);
        }
        _lockedIndices.Clear();
        foreach (int idx in updatedLocks)
            _lockedIndices.Add(idx);

        // Redistribute freed chance across remaining unlocked entries
        if (freedChance > 0f && current.Entries.Count > 0)
        {
            var unlocked = new List<int>();
            float unlockedSum = 0f;
            for (int i = 0; i < current.Entries.Count; i++)
            {
                if (!_lockedIndices.Contains(i))
                {
                    unlocked.Add(i);
                    unlockedSum += current.Entries[i]?.Chance ?? 0f;
                }
            }

            if (unlocked.Count > 0)
            {
                if (unlockedSum > 0.0001f)
                {
                    foreach (int idx in unlocked)
                    {
                        float cur = current.Entries[idx]?.Chance ?? 0f;
                        current.Entries[idx].Chance = RoundChance(cur + freedChance * (cur / unlockedSum));
                    }
                }
                else
                {
                    float share = RoundChance(freedChance / unlocked.Count);
                    foreach (int idx in unlocked)
                        current.Entries[idx].Chance = share;
                }
            }
        }

        NotifyChanged(current);
        RebuildRows(current);
    }

    private void NotifyChanged(SpawnTable table)
    {
        table.EmitChanged();
        EmitChanged(GetEditedProperty(), table);
    }

    private static float RoundChance(float value)
    {
        return Mathf.Round(value * 10000f) / 10000f;
    }
}
#endif

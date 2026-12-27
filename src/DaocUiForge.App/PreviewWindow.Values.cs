using Avalonia.Controls;
using Avalonia.Threading;
using DaocUiForge.Core.Model;
using DaocUiForge.Core.Reference;
using DaocUiForge.Core.Render;
using static DaocUiForge.Core.Localization.Strings;

namespace DaocUiForge.App;

/// <summary>The values in the game view: moving by themselves, or set by hand.</summary>
public sealed partial class PreviewWindow
{
    /// <summary>Set by hand, here or in the editor. They win over the moving ones.</summary>
    private readonly TestValues _tests;

    private readonly Simulation _simulation = new(ReferenceData.Default);

    private readonly DispatcherTimer _playing = new() { Interval = TimeSpan.FromMilliseconds(250) };

    private readonly CheckBox _play = new()
    {
        Content = T("Play"), FontSize = 11.5, Focusable = false,
        [ToolTip.TipProperty] = T("Let health, power, buffs and clocks move as if someone were playing (P)"),
    };

    private TestValueDialog? _dialog;

    /// <summary>The adapters each window names.</summary>
    private readonly Dictionary<WindowDef, HashSet<string>> _adapters = new();

    private readonly CheckBox _fourth = new()
    {
        Content = T("4th quickbar"), FontSize = 11.5, Focusable = false,
        [ToolTip.TipProperty] = T("Show the fourth quickbar of Eden (4). The options window has the same switch."),
    };

    /// <summary>Show or hide a quickbar. The fourth is remembered for the next time.</summary>
    private void ToggleBar(string bar)
    {
        Toggle(Find(bar));
        if (bar == FourthBar) _settings.ShowFourthQuickbar = _stack.Contains(bar);
    }

    private const string FourthBar = "quickbar4";

    private void Play(bool on)
    {
        _play.IsChecked = on;
        _playing.IsEnabled = on;
    }

    private void Go()
    {
        var changed = _simulation.Step(_playing.Interval.TotalSeconds);
        if (changed.Count == 0) return;
        _ctx.Reference = _tests.Apply(_simulation.Apply());
        _stage.Update(changed);
    }

    private bool Shows(WindowDef def, IReadOnlySet<string> changed)
    {
        if (def.Id.Equals("chat", StringComparison.OrdinalIgnoreCase) && changed.Contains(Simulation.LogChanged)) return true;
        if (def == ClientBars.Effects) return changed.Contains(Simulation.EffectsChanged);
        if (!_adapters.TryGetValue(def, out var names))
            _adapters[def] = names = def.Node.Descendants()
                .Where(n => !n.HasElements && n.Name.LocalName.Contains("Adapter", StringComparison.OrdinalIgnoreCase))
                .Select(n => n.Value.Trim().ToLowerInvariant()).ToHashSet();
        return names.Overlaps(changed);
    }

    /// <summary>The values in a window of their own, at this adapter if there is one.</summary>
    private void EditValues(string? adapter = null)
    {
        if (_dialog is null)
        {
            _dialog = TestValueDialog.Open(this, ReferenceData.Default, _tests, () =>
            {
                _ctx.Reference = _tests.Apply(_simulation.Apply());
                Refill();
            });
            _dialog.Closed += (_, _) => { _dialog = null; _stage.Focus(); };
        }
        else _dialog.Activate();
        if (adapter is not null) _dialog.Pick(adapter);
    }
}

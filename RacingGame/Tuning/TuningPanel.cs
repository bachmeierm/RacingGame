using ImGuiNET;

namespace RacingGame.Tuning;

/// <summary>Shows a slider or a list for every value of a settings record and saves the result.</summary>
internal sealed class TuningPanel<T>
    where T : class
{
    private readonly string title;
    private readonly SettingsFile<T> file;
    private readonly Func<T, T> copy;
    private readonly Action<T> onChanged;
    private readonly Setting[] settings = Setting.GetAll(typeof(T));

    private T savedValues;
    private T values;
    private string errorMessage = "";

    /// <param name="title">The title of the tab.</param>
    /// <param name="file">Where the settings are stored.</param>
    /// <param name="values">The loaded settings.</param>
    /// <param name="copy">Creates a copy of the settings.</param>
    /// <param name="onChanged">Receives new settings whenever a value has changed.</param>
    public TuningPanel(string title, SettingsFile<T> file, T values, Func<T, T> copy, Action<T> onChanged)
    {
        this.title = title;
        this.file = file;
        this.values = values;
        this.copy = copy;
        this.onChanged = onChanged;
        savedValues = values;
    }

    public void Draw()
    {
        // The part after ### identifies the tab, so the marker for changes does not close it.
        var hasChanges = !values.Equals(savedValues);

        if (!ImGui.BeginTabItem($"{title}{(hasChanges ? " *" : "")}###{title}"))
        {
            return;
        }

        if (ImGui.Button("Save"))
        {
            TryAccessFile(Save);
        }

        ImGui.SameLine();

        if (ImGui.Button("Load saved values"))
        {
            TryAccessFile(Load);
        }

        if (errorMessage.Length > 0)
        {
            ImGui.TextWrapped(errorMessage);
        }

        ImGui.Separator();

        if (ImGui.BeginChild("Values"))
        {
            ImGui.PushItemWidth(ImGui.GetContentRegionAvail().X * 0.5f);

            foreach (var setting in settings)
            {
                if (setting.Choices.Length > 0)
                {
                    DrawChoices(setting);
                }
                else
                {
                    DrawSlider(setting);
                }
            }

            ImGui.PopItemWidth();
        }

        ImGui.EndChild();
        ImGui.EndTabItem();
    }

    /// <returns>Enough decimals to set every value precisely.</returns>
    private static string GetFormat(Setting setting)
    {
        var decimals = setting.Range.Maximum switch
        {
            <= 3f => 3,
            <= 20f => 2,
            <= 200f => 1,
            _ => 0
        };

        return $"%.{decimals}f {setting.Range.Unit}";
    }

    private void DrawSlider(Setting setting)
    {
        var value = setting.GetValue(values);
        var range = setting.Range;

        if (ImGui.SliderFloat(
                setting.Name,
                ref value,
                range.Minimum,
                range.Maximum,
                GetFormat(setting),
                ImGuiSliderFlags.AlwaysClamp))
        {
            Change(setting, value);
        }
    }

    private void DrawChoices(Setting setting)
    {
        var choice = (int)setting.GetValue(values);

        if (ImGui.Combo(setting.Name, ref choice, setting.Choices, setting.Choices.Length))
        {
            Change(setting, choice);
        }
    }

    private void Change(Setting setting, float value)
    {
        var changed = copy(values);
        setting.SetValue(changed, value);
        Apply(changed);
    }

    private void Save()
    {
        file.Save(values);
        savedValues = values;
    }

    private void Load()
    {
        savedValues = file.Load();
        Apply(savedValues);
    }

    private void Apply(T changed)
    {
        values = changed;
        onChanged(changed);
    }

    private void TryAccessFile(Action access)
    {
        try
        {
            access();
            errorMessage = "";
        }
        catch (Exception exception)
            when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            errorMessage = exception.Message;
        }
    }
}

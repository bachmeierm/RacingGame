using System.Reflection;
using RacingGame.Simulation;

namespace RacingGame.Tuning;

/// <summary>A number of a settings record. Uses reflection, so it is only for loading and debug windows.</summary>
internal sealed class Setting
{
    private readonly PropertyInfo property;

    private Setting(PropertyInfo property, ValueRangeAttribute range)
    {
        this.property = property;
        Range = range;
    }

    public string Name => property.Name;

    public ValueRangeAttribute Range { get; }

    /// <returns>All settings of a type in the order of their declaration.</returns>
    public static Setting[] GetAll(Type settingsType) =>
    [
        .. settingsType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite)
            .Select(property => new Setting(
                property,
                property.GetCustomAttribute<ValueRangeAttribute>() ??
                throw new InvalidOperationException($"{settingsType.Name}.{property.Name} has no value range.")))
    ];

    public float GetValue(object settings) => (float)property.GetValue(settings)!;

    /// <summary>Changes the settings object itself. Only valid for a copy that nobody else uses yet.</summary>
    public void SetValue(object settings, float value) => property.SetValue(settings, value);
}

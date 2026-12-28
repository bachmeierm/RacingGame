using System.Globalization;
using System.Reflection;
using RacingGame.Simulation;

namespace RacingGame.Tuning;

/// <summary>
/// A number or a choice of a settings record. Uses reflection, so it is only for loading and debug windows.
/// </summary>
internal sealed class Setting
{
    private readonly PropertyInfo property;

    private Setting(PropertyInfo property, ValueRangeAttribute range)
    {
        this.property = property;
        Range = range;
        Choices = property.PropertyType.IsEnum ? Enum.GetNames(property.PropertyType) : [];
    }

    public string Name => property.Name;

    /// <summary>The names of the values from 0 on, or nothing if the setting is a number.</summary>
    public string[] Choices { get; }

    public ValueRangeAttribute Range { get; }

    /// <returns>All settings of a type in the order of their declaration.</returns>
    public static Setting[] GetAll(Type settingsType) =>
    [
        .. settingsType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.CanWrite)
            .Select(property => new Setting(property, GetRange(property)))
    ];

    public float GetValue(object settings) =>
        Convert.ToSingle(property.GetValue(settings), CultureInfo.InvariantCulture);

    /// <summary>Changes the settings object itself. Only valid for a copy that nobody else uses yet.</summary>
    public void SetValue(object settings, float value)
    {
        property.SetValue(
            settings, Choices.Length > 0 ? Enum.ToObject(property.PropertyType, (int)value) : value);
    }

    private static ValueRangeAttribute GetRange(PropertyInfo property)
    {
        if (property.PropertyType.IsEnum)
        {
            return new ValueRangeAttribute(0f, Enum.GetNames(property.PropertyType).Length - 1);
        }

        return property.GetCustomAttribute<ValueRangeAttribute>() ??
               throw new InvalidOperationException(
                   $"{property.DeclaringType!.Name}.{property.Name} has no value range.");
    }
}

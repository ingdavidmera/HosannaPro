using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using Presentador.Persistence;

namespace Presentador;

internal sealed class SqliteSettingsProvider : SettingsProvider
{
    private readonly IUserSettingsStore _store;

    public SqliteSettingsProvider(IUserSettingsStore store)
    {
        _store = store;
        Initialize(nameof(SqliteSettingsProvider), new NameValueCollection());
    }

    public override string ApplicationName { get; set; } = "Presentador";

    public override SettingsPropertyValueCollection GetPropertyValues(SettingsContext context, SettingsPropertyCollection properties)
    {
        var stored = _store.ReadAll();
        var result = new SettingsPropertyValueCollection();
        foreach (SettingsProperty property in properties)
        {
            var value = new SettingsPropertyValue(property);
            if (stored.TryGetValue(property.Name, out var serialized))
                value.SerializedValue = serialized;

            value.IsDirty = false;
            result.Add(value);
        }

        return result;
    }

    public override void SetPropertyValues(SettingsContext context, SettingsPropertyValueCollection values)
    {
        var changes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (SettingsPropertyValue value in values)
        {
            if (!value.IsDirty || value.Property.Attributes[typeof(UserScopedSettingAttribute)] == null)
                continue;

            changes.Add(value.Name, value.SerializedValue switch
            {
                null => null,
                string text => text,
                _ => throw new ConfigurationErrorsException($"El ajuste «{value.Name}» no usa serialización de texto.")
            });
        }

        _store.Write(changes);
        foreach (SettingsPropertyValue value in values)
        {
            if (changes.ContainsKey(value.Name))
                value.IsDirty = false;
        }
    }
}

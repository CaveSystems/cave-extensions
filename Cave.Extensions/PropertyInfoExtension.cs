using System;
using System.Reflection;

namespace Cave;

/// <summary>Provides extensions to the <see cref="PropertyInfo"/> class.</summary>
public static class PropertyInfoExtension
{
    #region Internal Methods

    /// <summary>
    /// Finds the matching property declared on a base type of the specified property.
    /// </summary>
    /// <remarks>Searches the inheritance chain using instance, public, and non-public members declared on
    /// each base type.</remarks>
    /// <param name="property">Property to match by name, property type, and indexer parameter types.</param>
    /// <returns>The first matching base property; otherwise, <see langword="null"/>.</returns>
    public static PropertyInfo? FindBaseProperty(this PropertyInfo property)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var parameters = property.GetIndexParameters();
        var types = new Type[parameters.Length];
        for (var i = 0; i < types.Length; i++)
        {
            types[i] = parameters[i].ParameterType;
        }
        for (var baseType = property.DeclaringType?.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            var result = baseType.GetProperty(property.Name, flags, null, property.PropertyType, types, null);
            if (result is not null)
            {
                return result;
            }
        }
        return null;
    }

    #endregion Internal Methods

    #region Public Methods

    /// <summary>Finds the getter of the specified property.</summary>
    /// <remarks>Follows the base type chain and includes non-public getters.</remarks>
    /// <param name="property">Property to check.</param>
    /// <returns>Returns the most derived getter or null if none exists.</returns>
    public static MethodInfo? FindGetter(this PropertyInfo property)
    {
        for (var current = property; current is not null; current = FindBaseProperty(current))
        {
            var getter = current.GetGetMethod(true);
            if (getter is not null)
            {
                return getter;
            }
        }
        return null;
    }

    /// <summary>Finds the setter of the specified property.</summary>
    /// <remarks>Follows the base type chain and includes non-public and init-only setters.</remarks>
    /// <param name="property">Property to check.</param>
    /// <returns>Returns the most derived setter or null if none exists.</returns>
    public static MethodInfo? FindSetter(this PropertyInfo property)
    {
        for (var current = property; current is not null; current = FindBaseProperty(current))
        {
            var setter = current.GetSetMethod(true);
            if (setter is not null)
            {
                return setter;
            }
        }
        return null;
    }

    /// <summary>Checks whether the setter of the specified property is declared as init-only.</summary>
    /// <remarks>Follows overrides and base declarations, including non-public setters.</remarks>
    /// <param name="property">Property to check.</param>
    /// <returns>Returns true if the setter is declared with init or false otherwise.</returns>
    public static bool IsExternalInit(this PropertyInfo property)
    {
        var setter = property.FindSetter();
        if (setter is null)
        {
            return false;
        }
        if (setter.IsExternalInit())
        {
            return true;
        }
        var baseDefinition = setter.GetBaseDefinition();
        return !ReferenceEquals(baseDefinition, setter) && baseDefinition.IsExternalInit();
    }

    /// <summary>Checks whether the specified property is an index property or not.</summary>
    /// <param name="property">Property to check.</param>
    /// <returns>Returns true if the specified property is an index property or false otherwise.</returns>
    public static bool IsIndexProperty(this PropertyInfo property) => property is not null && (property.GetIndexParameters().Length > 0);

    #endregion Public Methods
}

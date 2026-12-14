using System.Reflection;

namespace Cave;

/// <summary>Provides extensions to the <see cref="FieldInfo"/> class.</summary>
public static class FieldInfoExtension
{
    #region Public Methods

    /// <summary>Checks whether the specified field is declared with the readonly modifier.</summary>
    /// <remarks>Includes static readonly fields and fields of readonly structs. Constants are not treated as readonly.</remarks>
    /// <param name="field">Field to check.</param>
    /// <returns>Returns true if the field is declared readonly or false otherwise.</returns>
    public static bool IsReadonly(this FieldInfo field) => field is not null && field.IsInitOnly && !field.IsLiteral;

    #endregion Public Methods
}

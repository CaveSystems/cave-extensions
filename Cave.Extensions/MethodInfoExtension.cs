using System.Reflection;

namespace Cave;

/// <summary>
/// Provides extension methods for <see cref="MethodInfo"/> to inspect metadata for init-only members.
/// </summary>
/// <remarks>Detects <c>System.Runtime.CompilerServices.IsExternalInit</c> by checking required custom modifiers
/// on the return parameter.</remarks>
public static class MethodInfoExtension
{
    const string IsExternalInitName = "System.Runtime.CompilerServices.IsExternalInit";

    /// <summary>
    /// Determines whether the method's return parameter includes the required init-only custom modifier.
    /// </summary>
    /// <remarks>Returns <see langword="false"/> when <paramref name="method"/> is <see langword="null"/> or
    /// when no matching required custom modifier is found.</remarks>
    /// <param name="method">Method metadata to inspect.</param>
    /// <returns><see langword="true"/> if the return parameter has a required custom modifier with full name
    /// <c>System.Runtime.CompilerServices.IsExternalInit</c>; otherwise, <see langword="false"/>.</returns>
    public static bool IsExternalInit(this MethodInfo method)
    {
        var parameter = method?.ReturnParameter;
        if (parameter is null)
        {
            return false;
        }
        foreach (var modifier in parameter.GetRequiredCustomModifiers())
        {
            if (modifier.FullName == IsExternalInitName)
            {
                return true;
            }
        }
        return false;
    }
}

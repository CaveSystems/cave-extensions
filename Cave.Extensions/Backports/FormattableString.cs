#if NET20 || NET35 || NET40 || NET45

#pragma warning disable SA1600 // No comments for backports
#pragma warning disable CS1591 // No comments for backports
#pragma warning disable IDE0130 // Namespace does not match folder structure

using System.Globalization;

namespace System;

public abstract class FormattableString : IFormattable
{
    public static string Invariant(FormattableString formattable)
    {
        if (formattable == null)
        {
            throw new ArgumentNullException(nameof(formattable));
        }

        return formattable.ToString(CultureInfo.InvariantCulture);
    }

    public abstract string Format { get; }

    public abstract int ArgumentCount { get; }

    string IFormattable.ToString(string ignored, IFormatProvider formatProvider) => ToString(formatProvider);

    public abstract object[] GetArguments();

    public abstract object GetArgument(int index);

    public abstract string ToString(IFormatProvider formatProvider);

    public override string ToString() => ToString(CultureInfo.CurrentCulture);
}

#endif

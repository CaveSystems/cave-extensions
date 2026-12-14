#if NET20 || NET35 || NET40 || NET45 || NET46 || NET462 || NET47 || NET48 || NETSTANDARD

#pragma warning disable SA1600 // No comments for backports
#pragma warning disable CS1591 // No comments for backports
#pragma warning disable IDE0130 // Namespace does not match folder structure

namespace System.Runtime.CompilerServices;

public static class RuntimeHelpers
{
    #region Static

    public static T[] GetSubArray<T>(T[] array, Range range)
    {
        //end is exclusive, start inclusive
        var start = range.Start.GetOffset(array.Length);
        var end = range.End.GetOffset(array.Length);
        var count = end - start;
        var result = new T[count];
        Array.Copy(array, start, result, 0, count);
        return result;
    }

    #endregion Static
}

#endif

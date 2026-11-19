using System;
using System.Diagnostics;
using System.Text;
using Cave;
using NUnit.Framework;

namespace Test;

[TestFixture]
public class TestHashCode
{
    static void Check(IChecksum<uint> checksum, byte[] data, uint value)
    {
        checksum.Reset();
        checksum.Update(data);
        Assert.AreEqual(value, checksum.Value);
    }

    const int hashCount = 1234567890;

#if NET5_0_OR_GREATER || NETSTANDARD2_0_OR_GREATER
    [Test]
    public void RpmHashCodeFramework()
    {
        HashCode hash = new();
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < hashCount; i++)
        {
            hash.Add(i);
        }
        watch.Stop();
        Console.WriteLine($"HashCode: {hashCount} checksums: {hashCount * 1000.0 / watch.ElapsedMilliseconds:N3} /s");
    }
#endif

    [Test]
    public void RpmXxHash32()
    {
        XxHash32 hash = new();
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < hashCount; i++)
        {
            hash.Feed(i);
        }
        watch.Stop();
        Console.WriteLine($"XxHash32: {hashCount} checksums: {(hashCount * 1000.0) / watch.ElapsedMilliseconds:N3} /s");
    }

    [Test]
    public void RpmFastCrc32()
    {
        var crc = new FastCrc32();
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < hashCount; i++)
        {
            crc.Feed(i);
        }
        watch.Stop();
        Console.WriteLine($"FastCrc32: {hashCount} checksums: {(hashCount * 1000.0) / watch.ElapsedMilliseconds:N3} /s");
    }
}

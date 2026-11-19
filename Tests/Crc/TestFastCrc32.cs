using System.Text;
using Cave;
using NUnit.Framework;

namespace Test.Crc;

/// <summary>Tests for the <see cref="FastCrc32"/> struct.</summary>
[TestFixture]
public class TestFastCrc32
{
    static void Check(byte[] data, uint value)
    {
        var crc = new FastCrc32();
        crc.Update(data);
        Assert.AreEqual(value, crc.Value);
    }

    [Test]
    public void FastCrc32MatchesBzip2()
    {
        //check table against CRC32.BZIP2 table
        CollectionAssert.AreEqual(CRC32.BZIP2.Table, FastCrc32.Table);
        //check crc test values (same as CRC32.BZIP2)
        Check(Encoding.ASCII.GetBytes("123456789"), 0xfc891918);
        Check(Encoding.ASCII.GetBytes("Check123!"), 0x292C603E);
    }

    [Test]
    public void FastCrc32Reset()
    {
        var crc = new FastCrc32();
        crc.Update(Encoding.ASCII.GetBytes("garbage"));
        crc.Reset();
        crc.Update(Encoding.ASCII.GetBytes("123456789"));
        Assert.AreEqual(0xfc891918, crc.Value);
    }

    [Test]
    public void FastCrc32UpdateVariants()
    {
        var data = Encoding.ASCII.GetBytes("123456789");

        //byte wise update
        var crc1 = new FastCrc32();
        foreach (var b in data)
        {
            crc1.Update(b);
        }
        Assert.AreEqual(0xfc891918, crc1.Value);

        //update with offset and count
        var crc2 = new FastCrc32();
        var padded = Encoding.ASCII.GetBytes("xx123456789yy");
        crc2.Update(padded, 2, 9);
        Assert.AreEqual(0xfc891918, crc2.Value);

        //feed
        var crc3 = new FastCrc32();
        crc3.Feed(data);
        Assert.AreEqual(0xfc891918, crc3.Value);

        //split updates give same result as single update
        var crc4 = new FastCrc32();
        crc4.Update(data, 0, 5);
        crc4.Update(data, 5, 4);
        Assert.AreEqual(0xfc891918, crc4.Value);
    }

    [Test]
    public void FastCrc32CompareWithCrc32Bzip2()
    {
        var random = new System.Random(0x1234);
        var data = new byte[1024];
        random.NextBytes(data);

        var reference = CRC32.BZIP2;
        reference.Reset();
        reference.Update(data);

        var fast = new FastCrc32();
        fast.Update(data);

        Assert.AreEqual(reference.Value, fast.Value);
        Assert.AreEqual((int)~0xffffffff, new FastCrc32().ToHashCode() ^ (int)new FastCrc32().Value ^ new FastCrc32().ToHashCode());
    }

    [Test]
    public void FastCrc32HashCode()
    {
        var crc = new FastCrc32();
        crc.Update(Encoding.ASCII.GetBytes("123456789"));
        Assert.AreEqual((int)crc.Value, crc.ToHashCode());
        Assert.AreEqual(crc.ToHashCode(), crc.GetHashCode());
    }

    [Test]
    public void FastCrc32FeedIntMatchesByteWise()
    {
        var value = unchecked((int)0xA1B2C3D4);

        var crc1 = new FastCrc32();
        crc1.Feed(value);

        var crc2 = new FastCrc32();
        crc2.Update(value & 0xFF);
        crc2.Update((value >> 8) & 0xFF);
        crc2.Update((value >> 16) & 0xFF);
        crc2.Update((value >> 24) & 0xFF);

        Assert.AreEqual(crc2.Value, crc1.Value);
    }

    [Test]
    public void FastCrc32BlockBoundaries()
    {
        var random = new System.Random(0x4711);
        foreach (var length in new[] { 0, 1, 7, 8, 9, 15, 16, 17, 31, 64, 1023 })
        {
            var data = new byte[length];
            random.NextBytes(data);

            var reference = CRC32.BZIP2;
            reference.Reset();
            reference.Update(data);

            var fast = new FastCrc32();
            fast.Update(data);

            Assert.AreEqual(reference.Value, fast.Value, $"Mismatch at length {length}!");
        }
    }
}

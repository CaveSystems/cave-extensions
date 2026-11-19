using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Cave;

/// <summary>Provides a fast managed implementation of the Cyclic Redundancy Checksum with 32 bits without reflection.</summary>
[SuppressMessage("Usage", "CA2231", Justification = "Not equatable")]
public struct FastCrc32 : IHashingFunction, IChecksum<uint>
{
    #region Private Fields

    static readonly uint[][] slicingTable = BuildSlicingTable();

    static uint[][] BuildSlicingTable()
    {
        var tables = new uint[8][];
        tables[0] = CRC32.BZIP2.Table;
        for (var t = 1; t < 8; t++)
        {
            tables[t] = new uint[256];
            for (var i = 0; i < 256; i++)
            {
                var c = tables[t - 1][i];
                tables[t][i] = (c << 8) ^ tables[0][c >> 24];
            }
        }
        return tables;
    }

    uint currentCRC = Initializer;

    #endregion Private Fields

    #region Public Fields

    /// <summary>The initializer value.</summary>
    public const uint Initializer = 0xffffffff;

    /// <summary>
    /// Provides the default polynomial (*the* standard CRC-32 polynomial, first popularized by Ethernet)
    /// x^32+x^26+x^23+x^22+x^16+x^12+x^11+x^10+x^8+x^7+x^5+x^4+x^2+x^1+x^0 (little endian value).
    /// </summary>
    public const uint Polynomial = 0x04c11db7;

    #endregion Public Fields

    #region Public Constructors

    /// <summary>Initializes a new instance of the <see cref="FastCrc32"/> struct.</summary>
    /// <remarks>This produces a checksum equivalent to <see cref="CRC32.BZIP2"/>.</remarks>
    public FastCrc32() { }

    #endregion Public Constructors

    #region Public Properties

    /// <summary>Gets the lookup table.</summary>
    public static uint[] Table => (uint[])CRC32.BZIP2.Table.Clone();

    /// <summary>Gets the name of the hash.</summary>
    public string Name => "CRC-32/BZIP2";

    /// <inheritdoc/>
    public uint Value
    {
        [MethodImpl((MethodImplOptions)0x0100)]
        get => ~currentCRC;
    }

    #endregion Public Properties

    #region Public Methods

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public void Feed(byte[] data) => HashCore(data, 0, data.Length);

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public unsafe void Feed(byte* data, int length)
    {
        var t0 = slicingTable[0];
        var t1 = slicingTable[1];
        var t2 = slicingTable[2];
        var t3 = slicingTable[3];
        var t4 = slicingTable[4];
        var t5 = slicingTable[5];
        var t6 = slicingTable[6];
        var t7 = slicingTable[7];

        var c = currentCRC;
        var end = data + length;

        while (data + 8 <= end)
        {
            c =
                t7[((c >> 24) ^ data[0]) & 0xFF] ^
                t6[((c >> 16) ^ data[1]) & 0xFF] ^
                t5[((c >> 8) ^ data[2]) & 0xFF] ^
                t4[(c ^ data[3]) & 0xFF] ^
                t3[data[4]] ^
                t2[data[5]] ^
                t1[data[6]] ^
                t0[data[7]];
            data += 8;
        }

        while (data < end)
        {
            c = (c << 8) ^ t0[((c >> 24) ^ *data) & 0xFF];
            data++;
        }

        currentCRC = c;
    }

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public void Feed(int value)
    {
        var c = currentCRC;
        currentCRC =
            slicingTable[3][((c >> 24) ^ value) & 0xFF] ^
            slicingTable[2][((c >> 16) ^ (value >> 8)) & 0xFF] ^
            slicingTable[1][((c >> 8) ^ (value >> 16)) & 0xFF] ^
            slicingTable[0][(c ^ (value >> 24)) & 0xFF];
    }

    /// <summary>Returns the same value <see cref="ToHashCode"/> returns.</summary>
    /// <returns>The computed hash code.</returns>
    public override int GetHashCode() => ToHashCode();

    /// <summary>
    /// Processes a specified region of the input byte array and updates the hash state with the provided data segment.
    /// </summary>
    /// <param name="data">The input byte array containing the data to be hashed.</param>
    /// <param name="offset">The zero-based index in the array at which to begin reading data.</param>
    /// <param name="length">The number of bytes to process from the input array, starting at the specified offset.</param>
    [MethodImpl((MethodImplOptions)0x0100)]
    public void HashCore(byte[] data, int offset, int length)
    {
        var t0 = slicingTable[0];
        var t1 = slicingTable[1];
        var t2 = slicingTable[2];
        var t3 = slicingTable[3];
        var t4 = slicingTable[4];
        var t5 = slicingTable[5];
        var t6 = slicingTable[6];
        var t7 = slicingTable[7];

        var c = currentCRC;
        var end = offset + length;

        while (offset + 8 <= end)
        {
            c =
                t7[((c >> 24) ^ data[offset]) & 0xFF] ^
                t6[((c >> 16) ^ data[offset + 1]) & 0xFF] ^
                t5[((c >> 8) ^ data[offset + 2]) & 0xFF] ^
                t4[(c ^ data[offset + 3]) & 0xFF] ^
                t3[data[offset + 4]] ^
                t2[data[offset + 5]] ^
                t1[data[offset + 6]] ^
                t0[data[offset + 7]];
            offset += 8;
        }

        while (offset < end)
        {
            c = (c << 8) ^ t0[((c >> 24) ^ data[offset]) & 0xFF];
            offset++;
        }

        currentCRC = c;
    }

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public void Reset() => currentCRC = Initializer;

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public int ToHashCode() => (int)~currentCRC;

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public void Update(int value)
    {
        var i = ((currentCRC >> 24) ^ value) & 0xFF;
        currentCRC = (currentCRC << 8) ^ CRC32.BZIP2.Table[i];
    }

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public void Update(byte[] buffer) => HashCore(buffer, 0, buffer.Length);

    /// <inheritdoc/>
    [MethodImpl((MethodImplOptions)0x0100)]
    public void Update(byte[] buffer, int offset, int count) => HashCore(buffer, offset, count);

    #endregion Public Methods
}

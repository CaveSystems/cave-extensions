using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Cave;
using NUnit.Framework;

namespace Test;

/// <summary>Tests for the <see cref="StringExtensions"/> class.</summary>
[TestFixture]
public class StringExtensionsTests
{
    #region Public Methods

    /// <summary>Tests AfterFirst with char, char array and string patterns.</summary>
    [Test]
    public void AfterFirstTest()
    {
        Assert.That("a.b.c".AfterFirst('.'), Is.EqualTo("b.c"));
        Assert.That("abc".AfterFirst('.'), Is.EqualTo(string.Empty));
        Assert.That(((string?)null).AfterFirst('.'), Is.EqualTo(string.Empty));
        Assert.That("a.b,c".AfterFirst(new[] { ',', '.' }), Is.EqualTo("b,c"));
        Assert.That("a--b--c".AfterFirst("--"), Is.EqualTo("b--c"));
        Assert.Throws<ArgumentNullException>(() => "abc".AfterFirst((string)null!));
    }

    /// <summary>Tests AfterLast with char, char array and string patterns.</summary>
    [Test]
    public void AfterLastTest()
    {
        Assert.That("a.b.c".AfterLast('.'), Is.EqualTo("c"));
        Assert.That("abc".AfterLast('.'), Is.EqualTo(string.Empty));
        Assert.That("a.b,c".AfterLast(new[] { ',', '.' }), Is.EqualTo("c"));
        Assert.That("a--b--c".AfterLast("--"), Is.EqualTo("c"));
        Assert.Throws<ArgumentNullException>(() => "abc".AfterLast((string)null!));
    }

    /// <summary>Tests BeforeFirst with char, char array and string patterns.</summary>
    [Test]
    public void BeforeFirstTest()
    {
        Assert.That("a.b.c".BeforeFirst('.'), Is.EqualTo("a"));
        Assert.That("abc".BeforeFirst('.'), Is.EqualTo("abc"));
        Assert.That(((string?)null).BeforeFirst('.'), Is.EqualTo(string.Empty));
        Assert.That("a.b,c".BeforeFirst(new[] { ',', '.' }), Is.EqualTo("a"));
        Assert.That("a--b--c".BeforeFirst("--"), Is.EqualTo("a"));
    }

    /// <summary>Tests BeforeLast with char, char array and string patterns.</summary>
    [Test]
    public void BeforeLastTest()
    {
        Assert.That("a.b.c".BeforeLast('.'), Is.EqualTo("a.b"));
        Assert.That("abc".BeforeLast('.'), Is.EqualTo("abc"));
        Assert.That("a.b,c".BeforeLast(new[] { ',', '.' }), Is.EqualTo("a.b"));
        Assert.That("a--b--c".BeforeLast("--"), Is.EqualTo("a--b"));
    }

    /// <summary>Tests codepoint counting including surrogate pairs.</summary>
    [Test]
    public void CountCodepointsTest()
    {
        Assert.That("abc".CountCodepoints(), Is.EqualTo(3));
        Assert.That(string.Empty.CountCodepoints(), Is.EqualTo(0));
        var emoji = char.ConvertFromUtf32(0x1F600);
        Assert.That(emoji.CountCodepoints(), Is.EqualTo(1));
        Assert.That(("a" + emoji + "b").CountCodepoints(), Is.EqualTo(3));
        Assert.That("abc".ToCharArray().CountCodepoints(), Is.EqualTo(3));
        Assert.That("abc".ToCharArray().CountCodepoints(2), Is.EqualTo(2));
    }

    /// <summary>Tests newline detection for CRLF, LF, CR and none.</summary>
    [Test]
    public void DetectNewLineTest()
    {
        Assert.That("a\r\nb".DetectNewLine(), Is.EqualTo("\r\n"));
        Assert.That("a\nb".DetectNewLine(), Is.EqualTo("\n"));
        Assert.That("a\rb".DetectNewLine(), Is.EqualTo("\r"));
        Assert.That("ab".DetectNewLine(), Is.Null);
        Assert.Throws<ArgumentNullException>(() => ((string)null!).DetectNewLine());
    }

    /// <summary>Tests escaping and unescaping roundtrip.</summary>
    [Test]
    public void EscapeUnescapeTest()
    {
        Assert.That("abc".Escape(), Is.EqualTo("abc"));
        Assert.That("a\tb\nc".Escape(), Is.EqualTo("a\\tb\\nc"));
        Assert.That("a\"b\\c".Escape(), Is.EqualTo("a\\\"b\\\\c"));
        Assert.That("ä".Escape(), Is.EqualTo("\\u00e4"));
        Assert.That(((string)null!).Escape(), Is.EqualTo(string.Empty));

        var original = "a\tb\n\"c\\d\rä\u0001";
        Assert.That(original.Escape().Unescape(), Is.EqualTo(original));
        Assert.Throws<InvalidDataException>(() => "\\x".Unescape());
        Assert.That("\\x".Unescape(false), Is.EqualTo("\\x"));
        Assert.That(((string)null!).Unescape(), Is.EqualTo(string.Empty));
    }

    /// <summary>Tests utf8 escaping keeping non ascii characters.</summary>
    [Test]
    public void EscapeUtf8Test()
    {
        Assert.That("ä".EscapeUtf8(), Is.EqualTo("ä"));
        Assert.That("a\tb".EscapeUtf8(), Is.EqualTo("a\\tb"));
        Assert.That("\u0001".EscapeUtf8(), Is.EqualTo("\\u0001"));
        Assert.That(string.Empty.EscapeUtf8(), Is.EqualTo(string.Empty));
    }

    /// <summary>Tests length enforcement by padding and cutting.</summary>
    [Test]
    public void ForceLengthTest()
    {
        Assert.That("abc".ForceLength(5), Is.EqualTo("abc  "));
        Assert.That("abcdef".ForceLength(3), Is.EqualTo("abc"));
        Assert.That("abc".ForceLength(3), Is.EqualTo("abc"));
    }

    /// <summary>Tests maximum length enforcement.</summary>
    [Test]
    public void ForceMaxLengthTest()
    {
        Assert.That("abcdef".ForceMaxLength(3), Is.EqualTo("abc"));
        Assert.That("ab".ForceMaxLength(3), Is.EqualTo("ab"));
        Assert.Throws<ArgumentNullException>(() => "abc".ForceMaxLength(2, null!));
    }

    /// <summary>Tests fail safe format replacing indexed arguments.</summary>
    [Test]
    public void FormatTest()
    {
        Assert.That("Hello {0}!".Format("World"), Is.EqualTo("Hello World!"));
        Assert.That("{0} {1}".Format("a", null!), Is.EqualTo("a <null>"));
        Assert.That("no args".Format(), Is.EqualTo("no args"));
        Assert.That(((string)null!).Format("x"), Is.EqualTo(string.Empty));
    }

    /// <summary>Tests binary size formatting with IEC units.</summary>
    [Test]
    public void FormatBinarySizeTest()
    {
        Assert.That(0L.FormatBinarySize(CultureInfo.InvariantCulture).StartsWith("0.000"), Is.True);
        Assert.That(1024L.FormatBinarySize(CultureInfo.InvariantCulture).Contains("1.000"), Is.True);
        Assert.That((1024L * 1024).FormatBinarySize(CultureInfo.InvariantCulture).Contains("MiB"), Is.True);
    }

    /// <summary>Tests SI size formatting.</summary>
    [Test]
    public void FormatSizeTest()
    {
        Assert.That(999f.FormatSize(CultureInfo.InvariantCulture), Is.EqualTo("999"));
        Assert.That(1000f.FormatSize(CultureInfo.InvariantCulture).Contains("k"), Is.True);
        Assert.That((-1000f).FormatSize(CultureInfo.InvariantCulture).StartsWith("-"), Is.True);
    }

    /// <summary>Tests seconds formatting with SI fractions.</summary>
    [Test]
    public void FormatSecondsTest()
    {
        Assert.That(0d.FormatSeconds(), Is.EqualTo("0.00s"));
        Assert.That(1d.FormatSeconds().EndsWith("s"), Is.True);
        Assert.That(0.001.FormatSeconds().Contains("ms"), Is.True);
        Assert.That((-1d).FormatSeconds().StartsWith("-"), Is.True);
    }

    /// <summary>Tests time span formatting with unit selection.</summary>
    [Test]
    public void FormatTimeTest()
    {
        Assert.That(TimeSpan.Zero.FormatTime(), Is.EqualTo("0s"));
        Assert.That(TimeSpan.FromSeconds(10).FormatTime().EndsWith("s"), Is.True);
        Assert.That(TimeSpan.FromMinutes(5).FormatTime().EndsWith("min"), Is.True);
        Assert.That(TimeSpan.FromHours(3).FormatTime().EndsWith("h"), Is.True);
        Assert.That(TimeSpan.FromDays(2).FormatTime().EndsWith("d"), Is.True);
        Assert.That(TimeSpan.FromMilliseconds(5).FormatTime().EndsWith("ms"), Is.True);
        Assert.That((-TimeSpan.FromSeconds(1)).FormatTime().StartsWith("-"), Is.True);
    }

    /// <summary>Tests time span formatting with millisecond digits.</summary>
    [Test]
    public void FormatTimeSpanTest()
    {
        Assert.That(new TimeSpan(0, 1, 2).FormatTimeSpan(0), Is.EqualTo("01:02"));
        Assert.That(new TimeSpan(0, 0, 1, 2, 500).FormatTimeSpan(1), Is.EqualTo("01:02.5"));
        Assert.Throws<NotSupportedException>(() => TimeSpan.Zero.FormatTimeSpan(4));
    }

    /// <summary>Tests retrieval of invalid and valid chars.</summary>
    [Test]
    public void GetValidInvalidCharsTest()
    {
        Assert.That("a1b2".GetValidChars("ab"), Is.EqualTo("ab"));
        Assert.That("a1b2".GetInvalidChars("ab"), Is.EqualTo("12"));
        Assert.That(((string)null!).GetValidChars("ab"), Is.EqualTo(string.Empty));
        Assert.That("abc".GetValidChars(string.Empty), Is.EqualTo(string.Empty));
    }

    /// <summary>Tests sql like pattern matching.</summary>
    [Test]
    public void LikeAndGetLikeExpressionTest()
    {
        Assert.That("Hello World".Like("Hello%"), Is.True);
        Assert.That("Hello World".Like("%world"), Is.True);
        Assert.That("Hello".Like("H_llo"), Is.True);
        Assert.That("Hello".Like("X%"), Is.False);
        Assert.That(((string?)null).Like(null), Is.True);
        Assert.That(((string?)null).Like("x"), Is.False);
        var regex = "a%b".GetLikeExpression();
        Assert.That(regex.IsMatch("axxxb"), Is.True);
        Assert.That(regex.IsMatch("b"), Is.False);
        Assert.Throws<ArgumentNullException>(() => ((string)null!).GetLikeExpression());
    }

    /// <summary>Tests substring extraction between marks.</summary>
    [Test]
    public void GetStringTest()
    {
        Assert.That("x(abc)y".GetString(-1, '(', ')'), Is.EqualTo("abc"));
        Assert.That("x[abc]y".GetString(-1, "[", "]"), Is.EqualTo("abc"));
        Assert.That("xy".GetString(-1, '(', ')', false), Is.EqualTo(string.Empty));
        Assert.Throws<ArgumentException>(() => "xy".GetString(-1, '(', ')'));
    }

    /// <summary>Tests checks for valid and invalid chars.</summary>
    [Test]
    public void HasValidInvalidCharsTest()
    {
        Assert.That("abc".HasInvalidChars("ab"), Is.True);
        Assert.That("ab".HasInvalidChars("ab"), Is.False);
        Assert.That("abc".HasValidChars("xa"), Is.True);
        Assert.That("abc".HasValidChars("xyz"), Is.False);
        Assert.That(((string)null!).HasInvalidChars("ab"), Is.False);
    }

    /// <summary>Tests index retrieval of the first invalid char.</summary>
    [Test]
    public void IndexOfInvalidCharTest()
    {
        Assert.That("ab1".IndexOfInvalidChar("ab"), Is.EqualTo(2));
        Assert.That("ab".IndexOfInvalidChar("ab"), Is.EqualTo(-1));
        Assert.That("ab".IndexOfInvalidChar(string.Empty), Is.EqualTo(0));
        Assert.That("1ab1".IndexOfInvalidChar("ab", 1), Is.EqualTo(3));
    }

    /// <summary>Tests boxing checks with char and string markers.</summary>
    [Test]
    public void IsBoxedTest()
    {
        Assert.That("'abc'".IsBoxed('\''), Is.True);
        Assert.That("(abc)".IsBoxed('(', ')'), Is.True);
        Assert.That("--abc--".IsBoxed("--"), Is.True);
        Assert.That("<abc>".IsBoxed("<", ">"), Is.True);
        Assert.That("abc".IsBoxed('\''), Is.False);
        Assert.That(string.Empty.IsBoxed('\''), Is.False);
    }

    /// <summary>Tests joining of collections.</summary>
    [Test]
    public void JoinTest()
    {
        Assert.That(new[] { "a", "b", "c" }.Join(","), Is.EqualTo("a,b,c"));
        Assert.That(new[] { "a", "b" }.Join('-'), Is.EqualTo("a-b"));
        Assert.That(new[] { 1, 2 }.Join(",", CultureInfo.InvariantCulture), Is.EqualTo("1,2"));
        Assert.That(new[] { "a", "b" }.JoinNewLine(), Is.EqualTo("a\r\nb"));
        Assert.That(((string[])null!).Join(","), Is.EqualTo(string.Empty));
    }

    /// <summary>Tests binary size parsing roundtrip.</summary>
    [Test]
    public void ParseBinarySizeTest()
    {
        Assert.That("15 B".ParseBinarySize(), Is.EqualTo(15d));
        Assert.That("1 kB".ParseBinarySize(), Is.EqualTo(1000d));
        Assert.That("1 kiB".ParseBinarySize(), Is.EqualTo(1024d));
        Assert.That("1 MiB".ParseBinarySize(), Is.EqualTo(1024d * 1024d));
        Assert.Throws<ArgumentException>(() => "gibberish".ParseBinarySize());
        Assert.Throws<ArgumentNullException>(() => ((string)null!).ParseBinarySize());
    }

    /// <summary>Tests date time parsing of interop and display formats.</summary>
    [Test]
    public void ParseDateTimeTest()
    {
        var dt = new DateTime(2026, 11, 19, 8, 30, 15, 123, DateTimeKind.Local);
        var text = dt.ToString(StringExtensions.InteropDateTimeFormatWithoutTimeZone, CultureInfo.InvariantCulture);
        Assert.That(text.ParseDateTime(), Is.EqualTo(dt));
        Assert.That(StringExtensions.TryParseDateTime(text, out var parsed), Is.True);
        Assert.That(parsed, Is.EqualTo(dt));
    }

    /// <summary>Tests hex string parsing and generation roundtrip.</summary>
    [Test]
    public void HexStringTest()
    {
        var data = new byte[] { 0x01, 0xAB, 0xFF };
        Assert.That(data.ToHexString(), Is.EqualTo("01abff"));
        Assert.That(data.ToHexString(upperCase: true), Is.EqualTo("01ABFF"));
        Assert.That("01abff".ParseHexString(), Is.EqualTo(data));
        Assert.Throws<ArgumentException>(() => "zz".ParseHexString());
        Assert.Throws<ArgumentNullException>(() => ((string)null!).ParseHexString());
    }

    /// <summary>Tests parsing of Point, Size and Rectangle ToString results.</summary>
    [Test]
    public void ParseDrawingTypesTest()
    {
        var point = new Point(1, 2);
        Assert.That(point.ToString().ParsePoint(), Is.EqualTo(point));
        var pointF = new PointF(1.5f, 2.5f);
        Assert.That(pointF.ToString().ParsePointF(), Is.EqualTo(pointF));
        var size = new Size(3, 4);
        Assert.That(size.ToString().ParseSize(), Is.EqualTo(size));
        var rect = new Rectangle(1, 2, 3, 4);
        Assert.That(rect.ToString().ParseRectangle(), Is.EqualTo(rect));
        var rectF = new RectangleF(1, 2, 3, 4);
        Assert.That(rectF.ToString().ParseRectangleF(), Is.EqualTo(rectF));
        Assert.Throws<ArgumentException>(() => "{bad}".ParsePoint());
    }

    /// <summary>Tests char replacement functions.</summary>
    [Test]
    public void ReplaceCharsTest()
    {
        Assert.That("a-b_c".ReplaceChars(new[] { '-', '_' }, "+"), Is.EqualTo("a+b+c"));
        Assert.That("a-b".ReplaceChars("-", "+"), Is.EqualTo("a+b"));
        Assert.That("a1b".ReplaceInvalidChars(new[] { 'a', 'b' }, "_"), Is.EqualTo("a_b"));
        Assert.That("a1b".ReplaceInvalidChars("ab", "_"), Is.EqualTo("a_b"));
        Assert.That(((string)null!).ReplaceChars("-", "+"), Is.EqualTo(string.Empty));
    }

    /// <summary>Tests newline replacement.</summary>
    [Test]
    public void ReplaceNewLineTest()
    {
        Assert.That("a\r\nb\nc".ReplaceNewLine("|"), Is.EqualTo("a|b|c"));
        Assert.Throws<ArgumentNullException>(() => ((string)null!).ReplaceNewLine("|"));
    }

    /// <summary>Tests part replacement by index.</summary>
    [Test]
    public void ReplacePartTest()
    {
        Assert.That("a,b,c".ReplacePart(',', 1, "x"), Is.EqualTo("a,x,c"));
        Assert.Throws<ArgumentNullException>(() => ((string)null!).ReplacePart(',', 0, "x"));
    }

    /// <summary>Tests splitting at indices.</summary>
    [Test]
    public void SplitAtTest()
    {
        Assert.That("abcdef".SplitAt(2, 4), Is.EqualTo(new[] { "ab", "cd", "ef" }));
        Assert.That(((string)null!).SplitAt(1), Is.Empty);
    }

    /// <summary>Tests splitting keeping the separators.</summary>
    [Test]
    public void SplitKeepSeparatorsTest()
    {
        Assert.That("a+b-c".SplitKeepSeparators('+', '-'), Is.EqualTo(new[] { "a", "+", "b", "-", "c" }));
        Assert.That(string.Empty.SplitKeepSeparators('+'), Is.Empty);
    }

    /// <summary>Tests platform independent newline splitting.</summary>
    [Test]
    public void SplitNewLineTest()
    {
        Assert.That("a\r\nb\nc\rd".SplitNewLine(), Is.EqualTo(new[] { "a", "b", "c", "d" }));
        Assert.That("a\n\nb".SplitNewLine(StringSplitOptions.RemoveEmptyEntries), Is.EqualTo(new[] { "a", "b" }));
        Assert.That("a\n\nb".SplitNewLine(), Is.EqualTo(new[] { "a", "", "b" }));
        Assert.That(((string)null!).SplitNewLine(), Is.Empty);
    }

    /// <summary>Tests newline and length splitting.</summary>
    [Test]
    public void SplitNewLineAndLengthTest()
    {
        var result = "aaaa bbbb cccc".SplitNewLineAndLength(5);
        foreach (var line in result)
        {
            Assert.That(line.Length, Is.LessThanOrEqualTo(5));
        }
    }

    /// <summary>Tests integer conversion with default values.</summary>
    [Test]
    public void ToIntegerTest()
    {
        Assert.That("42".ToInt32(), Is.EqualTo(42));
        Assert.That("x".ToInt32(7), Is.EqualTo(7));
        Assert.That("42".ToInt64(0L), Is.EqualTo(42L));
        Assert.That("x".ToInt64(7L), Is.EqualTo(7L));
        Assert.That("42".ToInt64(0UL), Is.EqualTo(42UL));
        Assert.That("42".ToUInt32(), Is.EqualTo(42u));
        Assert.That("x".ToUInt32(7), Is.EqualTo(7u));
    }

    /// <summary>Tests object to string conversion with null handling.</summary>
    [Test]
    public void ToStringObjectTest()
    {
        Assert.That(StringExtensions.ToString(null!), Is.EqualTo("<null>"));
        Assert.That(StringExtensions.ToString(1.5d, CultureInfo.InvariantCulture), Is.EqualTo("1.5"));
        Assert.That(StringExtensions.ToString("abc"), Is.EqualTo("abc"));
    }

    /// <summary>Tests string array conversion of enumerables.</summary>
    [Test]
    public void ToStringArrayTest()
    {
        Assert.That(new object[] { 1, "a" }.ToStringArray(), Is.EqualTo(new[] { "1", "a" }));
        Assert.Throws<ArgumentNullException>(() => ((object[])null!).ToStringArray());
    }

    /// <summary>Tests exception to text conversion.</summary>
    [Test]
    public void ToTextTest()
    {
        var ex = new InvalidOperationException("outer", new ArgumentException("inner"));
        var text = ex.ToText();
        Assert.That(text.Contains("outer"), Is.True);
        Assert.That(text.Contains("inner"), Is.True);
        Assert.That(ex.ToText(true).Contains("outer"), Is.True);
    }

    /// <summary>Tests unboxing with chars, strings and brackets.</summary>
    [Test]
    public void UnboxTest()
    {
        Assert.That("'abc'".Unbox('\''), Is.EqualTo("abc"));
        Assert.That("(abc)".Unbox('(', ')'), Is.EqualTo("abc"));
        Assert.That("--abc--".Unbox("--"), Is.EqualTo("abc"));
        Assert.That("<abc>".Unbox("<", ">"), Is.EqualTo("abc"));
        Assert.That("[abc]".UnboxBrackets(), Is.EqualTo("abc"));
        Assert.That("{abc}".UnboxBrackets(), Is.EqualTo("abc"));
        Assert.That("(abc)".UnboxBrackets(), Is.EqualTo("abc"));
        Assert.That("\"abc\"".UnboxText(), Is.EqualTo("abc"));
        Assert.That("'abc'".UnboxText(), Is.EqualTo("abc"));
        Assert.Throws<FormatException>(() => "abc".Unbox('\''));
        Assert.That("abc".Unbox('\'', false), Is.EqualTo("abc"));
        Assert.That(((string)null!).Unbox('\''), Is.EqualTo(string.Empty));
    }

    #endregion Public Methods
}


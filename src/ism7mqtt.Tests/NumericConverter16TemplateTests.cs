using System;
using ism7mqtt.ISM7.Xml;
using Xunit;

namespace ism7mqtt.Tests;

public class NumericConverter16TemplateTests
{
    private static NumericConverter16Template CreateSspr() => new() { CTID = 80024, TelegramNr = 346, Type = "SSPR" };

    [Theory]
    [InlineData(0x00, "0")]
    [InlineData(0x43, "26")]
    [InlineData(0x80, "50")]
    [InlineData(0xFF, "100")]
    public void Sspr_ReadsPercent(byte low, string expected)
    {
        var converter = CreateSspr();

        converter.AddTelegram(346, low, 0x00);

        Assert.Equal(expected, converter.GetValue().ToString());
    }

    [Theory]
    [InlineData("0", "0x00")]
    [InlineData("1", "0x03")]
    [InlineData("26", "0x43")]
    [InlineData("50", "0x80")]
    [InlineData("50.0", "0x80")]
    [InlineData("100", "0xFF")]
    public void Sspr_WritesPercent(string value, string expectedLow)
    {
        var write = Assert.Single(CreateSspr().GetWrite(value));

        Assert.Equal(346, write.InfoNumber);
        Assert.Equal(expectedLow, write.DBLow);
        Assert.Equal("0x00", write.DBHigh);
    }

    [Fact]
    public void Sspr_ReadReturnsWrittenValue_ForEveryPercent()
    {
        for (var percent = 0; percent <= 100; percent++)
        {
            var converter = CreateSspr();
            var write = Assert.Single(converter.GetWrite(percent.ToString()));

            converter.AddTelegram(346, Convert.ToByte(write.DBLow, 16), Convert.ToByte(write.DBHigh, 16));

            Assert.Equal(percent.ToString(), converter.GetValue().ToString());
        }
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("101")]
    [InlineData("NaN")]
    [InlineData("abc")]
    public void Sspr_IgnoresInvalidValues(string value)
    {
        Assert.Empty(CreateSspr().GetWrite(value));
    }
}

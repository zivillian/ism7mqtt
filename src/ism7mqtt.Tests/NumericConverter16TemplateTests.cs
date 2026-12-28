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

    private static NumericConverter16Template Create(string type) => new() { CTID = 1, TelegramNr = 100, Type = type };

    [Theory]
    [InlineData("SS10", "-12", 0xFF88)]
    [InlineData("SS10", "-0.1", 0xFFFF)]
    [InlineData("SS10", "21.5", 0x00D7)]
    [InlineData("SS10", "-3276.8", 0x8000)]
    [InlineData("SS10", "3276.7", 0x7FFF)]
    [InlineData("US10", "6553.5", 0xFFFF)]
    [InlineData("SS100", "2.3", 230)]
    [InlineData("SS100", "1.15", 115)]
    [InlineData("SS100", "0.29", 29)]
    [InlineData("SS100", "-1.15", 0xFF8D)]
    [InlineData("US4", "2.25", 9)]
    [InlineData("IntDiv60", "2", 120)]
    public void Scaled_WritesRawValue(string type, string value, int expected)
    {
        var write = Assert.Single(Create(type).GetWrite(value));

        Assert.Equal(100, write.InfoNumber);
        Assert.Equal($"0x{expected & 0xFF:X2}", write.DBLow);
        Assert.Equal($"0x{expected >> 8:X2}", write.DBHigh);
    }

    [Theory]
    [InlineData("SS10")]
    [InlineData("US10")]
    [InlineData("SS100")]
    [InlineData("US4")]
    public void Scaled_WriteReturnsReadValue_ForEveryRawValue(string type)
    {
        for (var raw = 0; raw <= UInt16.MaxValue; raw++)
        {
            var converter = Create(type);
            converter.AddTelegram(100, (byte)(raw & 0xFF), (byte)(raw >> 8));

            var write = Assert.Single(converter.GetWrite(converter.GetValue().ToString()));

            Assert.Equal(raw, Convert.ToByte(write.DBHigh, 16) << 8 | Convert.ToByte(write.DBLow, 16));
        }
    }

    [Theory]
    [InlineData("SS10", "7000")]
    [InlineData("SS10", "3276.8")]
    [InlineData("SS10", "-3276.9")]
    [InlineData("SS100", "327.68")]
    [InlineData("US10", "-0.1")]
    [InlineData("US10", "6553.6")]
    [InlineData("US4", "-1")]
    [InlineData("SS10", "NaN")]
    [InlineData("SS10", "1E28")]
    [InlineData("SS10", "1E30")]
    [InlineData("SS10", "abc")]
    public void Scaled_IgnoresInvalidValues(string type, string value)
    {
        Assert.Empty(Create(type).GetWrite(value));
    }
}

using ism7mqtt.ISM7.Xml;
using Xunit;

namespace ism7mqtt.Tests;

public class BitConverterTemplateTests
{
    [Theory]
    [InlineData(0xA5, 0x00)]
    [InlineData(0xA5, 0x01)]
    [InlineData(0xA5, 0x80)]
    [InlineData(0xA5, 0xFF)]
    public void Bit4to7_ReturnsUpperNibbleOfLowByte_AndIgnoresHighByte(byte low, byte high)
    {
        var converter = new Bit4to7ConverterTemplate { CTID = 40083, TelegramNr = 101 };

        converter.AddTelegram(101, low, high);

        Assert.True(converter.HasValue);
        Assert.Equal("10", converter.GetValue().ToString());
        Assert.False(converter.HasValue);
    }

    [Theory]
    [InlineData(0xA5, 0x00)]
    [InlineData(0xA5, 0x01)]
    [InlineData(0xA5, 0x80)]
    [InlineData(0xA5, 0xFF)]
    public void Bit0to3_ReturnsLowerNibbleOfLowByte_AndIgnoresHighByte(byte low, byte high)
    {
        var converter = new Bit0to3ConverterTemplate { CTID = 40084, TelegramNr = 101 };

        converter.AddTelegram(101, low, high);

        Assert.True(converter.HasValue);
        Assert.Equal("5", converter.GetValue().ToString());
        Assert.False(converter.HasValue);
    }
}

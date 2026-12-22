using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using ism7mqtt.ISM7.Protocol;
using Xunit;

namespace ism7mqtt.Tests;

public class WriteRequestTests
{
    private const string Ip = "127.0.0.1";

    private static Ism7Config CreateConfig()
    {
        var path = TestFixtures.WriteParameterFile("write-request.json", 9091);
        var config = new Ism7Config(path, new Ism7Localizer("DEU"));
        config.AddAllDevices(Ip).ToList();
        return config;
    }

    private static string TopicOf(Ism7Config config, string busAddress)
    {
        return config.Devices.First(x => x.MqttTopic.EndsWith("_" + busAddress)).MqttTopic;
    }

    [Fact]
    public void CwlWrite_CarriesServiceWriteNumber()
    {
        var config = CreateConfig();
        var topic = TopicOf(config, "0x3C");

        var writes = config.GetWriteRequest(topic, new[] { "Funktion_der_Bypass_Klappe", "value" }, "1").ToList();

        var write = Assert.Single(writes);
        Assert.Equal(27, write.InfoNumber);
        Assert.Equal(4080, write.ServiceNumber);
        Assert.Equal("0x3C", write.BusAddress);
    }

    [Fact]
    public void CwlWrite_ByText_CarriesServiceWriteNumber()
    {
        var config = CreateConfig();
        var topic = TopicOf(config, "0x3C");

        var writes = config.GetWriteRequest(topic, new[] { "Abluftventilator-Modus_Schalteingang_1", "text" }, "Luftdurchsatz Stufe 1").ToList();

        var write = Assert.Single(writes);
        Assert.Equal(17, write.InfoNumber);
        Assert.Equal("0x02", write.DBLow);
        Assert.Equal(4080, write.ServiceNumber);
    }

    [Fact]
    public void CwlWrite_Json_CarriesServiceWriteNumber()
    {
        var config = CreateConfig();
        var topic = TopicOf(config, "0x3C");

        var writes = config.GetWriteRequest(topic, new JsonObject { ["Funktion der Bypass Klappe"] = 1 }).ToList();

        var write = Assert.Single(writes);
        Assert.Equal(4080, write.ServiceNumber);
    }

    [Fact]
    public void CwlWrite_SerializesSnrAttribute()
    {
        var config = CreateConfig();
        var topic = TopicOf(config, "0x3C");
        var writes = config.GetWriteRequest(topic, new[] { "Funktion_der_Bypass_Klappe", "value" }, "1").ToList();

        var request = new TelegramBundleReq
        {
            BundleId = "1",
            GatewayId = "1",
            AbortOnError = true,
            TelegramBundleType = TelegramBundleType.write,
            InfoWriteTelegrams = writes
        };
        var xml = Encoding.UTF8.GetString(request.Serialize());

        Assert.Contains("<iwr se=\"\" ba=\"0x3C\" in=\"27\" dl=\"0x01\" dh=\"0x00\" snr=\"4080\" />", xml);
    }

    [Fact]
    public void NonCwlWrite_HasNoServiceNumber()
    {
        var config = CreateConfig();
        var topic = TopicOf(config, "0x35");

        var writes = config.GetWriteRequest(topic, new[] { "Programmwahl_Lueftung", "value" }, "1").ToList();

        var write = Assert.Single(writes);
        Assert.Equal(-1, write.ServiceNumber);
        Assert.False(write.ShouldSerializeServiceNumber());
    }
}

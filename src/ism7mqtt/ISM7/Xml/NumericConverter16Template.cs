using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using ism7mqtt.ISM7.Protocol;

namespace ism7mqtt.ISM7.Xml
{
    public class NumericConverter16Template:SingleTelegramConverterTemplateBase
    {
        private ushort? _value;

        protected override void AddTelegram(byte low, byte high)
        {
            _value = (ushort) ((high << 8) | low);
        }

        public override bool HasValue => _value.HasValue;

        public override JsonValue GetValue()
        {
            if (!HasValue)
                throw new InvalidOperationException();
            JsonValue result;
            switch (Type)
            {
                case "US":
                    result = JsonValue.Create(_value.Value);
                    break;
                case "SS":
                    result = JsonValue.Create((short)_value.Value);
                    break;
                case "SS10":
                    result = JsonValue.Create(((short)_value.Value) / 10.0);
                    break;
                case "US10":
                    result = JsonValue.Create(_value.Value / 10.0);
                    break;
                case "SS100":
                    result = JsonValue.Create(((short)_value.Value) / 100.0);
                    break;
                case "SSPR":
                    // raw 0..255 = 0..100 %, rounded down like Wolf does
                    result = JsonValue.Create(_value.Value * 20 / 51);
                    break;
                case "US4":
                    result = JsonValue.Create(_value.Value / 4.0);
                    break;
                case "IntDiv60":
                    result = JsonValue.Create(_value.Value / 60.0);
                    break;
                default:
                    throw new NotImplementedException($"type '{Type}' for CTID '{CTID}' is not yet implemented");
            }
            _value = null;
            return result;
        }

        public override IEnumerable<InfoWrite> GetWrite(string value)
        {
            if (!TelegramNr.HasValue) yield break;
            ushort data;
            switch (Type)
            {
                case "US":
                    if (!UInt16.TryParse(value, out data)) yield break;
                    break;
                case "SS":
                    if (!Int16.TryParse(value, out var int16)) yield break;
                    data = (ushort) int16;
                    break;
                case "SS10":
                    if (!TryScale(value, 10, Int16.MinValue, Int16.MaxValue, out data)) yield break;
                    break;
                case "US10":
                    if (!TryScale(value, 10, UInt16.MinValue, UInt16.MaxValue, out data)) yield break;
                    break;
                case "SS100":
                    if (!TryScale(value, 100, Int16.MinValue, Int16.MaxValue, out data)) yield break;
                    break;
                case "SSPR":
                    if (!Double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)) yield break;
                    if (!(parsed >= 0 && parsed <= 100)) yield break;
                    // whole percent, rounded up like Wolf does, so that reading returns the written value
                    data = (ushort) (((int) parsed * 51 + 19) / 20);
                    break;
                case "US4":
                    if (!TryScale(value, 4, UInt16.MinValue, UInt16.MaxValue, out data)) yield break;
                    break;
                case "IntDiv60":
                    if (!TryScale(value, 60, UInt16.MinValue, UInt16.MaxValue, out data)) yield break;
                    break;
                default:
                    throw new NotImplementedException($"type '{Type}' for CTID '{CTID}' is not yet implemented");
            }
            yield return new InfoWrite{InfoNumber = TelegramNr.Value, DBLow = $"0x{(data & 0xff):X2}", DBHigh = $"0x{(data >> 8):X2}"};
        }

        private static bool TryScale(string value, int factor, int min, int max, out ushort data)
        {
            data = 0;
            // decimal, because 2.3 * 100 is 229.99999999999997 as double
            if (!Decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)) return false;
            // no valid value is larger, and the multiplication below cannot overflow
            if (Math.Abs(parsed) > UInt16.MaxValue) return false;
            var scaled = Math.Round(parsed * factor, MidpointRounding.AwayFromZero);
            if (scaled < min || scaled > max) return false;
            // via int, because casting a negative decimal directly to ushort throws
            data = unchecked((ushort) (int) scaled);
            return true;
        }

        public override ConverterTemplateBase Clone()
        {
            return Clone(new NumericConverter16Template());
        }
    }
}
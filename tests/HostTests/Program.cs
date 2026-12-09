using System;
using System.Linq;
using System.Reflection;
using AdisApi;
using FX3Api;

internal static class Program
{
    private static int assertions;
    private static int failures;

    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) { Console.Error.WriteLine("FAIL: " + message); failures++; }
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try { action(); Check(false, message); }
        catch (T) { Check(true, message); }
    }

    private static PinPWMInfo Info(uint pin, double frequency)
    {
        var info = new PinPWMInfo();
        typeof(PinPWMInfo).GetMethod("SetValues", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(info, new object[] { new FX3PinObject(pin), frequency, frequency, 50.0, 50.0 });
        return info;
    }

    private static void PinIdentity()
    {
        for (uint number = 0; number <= 63; number++)
        {
            foreach (bool inverted in new[] { false, true })
            {
                IPinObject pin = new FX3PinObject(number, inverted);
                Check(pin.pinConfig == (number | (inverted ? 0x200u : 0)), "pin configuration bits");
                Check(pin.Equals(new FX3PinObject(number, inverted)), "equal configuration");
                Check(!pin.Equals(new FX3PinObject(number, !inverted)), "inversion identity");
                Check(!pin.Equals(null) && !pin.Equals("pin"), "unrelated pin identity");
                Check(pin.GetHashCode() == (int)pin.pinConfig, "pin hash");
            }
        }
        var stable = new FX3PinObject(63);
        Throws<ArgumentOutOfRangeException>(() => stable.PinNumber = 64, "invalid assignment");
        Check(stable.PinNumber == 63, "failed assignment preserves pin");
        Throws<ArgumentOutOfRangeException>(() => new FX3PinObject(uint.MaxValue), "invalid constructor");
    }

    private static void SpiWireLayout()
    {
        foreach (bool hardware in new[] { false, true })
        {
            var config = new BitBangSpiConfig(hardware);
            byte[] expectedPins = hardware ? new byte[] { 53, 54, 56, 55 } : new byte[] { 5, 6, 7, 12 };
            Check(config.GetParameterArray().Take(4).SequenceEqual(expectedPins), "SPI pin order");
            foreach (uint timer in new[] { 0u, 1u, 0x89abcdefu, uint.MaxValue })
            {
                foreach (bool phase in new[] { false, true })
                {
                    config.SCLKHalfPeriodTicks = timer;
                    config.StallTicks = ~timer;
                    config.CSLeadTicks = 0xabcd;
                    config.CSLagTicks = 0xfedc;
                    config.CPHA = phase;
                    config.CPOL = !phase;
                    byte[] bytes = config.GetParameterArray();
                    Check(bytes.Length == 18, "SPI wire length");
                    for (int i = 0; i < 4; i++)
                    {
                        Check(bytes[4 + i] == (byte)(timer >> (i * 8)), "little-endian clock timer");
                        Check(bytes[12 + i] == (byte)(~timer >> (i * 8)), "little-endian stall timer");
                    }
                    Check(bytes[8] == 0xcd && bytes[9] == 0xab && bytes[10] == 0xdc && bytes[11] == 0xfe, "lead/lag layout");
                    Check(bytes[16] == (phase ? 255 : 0) && bytes[17] == (phase ? 0 : 255), "existing VB boolean wire convention");
                    bytes[0] = 255;
                    Check(config.GetParameterArray()[0] == expectedPins[0], "wire buffer detached");
                }
            }
        }
    }

    private static void PwmLookup()
    {
        var missing = new PinPWMInfo();
        Check(missing.IdealFrequency == -1 && missing.RealFrequency == -1, "missing frequency sentinel");
        var pins = new PinList();
        for (uint number = 0; number <= 63; number++)
        {
            var original = Info(number, 1000);
            var updated = Info(number, 2000);
            pins.AddReplace(original);
            pins.AddReplace(updated);
            Check(pins.Count == number + 1, "replacement preserves count");
            Check(ReferenceEquals(pins.GetPinPWMInfo(number), updated), "replacement uses latest value");
            foreach (bool inverted in new[] { false, true })
            {
                IPinObject pin = new FX3PinObject(number, inverted);
                Check(pins.Contains(pin), "PWM lookup ignores inversion flag");
                Check(ReferenceEquals(pins.GetPinPWMInfo(pin), updated), "PWM retrieval identifies physical GPIO");
            }
        }
        Check(!pins.Contains(64u) && pins.GetPinPWMInfo(64u).FX3GPIONumber == -1, "unknown GPIO");
    }

    private static int Main()
    {
        PinIdentity();
        SpiWireLayout();
        PwmLookup();
        Console.WriteLine("Host API: {0} assertions, {1} failures; no USB enumeration or transfer", assertions, failures);
        return failures == 0 ? 0 : 1;
    }
}

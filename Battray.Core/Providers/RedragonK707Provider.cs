using System.Diagnostics;
using HidSharp;

namespace Battray.Providers;

/// <summary>
/// K707-RGB-PRO, receptor BY 2.4 GHz (3554:FA09, conforme KB.ini do driver oficial).
/// Protocolo da família BY; compatibilidade da leitura a validar no hardware.
/// </summary>
public sealed class RedragonK707Provider : IBatteryProvider
{
    private const int Vid = 0x3554, Pid = 0xFA09;
    private const byte ReportId = 0x13;
    private const int Size = 20;
    public string Name => "K707 Pro";

    public BatteryReading? ReadBattery()
    {
        foreach (var d in DeviceList.Local.GetHidDevices(Vid, Pid).Where(IsChannel))
        {
            try
            {
                using var s = d.Open();
                s.ReadTimeout = 250;
                s.WriteTimeout = 500;

                // Mantém o pedido de identificação do Battray original (pode provocar status 0A).
                var r = Exchange(s, 0x05, 1500);
                if (r is not null) return r;
                // Consulta explícita de bateria da família BY.
                r = Exchange(s, 0x4A, 3000);
                if (r is not null) return r;
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }

    private BatteryReading? Exchange(HidStream s, byte cmd, int timeoutMs)
    {
        var tx = MakeRequest(cmd);
        HidDiagnostics.Trace(Name, "TX", tx);
        s.Write(tx);
        var timer = Stopwatch.StartNew();
        var rx = new byte[Size];
        while (timer.ElapsedMilliseconds < timeoutMs)
        {
            int n;
            try { n = s.Read(rx, 0, rx.Length); }
            catch (TimeoutException) { continue; }
            HidDiagnostics.Trace(Name, "RX", rx.AsSpan(0, n));
            var reading = Decode(rx.AsSpan(0, n));
            if (reading is not null) return reading;
        }
        return null;
    }

    internal static byte[] MakeRequest(byte cmd)
    {
        var tx = new byte[Size];
        tx[0] = ReportId;
        tx[1] = cmd;
        tx[2] = 1;
        tx[19] = Sum(tx.AsSpan(0, 19));
        return tx;
    }

    internal static BatteryReading? Decode(ReadOnlySpan<byte> rx)
    {
        if (rx.Length != Size || rx[0] != ReportId || rx[19] != Sum(rx[..19])) return null;
        int pct;
        byte flags;
        if (rx[1] == 0x0A && rx[4] == 0x04 && rx[5] == 0x05)
        {
            pct = rx[6]; flags = rx[7];
        }
        else if ((rx[1] & 0x7F) == 0x4A)
        {
            // Descarta eco do pedido e resposta vazia (não confundir com bateria real).
            if (rx[5] == 0 && rx[6] == 0) return null;
            pct = rx[5]; flags = rx[6];
        }
        else return null;
        if (pct > 100) return null;

        var status = (flags & 0x10) != 0
            ? (pct == 100 ? ChargeStatus.Full : ChargeStatus.Charging)
            : ChargeStatus.Discharging;
        return new BatteryReading("K707 Pro", pct, status, $"flags 0x{flags:X2}");
    }

    private static byte Sum(ReadOnlySpan<byte> bytes)
    {
        int sum = 0;
        foreach (byte b in bytes) sum += b;
        return unchecked((byte)sum);
    }

    private static bool IsChannel(HidDevice d) =>
        HidDiagnostics.HasReports(d, ReportId, Size);
}

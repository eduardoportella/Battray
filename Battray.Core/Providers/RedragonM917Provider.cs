using System.Diagnostics;
using HidSharp;

namespace Battray.Providers;

/// <summary>
/// M917-PRO: Areson 25A7:FA7C (dongle verificado pelo diagnóstico) e
/// variante Compx 3554:F5D5 / F55E. Consulta somente status e bateria.
/// Compatibilidade da leitura a validar no hardware.
/// </summary>
public sealed class RedragonM917Provider : IBatteryProvider
{
    private const int Vid = 0x3554;
    private static readonly int[] Pids = [0xF55E, 0xF5D5];
    private const byte ReportId = 0x08;
    private const int Size = 17;
    public string Name => "M917 Pro";

    public BatteryReading? ReadBattery()
    {
        // A variante Areson expõe duas coleções HID distintas, não relatórios de saída.
        var areson = ReadAreson();
        if (areson is not null) return areson;
        return ReadCompx();
    }

    private BatteryReading? ReadAreson()
    {
        var devices = DeviceList.Local.GetHidDevices(0x25A7, 0xFA7C).ToArray();
        var commands = devices.Where(d => AresonChannel(d, feature: true));
        var replies = devices.Where(d => AresonChannel(d, feature: false));
        foreach (var command in commands)
        foreach (var reply in replies)
        {
            try
            {
                // Abra o receptor da resposta antes de enviar o pedido.
                using var input = reply.Open();
                input.ReadTimeout = 200;
                using var feature = command.Open();
                feature.ReadTimeout = 200;
                feature.WriteTimeout = 500;
                var tx = MakeRequest(0x04);
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    HidDiagnostics.Trace(Name, "TX feature", tx);
                    feature.SetFeature(tx);
                    var timer = Stopwatch.StartNew();
                    var rx = new byte[Size];
                    while (timer.ElapsedMilliseconds < 1200)
                    {
                        int n;
                        try { n = input.Read(rx, 0, rx.Length); }
                        catch (TimeoutException) { continue; }
                        HidDiagnostics.Trace(Name, "RX input", rx.AsSpan(0, n));
                        var reading = DecodeAreson(rx.AsSpan(0, n));
                        if (reading is not null) return reading;
                    }
                    // Algumas revisões devolvem a resposta na própria coleção feature.
                    var fallback = new byte[Size];
                    fallback[0] = ReportId;
                    try
                    {
                        feature.GetFeature(fallback);
                        HidDiagnostics.Trace(Name, "RX feature", fallback);
                        var reading = DecodeAreson(fallback);
                        if (reading is not null) return reading;
                    }
                    catch (IOException) { }
                    catch (TimeoutException) { }
                }
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
            {
                if (Environment.GetEnvironmentVariable("BATTRAY_DEBUG") == "1")
                    Console.WriteLine($"{Name} 25A7:FA7C: {ex.GetType().Name}: {ex.Message}");
            }
        }
        return null;
    }

    private static bool AresonChannel(HidDevice device, bool feature)
    {
        try
        {
            var descriptor = device.GetReportDescriptor();
            return feature
                ? device.GetMaxFeatureReportLength() == Size &&
                  descriptor.FeatureReports.Any(r => r.ReportID == ReportId)
                : device.GetMaxInputReportLength() == Size &&
                  descriptor.InputReports.Any(r => r.ReportID == 0x09);
        }
        catch { return false; }
    }

    // FA7C usa percentual direto (não a escala 0..10 de alguns outros Areson).
    // HidSharp preserva o ID do relatório no byte zero.
    internal static BatteryReading? DecodeAreson(ReadOnlySpan<byte> rx)
    {
        if (rx.Length != Size || (rx[0] != 0x09 && rx[0] != ReportId) ||
            rx[1] != 0x04 || rx[2] != 0 || rx[5] != 2 ||
            rx[16] != Checksum(rx[..16]) || rx[6] > 100 || rx[7] > 1) return null;

        int percent = rx[6];
        var status = rx[7] == 1
            ? (percent == 100 ? ChargeStatus.Full : ChargeStatus.Charging)
            : ChargeStatus.Discharging;
        return new BatteryReading("M917 Pro", percent, status);
    }

    private BatteryReading? ReadCompx()
    {
        foreach (int pid in Pids)
        foreach (var d in DeviceList.Local.GetHidDevices(Vid, pid)
                     .Where(d => HidDiagnostics.HasReports(d, ReportId, Size)))
        {
            try
            {
                using var s = d.Open();
                s.ReadTimeout = 200;
                s.WriteTimeout = 500;

                // 03: status da conexão, 04: bateria. Não envia configuração.
                var online = Query(s, 0x03);
                if (online is not null && online[6] == 0) continue;
                var reply = Query(s, 0x04);
                if (reply is null) continue;
                var reading = Decode(reply);
                if (reading is not null) return reading;
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            catch (UnauthorizedAccessException) { }
        }
        return null;
    }

    private byte[]? Query(HidStream s, byte cmd)
    {
        var tx = MakeRequest(cmd);
        HidDiagnostics.Trace(Name, "TX", tx);
        s.Write(tx);
        var timer = Stopwatch.StartNew();
        var rx = new byte[Size];
        while (timer.ElapsedMilliseconds < 900)
        {
            int n;
            try { n = s.Read(rx, 0, rx.Length); }
            catch (TimeoutException) { continue; }
            HidDiagnostics.Trace(Name, "RX", rx.AsSpan(0, n));
            if (n == Size && ValidReply(rx, cmd) && !rx.AsSpan().SequenceEqual(tx)) return rx;
        }
        return null;
    }

    internal static byte[] MakeRequest(byte cmd)
    {
        var tx = new byte[Size];
        tx[0] = ReportId;
        tx[1] = cmd;
        tx[16] = Checksum(tx.AsSpan(0, 16));
        return tx;
    }

    private static bool ValidReply(ReadOnlySpan<byte> rx, byte cmd) =>
        rx.Length == Size && rx[0] == ReportId && rx[1] == cmd &&
        rx[16] == Checksum(rx[..16]);

    internal static BatteryReading? Decode(ReadOnlySpan<byte> rx)
    {
        if (!ValidReply(rx, 0x04) || rx[2] != 0 || rx[5] != 2 || rx[6] > 100) return null;
        int pct = rx[6];
        bool charging = rx[7] != 0;
        var status = charging ? (pct == 100 ? ChargeStatus.Full : ChargeStatus.Charging)
                              : ChargeStatus.Discharging;
        int mv = (rx[8] << 8) | rx[9];
        return new BatteryReading("M917 Pro", pct, status, $"{mv} mV");
    }

    private static byte Checksum(ReadOnlySpan<byte> bytes)
    {
        int sum = 0;
        foreach (byte b in bytes) sum += b;
        return unchecked((byte)(0x55 - sum));
    }
}

using HidSharp;

namespace Battray.Providers;

/// <summary>Filtra coleções HID e permite diagnóstico sem intervenção nas configurações.</summary>
public static class HidDiagnostics
{
    internal static bool HasReports(HidDevice d, byte id, int length)
    {
        try
        {
            var descriptor = d.GetReportDescriptor();
            return d.GetMaxInputReportLength() == length && d.GetMaxOutputReportLength() == length &&
                   descriptor.InputReports.Any(r => r.ReportID == id) &&
                   descriptor.OutputReports.Any(r => r.ReportID == id);
        }
        catch { return false; }
    }

    internal static void Trace(string name, string direction, ReadOnlySpan<byte> bytes)
    {
        if (Environment.GetEnvironmentVariable("BATTRAY_DEBUG") == "1")
            Console.WriteLine($"{name} {direction} {Convert.ToHexString(bytes)}");
    }

    /// <summary>Lista IDs e descritores; não abre streams nem envia relatórios.</summary>
    public static void ListDevices()
    {
        foreach (var d in DeviceList.Local.GetHidDevices())
        {
            try
            {
                var descriptor = d.GetReportDescriptor();
                Console.WriteLine($"{d.VendorID:X4}:{d.ProductID:X4} {d.GetProductName()} " +
                    $"input={d.GetMaxInputReportLength()} output={d.GetMaxOutputReportLength()} " +
                    $"feature={d.GetMaxFeatureReportLength()} " +
                    $"inIDs={string.Join(",", descriptor.InputReports.Select(r => r.ReportID.ToString("X2")))} " +
                    $"outIDs={string.Join(",", descriptor.OutputReports.Select(r => r.ReportID.ToString("X2")))} " +
                    $"featureIDs={string.Join(",", descriptor.FeatureReports.Select(r => r.ReportID.ToString("X2")))}");
            }
            catch (Exception e)
            {
                Console.WriteLine($"{d.VendorID:X4}:{d.ProductID:X4}: descritor indisponível ({e.GetType().Name})");
            }
        }
    }
}

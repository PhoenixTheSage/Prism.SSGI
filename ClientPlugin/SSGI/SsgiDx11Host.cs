using System;
using System.Reflection;

namespace ClientPlugin;

/// <summary>
/// Reaches the DX11 SSGI entry only while the process is on the DX11 renderer.
/// That entry and the SVGF passes share this assembly and touch SharpDX and
/// VRage.Render11; they are reached only by reflection, so Vulkan never runs them.
/// </summary>
static class SsgiDx11Host
{
    static bool closed;
    static bool initialized;
    static bool guestDisabled;
    static string status = "waiting for the DX11 renderer";
    public static string Status => status;

    public static void Init() => Poll();

    public static void Poll()
    {
        if (initialized || closed)
            return;
        if (!Anomaly.AnomalyRenderer.Found || !Anomaly.AnomalyRenderer.Decided)
            return;
        if (!Anomaly.AnomalyRenderer.AllowDx11Device)
        {
            closed = Anomaly.AnomalyRenderer.Decided;
            status = "DX11 SSGI not required on " + Anomaly.AnomalyRenderer.ActiveName;
            return;
        }
        if (!guestDisabled)
        {
            SSGI.SsgiGuest.DisableForDx11();
            guestDisabled = true;
        }
        initialized = Call("Init");
    }

    public static void Reload() => Call("Reload");

    static bool Call(string method)
    {
        if (closed || !Anomaly.AnomalyRenderer.AllowDx11Device)
            return false;
        try
        {
            var entry = typeof(SsgiDx11Host).Assembly.GetType("ClientPlugin.SSGI.SsgiDx11Entry", true);
            var call = entry.GetMethod(method, BindingFlags.Public | BindingFlags.Static)
                ?? throw new MissingMethodException(entry.FullName, method);
            call.Invoke(null, null);
            status = "DX11 SSGI initialized";
            return true;
        }
        catch (Exception e)
        {
            int code = e.GetBaseException().HResult;
            if (code == unchecked((int)0x887A0005) || code == unchecked((int)0x887A0006) ||
                code == unchecked((int)0x887A0007) || code == unchecked((int)0x887A0020)) throw;
            closed = true;
            Report("DX11 " + method + " failed: " + e.GetBaseException());
            return false;
        }
    }

    static void Report(string message)
    {
        if (message == status) return;
        status = message;
        VRage.Utils.MyLog.Default.WriteLine("SSGI: " + message);
    }
}

using System.Runtime.InteropServices;

namespace Djendela.Engine;

/// <summary>Mengecek apakah Windows Firewall memblokir sebuah program. Hanya membaca, tidak mengubah apa pun.</summary>
internal static class FirewallCheck
{
    /// <param name="Profiles">Jenis jaringan (gabungan 1 = domain, 2 = private, 4 = public).</param>
    internal sealed record Rule(bool Allow, int Profiles);

    /// <summary>False juga kalau tidak bisa dipastikan, supaya tidak menuduh yang salah.</summary>
    public static bool IsBlocked(string exePath)
    {
        try
        {
            dynamic policy = Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2", throwOnError: true)!)!;
            var rules = new List<Rule>();
            foreach (dynamic rule in policy.Rules)
            {
                // 1 = koneksi masuk
                if (rule.ApplicationName is string app && (int)rule.Direction == 1 && (bool)rule.Enabled
                    && Environment.ExpandEnvironmentVariables(app).Equals(exePath, StringComparison.OrdinalIgnoreCase))
                    rules.Add(new((int)rule.Action == 1, (int)rule.Profiles));
            }

            var active = (int)policy.CurrentProfileTypes;
            var profiles = new[] { 1, 2, 4 }.Where(p => (active & p) != 0).ToList();
            return profiles.Count > 0 && profiles.All(p =>
                (bool)policy.FirewallEnabled[p] && ((bool)policy.BlockAllInboundTraffic[p] || IsBlocked(rules, p)));
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or UnauthorizedAccessException
            or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            Log.Write("app", "Firewall tidak bisa dicek: " + ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Tanpa aturan sama sekali berarti Windows belum bertanya, jadi belum dianggap diblokir.
    /// Kalau aturannya cuma ada untuk jenis jaringan lain, Windows memblokir tanpa bertanya lagi.
    /// </summary>
    internal static bool IsBlocked(IReadOnlyCollection<Rule> rules, int profile)
    {
        var here = rules.Where(r => (r.Profiles & profile) != 0).ToList();
        return here.Any(r => !r.Allow) || (rules.Count > 0 && here.Count == 0);
    }
}

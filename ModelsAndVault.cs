using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using Renci.SshNet;

namespace OnepisuDesktop;

public enum ServiceCategory { AI, SOCIAL }
public enum TunnelMode { DIRECT, SSH, PROXY }

public class ServiceDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Url { get; set; } = "";
    public ServiceCategory Category { get; set; } = ServiceCategory.AI;
    public long BadgeColorHex { get; set; } = 0xFF3B82F6;
    public bool IsCustom { get; set; } = false;
}

public class CookieEntry
{
    public string Url { get; set; } = "";
    public string Domain { get; set; } = "";
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
    public string Path { get; set; } = "/";
}

public class AccountSlot
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string ServiceId { get; set; } = "";
    public string Label { get; set; } = "";
    public bool IsFavorite { get; set; } = false;
    public List<CookieEntry> Cookies { get; set; } = new();
    public List<string> VisitedOrigins { get; set; } = new();
    public string CustomProxy { get; set; } = ""; // Opsional proxy khusus slot ini (mis. socks5://127.0.0.1:1080)
}

public class NetSettings
{
    public TunnelMode Mode { get; set; } = TunnelMode.DIRECT;
    public string ProxyType { get; set; } = "SOCKS5";
    public string ProxyHost { get; set; } = "127.0.0.1";
    public int ProxyPort { get; set; } = 1080;
    public string SshHost { get; set; } = "";
    public int SshPort { get; set; } = 22;
    public string SshUser { get; set; } = "";
    public string SshPass { get; set; } = "";
    public bool StrictLock { get; set; } = true;
    public bool BlockIdForMuse { get; set; } = true;
}

public class IpStatus
{
    public string Ip { get; set; } = "";
    public string Country { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string? Error { get; set; }
}

public class AppState
{
    public List<ServiceDef> Services { get; set; } = new();
    public List<AccountSlot> Accounts { get; set; } = new();
    public string? ActiveAccountId { get; set; }
}

public static class AppPaths
{
    public static string RootDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "OnepisuDesktop"
    );
    public static string StateFile => Path.Combine(RootDir, "onepisu_state.json");
    public static string NetFile => Path.Combine(RootDir, "onepisu_net.json");
    public static string ProfilesDir => Path.Combine(RootDir, "Profiles");

    public static string GetSlotProfileDir(string slotId)
    {
        var safe = string.Concat(slotId.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'));
        if (string.IsNullOrWhiteSpace(safe)) safe = "default";
        var dir = Path.Combine(ProfilesDir, safe);
        Directory.CreateDirectory(dir);
        return dir;
    }

    public static void EnsureDirs()
    {
        Directory.CreateDirectory(RootDir);
        Directory.CreateDirectory(ProfilesDir);
    }
}

public static class DefaultCatalog
{
    public static List<ServiceDef> DefaultServices => new()
    {
        new ServiceDef { Id = "chatgpt", Name = "ChatGPT", Url = "https://chatgpt.com", Category = ServiceCategory.AI, BadgeColorHex = 0xFF10A37F },
        new ServiceDef { Id = "gemini", Name = "Gemini", Url = "https://gemini.google.com", Category = ServiceCategory.AI, BadgeColorHex = 0xFF4285F4 },
        new ServiceDef { Id = "claude", Name = "Claude", Url = "https://claude.ai", Category = ServiceCategory.AI, BadgeColorHex = 0xFFD97757 },
        new ServiceDef { Id = "museai", Name = "Muse AI", Url = "https://muse.ai", Category = ServiceCategory.AI, BadgeColorHex = 0xFF2563EB },
        new ServiceDef { Id = "dola", Name = "Dola", Url = "https://www.cici.com", Category = ServiceCategory.AI, BadgeColorHex = 0xFF8B5CF6 },
        new ServiceDef { Id = "deepseek", Name = "DeepSeek", Url = "https://chat.deepseek.com", Category = ServiceCategory.AI, BadgeColorHex = 0xFF4F46E5 },
        new ServiceDef { Id = "grok", Name = "Grok", Url = "https://grok.com", Category = ServiceCategory.AI, BadgeColorHex = 0xFF64748B },
        new ServiceDef { Id = "facebook", Name = "Facebook", Url = "https://m.facebook.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFF1877F2 },
        new ServiceDef { Id = "gmail", Name = "Gmail", Url = "https://mail.google.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFFEA4335 },
        new ServiceDef { Id = "whatsapp", Name = "WhatsApp", Url = "https://web.whatsapp.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFF25D366 },
        new ServiceDef { Id = "github", Name = "GitHub", Url = "https://github.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFF24292E },
        new ServiceDef { Id = "instagram", Name = "Instagram", Url = "https://www.instagram.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFFE4405F },
        new ServiceDef { Id = "tiktok", Name = "TikTok", Url = "https://www.tiktok.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFF334155 },
        new ServiceDef { Id = "youtube", Name = "YouTube", Url = "https://www.youtube.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFFFF0000 },
        new ServiceDef { Id = "x", Name = "X", Url = "https://x.com", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFF475569 },
        new ServiceDef { Id = "threads", Name = "Threads", Url = "https://www.threads.net", Category = ServiceCategory.SOCIAL, BadgeColorHex = 0xFF3F3F46 }
    };
}

public static class DataVault
{
    public static AppState LoadState()
    {
        AppPaths.EnsureDirs();
        if (!File.Exists(AppPaths.StateFile))
        {
            var initial = new AppState
            {
                Services = DefaultCatalog.DefaultServices,
                Accounts = DefaultCatalog.DefaultServices.Select(s => new AccountSlot
                {
                    Id = $"init_{s.Id}_1",
                    ServiceId = s.Id,
                    Label = $"1 {s.Name}",
                    VisitedOrigins = new List<string> { s.Url }
                }).ToList()
            };
            SaveState(initial);
            return initial;
        }
        try
        {
            return ParseStateJson(File.ReadAllText(AppPaths.StateFile));
        }
        catch
        {
            return new AppState { Services = DefaultCatalog.DefaultServices };
        }
    }

    public static void SaveState(AppState state)
    {
        AppPaths.EnsureDirs();
        File.WriteAllText(AppPaths.StateFile, SerializeStateJson(state, indented: false));
    }

    public static string SerializeStateJson(AppState state, bool indented = true)
    {
        var root = new JsonObject
        {
            ["activeAccountId"] = state.ActiveAccountId
        };

        var svcArr = new JsonArray();
        foreach (var s in state.Services)
        {
            svcArr.Add(new JsonObject
            {
                ["id"] = s.Id,
                ["name"] = s.Name,
                ["url"] = s.Url,
                ["category"] = s.Category.ToString(),
                ["badgeColorHex"] = s.BadgeColorHex,
                ["isCustom"] = s.IsCustom
            });
        }
        root["services"] = svcArr;

        var accArr = new JsonArray();
        foreach (var a in state.Accounts)
        {
            var originsArr = new JsonArray();
            foreach (var o in a.VisitedOrigins) originsArr.Add(o);

            var cArr = new JsonArray();
            foreach (var c in a.Cookies)
            {
                cArr.Add(new JsonObject
                {
                    ["url"] = c.Url,
                    ["domain"] = c.Domain,
                    ["name"] = c.Name,
                    ["value"] = c.Value,
                    ["path"] = c.Path
                });
            }

            var accObj = new JsonObject
            {
                ["id"] = a.Id,
                ["serviceId"] = a.ServiceId,
                ["label"] = a.Label,
                ["isFavorite"] = a.IsFavorite,
                ["visitedOrigins"] = originsArr,
                ["cookies"] = cArr
            };
            if (!string.IsNullOrWhiteSpace(a.CustomProxy)) accObj["customProxy"] = a.CustomProxy;
            accArr.Add(accObj);
        }
        root["accounts"] = accArr;

        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = indented });
    }

    public static AppState ParseStateJson(string rawJson)
    {
        var root = JsonNode.Parse(rawJson)?.AsObject() ?? new JsonObject();
        var services = new List<ServiceDef>();
        if (root["services"] is JsonArray svcArr)
        {
            foreach (var node in svcArr)
            {
                if (node is not JsonObject o) continue;
                Enum.TryParse<ServiceCategory>(o["category"]?.GetValue<string>() ?? "AI", out var cat);
                services.Add(new ServiceDef
                {
                    Id = o["id"]?.GetValue<string>() ?? "",
                    Name = o["name"]?.GetValue<string>() ?? "",
                    Url = o["url"]?.GetValue<string>() ?? "",
                    Category = cat,
                    BadgeColorHex = o["badgeColorHex"]?.GetValue<long>() ?? 0xFF3B82F6,
                    IsCustom = o["isCustom"]?.GetValue<bool>() ?? false
                });
            }
        }
        var mergedServices = services.Concat(DefaultCatalog.DefaultServices).GroupBy(x => x.Id).Select(g => g.First()).ToList();

        var accounts = new List<AccountSlot>();
        if (root["accounts"] is JsonArray accArr)
        {
            foreach (var node in accArr)
            {
                if (node is not JsonObject o) continue;
                var origins = new List<string>();
                if (o["visitedOrigins"] is JsonArray oa)
                    foreach (var x in oa) if (x != null) origins.Add(x.GetValue<string>());

                var cookies = new List<CookieEntry>();
                if (o["cookies"] is JsonArray ca)
                {
                    foreach (var cn in ca)
                    {
                        if (cn is not JsonObject co) continue;
                        cookies.Add(new CookieEntry
                        {
                            Url = co["url"]?.GetValue<string>() ?? "",
                            Domain = co["domain"]?.GetValue<string>() ?? "",
                            Name = co["name"]?.GetValue<string>() ?? "",
                            Value = co["value"]?.GetValue<string>() ?? "",
                            Path = co["path"]?.GetValue<string>() ?? "/"
                        });
                    }
                }
                accounts.Add(new AccountSlot
                {
                    Id = o["id"]?.GetValue<string>() ?? Guid.NewGuid().ToString(),
                    ServiceId = o["serviceId"]?.GetValue<string>() ?? "",
                    Label = o["label"]?.GetValue<string>() ?? "",
                    IsFavorite = o["isFavorite"]?.GetValue<bool>() ?? false,
                    VisitedOrigins = origins,
                    Cookies = cookies,
                    CustomProxy = o["customProxy"]?.GetValue<string>() ?? ""
                });
            }
        }
        return new AppState
        {
            Services = mergedServices,
            Accounts = accounts,
            ActiveAccountId = root["activeAccountId"]?.GetValue<string>()
        };
    }

    public static AppState ImportSyncJson(string rawJson, AppState current)
    {
        var imported = ParseStateJson(rawJson);
        var mergedServices = current.Services.Concat(imported.Services).GroupBy(x => x.Id).Select(g => g.First()).ToList();
        var byId = current.Accounts.ToDictionary(a => a.Id);

        foreach (var acc in imported.Accounts)
        {
            if (!byId.TryGetValue(acc.Id, out var existing))
            {
                byId[acc.Id] = acc;
            }
            else
            {
                existing.IsFavorite = existing.IsFavorite || acc.IsFavorite;
                existing.Cookies = MergeCookies(existing.Cookies, acc.Cookies);
                existing.VisitedOrigins = existing.VisitedOrigins.Concat(acc.VisitedOrigins).Distinct().ToList();
            }
        }
        var next = new AppState { Services = mergedServices, Accounts = byId.Values.ToList(), ActiveAccountId = current.ActiveAccountId };
        SaveState(next);
        return next;
    }

    public static List<CookieEntry> ParseImportedCookies(string raw, string fallbackUrl)
    {
        var t = raw.Trim();
        var list = new List<CookieEntry>();
        if (string.IsNullOrEmpty(t)) return list;

        if (t.StartsWith("[") || t.StartsWith("{"))
        {
            var node = JsonNode.Parse(t);
            var arr = node as JsonArray ?? (node?["cookies"] as JsonArray);
            if (arr != null)
            {
                foreach (var item in arr)
                {
                    if (item is not JsonObject o) continue;
                    var name = o["name"]?.GetValue<string>() ?? "";
                    var val = o["value"]?.GetValue<string>() ?? "";
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    var dom = o["domain"]?.GetValue<string>() ?? ExtractHost(fallbackUrl);
                    var url = o["url"]?.GetValue<string>() ?? $"https://{dom.TrimStart('.')}";
                    var path = o["path"]?.GetValue<string>() ?? "/";
                    list.Add(new CookieEntry { Url = url, Domain = dom, Name = name, Value = val, Path = path });
                }
            }
        }
        else
        {
            foreach (var line in t.Split('\n'))
            {
                var l = line.Trim();
                if (string.IsNullOrEmpty(l) || l.StartsWith("#")) continue;
                var parts = l.Split('\t');
                if (parts.Length >= 7 && !string.IsNullOrWhiteSpace(parts[5]))
                {
                    var dom = parts[0].Trim();
                    list.Add(new CookieEntry
                    {
                        Url = $"https://{dom.TrimStart('.')}",
                        Domain = dom,
                        Path = string.IsNullOrWhiteSpace(parts[2]) ? "/" : parts[2].Trim(),
                        Name = parts[5].Trim(),
                        Value = parts[6].Trim()
                    });
                }
            }
        }
        return list;
    }

    public static string ExportAccountCookiesJson(AccountSlot acc)
    {
        var arr = new JsonArray();
        foreach (var c in acc.Cookies)
        {
            arr.Add(new JsonObject
            {
                ["url"] = c.Url,
                ["domain"] = c.Domain,
                ["name"] = c.Name,
                ["value"] = c.Value,
                ["path"] = c.Path
            });
        }
        return arr.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    public static List<CookieEntry> MergeCookies(List<CookieEntry> oldList, List<CookieEntry> newList)
    {
        var dict = new Dictionary<string, CookieEntry>();
        foreach (var c in oldList) dict[$"{c.Domain}|{c.Name}"] = c;
        foreach (var c in newList) dict[$"{c.Domain}|{c.Name}"] = c;
        return dict.Values.ToList();
    }

    public static string ExtractHost(string url)
    {
        try { return new Uri(url).Host; } catch { return url; }
    }
}

public static class SshEngine
{
    private static SshClient? _client;
    private static ForwardedPortDynamic? _portFwd;
    public static int LocalPort { get; private set; }
    public static bool IsRunning => _client != null && _client.IsConnected && LocalPort > 0;
    public static string StatusText { get; private set; } = "Terputus";

    public static async Task<(bool Ok, string Msg)> ConnectAsync(NetSettings s)
    {
        Disconnect();
        if (string.IsNullOrWhiteSpace(s.SshHost) || string.IsNullOrWhiteSpace(s.SshUser))
            return (false, "Host & Username SSH wajib diisi");

        return await Task.Run(() =>
        {
            try
            {
                StatusText = $"Menghubungkan ke {s.SshHost}...";
                var auth = new PasswordAuthenticationMethod(s.SshUser.Trim(), s.SshPass);
                var conn = new ConnectionInfo(s.SshHost.Trim(), s.SshPort, s.SshUser.Trim(), auth)
                {
                    Timeout = TimeSpan.FromSeconds(15)
                };
                var client = new SshClient(conn) { KeepAliveInterval = TimeSpan.FromSeconds(15) };
                client.Connect();

                var listener = new TcpListener(IPAddress.Loopback, 0);
                listener.Start();
                uint freePort = (uint)((IPEndPoint)listener.LocalEndpoint).Port;
                listener.Stop();

                var fwd = new ForwardedPortDynamic("127.0.0.1", freePort);
                client.AddForwardedPort(fwd);
                fwd.Start();

                _client = client;
                _portFwd = fwd;
                LocalPort = (int)freePort;
                StatusText = $"Terhubung (127.0.0.1:{LocalPort})";
                return (true, "SSH Terhubung!");
            }
            catch (Exception ex)
            {
                Disconnect();
                StatusText = $"Gagal: {ex.Message}";
                return (false, ex.Message);
            }
        });
    }

    public static void Disconnect()
    {
        LocalPort = 0;
        try { _portFwd?.Stop(); _portFwd?.Dispose(); } catch { }
        _portFwd = null;
        try { if (_client?.IsConnected == true) _client.Disconnect(); _client?.Dispose(); } catch { }
        _client = null;
        StatusText = "Terputus";
    }
}

public static class NetVault
{
    public static NetSettings Load()
    {
        AppPaths.EnsureDirs();
        if (!File.Exists(AppPaths.NetFile)) return new NetSettings();
        try { return JsonSerializer.Deserialize<NetSettings>(File.ReadAllText(AppPaths.NetFile)) ?? new NetSettings(); }
        catch { return new NetSettings(); }
    }

    public static void Save(NetSettings s)
    {
        AppPaths.EnsureDirs();
        File.WriteAllText(AppPaths.NetFile, JsonSerializer.Serialize(s));
    }

    public static string? ResolveProxyServerArg(NetSettings s, string customSlotProxy)
    {
        if (!string.IsNullOrWhiteSpace(customSlotProxy)) return customSlotProxy.Trim();
        return s.Mode switch
        {
            TunnelMode.DIRECT => null,
            TunnelMode.PROXY => string.IsNullOrWhiteSpace(s.ProxyHost) ? null : $"{(s.ProxyType == "SOCKS5" ? "socks5" : "http")}://{s.ProxyHost.Trim()}:{s.ProxyPort}",
            TunnelMode.SSH => SshEngine.IsRunning ? $"socks5://127.0.0.1:{SshEngine.LocalPort}" : (s.StrictLock ? "socks5://127.0.0.1:9" : null),
            _ => null
        };
    }

    public static async Task<IpStatus> FetchIpAsync(NetSettings s, string customProxy = "")
    {
        var proxyArg = ResolveProxyServerArg(s, customProxy);
        if (proxyArg == "socks5://127.0.0.1:9")
            return new IpStatus { Error = "SSH belum terhubung" };

        var handler = new SocketsHttpHandler();
        if (!string.IsNullOrWhiteSpace(proxyArg))
            handler.Proxy = new WebProxy(proxyArg);
        else
            handler.UseProxy = false;

        using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(8) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("OnepisuDesktop/1.0");

        try
        {
            var json = await http.GetStringAsync("https://ipwho.is/");
            var obj = JsonNode.Parse(json)?.AsObject();
            if (obj != null && obj["ip"] != null)
            {
                return new IpStatus
                {
                    Ip = obj["ip"]?.GetValue<string>() ?? "",
                    Country = obj["country"]?.GetValue<string>() ?? "",
                    CountryCode = obj["country_code"]?.GetValue<string>() ?? ""
                };
            }
        }
        catch { }

        try
        {
            var json = await http.GetStringAsync("https://ipinfo.io/json");
            var obj = JsonNode.Parse(json)?.AsObject();
            var cc = obj?["country"]?.GetValue<string>() ?? "";
            return new IpStatus
            {
                Ip = obj?["ip"]?.GetValue<string>() ?? "",
                Country = cc,
                CountryCode = cc
            };
        }
        catch
        {
            return new IpStatus { Error = "Gagal cek IP" };
        }
    }

    public static (string Tz, int OffsetMin, string Lang) TimezoneForCountry(string cc) => cc.Trim().ToUpperInvariant() switch
    {
        "CA" => ("America/Toronto", 300, "en-CA"),
        "US" => ("America/New_York", 300, "en-US"),
        "SG" => ("Asia/Singapore", -480, "en-SG"),
        "JP" => ("Asia/Tokyo", -540, "ja-JP"),
        "AU" => ("Australia/Sydney", -600, "en-AU"),
        "GB" or "UK" => ("Europe/London", 0, "en-GB"),
        _ => ("America/New_York", 300, "en-US")
    };
}

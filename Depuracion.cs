using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IGP_Soft;

internal static class DepuracionNavegador
{
    public const string ArchivoPuerto = "IGP_Soft.puerto.txt";

    private const string ElegirCampo =
        "(function(){var a=document.activeElement;if(a&&a!==document.body&&a!==document.documentElement)return;" +
        "var e=document.querySelector('input:not([type=hidden]):not([disabled]):not([readonly]),textarea,[contenteditable=\"true\"]');if(e)e.focus();})()";

    public static int PuertoLibre()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int p = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return p;
    }

    public static void GuardarPuerto(string perfil, int puerto)
    {
        try { File.WriteAllText(Path.Combine(perfil, ArchivoPuerto), puerto.ToString()); }
        catch { }
    }

    public static int? Puerto(string perfil)
    {
        try { return int.TryParse(File.ReadAllText(Path.Combine(perfil, ArchivoPuerto)).Trim(), out int p) && p > 0 ? p : null; }
        catch { return null; }
    }

    public static IEnumerable<string> Partes(string texto)
    {
        var sb = new StringBuilder();
        foreach (char c in texto)
        {
            if (c == '\r') continue;
            if (c is '\t' or '\n')
            {
                if (sb.Length > 0) yield return sb.ToString();
                sb.Clear();
                yield return c.ToString();
            }
            else sb.Append(c);
        }
        if (sb.Length > 0) yield return sb.ToString();
    }

    internal static bool Coincide(string? tituloPagina, string? urlPagina, string tituloVentana, string? url)
    {
        if (!string.IsNullOrWhiteSpace(tituloPagina) && tituloVentana.StartsWith(tituloPagina.Trim(), StringComparison.Ordinal)) return true;
        return url is not null && urlPagina is not null && string.Equals(urlPagina.TrimEnd('/'), url.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<bool> Escribir(BrowserFamily familia, string perfil, string tituloVentana, string? url, string texto)
    {
        if (Puerto(perfil) is not int puerto) return false;
        try
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            return familia == BrowserFamily.Chromium
                ? await Chromium(puerto, tituloVentana, url, texto, limite.Token).ConfigureAwait(false)
                : await Firefox(puerto, tituloVentana, url, texto, limite.Token).ConfigureAwait(false);
        }
        catch { return false; }
    }

    private static async Task<bool> Chromium(int puerto, string tituloVentana, string? url, string texto, CancellationToken ct)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        JsonArray? paginas = JsonNode.Parse(await http.GetStringAsync($"http://127.0.0.1:{puerto}/json/list", ct).ConfigureAwait(false)) as JsonArray;
        string? ws = paginas?.OfType<JsonObject>()
            .Where(p => (string?)p["type"] == "page")
            .FirstOrDefault(p => Coincide((string?)p["title"], (string?)p["url"], tituloVentana, url))?["webSocketDebuggerUrl"]?.GetValue<string>();
        if (ws is null) return false;
        await using var c = await Canal.Abrir(new Uri(ws), ct).ConfigureAwait(false);
        await c.Pedir("Emulation.setFocusEmulationEnabled", new JsonObject { ["enabled"] = true }, ct).ConfigureAwait(false);
        await c.Pedir("Runtime.evaluate", new JsonObject { ["expression"] = ElegirCampo }, ct).ConfigureAwait(false);
        foreach (string parte in Partes(texto))
        {
            if (parte is "\t" or "\n")
            {
                bool tab = parte == "\t";
                var tecla = new JsonObject
                {
                    ["type"] = "keyDown", ["key"] = tab ? "Tab" : "Enter", ["code"] = tab ? "Tab" : "Enter",
                    ["windowsVirtualKeyCode"] = tab ? 9 : 13, ["nativeVirtualKeyCode"] = tab ? 9 : 13,
                };
                if (!tab) tecla["text"] = "\r";
                await c.Pedir("Input.dispatchKeyEvent", tecla, ct).ConfigureAwait(false);
                var suelta = tecla.DeepClone().AsObject();
                suelta["type"] = "keyUp";
                suelta.Remove("text");
                await c.Pedir("Input.dispatchKeyEvent", suelta, ct).ConfigureAwait(false);
            }
            else await c.Pedir("Input.insertText", new JsonObject { ["text"] = parte }, ct).ConfigureAwait(false);
        }
        return true;
    }

    private static async Task<bool> Firefox(int puerto, string tituloVentana, string? url, string texto, CancellationToken ct)
    {
        await using var c = await Canal.Abrir(new Uri($"ws://127.0.0.1:{puerto}/session"), ct).ConfigureAwait(false);
        await c.Pedir("session.new", new JsonObject { ["capabilities"] = new JsonObject() }, ct).ConfigureAwait(false);
        try
        {
            JsonNode? arbol = await c.Pedir("browsingContext.getTree", new JsonObject { ["maxDepth"] = 0 }, ct).ConfigureAwait(false);
            string? contexto = null;
            foreach (JsonObject ctx in (arbol?["contexts"] as JsonArray)?.OfType<JsonObject>() ?? Enumerable.Empty<JsonObject>())
            {
                string id = (string)ctx["context"]!;
                JsonNode? r = await c.Pedir("script.evaluate", new JsonObject
                {
                    ["expression"] = "document.title", ["awaitPromise"] = false, ["target"] = new JsonObject { ["context"] = id },
                }, ct).ConfigureAwait(false);
                if (Coincide((string?)r?["result"]?["value"], (string?)ctx["url"], tituloVentana, url)) { contexto = id; break; }
            }
            if (contexto is null) return false;
            await c.Pedir("script.evaluate", new JsonObject
            {
                ["expression"] = ElegirCampo, ["awaitPromise"] = false, ["target"] = new JsonObject { ["context"] = contexto },
            }, ct).ConfigureAwait(false);
            var acciones = new JsonArray();
            foreach (string parte in Partes(texto))
            {
                IEnumerable<string> teclas = parte switch
                {
                    "\t" => new[] { "" },
                    "\n" => new[] { "" },
                    _ => System.Globalization.StringInfo.GetTextElementEnumerator(parte) is var e ? Elementos(e) : Array.Empty<string>(),
                };
                foreach (string t in teclas)
                {
                    acciones.Add(new JsonObject { ["type"] = "keyDown", ["value"] = t });
                    acciones.Add(new JsonObject { ["type"] = "keyUp", ["value"] = t });
                }
            }
            await c.Pedir("input.performActions", new JsonObject
            {
                ["context"] = contexto,
                ["actions"] = new JsonArray { new JsonObject { ["type"] = "key", ["id"] = "teclado", ["actions"] = acciones } },
            }, ct).ConfigureAwait(false);
            return true;
        }
        finally
        {
            try { await c.Pedir("session.end", new JsonObject(), ct).ConfigureAwait(false); }
            catch { }
        }
    }

    private static IEnumerable<string> Elementos(System.Globalization.TextElementEnumerator e)
    {
        while (e.MoveNext()) yield return e.GetTextElement();
    }

    private sealed class Canal : IAsyncDisposable
    {
        private readonly ClientWebSocket _ws = new();
        private int _id;

        public static async Task<Canal> Abrir(Uri uri, CancellationToken ct)
        {
            var c = new Canal();
            await c._ws.ConnectAsync(uri, ct).ConfigureAwait(false);
            return c;
        }

        public async Task<JsonNode?> Pedir(string metodo, JsonObject parametros, CancellationToken ct)
        {
            int id = ++_id;
            var msg = new JsonObject { ["id"] = id, ["method"] = metodo, ["params"] = parametros };
            await _ws.SendAsync(Encoding.UTF8.GetBytes(msg.ToJsonString()), WebSocketMessageType.Text, true, ct).ConfigureAwait(false);
            var buf = new byte[64 * 1024];
            while (true)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult r;
                do
                {
                    r = await _ws.ReceiveAsync(buf, ct).ConfigureAwait(false);
                    if (r.MessageType == WebSocketMessageType.Close) throw new IOException("cerrado");
                    ms.Write(buf, 0, r.Count);
                } while (!r.EndOfMessage);
                if (JsonNode.Parse(ms.ToArray()) is not JsonObject o || o["id"]?.GetValue<int>() != id) continue;
                if (o["error"] is JsonNode error) throw new IOException(error.ToJsonString());
                return o["result"];
            }
        }

        public async ValueTask DisposeAsync()
        {
            try { await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None).ConfigureAwait(false); }
            catch { }
            _ws.Dispose();
        }
    }
}

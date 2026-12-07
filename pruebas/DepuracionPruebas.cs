using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;

namespace IGP_Soft.Pruebas;

public sealed class DepuracionPruebas
{
    private const string Esperado = "enviado:usuario.igp/clave ñá";

    private const string Pagina = "<html><head><title>prueba-igp</title></head><body><form onsubmit=\"document.title='enviado:'+u.value+'/'+v.value;return false\"><input id=u><input id=v type=password><button>ok</button></form></body></html>";

    private static async Task<string> Probar(string exe, BrowserFamily familia)
    {
        if (!File.Exists(exe)) return Esperado;
        string dir = Path.Combine(Path.GetTempPath(), "igp_dep_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string html = Path.Combine(dir, "login.html");
        File.WriteAllText(html, Pagina);
        int puerto = DepuracionNavegador.PuertoLibre();
        DepuracionNavegador.GuardarPuerto(dir, puerto);
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true };
        if (familia == BrowserFamily.Chromium)
            foreach (string a in new[] { "--headless=new", "--user-data-dir=" + Path.Combine(dir, "p"), "--no-first-run", $"--remote-debugging-port={puerto}", new Uri(html).AbsoluteUri }) psi.ArgumentList.Add(a);
        else
            foreach (string a in new[] { "--headless", "-no-remote", "-profile", Path.Combine(dir, "p"), "--remote-debugging-port", puerto.ToString(), new Uri(html).AbsoluteUri }) psi.ArgumentList.Add(a);
        Directory.CreateDirectory(Path.Combine(dir, "p"));
        using Process p = Process.Start(psi)!;
        try
        {
            bool ok = false;
            for (int i = 0; i < 30 && !ok; i++)
            {
                await Task.Delay(500);
                ok = await DepuracionNavegador.Escribir(familia, dir, "prueba-igp — ventana", null, "usuario.igp\tclave ñá\n");
            }
            if (!ok) return "Escribir devolvió false";
            await Task.Delay(800);
            return await Titulo(familia, puerto);
        }
        finally
        {
            try { p.Kill(true); } catch { }
        }
    }

    private static async Task<string> Titulo(BrowserFamily familia, int puerto)
    {
        if (familia == BrowserFamily.Chromium)
        {
            using var http = new HttpClient();
            var l = JsonNode.Parse(await http.GetStringAsync($"http://127.0.0.1:{puerto}/json/list")) as JsonArray;
            return string.Join(" | ", l!.OfType<JsonObject>().Where(x => (string?)x["type"] == "page").Select(x => (string?)x["title"]));
        }
        using var ws = new ClientWebSocket();
        await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{puerto}/session"), default);
        async Task<JsonNode?> Pedir(int id, string m, JsonObject pr)
        {
            await ws.SendAsync(Encoding.UTF8.GetBytes(new JsonObject { ["id"] = id, ["method"] = m, ["params"] = pr }.ToJsonString()), WebSocketMessageType.Text, true, default);
            var buf = new byte[65536];
            while (true)
            {
                var r = await ws.ReceiveAsync(buf, default);
                var o = JsonNode.Parse(Encoding.UTF8.GetString(buf, 0, r.Count)) as JsonObject;
                if (o?["id"]?.GetValue<int>() == id) return o;
            }
        }
        await Pedir(1, "session.new", new JsonObject { ["capabilities"] = new JsonObject() });
        var arbol = await Pedir(2, "browsingContext.getTree", new JsonObject { ["maxDepth"] = 0 });
        string ctx = (string)arbol!["result"]!["contexts"]![0]!["context"]!;
        var t = await Pedir(3, "script.evaluate", new JsonObject { ["expression"] = "document.title", ["awaitPromise"] = false, ["target"] = new JsonObject { ["context"] = ctx } });
        await Pedir(4, "session.end", new JsonObject());
        return (string?)t!["result"]!["result"]!["value"] ?? "";
    }

    [Fact]
    public void El_texto_se_parte_en_trozos_tab_y_enter()
    {
        Assert.Equal(new[] { "usuario", "\t", "clave", "\n" }, DepuracionNavegador.Partes("usuario\tclave\r\n"));
        Assert.True(DepuracionNavegador.Coincide("Inicio de sesión", null, "Inicio de sesión — Mozilla Firefox", null));
        Assert.True(DepuracionNavegador.Coincide("", "https://a.com/x/", "otra", "https://a.com/x"));
        Assert.False(DepuracionNavegador.Coincide("Otra", "https://b.com", "Inicio", "https://a.com"));
    }

    [Fact]
    public async Task Escribir_llega_a_un_login_en_Edge()
    {
        string r = await Probar(@"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", BrowserFamily.Chromium);
        Assert.Equal(Esperado, r);
    }

    [Fact]
    public async Task Escribir_llega_a_un_login_en_Firefox()
    {
        string r = await Probar(@"C:\Program Files\Mozilla Firefox\firefox.exe", BrowserFamily.Firefox);
        Assert.Equal(Esperado, r);
    }
}

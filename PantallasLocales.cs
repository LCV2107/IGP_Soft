using System.Threading;

namespace IGP_Soft;

internal sealed class PantallasLocales : IPantallas, IDisposable
{
    private const string OrderKey = "ordenMonitores";

    private readonly Icon? _icon;
    private readonly SynchronizationContext _ui;
    private readonly List<PantallaMonitor> _pantallas = new();
    private readonly HashSet<string> _openedUrls = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _excludedDevices = new();
    private readonly Dictionary<string, DisplaySurface> _surfaces = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Form> _identifyForms = new();
    private readonly List<Task<LaunchedWindow?>> _pendingLaunches = new();
    private readonly Dictionary<string, List<Task>> _windowTasks = new(StringComparer.OrdinalIgnoreCase);
    private readonly System.Windows.Forms.Timer _guard = new() { Interval = 1500 };
    private readonly System.Windows.Forms.Timer _maintenance = new() { Interval = 5000 };
    private List<MonitorInfo> _monitors = new();
    private List<string> _physicalOrder = new();
    private bool _skipPrimary;
    private bool _skipPrimaryTouched;
    private bool _applyingProfile;
    private bool _disposed;
    private DateTime _lastReload = DateTime.Now;
    private long _seq;

    public PantallasLocales(Icon? icon)
    {
        _icon = icon;
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        Browsers = BrowserLocator.InstalledAll();
        string? want = Config.Get("browser") ?? BrowserLocator.DefaultName();
        Browser = Browsers.FirstOrDefault(b => b.Name.Equals(want, StringComparison.OrdinalIgnoreCase))
                  ?? Browsers.FirstOrDefault();
    }

    public event Action? SurfaceShown;
    public event Action? ZoneOpened;
    public event Action<Resultado>? Aviso;
    public event Action<EstadoPantallas>? Cambio;

    public List<Browser> Browsers { get; }
    public Browser? Browser { get; private set; }
    public IReadOnlyList<PantallaMonitor> Monitores => _pantallas;
    public bool SkipPrimary => _skipPrimary;
    public bool SessionReady { get; set; }
    public bool IsIdentifying => _identifyForms.Any(f => !f.IsDisposed);
    public int OpenCount => _pantallas.Sum(t => t.Segments.Count(s => s.Launched is not null));
    public int ZoneCount => _pantallas.Where(t => !t.Excluded).Sum(t => t.Usable.Count());
    public bool AnyBusy => _pantallas.Any(t => t.Segments.Any(s => s.Launched is not null || s.Pending is not null));
    public bool IsOpen(string url) => _openedUrls.Contains(url);

    public EstadoPantallas Estado => new(
        _seq, Environment.MachineName, Browser?.Name, Browsers.Select(b => b.Name).ToList(), _skipPrimary, HasCustomNumbering(),
        _pantallas.Select(EstadoPantallas.MonitorDesde).ToList(), LinkStore.Links.ToList(), ProfileStore.Items.ToList());

    public void Refresh() => Notify();

    public void Start()
    {
        Profiles.CleanupOld();
        ReloadMonitors();
        _guard.Tick += (_, _) =>
        {
            CheckClosedWindows();
            EnforceWindows();
            VigilarVideos();
            RevisarVistas();
            CapturarEnlaces();
            foreach (DisplaySurface surface in _surfaces.Values)
                if (!surface.IsDisposed) surface.BarrasAlFrente();
        };
        _guard.Start();
        _maintenance.Tick += (_, _) =>
        {
            int hours = Profiles.ReloadHours;
            if (hours > 0 && DateTime.Now - _lastReload >= TimeSpan.FromHours(hours)) ReloadAll();
            RevisarVideos();
        };
        _maintenance.Start();
        WindowWatcher.Start(OnWindowMoved);
        AssetStore.Moved += OnAssetsMoved;
        TecladoWeb.Iniciar(NavegarConTeclado);
        FondoZonas.Cambio += AplicarFondo;
    }

    private void AplicarFondo()
    {
        Color c = FondoZonas.Color;
        foreach (DisplaySurface surface in _surfaces.Values.Where(s => !s.IsDisposed))
        {
            surface.BackColor = c;
            surface.Invalidate();
        }
        foreach (Segment s in _pantallas.SelectMany(p => p.Segments))
            if (s.Launched?.Tag is VisorImagen v && !v.IsDisposed)
            {
                v.BackColor = c;
                v.Invalidate();
            }
    }

    private bool _vistaCambiada;

    private void RevisarVistas()
    {
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Segments)
                if (s.Launched is { PaginaImagen: true, Closed: false } w &&
                    Encuadre.LeerTitulo(WindowManager.Titulo(w.Hwnd)) is { } v && v != w.VistaPagina)
                {
                    w.VistaPagina = v;
                    _vistaCambiada = true;
                }
        if (!_vistaCambiada) return;
        _vistaCambiada = false;
        Notify();
        SaveLastSession();
    }

    public Task<Resultado> VistaImagen(string monitor, int zona, string accion)
    {
        if (!Encuadre.EsAccion(accion)) return Task.FromResult(Resultado.Falla("accion_no_valida"));
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        if (seg.Launched?.Tag is VisorImagen visor)
        {
            visor.Aplicar(accion);
            return Ok();
        }
        if (seg.Launched is { PaginaImagen: true } w && seg.Link is { } link)
        {
            VistaImagen nueva = Encuadre.AplicarSinMedidas(w.VistaPagina ?? IGP_Soft.VistaImagen.Encajada, accion);
            _ = OpenAsync(t, seg, link, quiet: true, vista: IGP_Soft.VistaImagen.ParaGuardar(nueva));
            return Ok();
        }
        return Task.FromResult(Resultado.Falla("no_es_imagen"));
    }

    private void AplicarVista(Segment s, VistaImagen? vista)
    {
        if (s.Launched?.Tag is VisorImagen visor) visor.Fijar(vista ?? IGP_Soft.VistaImagen.Encajada);
        else if (s.Launched is null) s.VistaPedida = vista;
    }

    private bool NavegarConTeclado(string accion)
    {
        if (_disposed) return false;
        IntPtr activa = NativeMethods.GetForegroundWindow();
        if (activa == IntPtr.Zero) return false;
        foreach (PantallaMonitor t in _pantallas)
        {
            bool superficie = _surfaces.TryGetValue(t.Device, out DisplaySurface? s) && !s.IsDisposed && s.IsHandleCreated && s.Handle == activa;
            Segment? seg = superficie
                ? SegmentAt(t, Cursor.Position)
                : t.Usable.FirstOrDefault(x => x.Launched is { } w && w.Hwnd == activa);
            if (seg is not null) return Navegar(seg, accion);
            if (superficie) return false;
        }
        return false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        TecladoWeb.Detener();
        FondoZonas.Cambio -= AplicarFondo;
        _guard.Stop();
        _maintenance.Stop();
        WindowWatcher.Stop();
        AssetStore.Moved -= OnAssetsMoved;
        CloseIdentifyForms();
        CloseAllSurfaces();
        CloseInFlightLaunches();
        _disposed = true;
        _guard.Dispose();
        _maintenance.Dispose();
    }

    private void Notify()
    {
        if (_disposed) return;
        _seq++;
        foreach (PantallaMonitor t in _pantallas)
        {
            if (!_surfaces.TryGetValue(t.Device, out DisplaySurface? surface) || surface.IsDisposed) continue;
            surface.SetBarras(t.Bloqueado ? new() : Barras(t));
            if (!t.Bloqueado) surface.SetContents(t.Usable.Where(s => s.Link is not null).Select(s => s.Link!.Titulo.TrimStart('▣', ' ')));
        }
        Cambio?.Invoke(Estado);
    }

    private void Avisar(Resultado r)
    {
        if (!_disposed && r.Mensaje is not null) Aviso?.Invoke(r);
    }

    public void SetBrowser(string name)
    {
        Browser? b = Browsers.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (b is null || ReferenceEquals(b, Browser)) return;
        Browser = b;
        Config.Set("browser", b.Name);
        Notify();
    }

    public void ReloadSettings()
    {
        Config.Reload();
        LinkStore.Load();
        ProfileStore.Load();
        if (Config.Get("browser") is { } want) SetBrowser(want);
        Notify();
    }

    public void SetSkipPrimary(bool value)
    {
        _skipPrimaryTouched = true;
        if (_skipPrimary == value) return;
        _skipPrimary = value;
        ApplySkipPrimary();
        SaveLastSession();
    }

    public void ReloadMonitors()
    {
        CloseIdentifyForms();

        List<MonitorInfo> current = MonitorGroups.Apply(MonitorEnumerator.GetOrdered());
        var currentDevices = current.Select(m => m.DeviceName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (PantallaMonitor missing in _pantallas.Where(t => !currentDevices.Contains(t.Device)).ToList())
            CloseTileWindows(missing, congeladas: true);

        var prev = new Dictionary<string, (GridLayout layout, List<(LinkDef? Link, LaunchedWindow? Win, object? Pending)> items, PantallaMonitor tile)>();
        foreach (PantallaMonitor t in _pantallas)
            prev[t.Device] = (t.Grid, t.Segments.Select(s => (s.Link, s.Launched, s.Pending)).ToList(), t);
        _pantallas.Clear();

        _monitors = SavedOrder(current);
        _physicalOrder = MonitorEnumerator.GetOrdered().Select(m => m.DeviceName).ToList();

        if (!_skipPrimaryTouched)
        {
            bool auto = _monitors.Count > LinkStore.Links.Count;
            if (auto != _skipPrimary)
            {
                _skipPrimary = auto;
                _skipPrimaryTouched = true;
            }
        }

        for (int i = 0; i < _monitors.Count; i++)
        {
            MonitorInfo m = _monitors[i];
            var tile = new PantallaMonitor(i + 1, m) { Excluded = _excludedDevices.Contains(m.DeviceName) };

            if (prev.TryGetValue(m.DeviceName, out var pv))
            {
                tile.Apply(pv.layout);
                for (int k = 0; k < tile.Segments.Count && k < pv.items.Count; k++)
                {
                    tile.Segments[k].Link = pv.items[k].Link;
                    tile.Segments[k].Launched = pv.items[k].Win;
                    tile.Segments[k].Pending = pv.items[k].Pending;
                    if (k < pv.tile.Segments.Count)
                    {
                        tile.Segments[k].Pestanas.AddRange(pv.tile.Segments[k].Pestanas);
                        tile.Segments[k].Activa = pv.tile.Segments[k].Activa;
                    }
                }
                tile.Bloqueado = pv.tile.Bloqueado;
                tile.GrillaProyectada = pv.tile.GrillaProyectada;
                tile.Congeladas.AddRange(pv.tile.Congeladas);
            }
            _pantallas.Add(tile);

            if (_surfaces.TryGetValue(m.DeviceName, out DisplaySurface? surface) && !surface.IsDisposed)
            {
                surface.Place(m);
                foreach (Segment s in tile.Segments)
                    if (s.Launched is not null)
                        WindowManager.Reposition(s.Launched, AreaOf(tile, s));
                foreach (Congelada c in tile.Congeladas)
                    WindowManager.Reposition(c.Win, c.Area);
            }
        }

        ApplySkipPrimary();
    }

    private static List<MonitorInfo> SavedOrder(List<MonitorInfo> current)
    {
        string[] saved = (Config.Get(OrderKey) ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
        var ordered = saved.Select(d => current.FirstOrDefault(m => m.DeviceName.Equals(d, StringComparison.OrdinalIgnoreCase)))
                           .OfType<MonitorInfo>().ToList();
        ordered.AddRange(current.Where(m => !ordered.Contains(m)));
        return ordered;
    }

    public void SwapNumbers(PantallaMonitor a, PantallaMonitor b)
    {
        (a.Number, b.Number) = (b.Number, a.Number);
        ApplyNumbering();
    }

    private void ApplyNumbering()
    {
        _pantallas.Sort((a, b) => a.Number.CompareTo(b.Number));
        _monitors = _pantallas.Select(t => t.Monitor).ToList();
        Config.Set(OrderKey, string.Join("|", _pantallas.Select(t => t.Device)));
        foreach (PantallaMonitor t in _pantallas)
            if (_surfaces.TryGetValue(t.Device, out DisplaySurface? surface) && !surface.IsDisposed)
                surface.Number = t.Number;
        Notify();
        SaveLastSession();
    }

    private static int NaturalIndex(MonitorInfo m, List<string> physical)
    {
        var members = m.Members ?? new[] { m };
        return members.Select(x => physical.FindIndex(d => d.Equals(x.DeviceName, StringComparison.OrdinalIgnoreCase)))
                      .Where(i => i >= 0).DefaultIfEmpty(99).Min();
    }

    private List<PantallaMonitor> NaturalOrder() =>
        _pantallas.OrderBy(t => NaturalIndex(t.Monitor, _physicalOrder)).ToList();

    public void ResetNumbering()
    {
        List<PantallaMonitor> natural = NaturalOrder();
        for (int i = 0; i < natural.Count; i++) natural[i].Number = i + 1;
        ApplyNumbering();
        Config.Set(OrderKey, "");
    }

    public bool HasCustomNumbering() => !string.IsNullOrEmpty(Config.Get(OrderKey)) &&
        !_pantallas.SequenceEqual(NaturalOrder());

    public List<MonitorInfo> PhysicalMonitors() => MonitorEnumerator.GetOrdered();

    public List<OpenWindow> ListOpenWindows() => WindowManager.ListOpenWindows();

    public static string SpecOf(OpenWindow w) => WindowManager.SpecOf(w);

    public void SeparateMonitors(PantallaMonitor tile)
    {
        if (!tile.Monitor.IsCombined) return;
        var members = MonitorGroups.MembersOf(tile.Device);
        SetGroups(MonitorGroups.Saved().Where(g => !g.SequenceEqual(members, StringComparer.OrdinalIgnoreCase)).ToList());
    }

    public void SetGroups(List<List<string>> groups)
    {
        MonitorGroups.Save(groups);
        ReloadMonitors();
        SaveLastSession();
    }

    private void SyncGroupsWith(LayoutProfile p)
    {
        var physical = MonitorEnumerator.GetOrdered().Select(m => m.DeviceName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var wanted = p.Monitors.Where(m => MonitorGroups.IsGroupName(m.Device))
                               .Select(m => MonitorGroups.MembersOf(m.Device).ToList())
                               .Where(g => g.All(physical.Contains))
                               .ToList();
        var current = MonitorGroups.Saved();
        string Key(IEnumerable<List<string>> gs) => string.Join(";", gs.Select(g => string.Join("+", g)).OrderBy(x => x));
        if (Key(wanted) == Key(current)) return;
        MonitorGroups.Save(wanted);
        ReloadMonitors();
    }

    public void CloseMonitor(PantallaMonitor tile)
    {
        if (!tile.Segments.Any(s => s.Busy)) return;
        CloseTileWindows(tile);
        SaveLastSession();
    }

    private void ApplySkipPrimary()
    {
        foreach (PantallaMonitor t in _pantallas)
        {
            if (!t.Monitor.IsPrimary) continue;
            if (_skipPrimary)
            {
                CloseTileWindows(t);
                t.Excluded = true;
                _excludedDevices.Add(t.Device);
            }
            else
            {
                t.Excluded = false;
                _excludedDevices.Remove(t.Device);
            }
        }
        Notify();
    }

    private void CheckClosedWindows()
    {
        bool cambio = false;
        foreach (PantallaMonitor t in _pantallas.ToList())
        {
            foreach (Segment s in t.Segments.ToList())
            {
                for (int i = s.Pestanas.Count - 1; i >= 0; i--)
                    if (i < s.Pestanas.Count && s.Pestanas[i].Win is { } pw && !NativeMethods.IsWindow(pw.Hwnd))
                    {
                        CerrarPestanaEn(t, s, i);
                        cambio = true;
                    }
                if (s.Launched is null || NativeMethods.IsWindow(s.Launched.Hwnd)) continue;

                LaunchedWindow w = s.Launched;
                s.Launched = null;
                if (s.Link is not null) { _openedUrls.Remove(s.Link.Url); s.Link = null; }
                Task.Run(() => WindowManager.Close(w));
                cambio = true;
            }
            foreach (Congelada c in t.Congeladas.ToList())
            {
                if (NativeMethods.IsWindow(c.Win.Hwnd)) continue;
                t.Congeladas.Remove(c);
                Task.Run(() => WindowManager.Close(c.Win));
                cambio = true;
            }
            CloseSurfaceIfEmpty(t);
        }
        if (cambio) Notify();
    }

    private void OnWindowMoved(IntPtr hwnd)
    {
        if (IsIdentifying) return;
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Segments)
                if (s.Launched is { } w && w.Hwnd == hwnd)
                {
                    WindowManager.Reposition(w, AreaOf(t, s));
                    return;
                }
        foreach (PantallaMonitor t in _pantallas)
            foreach (Congelada c in t.Congeladas)
                if (c.Win.Hwnd == hwnd)
                {
                    WindowManager.Reposition(c.Win, c.Area);
                    return;
                }
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Segments)
                foreach (Pestana p in s.Pestanas)
                    if (p.Win is { } w && w.Hwnd == hwnd)
                    {
                        WindowManager.Reposition(w, AreaOf(t, s));
                        return;
                    }
    }

    private void EnforceWindows()
    {
        if (IsIdentifying) return;
        foreach (PantallaMonitor t in _pantallas) EnforceTile(t);
    }

    private static void EnforceTile(PantallaMonitor t)
    {
        foreach (Segment s in t.Segments)
        {
            foreach (Pestana p in s.Pestanas)
                if (p.Win is not null && p.Win != s.Launched)
                {
                    p.Win.Hidden = true;
                    WindowManager.Reposition(p.Win, AreaOf(t, s));
                }
            if (s.Launched is null) continue;
            s.Launched.Hidden = t.Maximized is not null && s != t.Maximized;
            WindowManager.Reposition(s.Launched, AreaOf(t, s));
        }
        foreach (Congelada c in t.Congeladas)
        {
            c.Win.Hidden = c.Oculta;
            WindowManager.Reposition(c.Win, c.Area);
        }
    }

    public bool ReloadAll()
    {
        _lastReload = DateTime.Now;
        if (_pantallas.Any(t => t.Bloqueado)) return false;
        bool any = _pantallas.Any(t => t.Segments.Any(s => s.Launched is { Attached: false, Native: false }));
        if (!any) return false;
        _ = ReloadAllAsync();
        return true;
    }

    private async Task ReloadAllAsync()
    {
        LayoutProfile snapshot = Snapshot("recarga");
        CloseAllWindows();
        await Task.Delay(3500);
        if (!_disposed) ApplyProfile(snapshot);
    }

    private void RevisarVideos()
    {
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Usable)
            {
                if (s.Link is null || s.Launched is not { Closed: false, Native: false } w || !MediaWrapper.EsVideo(s.Link.Url)) continue;
                if (DateTime.Now - w.VideoRevisado < TimeSpan.FromMinutes(2)) continue;
                if (Tirones(WindowManager.Titulo(w.Hwnd)) is not { } m) continue;
                w.VideoRevisado = DateTime.Now;
                Diagnostico.Log($"Video con tirones en el monitor {t.Number}, zona {t.DisplayNumber(s)} («{s.Link.Titulo}»): {m.Perdidos} de {m.Cuadros + m.Perdidos} cuadros perdidos en 10 s, video de {m.Tamano}, zona de {s.Area.Width}x{s.Area.Height}");
            }
    }

    private readonly HashSet<(string Monitor, int Zona, string Url)> _videosReabiertos = new();

    private void VigilarVideos()
    {
        if (_disposed) return;
        DateTime ahora = DateTime.Now;
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Usable)
            {
                if (s.Link is not { } link || s.Launched is not { Closed: false, Native: false, Attached: false, VideoConfirmado: false } w) continue;
                if (!MediaWrapper.EsVideo(link.Url) || ahora - w.Abierta < TimeSpan.FromSeconds(8) || w.Hidden) continue;
                LecturaVideo? l = LeerVideo(WindowManager.Titulo(w.Hwnd));
                var clave = (t.Id, s.Index, link.Url);
                if (l is { Total: > 0 })
                {
                    w.VideoConfirmado = true;
                    if (_videosReabiertos.Remove(clave))
                        Diagnostico.Log($"Video con imagen después de reabrir: monitor {t.Number}, zona {t.DisplayNumber(s)} («{link.Titulo}»)");
                    continue;
                }
                if (l is { Oculto: true } or { Pausado: true, Error: 0 }) continue;

                w.VideoConfirmado = true;
                Diagnostico.Log($"Video sin imagen a los {(int)(ahora - w.Abierta).TotalSeconds} s: monitor {t.Number}, zona {t.DisplayNumber(s)} («{link.Titulo}») · " +
                    (l is null ? "la página del video no informó" : $"cuadros 0, estado {l.ReadyState}/{l.NetworkState}, error {l.Error}") + " · " + DatosVideo(t, s, w));
                if (_videosReabiertos.Add(clave))
                {
                    Diagnostico.Log("  se reabre la zona una vez");
                    _ = OpenAsync(t, s, link, quiet: true, vista: Vistas.De(s));
                    continue;
                }
                _videosReabiertos.Remove(clave);
                Diagnostico.Log("  sigue sin imagen después de reabrir: se deja como está");
                Avisar(new Resultado(false, "video_sin_imagen", "Video sin imagen",
                    $"El video «{link.Titulo}» del monitor {t.Number}, zona {t.DisplayNumber(s)}, no muestra imagen. " +
                    "Se reabrió una vez y sigue igual. Los detalles quedaron en el diagnóstico (Ajustes ▸ Abrir el diagnóstico).", Nivel.Aviso));
            }
    }

    private void AnotarVideoAbierto(PantallaMonitor t, Segment s, LaunchedWindow w)
    {
        if (s.Link is not { } link || !MediaWrapper.EsVideo(link.Url)) return;
        Diagnostico.Log($"Video abierto: monitor {t.Number}, zona {t.DisplayNumber(s)} («{link.Titulo}») · {DatosVideo(t, s, w)}");
    }

    private string DatosVideo(PantallaMonitor t, Segment s, LaunchedWindow w)
    {
        Rectangle zona = s.Area;
        string monitores = t.Monitor.Members is { Count: > 1 } miembros
            ? $"grupo de {miembros.Count} monitores, la zona toca {miembros.Count(m => new Rectangle(m.X, m.Y, m.Width, m.Height).IntersectsWith(zona))}: " +
              string.Join(", ", miembros.Select(m => $"{m.ShortName} {m.Width}x{m.Height} en {MonitorEnumerator.TarjetaDe(m.DeviceName)}"))
            : $"{t.Monitor.ShortName} {t.Monitor.Width}x{t.Monitor.Height} en {MonitorEnumerator.TarjetaDe(t.Monitor.DeviceName)}";
        int videos = _pantallas.Sum(p => p.Segments.Count(x => x.Link is not null && MediaWrapper.EsVideo(x.Link.Url) &&
            x.Launched is { Closed: false } o && string.Equals(o.ProfileDir, w.ProfileDir, StringComparison.OrdinalIgnoreCase)));
        string aceleracion = w.SinGpu ? "apagada (--disable-gpu)" : "encendida";
        string perfil = w.AceleracionEnPerfil switch { true => "encendida", false => "APAGADA", null => "sin dato" };
        return $"{Browser?.Name} {VersionNavegador()} pid {w.ProcessId} · perfil {Profiles.TipoDe(w.ProfileDir)}" +
               $"{(w.NavegadorYaAbierto ? ", navegador ya abierto" : ", navegador nuevo")} · aceleración {aceleracion}, en el perfil {perfil}" +
               $" · {videos} video(s) en el mismo navegador · zona {zona.Width}x{zona.Height} · {monitores}" +
               $" · IGPDesk {(Diagnostico.Controlador is { } c ? $"conectado ({c})" : "sin conexión")}";
    }

    private string? _versionNavegador;
    private string? _versionDe;

    private string VersionNavegador()
    {
        if (Browser is not { } b) return "";
        if (_versionDe != b.ExePath)
        {
            _versionDe = b.ExePath;
            try { _versionNavegador = System.Diagnostics.FileVersionInfo.GetVersionInfo(b.ExePath).ProductVersion; }
            catch { _versionNavegador = null; }
        }
        return _versionNavegador ?? "";
    }

    public static LecturaVideo? LeerVideo(string titulo)
    {
        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(titulo,
            @"IGP_Soft · (?:(oculto)|(pausado)|\d+ cuadros · \d+ perdidos · \d+x\d+) · total (\d+) · estado (\d)/(\d) · error (\d+)");
        if (!m.Success) return null;
        return new LecturaVideo(m.Groups[1].Success, m.Groups[2].Success, long.Parse(m.Groups[3].Value),
            int.Parse(m.Groups[4].Value), int.Parse(m.Groups[5].Value), int.Parse(m.Groups[6].Value));
    }

    public static (int Cuadros, int Perdidos, string Tamano)? Tirones(string titulo)
    {
        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(titulo, @"(\d+) cuadros · (\d+) perdidos · (\d+x\d+)");
        if (!m.Success) return null;
        int cuadros = int.Parse(m.Groups[1].Value), perdidos = int.Parse(m.Groups[2].Value);
        return perdidos * 10 >= cuadros + perdidos && perdidos >= 5 ? (cuadros, perdidos, m.Groups[3].Value) : null;
    }

    public static Bitmap? CaptureMonitor(MonitorInfo monitor, int width)
    {
        try
        {
            int tw = Math.Clamp(width, 80, 1920);
            int th = Math.Max(1, (int)(tw * (double)monitor.Height / monitor.Width));
            using var full = new Bitmap(monitor.Width, monitor.Height);
            using (Graphics gf = Graphics.FromImage(full))
                gf.CopyFromScreen(monitor.X, monitor.Y, 0, 0, new Size(monitor.Width, monitor.Height));
            var thumb = new Bitmap(tw, th);
            using (Graphics gt = Graphics.FromImage(thumb))
            {
                gt.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                gt.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                gt.DrawImage(full, new Rectangle(0, 0, tw, th));
            }
            return thumb;
        }
        catch { return null; }
    }

    public async Task<Resultado> OpenAsync(PantallaMonitor tile, Segment seg, LinkDef link, bool quiet = false, VistaImagen? vista = null)
    {
        bool isWindow = WindowManager.IsWindowSpec(link.Url);
        TipoDocumento documento = Documentos.Existe(link.Url) ? Documentos.Tipo(link.Url) : TipoDocumento.Ninguno;
        bool office = documento is TipoDocumento.PowerPoint or TipoDocumento.Word;
        if (tile.Excluded || seg.Disabled || seg.Pending is not null || (Browser is null && !isWindow && documento == TipoDocumento.Ninguno))
            return Resultado.Falla("no_disponible");

        if (_openedUrls.Contains(link.Url) && seg.Link?.Url != link.Url)
        {
            var r = new Resultado(false, "enlace_en_uso", "Enlace en uso", $"El enlace «{link.Titulo}» ya está abierto en otra zona.");
            Avisar(r);
            return r;
        }

        seg.VistaPedida = vista;
        if (tile.Bloqueado)
        {
            Congelar(tile, seg);
            OlvidarPestanas(seg);
            if (seg.Link is not null) _openedUrls.Remove(seg.Link.Url);
            seg.Link = link;
            _openedUrls.Add(link.Url);
            Notify();
            return Resultado.Bien;
        }

        if (seg.Launched is not null || seg.Link is not null) CloseSeg(tile, seg);

        DisplaySurface surface;
        try { surface = EnsureSurface(tile); }
        catch (Exception ex)
        {
            CloseSurfaceIfEmpty(tile);
            var r = new Resultado(false, "pantalla", "Error", $"No se pudo preparar la pantalla:\n{ex.Message}", Nivel.Error);
            Avisar(r);
            return r;
        }

        LaunchedWindow? image = null;
        if (documento == TipoDocumento.Pdf)
        {
            var token = new object();
            seg.Pending = token;
            seg.Link = link;
            _openedUrls.Add(link.Url);
            Notify();
            image = await Documentos.MostrarPdf(surface, link.Url, AreaOf(tile, seg));
            (PantallaMonitor? pt, Segment? ps) = FindPending(token);
            _openedUrls.Remove(link.Url);
            if (_disposed || pt is null || ps is null)
            {
                if (image is not null) NativeImage.Dispose(image);
                return Resultado.Falla("cancelada");
            }
            ps.Pending = null;
            ps.Link = null;
            (tile, seg) = (pt, ps);
            if (image is null && Browser is null)
            {
                Notify();
                CloseSurfaceIfEmpty(tile);
                var r = new Resultado(false, "pdf", "No se pudo abrir", quiet ? null : $"No se pudo leer el PDF «{link.Titulo}».", Nivel.Aviso);
                Avisar(r);
                return r;
            }
            if (image is not null) WindowManager.Reposition(image, AreaOf(tile, seg));
        }
        else if (!isWindow && !office && NativeImage.Supports(link.Url))
            image = NativeImage.Show(surface, link.Url, AreaOf(tile, seg), vista, () => _vistaCambiada = true);

        if (image is not null)
        {
            seg.Link = link;
            seg.Launched = image;
            _openedUrls.Add(link.Url);
            Notify();
            SaveLastSession();
            EnforceWindows();
            ZoneOpened?.Invoke();
            return Resultado.Bien;
        }

        if (office)
            return await AttachAsync(tile, seg, link, surface, quiet,
                (area, parent) => Documentos.AbrirOffice(link.Url, area, parent), "No se pudo abrir");
        return isWindow
            ? await AttachAsync(tile, seg, link, surface, quiet, (area, parent) => WindowManager.Attach(link.Url, area, parent), "No se pudo adjuntar")
            : await LaunchAsync(tile, seg, link, surface, quiet);
    }

    private async Task<Resultado> AttachAsync(PantallaMonitor tile, Segment seg, LinkDef link, DisplaySurface surface, bool quiet,
        Func<Rectangle, IntPtr, (LaunchedWindow? Win, string? Error)> attach, string titulo)
    {
        var windowToken = new object();
        seg.Pending = windowToken;
        seg.Link = link;
        _openedUrls.Add(link.Url);
        Notify();

        string device = tile.Device;
        Rectangle windowArea = AreaOf(tile, seg);
        IntPtr windowParent = surface.Handle;
        Task<(LaunchedWindow? Win, string? Error)> attaching =
            Task.Run(() => attach(windowArea, windowParent));
        TrackWindowTask(device, attaching);
        (LaunchedWindow? Win, string? Error) result;
        try { result = await attaching; }
        catch (Exception ex) { result = (null, ex.Message); }

        (PantallaMonitor? wt, Segment? ws) = FindPending(windowToken);
        if (_disposed || wt is null || ws is null)
        {
            if (result.Win is { } orphan) TrackWindowTask(device, WindowManager.ReleaseAsync(orphan));
            return Resultado.Falla("cancelada");
        }

        ws.Pending = null;
        if (result.Win is null)
        {
            _openedUrls.Remove(link.Url);
            ws.Link = null;
            Notify();
            CloseSurfaceIfEmpty(wt);
            var r = new Resultado(false, "adjuntar", titulo,
                quiet ? null : $"{titulo} «{link.Titulo.TrimStart('▣', ' ')}».\n\n{result.Error}", Nivel.Aviso);
            Avisar(r);
            return r;
        }
        ws.Launched = result.Win;
        Notify();
        SaveLastSession();
        EnforceWindows();
        ZoneOpened?.Invoke();
        return Resultado.Bien;
    }

    private async Task<Resultado> LaunchAsync(PantallaMonitor tile, Segment seg, LinkDef link, DisplaySurface surface, bool quiet)
    {
        var token = new object();
        seg.Pending = token;
        seg.Link = link;
        _openedUrls.Add(link.Url);
        Notify();
        SaveLastSession();

        Browser browser = Browser!;
        bool keepData = Profiles.KeepData;
        Rectangle area = AreaOf(tile, seg);
        string tag = $"{tile.Monitor.ShortName}-{seg.Index}";
        IntPtr parent = surface.Handle;

        VistaImagen? vista = seg.VistaPedida;
        Task<LaunchedWindow?> launch = Task.Run(() => WindowManager.LaunchAndPlace(browser, link.Url, area, tag, parent, keepData, vista));
        _pendingLaunches.Add(launch);
        LaunchedWindow? win = null;
        string? error = null;
        try { win = await launch; }
        catch (Exception ex) { error = ex.Message; }
        finally { _pendingLaunches.Remove(launch); }
        if (win is not null && MediaWrapper.EsImagen(link.Url))
        {
            win.PaginaImagen = true;
            win.VistaPagina = vista;
        }

        (PantallaMonitor? t, Segment? s) = FindPending(token);
        if (_disposed || t is null || s is null)
        {
            if (win is not null) _ = Task.Run(() => WindowManager.Close(win));
            return Resultado.Falla("cancelada");
        }

        s.Pending = null;
        if (win is null)
        {
            _openedUrls.Remove(link.Url);
            s.Link = null;
            Notify();
            CloseSurfaceIfEmpty(t);
            var r = new Resultado(false, "navegador", "No se pudo abrir",
                quiet ? null
                : error is not null
                    ? $"No se pudo abrir el navegador:\n{error}"
                    : $"El navegador se inició, pero no se pudo integrar «{link.Titulo}» en la pantalla. " +
                      "La zona quedó libre para intentarlo nuevamente.", Nivel.Aviso);
            Avisar(r);
            return r;
        }

        s.Launched = win;
        AnotarVideoAbierto(t, s, win);
        Notify();
        EnforceWindows();
        ZoneOpened?.Invoke();
        return Resultado.Bien;
    }

    private (PantallaMonitor? Tile, Segment? Seg) FindPending(object token)
    {
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Segments)
                if (ReferenceEquals(s.Pending, token)) return (t, s);
        return (null, null);
    }

    public Resultado AutoAssignInOrder()
    {
        var targets = new List<(PantallaMonitor T, Segment S)>();
        foreach (PantallaMonitor t in _pantallas)
            if (!t.Excluded)
                foreach (Segment s in t.Usable)
                    targets.Add((t, s));

        if (targets.Count == 0)
        {
            var r = new Resultado(false, "sin_zonas", "Abrir en orden", "No hay zonas disponibles (todos los monitores están omitidos).");
            Avisar(r);
            return r;
        }

        int n = Math.Min(targets.Count, LinkStore.Links.Count);
        for (int i = 0; i < n; i++)
        {
            (PantallaMonitor t, Segment s) = targets[i];
            LinkDef link = LinkStore.Links[i];
            if (s.Link?.Url == link.Url || s.Pending is not null) continue;
            if (_openedUrls.Contains(link.Url)) continue;
            _ = OpenAsync(t, s, link);
        }
        return Resultado.Bien;
    }

    public void SetGrid(PantallaMonitor tile, int cols, int rows)
    {
        SetLayout(tile, GridLayout.Uniform(cols, rows));
        SaveLastSession();
    }

    public void SetGridAll(int cols, int rows)
    {
        foreach (PantallaMonitor t in _pantallas.Where(t => !t.Excluded)) SetLayout(t, GridLayout.Uniform(cols, rows));
        SaveLastSession();
    }

    public void ChangeLayout(PantallaMonitor tile, GridLayout layout)
    {
        SetLayout(tile, layout);
        SaveLastSession();
    }

    public void ToggleZone(PantallaMonitor tile, Segment seg)
    {
        var zones = tile.Grid.Zones.Select((z, i) => i == seg.Index ? z with { Off = !z.Off } : z).ToList();
        GridLayout next = tile.Grid.With(zones);
        if (next.ActiveCount == 0) return;
        SetLayout(tile, next);
        SaveLastSession();
    }

    private void SetLayout(PantallaMonitor tile, GridLayout layout)
    {
        if (layout.SameAs(tile.Grid)) return;

        List<Segment> old = tile.Segments.ToList();
        Dictionary<int, int> carry = GridLayout.Carry(tile.Grid, old.Where(s => s.Busy).Select(s => s.Index), layout);
        foreach (Segment s in old.Where(s => s.Busy && !carry.ContainsKey(s.Index)))
            CloseSeg(tile, s);

        var moving = carry.Select(kv => (Target: kv.Value, old[kv.Key].Link, old[kv.Key].Launched, old[kv.Key].Pending,
            Tabs: old[kv.Key].Pestanas.ToList(), old[kv.Key].Activa)).ToList();
        tile.Apply(layout);
        foreach (var m in moving)
        {
            Segment seg = tile.Segments[m.Target];
            seg.Link = m.Link;
            seg.Launched = m.Launched;
            seg.Pending = m.Pending;
            seg.Pestanas.AddRange(m.Tabs);
            seg.Activa = m.Activa;
            if (seg.Launched is not null) seg.Launched.Hidden = false;
            if (seg.Launched is not null)
                WindowManager.Reposition(seg.Launched, AreaOf(tile, seg));
        }

        CloseSurfaceIfEmpty(tile);
        Notify();
    }

    public void CloseZone(PantallaMonitor tile, Segment seg)
    {
        CloseSeg(tile, seg);
        SaveLastSession();
    }

    private void CloseSeg(PantallaMonitor tile, Segment seg)
    {
        if (tile.Bloqueado)
        {
            if (tile.Maximized == seg) tile.Maximized = null;
            Congelar(tile, seg);
            OlvidarPestanas(seg);
            seg.Pending = null;
            if (seg.Link is not null)
            {
                _openedUrls.Remove(seg.Link.Url);
                seg.Link = null;
            }
            Notify();
            return;
        }
        bool wasMax = tile.Maximized == seg;
        if (wasMax) tile.Maximized = null;
        foreach (Pestana p in seg.Pestanas)
            if (p.Win is not null && p.Win != seg.Launched) CerrarVentana(tile, p.Win);
        OlvidarPestanas(seg);
        if (seg.Launched is not null)
        {
            CerrarVentana(tile, seg.Launched);
            seg.Launched = null;
        }
        if (wasMax) EnforceTile(tile);
        seg.Pending = null;
        if (seg.Link is not null)
        {
            _openedUrls.Remove(seg.Link.Url);
            seg.Link = null;
        }
        Notify();
        CloseSurfaceIfEmpty(tile);
    }

    private void CerrarVentana(PantallaMonitor tile, LaunchedWindow w)
    {
        if (w.Attached) TrackWindowTask(tile.Device, WindowManager.ReleaseAsync(w));
        else if (w.Native) NativeImage.Dispose(w);
        else Task.Run(() => WindowManager.Close(w));
    }

    private void Congelar(PantallaMonitor tile, Segment seg)
    {
        if (seg.Launched is not null)
            tile.Congeladas.Add(new Congelada
            {
                Link = seg.Link ?? new LinkDef("", ""),
                Win = seg.Launched,
                Zona = seg.Index,
                Area = AreaOf(tile, seg),
                Oculta = seg.Launched.Hidden,
                Pestanas = seg.Pestanas.Count > 1 ? seg.Pestanas.Select(p => p.Link).ToList() : null,
                Activa = seg.Activa,
            });
        foreach (Pestana p in seg.Pestanas)
        {
            if (p.Win is not null && p.Win != seg.Launched)
                tile.Congeladas.Add(new Congelada { Link = p.Link, Win = p.Win, Zona = seg.Index, Area = AreaOf(tile, seg), Oculta = true, EsPestana = true });
            p.Win = null;
        }
        seg.Launched = null;
    }

    private void OlvidarPestanas(Segment seg)
    {
        foreach (Pestana p in seg.Pestanas)
            if (!string.Equals(p.Link.Url, seg.Link?.Url, StringComparison.OrdinalIgnoreCase))
                _openedUrls.Remove(p.Link.Url);
        seg.Pestanas.Clear();
        seg.Activa = 0;
    }

    private static List<(int Zona, Rectangle Area, IReadOnlyList<PestanaVista> Pestanas, int Activa)> Barras(PantallaMonitor t) =>
        t.Usable.Where(s => s.Link is not null && PestanasWeb.EsWeb(s.Link.Url)
                            && (s.Launched is { Native: false, Attached: false } || s.Pestanas.Count > 0)
                            && (t.Maximized is null || t.Maximized == s))
                .Select(s => (s.Index, AreaOf(t, s),
                    (IReadOnlyList<PestanaVista>)(s.Pestanas.Count > 0
                        ? s.Pestanas.Select(p => new PestanaVista(p.Link.Titulo, p.Win is null)).ToList()
                        : new List<PestanaVista> { new(s.Link!.Titulo, false) }),
                    s.Pestanas.Count > 0 ? s.Activa : 0))
                .ToList();

    private Resultado AvisoPestana(bool quiet, string codigo, string mensaje)
    {
        var r = new Resultado(false, codigo, "Pestañas", quiet ? null : mensaje, Nivel.Aviso);
        Avisar(r);
        return r;
    }

    public async Task<Resultado> AgregarPestana(PantallaMonitor tile, Segment seg, LinkDef link, bool quiet, bool activar)
    {
        if (tile.Excluded || seg.Disabled) return Resultado.Falla("no_disponible");
        if (!PestanasWeb.EsWeb(link.Url)) return AvisoPestana(quiet, "solo_web", "Solo se pueden abrir páginas web en pestañas.");
        if (seg.Link is null || !PestanasWeb.EsWeb(seg.Link.Url) || (!tile.Bloqueado && seg.Launched is { Native: true } or { Attached: true }))
            return AvisoPestana(quiet, "zona_sin_pagina", "Las pestañas solo se pueden agregar a una zona que muestra una página web.");
        if (!tile.Bloqueado && (seg.Launched is null || Browser is null)) return Resultado.Falla("no_disponible");
        if (Math.Max(1, seg.Pestanas.Count) >= PestanasWeb.Maximo)
            return AvisoPestana(quiet, "maximo_pestanas", $"Cada zona admite hasta {PestanasWeb.Maximo} pestañas.");
        if (_openedUrls.Contains(link.Url))
            return AvisoPestana(quiet, "enlace_en_uso", $"El enlace «{link.Titulo}» ya está abierto en otra zona o pestaña.");

        if (seg.Pestanas.Count == 0) seg.Pestanas.Add(new Pestana { Link = seg.Link, Win = seg.Launched });
        var tab = new Pestana { Link = link };
        seg.Pestanas.Add(tab);
        _openedUrls.Add(link.Url);
        if (activar) seg.Activa = seg.Pestanas.Count - 1;
        if (tile.Bloqueado)
        {
            if (activar) seg.Link = link;
            Notify();
            return Resultado.Bien;
        }
        return await LanzarPestana(tile, seg, tab, quiet);
    }

    private async Task<Resultado> LanzarPestana(PantallaMonitor tile, Segment seg, Pestana tab, bool quiet)
    {
        DisplaySurface surface;
        try
        {
            if (Browser is null) throw new InvalidOperationException("No hay un navegador compatible.");
            surface = EnsureSurface(tile);
        }
        catch (Exception ex)
        {
            int idx = seg.Pestanas.IndexOf(tab);
            if (idx >= 0) CerrarPestanaEn(tile, seg, idx);
            return AvisoPestana(quiet, "navegador", $"No se pudo abrir la pestaña «{tab.Link.Titulo}»:\n{ex.Message}");
        }
        var token = new object();
        tab.Pending = token;
        if (seg.Pestanas.IndexOf(tab) == seg.Activa) seg.Pending = token;
        _openedUrls.Add(tab.Link.Url);
        Notify();

        Browser browser = Browser!;
        bool keepData = Profiles.KeepData;
        Rectangle area = AreaOf(tile, seg);
        string tag = $"{tile.Monitor.ShortName}-{seg.Index}-p{seg.Pestanas.IndexOf(tab)}";
        IntPtr parent = surface.Handle;
        string url = tab.Link.Url;
        Task<LaunchedWindow?> launch = Task.Run(() => WindowManager.LaunchAndPlace(browser, url, area, tag, parent, keepData));
        _pendingLaunches.Add(launch);
        LaunchedWindow? win = null;
        string? error = null;
        try { win = await launch; }
        catch (Exception ex) { error = ex.Message; }
        finally { _pendingLaunches.Remove(launch); }

        (PantallaMonitor? t, Segment? s, int i) = FindPestana(token);
        if (_disposed || t is null || s is null)
        {
            if (win is not null) _ = Task.Run(() => WindowManager.Close(win));
            return Resultado.Falla("cancelada");
        }
        Pestana p = s.Pestanas[i];
        p.Pending = null;
        if (ReferenceEquals(s.Pending, token)) s.Pending = null;
        if (win is null)
        {
            CerrarPestanaEn(t, s, i);
            return AvisoPestana(quiet, "navegador", error is not null
                ? $"No se pudo abrir el navegador:\n{error}"
                : $"No se pudo integrar la pestaña «{p.Link.Titulo}» en la pantalla.");
        }
        if (t.Bloqueado)
        {
            t.Congeladas.Add(new Congelada { Link = p.Link, Win = win, Zona = s.Index, Area = AreaOf(t, s), Oculta = true, EsPestana = true });
            Notify();
            return Resultado.Bien;
        }
        p.Win = win;
        bool activa = i == s.Activa;
        if (activa)
        {
            s.Launched = win;
            s.Link = p.Link;
        }
        win.Hidden = !activa;
        if (s.Pestanas.Count == 1)
        {
            s.Pestanas.Clear();
            s.Activa = 0;
        }
        EnforceTile(t);
        if (activa) AlFrente(t, win);
        Notify();
        SaveLastSession();
        ZoneOpened?.Invoke();
        return Resultado.Bien;
    }

    private (PantallaMonitor? Tile, Segment? Seg, int Indice) FindPestana(object token)
    {
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Segments)
                for (int i = 0; i < s.Pestanas.Count; i++)
                    if (ReferenceEquals(s.Pestanas[i].Pending, token)) return (t, s, i);
        return (null, null, -1);
    }

    public void ActivarPestana(PantallaMonitor tile, Segment seg, int i)
    {
        if (i < 0 || i >= seg.Pestanas.Count || i == seg.Activa) return;
        Pestana tab = seg.Pestanas[i];
        if (!tile.Bloqueado && tab.Win is null) return;
        seg.Activa = i;
        seg.Link = tab.Link;
        if (!tile.Bloqueado)
        {
            seg.Pending = null;
            seg.Launched = tab.Win;
            tab.Win!.Hidden = false;
            EnforceTile(tile);
            AlFrente(tile, tab.Win);
        }
        Notify();
        SaveLastSession();
    }

    public void CerrarPestanaEn(PantallaMonitor tile, Segment seg, int i)
    {
        if (seg.Pestanas.Count == 0)
        {
            if (i == 0 && seg.Link is not null) CloseZone(tile, seg);
            return;
        }
        if (i < 0 || i >= seg.Pestanas.Count) return;
        Pestana tab = seg.Pestanas[i];
        if (tab.Win is not null) CerrarVentana(tile, tab.Win);
        if (tab.Pending is not null && ReferenceEquals(seg.Pending, tab.Pending)) seg.Pending = null;
        _openedUrls.Remove(tab.Link.Url);
        seg.Pestanas.RemoveAt(i);
        if (seg.Pestanas.Count == 0)
        {
            seg.Link = null;
            seg.Launched = null;
            seg.Activa = 0;
            Notify();
            CloseSurfaceIfEmpty(tile);
            SaveLastSession();
            return;
        }
        if (i < seg.Activa) seg.Activa--;
        else if (seg.Activa >= seg.Pestanas.Count) seg.Activa = seg.Pestanas.Count - 1;
        Pestana activa = seg.Pestanas[seg.Activa];
        seg.Link = activa.Link;
        seg.Launched = tile.Bloqueado ? null : activa.Win;
        if (seg.Launched is null && activa.Pending is not null) seg.Pending = activa.Pending;
        if (seg.Pestanas.Count == 1 && (activa.Win is not null || tile.Bloqueado))
        {
            seg.Pestanas.Clear();
            seg.Activa = 0;
        }
        EnforceTile(tile);
        if (seg.Launched is { } w)
        {
            w.Hidden = tile.Maximized is not null && tile.Maximized != seg;
            AlFrente(tile, w);
        }
        Notify();
        CloseSurfaceIfEmpty(tile);
        SaveLastSession();
    }

    private void AlFrente(PantallaMonitor tile, LaunchedWindow win)
    {
        NativeMethods.SetWindowPos(win.Hwnd, NativeMethods.HWND_TOP, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_ASYNCWINDOWPOS);
        if (_surfaces.TryGetValue(tile.Device, out DisplaySurface? surface) && !surface.IsDisposed) surface.BarrasAlFrente();
    }

    private async Task AbrirZonaAsync(PantallaMonitor t, Segment s, LinkDef link, List<LinkDef>? pestanas, int activa, bool quiet = true, VistaImagen? vista = null)
    {
        Resultado r = await OpenAsync(t, s, link, quiet, vista);
        if (!r.Ok || pestanas is null || pestanas.Count < 2) return;
        foreach (LinkDef p in pestanas.Skip(1))
        {
            string? primera = s.Pestanas.Count > 0 ? s.Pestanas[0].Link.Url : s.Link?.Url;
            if (_disposed || !string.Equals(primera, link.Url, StringComparison.OrdinalIgnoreCase)) return;
            await AgregarPestana(t, s, p, quiet, activar: false);
        }
        if (activa > 0 && activa < s.Pestanas.Count) ActivarPestana(t, s, activa);
    }

    private void EnZona(string device, int zona, Action<PantallaMonitor, Segment> accion)
    {
        if (_disposed) return;
        if (_pantallas.FirstOrDefault(t => t.Device.Equals(device, StringComparison.OrdinalIgnoreCase)) is not { } tile) return;
        if (tile.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return;
        accion(tile, seg);
    }

    private void PedirPestana(string device, int zona, DisplaySurface surface)
    {
        using var f = new NuevaPestanaForm(LinkStore.Links);
        if (f.ShowDialog(surface) != DialogResult.OK || f.Resultado is not { } link) return;
        EnZona(device, zona, (t, s) => _ = AgregarPestana(t, s, link, quiet: false, activar: true));
    }

    private void CloseTileWindows(PantallaMonitor tile, bool congeladas = false)
    {
        foreach (Segment s in tile.Segments.ToList())
            if (s.Launched is not null || s.Link is not null || s.Pending is not null)
                CloseSeg(tile, s);
        if (!congeladas || tile.Congeladas.Count == 0) return;
        foreach (Congelada c in tile.Congeladas) CerrarVentana(tile, c.Win);
        tile.Congeladas.Clear();
        tile.GrillaProyectada = tile.Grid;
        CloseSurfaceIfEmpty(tile);
    }

    public void CloseAllWindows()
    {
        foreach (PantallaMonitor t in _pantallas.ToList()) CloseTileWindows(t, congeladas: true);
        CloseAllSurfaces();
    }

    private DisplaySurface EnsureSurface(PantallaMonitor tile)
    {
        if (!_surfaces.TryGetValue(tile.Device, out DisplaySurface? surface) || surface.IsDisposed)
        {
            surface = new DisplaySurface(tile.Monitor, tile.Number, _icon);
            string device = tile.Device;
            DisplaySurface creada = surface;
            surface.PestanaActivada += (zona, i) => EnZona(device, zona, (t, s) => ActivarPestana(t, s, i));
            surface.PestanaCerrada += (zona, i) => EnZona(device, zona, (t, s) => CerrarPestanaEn(t, s, i));
            surface.PestanaNueva += zona => PedirPestana(device, zona, creada);
            surface.Navegacion += (zona, accion) => EnZona(device, zona, (_, s) => Navegar(s, accion));
            _surfaces[tile.Device] = surface;
            surface.Show();
        }
        surface.Place(tile.Monitor);
        SurfaceShown?.Invoke();
        return surface;
    }

    private static Rectangle AreaOf(PantallaMonitor tile, Segment seg) =>
        tile.Maximized == seg ? new Rectangle(0, 0, tile.Monitor.Width, tile.Monitor.Height) : ToSurfaceArea(tile, seg.Area);

    private static Rectangle ToSurfaceArea(PantallaMonitor tile, Rectangle screenArea) =>
        new(screenArea.X - tile.Monitor.X, screenArea.Y - tile.Monitor.Y,
            screenArea.Width, screenArea.Height);

    private void CloseSurfaceIfEmpty(PantallaMonitor tile)
    {
        if (tile.Segments.Any(s => s.Launched is not null || s.Pending is not null) || tile.Congeladas.Count > 0) return;
        if (WindowTasksPending(tile.Device)) return;
        if (!_surfaces.Remove(tile.Device, out DisplaySurface? surface)) return;
        if (!surface.IsDisposed) surface.Close();
    }

    private void TrackWindowTask(string device, Task task)
    {
        if (!_windowTasks.TryGetValue(device, out List<Task>? list))
            _windowTasks[device] = list = new List<Task>();
        list.Add(task);
        task.ContinueWith(_ => _ui.Post(_ =>
        {
            if (_disposed) return;
            if (_windowTasks.TryGetValue(device, out List<Task>? l)) l.Remove(task);
            if (_pantallas.FirstOrDefault(t => t.Device.Equals(device, StringComparison.OrdinalIgnoreCase)) is { } tile)
                CloseSurfaceIfEmpty(tile);
        }, null), TaskScheduler.Default);
    }

    private bool WindowTasksPending(string device) =>
        _windowTasks.TryGetValue(device, out List<Task>? list) && list.Any(t => !t.IsCompleted);

    private void CloseAllSurfaces()
    {
        var releases = _pantallas.SelectMany(Ventanas)
                                 .Where(w => w.Attached)
                                 .Select(WindowManager.ReleaseAsync)
                                 .Concat(_windowTasks.Values.SelectMany(l => l))
                                 .ToList();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (releases.Any(t => !t.IsCompleted) && sw.ElapsedMilliseconds < 5000)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
        if (releases.Any(t => !t.IsCompleted))
            Diagnostico.Log("Al cerrar: alguna ventana adjunta no respondió a tiempo para volver al escritorio");
        foreach (DisplaySurface surface in _surfaces.Values.ToList())
            if (!surface.IsDisposed) surface.Close();
        _surfaces.Clear();
    }

    private void CloseInFlightLaunches()
    {
        foreach (Task<LaunchedWindow?> launch in _pendingLaunches.ToList())
        {
            try
            {
                if (launch.Wait(TimeSpan.FromSeconds(20)) && launch.Result is { } w)
                    WindowManager.Close(w);
            }
            catch { }
        }
        _pendingLaunches.Clear();
    }

    public void CloseEverything()
    {
        var windows = _pantallas.SelectMany(Ventanas).ToList();
        CloseAllSurfaces();
        foreach (LaunchedWindow window in windows) WindowManager.Close(window);
    }

    private static IEnumerable<LaunchedWindow> Ventanas(PantallaMonitor t) =>
        t.Segments.Where(s => s.Launched is not null).Select(s => s.Launched!)
         .Concat(t.Segments.SelectMany(s => s.Pestanas.Where(p => p.Win is not null && p.Win != s.Launched).Select(p => p.Win!)))
         .Concat(t.Congeladas.Select(c => c.Win));

    public bool CloseAll()
    {
        if (_pantallas.All(t => t.Congeladas.Count == 0 && t.Segments.All(s => s.Launched is null && s.Pending is null && s.Link is null))) return false;
        CloseAllWindows();
        SaveLastSession();
        return true;
    }

    public void ToggleExcluded(PantallaMonitor tile)
    {
        if (!tile.Excluded) CloseTileWindows(tile);
        tile.Excluded = !tile.Excluded;
        if (tile.Excluded) _excludedDevices.Add(tile.Device);
        else _excludedDevices.Remove(tile.Device);
        if (tile.Monitor.IsPrimary)
        {
            _skipPrimaryTouched = true;
            if (_skipPrimary != tile.Excluded)
            {
                _skipPrimary = tile.Excluded;
                ApplySkipPrimary();
            }
        }
        Notify();
        SaveLastSession();
    }

    public LayoutProfile Snapshot(string name, bool proyectado = false) => new()
    {
        Name = name,
        Browser = Browser?.Name,
        Saved = DateTime.Now,
        Monitors = _pantallas.Select(t =>
        {
            bool real = proyectado && t.Bloqueado;
            GridLayout grid = real ? t.GrillaProyectada ?? t.Grid : t.Grid;
            return new MonitorLayout
            {
                Number = t.Number,
                Device = t.Device,
                Hardware = t.Id,
                Primary = t.Monitor.IsPrimary,
                Excluded = t.Excluded,
                Zones = grid.Zones.Count,
                Cols = grid.Cols,
                Rows = grid.Rows,
                Layout = grid.IsUniform ? null : grid.Zones.ToList(),
                Links = real
                    ? t.Congeladas.Where(c => !c.EsPestana)
                                  .Select(c => new ZoneLayout { Zone = c.Zona, Titulo = c.Link.Titulo, Url = c.Link.Url, Pestanas = c.Pestanas, Activa = c.Activa, Vista = IGP_Soft.VistaImagen.ParaGuardar(Vistas.De(c.Win)) })
                                  .ToList()
                    : t.Segments.Where(s => s.Link is not null)
                                .Select(s => new ZoneLayout
                                {
                                    Zone = s.Index, Titulo = s.Link!.Titulo, Url = s.Link.Url,
                                    Pestanas = s.Pestanas.Count > 1 ? s.Pestanas.Select(p => p.Link).ToList() : null,
                                    Activa = s.Pestanas.Count > 1 ? s.Activa : 0,
                                    Vista = IGP_Soft.VistaImagen.ParaGuardar(Vistas.De(s)),
                                })
                                .ToList(),
            };
        }).ToList(),
    };

    public void SaveLastSession()
    {
        if (!SessionReady || _applyingProfile) return;
        ProfileStore.Put(Snapshot(ProfileStore.LastSession, proyectado: true));
    }

    public Resultado Bloquear(PantallaMonitor tile)
    {
        if (tile.Bloqueado || tile.Excluded) return Resultado.Bien;
        if (tile.Segments.Any(s => s.Pending is not null || s.Pestanas.Any(p => p.Pending is not null)))
        {
            var r = new Resultado(false, "abriendo", "Bloquear proyección",
                $"Espera a que termine de abrirse lo que está cargando en el monitor {tile.Number} y vuelve a intentarlo.", Nivel.Aviso);
            Avisar(r);
            return r;
        }
        tile.GrillaProyectada = tile.Grid;
        foreach (Segment s in tile.Segments) Congelar(tile, s);
        tile.Maximized = null;
        tile.Bloqueado = true;
        Notify();
        return Resultado.Bien;
    }

    public void Desbloquear(PantallaMonitor tile)
    {
        if (!tile.Bloqueado) return;
        tile.Bloqueado = false;
        tile.GrillaProyectada = null;
        List<Congelada> congeladas = tile.Congeladas.ToList();
        tile.Congeladas.Clear();
        tile.Maximized = null;

        foreach (Segment s in tile.Segments.Where(s => s.Disabled && s.Link is not null))
        {
            OlvidarPestanas(s);
            _openedUrls.Remove(s.Link!.Url);
            s.Link = null;
        }
        var destinos = new List<(Segment Seg, Pestana? Tab)>();
        foreach (Segment s in tile.Usable.Where(s => s.Link is not null))
        {
            if (s.Pestanas.Count == 0) destinos.Add((s, null));
            else destinos.AddRange(s.Pestanas.Select(p => (s, (Pestana?)p)));
        }
        var plan = PlanDesbloqueo(destinos.Select((d, i) => (i, d.Tab?.Link.Url ?? d.Seg.Link!.Url)).ToList(),
            congeladas.Select(c => c.Link.Url).ToList());
        foreach ((int key, int k) in plan.Reusar)
        {
            (Segment seg, Pestana? tab) = destinos[key];
            LaunchedWindow win = congeladas[k].Win;
            bool visible = tab is null || seg.Pestanas.IndexOf(tab) == seg.Activa;
            if (tab is not null) tab.Win = win;
            if (visible) seg.Launched = win;
            win.Hidden = !visible;
            WindowManager.Reposition(win, AreaOf(tile, seg));
        }
        foreach (int k in plan.Cerrar) CerrarVentana(tile, congeladas[k].Win);

        var abrir = new List<(Segment Seg, LinkDef Link)>();
        var pestanas = new List<(Segment Seg, Pestana Tab)>();
        foreach (int key in plan.Abrir)
        {
            (Segment seg, Pestana? tab) = destinos[key];
            if (tab is not null) { pestanas.Add((seg, tab)); continue; }
            abrir.Add((seg, seg.Link!));
            _openedUrls.Remove(seg.Link!.Url);
            seg.Link = null;
        }
        EnforceTile(tile);
        Notify();
        foreach ((Segment seg, LinkDef link) in abrir) _ = OpenAsync(tile, seg, link, vista: seg.VistaPedida);
        foreach ((Segment seg, Pestana tab) in pestanas) _ = LanzarPestana(tile, seg, tab, quiet: false);
        CloseSurfaceIfEmpty(tile);
        SaveLastSession();
    }

    public static (List<(int Zona, int Congelada)> Reusar, List<int> Abrir, List<int> Cerrar) PlanDesbloqueo(
        IReadOnlyList<(int Zona, string Url)> borrador, IReadOnlyList<string> congeladas)
    {
        var libres = Enumerable.Range(0, congeladas.Count).ToList();
        var reusar = new List<(int, int)>();
        var abrir = new List<int>();
        foreach ((int zona, string url) in borrador)
        {
            int k = libres.FirstOrDefault(i => string.Equals(congeladas[i], url, StringComparison.OrdinalIgnoreCase), -1);
            if (k < 0) { abrir.Add(zona); continue; }
            reusar.Add((zona, k));
            libres.Remove(k);
        }
        return (reusar, abrir, libres);
    }

    public void ApplyProfile(LayoutProfile p)
    {
        if (p.Browser is not null && !p.Browser.Equals(Browser?.Name, StringComparison.OrdinalIgnoreCase))
            SetBrowser(p.Browser);
        if (Browser is null) return;
        SyncGroupsWith(p);

        var plan = new List<(PantallaMonitor Tile, MonitorLayout Layout)>();
        var used = new HashSet<PantallaMonitor>();
        foreach (MonitorLayout ml in p.Monitors.Where(ml => !string.IsNullOrEmpty(ml.Hardware)))
            if (_pantallas.FirstOrDefault(t => !used.Contains(t) &&
                    t.Id.Equals(ml.Hardware, StringComparison.OrdinalIgnoreCase)) is { } t)
            { used.Add(t); plan.Add((t, ml)); }
        foreach (MonitorLayout ml in p.Monitors.Where(ml => plan.All(x => x.Layout != ml)))
            if (_pantallas.FirstOrDefault(t => !used.Contains(t) &&
                    t.Device.Equals(ml.Device, StringComparison.OrdinalIgnoreCase)) is { } t)
            { used.Add(t); plan.Add((t, ml)); }
        foreach (MonitorLayout ml in p.Monitors.Where(ml => plan.All(x => x.Layout != ml)))
            if (_pantallas.FirstOrDefault(t => !used.Contains(t) && t.Number == ml.Number) is { } t)
            { used.Add(t); plan.Add((t, ml)); }

        _applyingProfile = true;
        try
        {
            foreach (PantallaMonitor t in _pantallas.Where(t => !used.Contains(t))) CloseTileWindows(t);

            var wanted = new List<(PantallaMonitor Tile, Segment Seg, LinkDef Link, ZoneLayout? Zone)>();
            foreach ((PantallaMonitor t, MonitorLayout ml) in plan)
            {
                if (t.Excluded != ml.Excluded) ToggleExcluded(t);
                if (t.Excluded) continue;

                (int cols, int rows) = ml.Cols > 0 && ml.Rows > 0 ? (ml.Cols, ml.Rows) : PantallaMonitor.LegacyGrid(ml.Zones);
                SetLayout(t, GridLayout.FromSaved(cols, rows, ml.Layout));

                foreach (Segment s in t.Segments)
                {
                    if (s.Disabled) continue;
                    ZoneLayout? z = ml.Links.FirstOrDefault(l => l.Zone == s.Index);
                    LinkDef? link = z is null ? null
                        : z.Pestanas is { Count: > 1 } tabs ? tabs[0]
                        : LinkStore.Links.FirstOrDefault(l => l.Url.Equals(z.Url, StringComparison.OrdinalIgnoreCase))
                          ?? new LinkDef(z.Titulo, z.Url);
                    if (s.Link?.Url.Equals(link?.Url, StringComparison.OrdinalIgnoreCase) == true)
                    {
                        AplicarVista(s, z?.Vista);
                        continue;
                    }

                    if (s.Link is not null || s.Launched is not null || s.Pending is not null) CloseSeg(t, s);
                    if (link is not null) wanted.Add((t, s, link, z));
                }
            }

            foreach ((PantallaMonitor t, Segment s, LinkDef link, ZoneLayout? z) in wanted)
                if (!_openedUrls.Contains(link.Url))
                    _ = AbrirZonaAsync(t, s, link, z?.Pestanas, z?.Activa ?? 0, vista: z?.Vista);
        }
        finally { _applyingProfile = false; }

        Notify();
        SaveLastSession();
    }

    public void IdentifyMonitors()
    {
        CloseIdentifyForms();

        foreach ((PantallaMonitor tile, MonitorInfo m) in _pantallas.SelectMany(t => (t.Monitor.Members ?? new[] { t.Monitor }).Select(p => (t, p))))
        {
            bool excl = tile.Excluded;
            const int w = 320, h = 240;
            var f = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                TopMost = true,
                BackColor = excl ? Color.FromArgb(71, 85, 105) : Theme.Accent,
                ControlBox = false,
                Size = new Size(w, h),
            };
            using (var shape = Theme.Round(new RectangleF(0, 0, w, h), 28)) f.Region = new Region(shape);
            int number = tile.Number;
            string caption = excl ? "Omitida" : tile.Monitor.IsCombined ? "Pantalla combinada" : m.IsPrimary ? "Monitor principal" : "Monitor";
            f.Paint += (_, e) =>
            {
                Theme.Smooth(e.Graphics);
                using var big = Theme.Ui(96f, FontStyle.Bold);
                TextRenderer.DrawText(e.Graphics, number.ToString(), big, new Rectangle(0, 10, w, 170), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(e.Graphics, caption, Theme.Section, new Rectangle(0, 172, w, 40), Color.FromArgb(219, 234, 254),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };

            f.Show();
            NativeMethods.SetWindowPos(f.Handle, IntPtr.Zero,
                m.X + (m.Width - w) / 2, m.Y + (m.Height - h) / 2, w, h,
                NativeMethods.SWP_NOZORDER | NativeMethods.SWP_SHOWWINDOW);

            var timer = new System.Windows.Forms.Timer { Interval = 3000 };
            Form fc = f;
            timer.Tick += (_, _) => { timer.Stop(); timer.Dispose(); if (!fc.IsDisposed) fc.Close(); };
            timer.Start();
            _identifyForms.Add(f);
        }
    }

    private void CloseIdentifyForms()
    {
        foreach (Form f in _identifyForms)
            if (!f.IsDisposed) f.Close();
        _identifyForms.Clear();
    }

    public PantallaMonitor? MonitorAt(Point screen) =>
        _pantallas.FirstOrDefault(t => !t.Excluded &&
            new Rectangle(t.Monitor.X, t.Monitor.Y, t.Monitor.Width, t.Monitor.Height).Contains(screen));

    public static Segment? SegmentAt(PantallaMonitor tile, Point screen) => tile.Usable.FirstOrDefault(s => s.Area.Contains(screen));

    public void Maximize(PantallaMonitor tile, Segment seg)
    {
        if (tile.Bloqueado || seg.Disabled || !seg.Busy || tile.Segments.Count <= 1 || tile.Maximized == seg) return;
        tile.Maximized = seg;
        EnforceTile(tile);
        if (seg.Launched is not null)
            NativeMethods.SetWindowPos(seg.Launched.Hwnd, NativeMethods.HWND_TOP, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE |
                (seg.Launched.Attached ? NativeMethods.SWP_ASYNCWINDOWPOS : 0));
        Notify();
    }

    public void RestoreGrid(PantallaMonitor tile)
    {
        if (tile.Maximized is null) return;
        tile.Maximized = null;
        EnforceTile(tile);
        Notify();
    }

    public void RestoreAllGrids()
    {
        foreach (PantallaMonitor t in _pantallas.Where(t => t.Maximized is not null).ToList()) RestoreGrid(t);
    }

    public void StepMaximize(PantallaMonitor tile, int dir)
    {
        var candidates = tile.Usable.Where(s => s.Launched is not null).ToList();
        if (candidates.Count == 0) candidates = tile.Usable.ToList();
        if (candidates.Count == 0) return;
        int i = tile.Maximized is null ? (dir > 0 ? 0 : candidates.Count - 1)
              : (candidates.IndexOf(tile.Maximized) + dir + candidates.Count) % candidates.Count;
        Maximize(tile, candidates[Math.Max(0, i)]);
    }

    private void OnAssetsMoved(IReadOnlyDictionary<string, string> map)
    {
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Segments)
            {
                if (s.Link is null || !map.TryGetValue(s.Link.Url, out string? to)) continue;
                _openedUrls.Remove(s.Link.Url);
                s.Link = s.Link with { Url = to };
                _openedUrls.Add(to);
            }
        foreach (Congelada c in _pantallas.SelectMany(t => t.Congeladas))
            if (map.TryGetValue(c.Link.Url, out string? to)) c.Link = c.Link with { Url = to };
        Notify();
        SaveLastSession();
    }

    private PantallaMonitor? FindMonitor(string id) =>
        _pantallas.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
        ?? _pantallas.FirstOrDefault(p => p.Device.Equals(id, StringComparison.OrdinalIgnoreCase));

    private static Task<Resultado> Ok() => Task.FromResult(Resultado.Bien);

    private static Task<Resultado> NoMonitor() => Task.FromResult(Resultado.Falla("monitor_no_encontrado"));

    private static Task<Resultado> NoZona() => Task.FromResult(Resultado.Falla("zona_no_encontrada"));

    public Task<Resultado> Abrir(string monitor, int zona, LinkDef enlace)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        Task<Resultado> open = OpenAsync(t, seg, enlace);
        return Task.FromResult(open.IsCompleted ? open.Result : Resultado.Bien);
    }

    public Task<Resultado> Cerrar(string monitor, int zona)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        CloseZone(t, seg);
        return Ok();
    }

    public Task<Resultado> CambiarGrilla(string monitor, GridLayout grilla)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (grilla.ActiveCount == 0) return Task.FromResult(Resultado.Falla("grilla_no_valida"));
        ChangeLayout(t, grilla);
        return Ok();
    }

    public Task<Resultado> DividirTodos(int columnas, int filas)
    {
        SetGridAll(columnas, filas);
        return Ok();
    }

    public Task<Resultado> AlternarOmitir(string monitor)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        ToggleExcluded(t);
        return Ok();
    }

    public Task<Resultado> OmitirPrincipal(bool omitir)
    {
        SetSkipPrimary(omitir);
        return Ok();
    }

    public Task<Resultado> CerrarMonitor(string monitor)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        CloseMonitor(t);
        return Ok();
    }

    public Task<Resultado> IntercambiarNumeros(string a, string b)
    {
        if (FindMonitor(a) is not { } ta || FindMonitor(b) is not { } tb) return NoMonitor();
        if (ta != tb) SwapNumbers(ta, tb);
        return Ok();
    }

    public Task<Resultado> NumeracionOriginal()
    {
        ResetNumbering();
        return Ok();
    }

    public Task<Resultado> Combinar(List<List<string>> grupos)
    {
        List<MonitorInfo> physical = MonitorEnumerator.GetOrdered();
        string? Device(string id) =>
            physical.FirstOrDefault(m => m.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.DeviceName
            ?? physical.FirstOrDefault(m => m.DeviceName.Equals(id, StringComparison.OrdinalIgnoreCase))?.DeviceName;
        var groups = new List<List<string>>();
        foreach (List<string> g in grupos)
        {
            var devices = g.Select(Device).ToList();
            if (devices.Count < 2 || devices.Any(d => d is null)) return Task.FromResult(Resultado.Falla("monitor_no_encontrado"));
            groups.Add(devices!);
        }
        SetGroups(groups);
        return Ok();
    }

    public Task<Resultado> Separar(string monitor)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        SeparateMonitors(t);
        return Ok();
    }

    public Task<Resultado> Bloquear(string? monitor, bool bloquear)
    {
        List<PantallaMonitor> tiles;
        if (monitor is null) tiles = _pantallas.Where(t => !t.Excluded).ToList();
        else if (FindMonitor(monitor) is { } t) tiles = new() { t };
        else return NoMonitor();
        Resultado r = Resultado.Bien;
        foreach (PantallaMonitor t in tiles)
        {
            if (!bloquear) Desbloquear(t);
            else if (Bloquear(t) is { Ok: false } f) r = f;
        }
        return Task.FromResult(r);
    }

    public Task<Resultado> AbrirPestana(string monitor, int zona, LinkDef enlace)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        Task<Resultado> open = AgregarPestana(t, seg, enlace, quiet: false, activar: true);
        return Task.FromResult(open.IsCompleted ? open.Result : Resultado.Bien);
    }

    public Task<Resultado> ActivarPestana(string monitor, int zona, int indice)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        ActivarPestana(t, seg, indice);
        return Ok();
    }

    public Task<Resultado> CerrarPestana(string monitor, int zona, int indice)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        CerrarPestanaEn(t, seg, indice);
        return Ok();
    }

    public async Task<Resultado> EscribirEnZona(string monitor, int zona, string texto)
    {
        if (texto.Length is 0 or > 2000) return Resultado.Falla("texto_no_valido");
        if (FindMonitor(monitor) is not { } t) return await NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return await NoZona();
        if (seg.Launched is not { Closed: false } w || !NativeMethods.IsWindow(w.Hwnd) ||
            !_surfaces.TryGetValue(t.Device, out DisplaySurface? surface) || surface.IsDisposed)
            return Resultado.Falla("zona_vacia");
        if (!w.Attached && !w.Native && Browser is { } b &&
            await DepuracionNavegador.Escribir(b.Family, w.ProfileDir, WindowManager.Titulo(w.Hwnd), seg.Link?.Url, texto))
            return Resultado.Bien;
        return EscrituraZona.Escribir(surface.Handle, w.Hwnd, texto)
            ? Resultado.Bien
            : new Resultado(false, "sin_foco", "Escribir", "Windows no dejó poner la zona al frente. Haz clic en la zona y vuelve a intentarlo.", Nivel.Aviso);
    }

    public Task<Resultado> NavegarWeb(string monitor, int zona, string accion)
    {
        if (!PestanasWeb.EsAccion(accion)) return Task.FromResult(Resultado.Falla("accion_no_valida"));
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        return Task.FromResult(Navegar(seg, accion) ? Resultado.Bien : Resultado.Falla("no_es_web"));
    }

    public static bool Navegar(Segment seg, string accion)
    {
        if (seg.Launched is not { } win || !PestanasWeb.EsWeb(seg.Link?.Url) || !NativeMethods.IsWindow(win.Hwnd)) return false;
        NativeMethods.PostMessage(win.Hwnd, NativeMethods.WM_APPCOMMAND, win.Hwnd, (IntPtr)(PestanasWeb.ComandoDe(accion) << 16));
        return true;
    }

    public Task<Resultado> Ampliar(string monitor, int zona)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        if (t.Segments.FirstOrDefault(s => s.Index == zona) is not { } seg) return NoZona();
        Maximize(t, seg);
        return Ok();
    }

    public Task<Resultado> Restaurar(string? monitor)
    {
        if (monitor is null) RestoreAllGrids();
        else if (FindMonitor(monitor) is { } t) RestoreGrid(t);
        else return NoMonitor();
        return Ok();
    }

    public Task<Resultado> AmpliarSiguiente(string monitor, int paso)
    {
        if (FindMonitor(monitor) is not { } t) return NoMonitor();
        StepMaximize(t, Math.Sign(paso) == 0 ? 1 : Math.Sign(paso));
        return Ok();
    }

    public Task<Resultado> AplicarPerfil(LayoutProfile perfil)
    {
        ApplyProfile(perfil);
        return Ok();
    }

    public Task<Resultado> AbrirEnOrden() => Task.FromResult(AutoAssignInOrder());

    public Task<Resultado> CerrarTodo() =>
        Task.FromResult(CloseAll() ? Resultado.Bien : Resultado.Falla("nada_abierto"));

    public Task<Resultado> Identificar()
    {
        IdentifyMonitors();
        return Ok();
    }

    public Task<Resultado> RecargarMonitores()
    {
        ReloadMonitors();
        return Ok();
    }

    public Task<Resultado> RecargarTodo() =>
        Task.FromResult(ReloadAll() ? Resultado.Bien : Resultado.Falla("nada_que_recargar"));

    public Task<Resultado> ElegirNavegador(string nombre)
    {
        if (!Browsers.Any(b => b.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
            return Task.FromResult(Resultado.Falla("navegador_no_instalado"));
        SetBrowser(nombre);
        return Ok();
    }

    public Task<Resultado> GuardarEnlaces(List<LinkDef> enlaces)
    {
        if (enlaces.Count == 0) return Task.FromResult(Resultado.Falla("lista_vacia"));
        LinkStore.Replace(enlaces);
        Notify();
        return Ok();
    }

    public Task<Resultado> GuardarPerfiles(List<LayoutProfile> perfiles)
    {
        var keep = ProfileStore.Get(ProfileStore.LastSession);
        var list = perfiles.Where(x => !ProfileStore.IsLastSession(x.Name)).ToList();
        if (keep is not null) list.Add(keep);
        ProfileStore.ReplaceAll(list);
        Notify();
        return Ok();
    }

    public Task<List<VentanaAbierta>> VentanasAbiertas() =>
        Task.FromResult(WindowManager.ListOpenWindows().Select(w => new VentanaAbierta(w.ProcessName, w.Title, SpecOf(w))).ToList());

    public Task<List<MonitorFisico>> MonitoresFisicos() =>
        Task.FromResult(MonitorEnumerator.GetOrdered().Select(m => new MonitorFisico(m.Id, m.X, m.Y, m.Width, m.Height, m.IsPrimary)).ToList());

    public Task<byte[]?> VistaPrevia(string monitor, int ancho, bool soloZonas = false)
    {
        if (FindMonitor(monitor) is not { } t) return Task.FromResult<byte[]?>(null);
        MonitorInfo m = t.Monitor;
        if (soloZonas)
        {
            List<VentanaZona> zonas = ZonasProyectadas(t);
            if (zonas.Count == 0) return Task.FromResult<byte[]?>(null);
            Color fondo = FondoZonas.Color;
            return Task.Run<byte[]?>(() =>
            {
                using Bitmap? bmp = CapturarZonas(m, zonas, fondo, ancho);
                return bmp is null ? null : Imagenes.Jpeg(bmp);
            });
        }
        return Task.Run<byte[]?>(() =>
        {
            using Bitmap? bmp = CaptureMonitor(m, ancho);
            return bmp is null ? null : Imagenes.Jpeg(bmp);
        });
    }

    private void CapturarEnlaces()
    {
        DateTime ahora = DateTime.Now;
        foreach (PantallaMonitor t in _pantallas)
            foreach (Segment s in t.Usable)
            {
                if (s.Link?.Url is not { } url || s.Pending is not null || s.Launched is not { Closed: false, Native: false, Capturado: false } w) continue;
                if (!PestanasWeb.EsWeb(url) && !WindowManager.IsWindowSpec(url)) continue;
                if (!NativeMethods.IsWindowVisible(w.Hwnd) || !NativeMethods.GetWindowRect(w.Hwnd, out NativeMethods.RECT r)) continue;
                if (w.Visto == default) { w.Visto = ahora; continue; }
                if (ahora - w.Visto < TimeSpan.FromSeconds(6)) continue;
                w.Capturado = true;
                IntPtr hwnd = w.Hwnd;
                Rectangle ventana = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
                Task.Run(() =>
                {
                    using Bitmap? img = CapturarVentana(hwnd, ventana);
                    if (img is null || Uniforme(img, new Rectangle(Point.Empty, img.Size))) return;
                    int ancho = Math.Min(320, img.Width), alto = Math.Max(1, img.Height * ancho / img.Width);
                    using var chica = new Bitmap(ancho, alto);
                    using (Graphics g = Graphics.FromImage(chica))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(img, 0, 0, ancho, alto);
                    }
                    CapturasEnlaces.Guardar(url, Imagenes.Jpeg(chica));
                    Miniaturas.Olvidar(url);
                });
            }
    }

    internal readonly record struct VentanaZona(IntPtr Hwnd, Rectangle Ventana, Rectangle Visible, string? Url = null);

    private static List<VentanaZona> ZonasProyectadas(PantallaMonitor t)
    {
        var lista = new List<VentanaZona>();
        var pantalla = new Rectangle(t.Monitor.X, t.Monitor.Y, t.Monitor.Width, t.Monitor.Height);
        foreach (Segment s in t.Segments)
        {
            if (s.Disabled || s.Pending is not null || s.Launched is not { Closed: false } w) continue;
            if (!NativeMethods.IsWindow(w.Hwnd) || !NativeMethods.IsWindowVisible(w.Hwnd)) continue;
            if (!NativeMethods.GetWindowRect(w.Hwnd, out NativeMethods.RECT r)) continue;
            Rectangle ventana = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            Rectangle visible = Rectangle.Intersect(ventana, pantalla);
            if (visible.Width < 4 || visible.Height < 4) continue;
            lista.Add(new VentanaZona(w.Hwnd, ventana, visible, s.Link?.Url));
        }
        return lista;
    }

    internal static Bitmap? CapturarZonas(MonitorInfo monitor, IReadOnlyList<VentanaZona> zonas, Color fondo, int width)
    {
        try
        {
            int tw = Math.Clamp(width, 80, 1920);
            int th = Math.Max(1, (int)(tw * (double)monitor.Height / monitor.Width));
            double k = tw / (double)monitor.Width;
            var thumb = new Bitmap(tw, th);
            using Graphics g = Graphics.FromImage(thumb);
            g.Clear(fondo);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            foreach (VentanaZona z in zonas)
            {
                var origen = new Rectangle(z.Visible.X - z.Ventana.X, z.Visible.Y - z.Ventana.Y, z.Visible.Width, z.Visible.Height);
                int x = (int)Math.Round((z.Visible.X - monitor.X) * k), y = (int)Math.Round((z.Visible.Y - monitor.Y) * k);
                int r = (int)Math.Round((z.Visible.Right - monitor.X) * k), b = (int)Math.Round((z.Visible.Bottom - monitor.Y) * k);
                var destino = new Rectangle(x, y, Math.Max(1, r - x), Math.Max(1, b - y));
                using Bitmap? img = CapturarVentana(z.Hwnd, z.Ventana);
                if (img is not null && !Uniforme(img, origen))
                {
                    g.DrawImage(img, destino, origen, GraphicsUnit.Pixel);
                    continue;
                }
                using Bitmap? pantalla = SinTapar(z) ? CopiaDePantalla(z.Visible) : null;
                if (pantalla is not null && !Uniforme(pantalla, new Rectangle(Point.Empty, pantalla.Size)))
                {
                    g.DrawImage(pantalla, destino);
                    continue;
                }
                using Image? mini = MiniaturaVideo(z.Url);
                if (mini is not null)
                {
                    float e = Math.Min(destino.Width / (float)mini.Width, destino.Height / (float)mini.Height);
                    int w = (int)(mini.Width * e), h = (int)(mini.Height * e);
                    g.DrawImage(mini, new Rectangle(destino.X + (destino.Width - w) / 2, destino.Y + (destino.Height - h) / 2, w, h));
                    continue;
                }
                if (img is not null) g.DrawImage(img, destino, origen, GraphicsUnit.Pixel);
            }
            return thumb;
        }
        catch { return null; }
    }

    internal static bool Uniforme(Bitmap bmp, Rectangle area)
    {
        area.Intersect(new Rectangle(Point.Empty, bmp.Size));
        if (area.Width <= 0 || area.Height <= 0) return true;
        Color c0 = bmp.GetPixel(area.X + area.Width / 2, area.Y + area.Height / 2);
        for (int i = 0; i < 12; i++)
            for (int j = 0; j < 8; j++)
            {
                Color c = bmp.GetPixel(area.X + (2 * i + 1) * area.Width / 24, area.Y + (2 * j + 1) * area.Height / 16);
                if (Math.Abs(c.R - c0.R) + Math.Abs(c.G - c0.G) + Math.Abs(c.B - c0.B) > 24) return false;
            }
        return true;
    }

    private static Bitmap? CopiaDePantalla(Rectangle area)
    {
        var bmp = new Bitmap(area.Width, area.Height);
        try
        {
            using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(area.Location, Point.Empty, area.Size);
            return bmp;
        }
        catch
        {
            bmp.Dispose();
            return null;
        }
    }

    private static bool SinTapar(VentanaZona z)
    {
        const uint GA_ROOT = 2;
        IntPtr raiz = NativeMethods.GetAncestor(z.Hwnd, GA_ROOT);
        for (int i = 1; i <= 3; i++)
            for (int j = 1; j <= 3; j++)
            {
                var p = new NativeMethods.POINT { X = z.Visible.X + i * z.Visible.Width / 4, Y = z.Visible.Y + j * z.Visible.Height / 4 };
                if (NativeMethods.GetAncestor(NativeMethods.WindowFromPoint(p), GA_ROOT) != raiz) return false;
            }
        return true;
    }

    private static Image? MiniaturaVideo(string? url)
    {
        if (string.IsNullOrEmpty(url) || url.Contains("://")) return null;
        string ruta = AssetStore.Resolve(url);
        return MediaWrapper.EsVideo(ruta) && File.Exists(ruta) ? Thumbnails.FromShell(ruta, 640) : null;
    }

    private static Bitmap? CapturarVentana(IntPtr hwnd, Rectangle ventana)
    {
        if (ventana.Width <= 0 || ventana.Height <= 0) return null;
        var bmp = new Bitmap(ventana.Width, ventana.Height);
        try
        {
            bool ok;
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                try { ok = NativeMethods.PrintWindow(hwnd, hdc, NativeMethods.PW_RENDERFULLCONTENT); }
                finally { g.ReleaseHdc(hdc); }
            }
            if (!ok)
                using (Graphics g = Graphics.FromImage(bmp))
                    g.CopyFromScreen(ventana.X, ventana.Y, 0, 0, ventana.Size);
            return bmp;
        }
        catch
        {
            bmp.Dispose();
            return null;
        }
    }

    private sealed class DisplaySurface : Form
    {
        public int Number { get; set; }

        public DisplaySurface(MonitorInfo monitor, int number, Icon? icon)
        {
            Number = number;
            Text = $"IGP_Soft — Monitor {number}";
            if (icon is not null) Icon = icon;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            BackColor = FondoZonas.Color;
            Place(monitor);
        }

        public void Place(MonitorInfo monitor)
        {
            Bounds = new Rectangle(monitor.X, monitor.Y, monitor.Width, monitor.Height);
            if (IsHandleCreated)
                NativeMethods.SetWindowPos(Handle, IntPtr.Zero,
                    monitor.X, monitor.Y, monitor.Width, monitor.Height,
                    NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_SHOWWINDOW);
        }

        private readonly Dictionary<int, BarraPestanas> _barras = new();

        public event Action<int, int>? PestanaActivada;
        public event Action<int, int>? PestanaCerrada;
        public event Action<int>? PestanaNueva;
        public event Action<int, string>? Navegacion;

        public void SetBarras(List<(int Zona, Rectangle Area, IReadOnlyList<PestanaVista> Pestanas, int Activa)> barras)
        {
            foreach (int z in _barras.Keys.Where(k => barras.All(b => b.Zona != k)).ToList())
            {
                _barras[z].Dispose();
                _barras.Remove(z);
            }
            foreach (var b in barras)
            {
                if (!_barras.TryGetValue(b.Zona, out BarraPestanas? barra))
                {
                    barra = new BarraPestanas(b.Zona);
                    barra.Activar += (x, i) => PestanaActivada?.Invoke(x.Zona, i);
                    barra.Cerrar += (x, i) => PestanaCerrada?.Invoke(x.Zona, i);
                    barra.Nueva += x => PestanaNueva?.Invoke(x.Zona);
                    barra.Navegar += (x, accion) => Navegacion?.Invoke(x.Zona, accion);
                    Controls.Add(barra);
                    _barras[b.Zona] = barra;
                }
                barra.Actualizar(b.Area, b.Pestanas, b.Activa);
            }
        }

        public void BarrasAlFrente()
        {
            foreach (BarraPestanas b in _barras.Values) b.AlFrente();
        }

        public void SetContents(IEnumerable<string> titles)
        {
            string list = string.Join(", ", titles);
            string text = $"IGP_Soft — Monitor {Number}" + (list.Length > 0 ? " · " + list : "");
            if (Text != text) Text = text;
        }

        protected override bool ShowWithoutActivation => true;

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x0210 || (m.WParam.ToInt64() & 0xFFFF) != 0x0201) return;
            long lp = m.LParam.ToInt64();
            var punto = new NativeMethods.POINT { X = (short)(lp & 0xFFFF), Y = (short)((lp >> 16) & 0xFFFF) };
            IntPtr hija = NativeMethods.ChildWindowFromPointEx(Handle, punto, 1 | 4);
            if (hija != IntPtr.Zero && hija != Handle) NativeMethods.SetFocus(hija);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x02000000 | 0x04000000;
                return cp;
            }
        }
    }
}

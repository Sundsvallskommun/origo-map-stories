using System.Text.Json;
using OrigoMapStories.UiTests.Infrastructure;
using OrigoMapStories.UiTests.Pages;

namespace OrigoMapStories.UiTests.Tests;

/// <summary>
/// Takes the screenshots in docs/user-guide/img/. Not part of the normal run
/// ([Explicit]): it needs the internet for the OpenStreetMap background, and
/// it writes into the repository. Run it after UI changes, then rebuild:
///
///   dotnet test tests/OrigoMapStories.UiTests --filter "FullyQualifiedName~UserGuideScreenshots"
///   npm run build-user-guide
///
/// The demo content (a made-up story in an ordinary town) is created through
/// the API in each test, so the screenshots do not show test fixtures.
/// </summary>
[Explicit("Writes docs/user-guide/img/ and needs internet access for map tiles")]
[Category("Screenshots")]
public class UserGuideScreenshots : UiTestBase
{
    private static string OutDir => Path.Combine(TestSettings.RepoRoot, "docs", "user-guide", "img");

    // Demo geometry in EPSG:3006 (SWEREF 99 TM).
    private static readonly double[] DemoExtent = [509400, 6567200, 515000, 6571500];
    private const string Today = "Bostader_idag";
    private const string Future = "Bostader_2040";
    private const string Transit = "Kollektivtrafik";

    // Real map tiles: no blocking proxy, and a smaller window that reads well
    // in a document.
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = TestServer.Main.BaseUrl,
        ViewportSize = new ViewportSize { Width = 1440, Height = 820 },
        Locale = "sv-SE"
    };

    [SetUp]
    public async Task SetUpDemoAsync()
    {
        Directory.CreateDirectory(OutDir);
        // The map editor's background: OpenStreetMap over the demo town.
        await Page.RouteAsync("**/editor-config.json", route => route.FulfillAsync(new()
        {
            ContentType = "application/json",
            Body = JsonSerializer.Serialize(new { background = new { type = "osm" }, center = new[] { 512300, 6569500 }, zoom = 9 })
        }));
        await SeedDemoContentAsync();
    }

    // ─── Screenshots ─────────────────────────────────────────────────────────

    [Test]
    public async Task Reading_a_story()
    {
        await Map.GotoAsync();
        await FitDemoAsync();
        await Map.OpenLayerAsync("Bostäder", "Idag");
        await SettleAsync();
        await ShotAsync("oversikt.png");
        await ShotAsync("meny.png", Map.LayerPanel.Root);

        await Map.TextPanel.MapLinks.Filter(new() { HasText = "centrum" }).ClickAsync();
        await SettleAsync();
        await ShotAsync("kartlank.png");
    }

    [Test]
    public async Task Logging_in_and_the_admin_view()
    {
        await Map.GotoAsync(admin: true);
        await Expect(Map.Login.Root).ToBeVisibleAsync();
        await ShotAsync("logga-in.png", Page.Locator(".o-admin-login-modal"), padding: 24);

        await Map.Login.LoginAsync(TestSettings.AdminPassword);
        await FitDemoAsync();
        await Map.OpenLayerAsync("Bostäder", "Idag");
        await SettleAsync();
        await ShotAsync("inloggad.png");
    }

    [Test]
    public async Task Editing_text_and_linking_it_to_the_map()
    {
        var map = await OpenAsAdminAsync();
        await FitDemoAsync();
        var text = await map.OpenLayerAsync("Bostäder", "Idag");
        await SettleAsync();

        await text.StartEditingAsync();
        await text.SelectParagraphAsync(1);
        await ShotAsync("redigera-text.png", text.Root);

        await map.LinkModal.OpenAsync(text);
        await ShotAsync("koppla-till-karta.png", Page.Locator(".o-mlink-modal"), padding: 24);
        await map.LinkModal.CancelButton.ClickAsync();
        await text.CancelAsync();
    }

    [Test]
    public async Task The_map_editor()
    {
        var map = await OpenAsAdminAsync();
        var text = await map.OpenLayerAsync("Bostäder", "Framtid 2040");
        await text.MapEditorButton.ClickAsync();
        await map.MapEditor.WaitForLoadedAsync();
        await map.MapEditor.Symbol("corridor-dashed").ClickAsync();
        await SettleEditorAsync();
        await ShotAsync("karteditor.png");
        await map.MapEditor.CloseAsync();
    }

    [Test]
    public async Task Site_configuration()
    {
        var map = await OpenAsAdminAsync();
        var panel = await map.OpenLayerPanelAsync();
        await map.SiteConfig.OpenAsync(panel);
        var dialog = Page.Locator(".o-cfg-panel");
        await ShotAsync("sajtkonfig-menyer.png", dialog);

        await map.SiteConfig.SelectTabAsync("profil");
        await ShotAsync("sajtkonfig-profil.png", dialog);

        await map.SiteConfig.SelectTabAsync("versioner");
        await Expect(Page.Locator(".o-cfg-versions-table tbody tr").First).ToBeVisibleAsync();
        await ShotAsync("sajtkonfig-versioner.png", dialog);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    /// <summary>A viewport screenshot, or one of an element (with some of its surroundings).</summary>
    private async Task ShotAsync(string file, ILocator? element = null, int padding = 0)
    {
        await Page.Mouse.MoveAsync(1, 1); // no hover effects or tooltips
        var path = Path.Combine(OutDir, file);
        if (element == null)
        {
            await Page.ScreenshotAsync(new() { Path = path });
            return;
        }
        var box = await element.BoundingBoxAsync() ?? throw new InvalidOperationException($"{file}: element has no box");
        var viewport = Page.ViewportSize!;
        var x = Math.Max(0, box.X - padding);
        var y = Math.Max(0, box.Y - padding);
        await Page.ScreenshotAsync(new()
        {
            Path = path,
            Clip = new Clip
            {
                X = x,
                Y = y,
                Width = Math.Min(viewport.Width - x, box.Width + 2 * padding),
                Height = Math.Min(viewport.Height - y, box.Height + 2 * padding)
            }
        });
    }

    /// <summary>Waits for map animations and for every map tile to be drawn; collapses Origo's legend first.</summary>
    private async Task SettleAsync()
    {
        // The expanded legend covers a corner of the map; its close button collapses it.
        await Page.EvaluateAsync(@"() => {
            const close = [...document.querySelectorAll('.o-legend button')]
                .find(b => b.innerHTML.includes('ic_close_24px') && b.offsetParent !== null);
            if (close) close.click();
        }");
        await Map.WaitForViewToSettleAsync();
        await Page.EvaluateAsync(RenderComplete("origo.api().getMap()"));
    }

    private async Task SettleEditorAsync()
    {
        var frame = Page.Frames.First(f => f.Url.Contains("editor.html"));
        await frame.EvaluateAsync(RenderComplete("window.mapStoriesEditor.map"));
    }

    // Resolves on the map's next rendercomplete (all tiles loaded), or after
    // 15 s so a slow tile server cannot hang the run.
    private static string RenderComplete(string map) => $@"() => new Promise(resolve => {{
        const map = {map};
        const timer = setTimeout(resolve, 15000);
        map.once('rendercomplete', () => {{ clearTimeout(timer); setTimeout(resolve, 300); }});
        map.render();
    }})";

    private Task FitDemoAsync() =>
        Page.EvaluateAsync(
            @"ext => {
                const map = origo.api().getMap();
                const mapExt = Origo.ol.proj.transformExtent(ext, 'EPSG:3006', origo.api().getProjection().getCode());
                map.getView().cancelAnimations();
                map.getView().fit(mapExt, { padding: [40, 40, 40, 40] });
                map.renderSync();
            }", DemoExtent);

    // ─── Demo content ────────────────────────────────────────────────────────

    private async Task SeedDemoContentAsync()
    {
        var token = await GetAdminTokenAsync();
        var auth = new Dictionary<string, string> { ["Authorization"] = $"Bearer {token}" };

        await SendAsync("PUT", "/api/site-config", auth, new
        {
            headerText = "Vår stad 2040",
            menus = new object[]
            {
                new { id = "bostader", label = "Bostäder", items = new object[]
                {
                    new { id = "idag", label = "Idag", layerName = Today },
                    new { id = "framtid", label = "Framtid 2040", layerName = Future }
                } },
                new { id = "trafik", label = "Trafik", items = new object[]
                {
                    new { id = "kollektiv", label = "Kollektivtrafik", layerName = Transit }
                } }
            }
        });

        await SendAsync("PUT", $"/api/geojson/{Today}", auth, Layer(Today,
            Feature("c1", "area-urban", Polygon([511700, 6570150], [512650, 6570150], [512650, 6571000], [511700, 6571000])),
            Feature("v1", "area-urban", Polygon([509800, 6567500], [510900, 6567500], [510900, 6568350], [509800, 6568350])),
            Feature("n1", "node-main", Point(512163, 6570593))));
        await SendAsync("PUT", $"/api/geojson/{Future}", auth, Layer(Future,
            Feature("u1", "area-urban", Polygon([513700, 6567900], [514700, 6567900], [514700, 6568800], [513700, 6568800])),
            Feature("s1", "corridor-dashed", Line([512650, 6570300], [513300, 6569400], [514000, 6568800]))));
        await SendAsync("PUT", $"/api/geojson/{Transit}", auth, Layer(Transit,
            Feature("l1", "corridor-major", Line([512024, 6571194], [512600, 6570100], [513300, 6569000], [514177, 6568351])),
            Feature("h1", "node-local", Point(512024, 6571194)),
            Feature("h2", "node-local", Point(514177, 6568351))));

        // A map-view link needs an Origo permalink of the whole demo area, taken
        // with both panels open so the area fits the map that is left over.
        await Map.GotoAsync();
        await Map.OpenLayerAsync("Bostäder", "Idag");
        await FitDemoAsync();
        var overview = await Page.EvaluateAsync<string>("() => { const v = origo.api(); return v.permalink.getHash(v); }");

        await SendAsync("POST", $"/api/content/{Today}", auth, Doc(
            H(1, ViewLink("Bostäder i dag", overview)),
            P(T("De flesta bostäderna finns i och runt "), Link("centrum", "c1", Today),
              T(". Här bor ungefär hälften av invånarna, i flerbostadshus från olika tider.")),
            P(T("I "), Link("de västra stadsdelarna", "v1", Today),
              T(" finns mest småhus och radhus. De byggdes under 1960- och 70-talen.")),
            H(2, T("Så läser du kartan")),
            Bullets("Klicka på en markerad text för att se platsen i kartan.",
                    "Klicka på ett område i kartan för att hitta det i texten.")));
        await SendAsync("POST", $"/api/content/{Future}", auth, Doc(
            H(1, ViewLink("Bostäder 2040", overview)),
            P(T("Till 2040 planeras ett nytt bostadsområde vid "), Link("universitetet", "u1", Future),
              T(", med plats för omkring 2 000 nya bostäder.")),
            P(T("Ett "), Link("nytt stråk", "s1", Future), T(" för gång och cykel binder ihop området med centrum."))));
        await SendAsync("POST", $"/api/content/{Transit}", auth, Doc(
            H(1, Link("Kollektivtrafik", "l1", Transit)),
            P(T("En "), Link("stomlinje", "l1", Transit), T(" går från "), Link("stationen", "h1", Transit),
              T(" till "), Link("universitetet", "h2", Transit), T(" var tionde minut."))));
    }

    private async Task SendAsync(string method, string path, Dictionary<string, string> headers, object body)
    {
        var options = new APIRequestContextOptions { Method = method, Headers = headers, DataObject = body };
        var res = await Page.APIRequest.FetchAsync(path, options);
        Assert.That(res.Ok, Is.True, $"{method} {path} returned {res.Status}: {await res.TextAsync()}");
    }

    private static object Layer(string name, params object[] features) => new
    {
        type = "FeatureCollection",
        name,
        crs = new { type = "name", properties = new { name = "urn:ogc:def:crs:EPSG::3006" } },
        features
    };

    private static object Feature(string id, string symbol, object geometry) =>
        new { type = "Feature", id, properties = new { symbolType = symbol }, geometry };

    private static object Point(double x, double y) => new { type = "Point", coordinates = new[] { x, y } };
    private static object Line(params double[][] coords) => new { type = "LineString", coordinates = coords };
    private static object Polygon(params double[][] ring) =>
        new { type = "Polygon", coordinates = new[] { ring.Append(ring[0]).ToArray() } };

    // Tiptap documents
    private static object Doc(params object[] content) => new { type = "doc", content };
    private static object H(int level, params object[] content) => new { type = "heading", attrs = new { level }, content };
    private static object P(params object[] content) => new { type = "paragraph", content };
    private static object T(string text) => new { type = "text", text };
    private static object Link(string text, string featureId, string layerName) => new
    {
        type = "text", text,
        marks = new[] { new { type = "mapFeatureLink", attrs = new { featureId, layerName, extent = (object?)null } } }
    };
    private static object ViewLink(string text, string mapState) => new
    {
        type = "text", text,
        marks = new[] { new { type = "mapViewLink", attrs = new { mapState, center = (object?)null, zoom = (object?)null } } }
    };
    private static object Bullets(params string[] items) => new
    {
        type = "bulletList",
        content = items.Select(i => new { type = "listItem", content = new[] { P(T(i)) } }).ToArray()
    };
}

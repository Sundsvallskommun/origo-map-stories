using System.Text.RegularExpressions;
using OrigoMapStories.UiTests.Infrastructure;

namespace OrigoMapStories.UiTests.Tests;

/// <summary>
/// The user guide (docs/user-guide, built to plugins/user-guide/) and the
/// admin's "?" button that opens it.
/// </summary>
public class UserGuideTests : UiTestBase
{
    private ILocator HelpButton => Map.LayerPanel.Root.Locator("#o-lp-help-btn");

    [Test]
    public async Task Admin_sees_a_help_button_that_opens_the_shipped_guide_in_a_new_tab()
    {
        var map = await OpenAsAdminAsync();
        await map.OpenLayerPanelAsync();

        await Expect(HelpButton).ToBeVisibleAsync();
        await Expect(HelpButton).ToHaveAttributeAsync("target", "_blank");
        await Expect(HelpButton).ToHaveAttributeAsync("href", new Regex("/plugins/user-guide/index\\.html$"));

        var guide = await Page.Context.RunAndWaitForPageAsync(() => HelpButton.ClickAsync());
        await Expect(guide.Locator("h1")).ToHaveTextAsync("Användarhandbok");
        AssertNoJsErrors();
    }

    [Test]
    public async Task Visitors_and_admins_who_are_not_logged_in_see_no_help_button()
    {
        await Map.GotoAsync();
        await Map.OpenLayerPanelAsync();
        await Expect(HelpButton).ToHaveCountAsync(0);

        await Map.GotoAsync(admin: true);
        await Map.Login.CancelButton.ClickAsync();
        await Map.OpenLayerPanelAsync();
        await Expect(HelpButton).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Every_page_link_and_image_in_the_built_guide_resolves()
    {
        var pages = new Queue<string>(["/plugins/user-guide/index.html"]);
        var seen = new HashSet<string>();
        while (pages.Count > 0)
        {
            var url = pages.Dequeue();
            if (!seen.Add(url)) continue;
            var res = await Page.APIRequest.GetAsync(url);
            Assert.That(res.Ok, Is.True, $"{url} returned {res.Status}");
            var html = await res.TextAsync();

            foreach (Match m in Regex.Matches(html, "<img [^>]*src=\"([^\"]+)\""))
            {
                var img = await Page.APIRequest.GetAsync(Resolve(url, m.Groups[1].Value));
                Assert.That(img.Ok, Is.True, $"image {m.Groups[1].Value} on {url} returned {img.Status} (run the UserGuideScreenshots tests and rebuild)");
            }
            foreach (Match m in Regex.Matches(html, "href=\"([^\"#:]+\\.html)(#[^\"]*)?\""))
                pages.Enqueue(Resolve(url, m.Groups[1].Value));
        }
        Assert.That(seen, Has.Count.GreaterThan(5), "the guide's pages are linked from its index");
    }

    private static string Resolve(string pageUrl, string relative) =>
        new Uri(new Uri("http://guide.test" + pageUrl), relative).AbsolutePath;
}

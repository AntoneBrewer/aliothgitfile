namespace AliothStarlightNova.App.Services;

/// <summary>Registry mapping navigation keys to page types.</summary>
public sealed class PageService
{
    private readonly Dictionary<string, Type> _pages = new(StringComparer.OrdinalIgnoreCase);

    public PageService()
    {
        // Registered in App.xaml.cs after pages are created
    }

    public void Register(string key, Type pageType) => _pages[key] = pageType;

    public Type? GetPageType(string key) => _pages.GetValueOrDefault(key);
}

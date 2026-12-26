using Microsoft.AspNetCore.Components;

namespace Schemathena.Tests;

/// <summary>Navigation fictive : page ouverte à une adresse donnée.</summary>
internal sealed class FakeNavigation : NavigationManager
{
    public FakeNavigation(string uri) => Initialize(new Uri(new Uri(uri), "/").ToString(), uri);
}

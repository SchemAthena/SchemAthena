namespace Schemathena.Tests;

public class PasswordGuardTests
{
    [Theory]
    [InlineData("https://db.example.org/admin", true)]
    [InlineData("http://localhost:5080/admin", true)]
    [InlineData("http://127.0.0.1:5080/admin", true)]
    [InlineData("http://192.0.2.10:5080/admin", false)]
    [InlineData("http://db.example.org/admin", false)]
    public void A_password_is_refused_only_when_it_would_travel_in_clear(string uri, bool allowed)
    {
        var guard = new PasswordGuard(new FakeNavigation(uri));
        Assert.Equal(allowed, guard.Allowed);
        guard.Check(null);
        guard.Check("");   // mot de passe enregistré : rien ne circule
        if (allowed) guard.Check("pw"); else Assert.Throws<ArgumentException>(() => guard.Check("pw"));
    }
}

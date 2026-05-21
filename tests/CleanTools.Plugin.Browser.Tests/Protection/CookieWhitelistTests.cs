using CleanTools.Plugins.Browser.Protection;
using FsCheck;

namespace CleanTools.Plugin.Browser.Tests.Protection;

[TestClass]
public class CookieWhitelistTests
{
    private CookieWhitelist _whitelist = null!;
    private string _testDataPath = null!;

    [TestInitialize]
    public void Setup()
    {
        _testDataPath = Path.Combine(Path.GetTempPath(), $"CookieWhitelistTests_{Guid.NewGuid()}.json");
        _whitelist = new CookieWhitelist(_testDataPath);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (File.Exists(_testDataPath))
        {
            File.Delete(_testDataPath);
        }
    }

    #region Add/Remove Tests

    [TestMethod]
    public void Add_ValidDomain_AddsToDomains()
    {
        _whitelist.Add("example.com");

        Assert.AreEqual(1, _whitelist.Count);
        Assert.IsTrue(_whitelist.IsWhitelisted("example.com"));
    }

    [TestMethod]
    public void Add_DuplicateDomain_DoesNotAddTwice()
    {
        _whitelist.Add("example.com");
        _whitelist.Add("example.com");

        Assert.AreEqual(1, _whitelist.Count);
    }

    [TestMethod]
    public void Add_EmptyDomain_DoesNotAdd()
    {
        _whitelist.Add("");
        _whitelist.Add("   ");

        Assert.AreEqual(0, _whitelist.Count);
    }

    [TestMethod]
    public void Remove_ExistingDomain_RemovesFromList()
    {
        _whitelist.Add("example.com");
        _whitelist.Remove("example.com");

        Assert.AreEqual(0, _whitelist.Count);
        Assert.IsFalse(_whitelist.IsWhitelisted("example.com"));
    }

    [TestMethod]
    public void Remove_NonExistingDomain_DoesNothing()
    {
        _whitelist.Add("example.com");
        _whitelist.Remove("other.com");

        Assert.AreEqual(1, _whitelist.Count);
    }

    #endregion

    #region IsWhitelisted Tests

    [TestMethod]
    public void IsWhitelisted_ExactMatch_ReturnsTrue()
    {
        _whitelist.Add("example.com");

        Assert.IsTrue(_whitelist.IsWhitelisted("example.com"));
    }

    [TestMethod]
    public void IsWhitelisted_SubdomainMatch_ReturnsTrue()
    {
        _whitelist.Add("example.com");

        Assert.IsTrue(_whitelist.IsWhitelisted("sub.example.com"));
        Assert.IsTrue(_whitelist.IsWhitelisted("deep.sub.example.com"));
    }

    [TestMethod]
    public void IsWhitelisted_ParentDomainNotWhitelisted_ReturnsFalse()
    {
        _whitelist.Add("sub.example.com");

        Assert.IsFalse(_whitelist.IsWhitelisted("example.com"));
        Assert.IsFalse(_whitelist.IsWhitelisted("other.example.com"));
    }

    [TestMethod]
    public void IsWhitelisted_DifferentDomain_ReturnsFalse()
    {
        _whitelist.Add("example.com");

        Assert.IsFalse(_whitelist.IsWhitelisted("other.com"));
        Assert.IsFalse(_whitelist.IsWhitelisted("example.org"));
    }

    [TestMethod]
    public void IsWhitelisted_CaseInsensitive()
    {
        _whitelist.Add("Example.COM");

        Assert.IsTrue(_whitelist.IsWhitelisted("example.com"));
        Assert.IsTrue(_whitelist.IsWhitelisted("EXAMPLE.COM"));
    }

    [TestMethod]
    public void IsWhitelisted_EmptyDomain_ReturnsFalse()
    {
        _whitelist.Add("example.com");

        Assert.IsFalse(_whitelist.IsWhitelisted(""));
        Assert.IsFalse(_whitelist.IsWhitelisted(null!));
    }

    #endregion

    #region Domain Normalization Tests

    [TestMethod]
    public void Add_WithProtocol_NormalizesCorrectly()
    {
        _whitelist.Add("https://example.com");

        Assert.IsTrue(_whitelist.IsWhitelisted("example.com"));
    }

    [TestMethod]
    public void Add_WithPath_NormalizesCorrectly()
    {
        _whitelist.Add("example.com/path/to/page");

        Assert.IsTrue(_whitelist.IsWhitelisted("example.com"));
    }

    [TestMethod]
    public void Add_WithPort_NormalizesCorrectly()
    {
        _whitelist.Add("example.com:8080");

        Assert.IsTrue(_whitelist.IsWhitelisted("example.com"));
    }

    [TestMethod]
    public void Add_WithLeadingDot_NormalizesCorrectly()
    {
        _whitelist.Add(".example.com");

        Assert.IsTrue(_whitelist.IsWhitelisted("example.com"));
    }

    #endregion

    #region Persistence Tests

    [TestMethod]
    public void Whitelist_PersistsAcrossInstances()
    {
        _whitelist.Add("example.com");
        _whitelist.Add("test.org");

        var newWhitelist = new CookieWhitelist(_testDataPath);

        Assert.AreEqual(2, newWhitelist.Count);
        Assert.IsTrue(newWhitelist.IsWhitelisted("example.com"));
        Assert.IsTrue(newWhitelist.IsWhitelisted("test.org"));
    }

    [TestMethod]
    public void Clear_RemovesAllAndPersists()
    {
        _whitelist.Add("example.com");
        _whitelist.Add("test.org");
        _whitelist.Clear();

        var newWhitelist = new CookieWhitelist(_testDataPath);

        Assert.AreEqual(0, newWhitelist.Count);
    }

    #endregion

    #region Property-Based Tests

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 7: Cookie whitelist preservation
    /// For any cookie from a whitelisted domain, IsWhitelisted should return true.
    /// </summary>
    [TestMethod]
    public void Property7_WhitelistedDomain_AlwaysReturnsTrue()
    {
        var domains = new[] { "google.com", "github.com", "microsoft.com", "amazon.com" };

        Prop.ForAll(
            Arb.From(Gen.Elements(domains)),
            domain =>
            {
                var whitelist = new CookieWhitelist(
                    Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.json"));
                whitelist.Add(domain);

                return whitelist.IsWhitelisted(domain);
            }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 7: Cookie whitelist preservation
    /// Subdomains of whitelisted domains should also be whitelisted.
    /// </summary>
    [TestMethod]
    public void Property7_SubdomainOfWhitelisted_ReturnsTrue()
    {
        var domains = new[] { "google.com", "github.com", "microsoft.com" };
        var subdomains = new[] { "www", "api", "mail", "docs" };

        Prop.ForAll(
            Arb.From(Gen.Elements(domains)),
            Arb.From(Gen.Elements(subdomains)),
            (domain, subdomain) =>
            {
                var whitelist = new CookieWhitelist(
                    Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.json"));
                whitelist.Add(domain);

                var fullDomain = $"{subdomain}.{domain}";
                return whitelist.IsWhitelisted(fullDomain);
            }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Feature: browser-cleaner-advanced, Property 7: Cookie whitelist preservation
    /// Non-whitelisted domains should return false.
    /// </summary>
    [TestMethod]
    public void Property7_NonWhitelistedDomain_ReturnsFalse()
    {
        var whitelisted = new[] { "google.com", "github.com" };
        var notWhitelisted = new[] { "facebook.com", "twitter.com", "linkedin.com" };

        Prop.ForAll(
            Arb.From(Gen.Elements(notWhitelisted)),
            domain =>
            {
                var whitelist = new CookieWhitelist(
                    Path.Combine(Path.GetTempPath(), $"test_{Guid.NewGuid()}.json"));
                foreach (var d in whitelisted)
                    whitelist.Add(d);

                return !whitelist.IsWhitelisted(domain);
            }).QuickCheckThrowOnFailure();
    }

    #endregion

    #region GetAll Tests

    [TestMethod]
    public void GetAll_ReturnsAllDomains()
    {
        _whitelist.Add("example.com");
        _whitelist.Add("test.org");
        _whitelist.Add("demo.net");

        var all = _whitelist.GetAll().ToList();

        Assert.AreEqual(3, all.Count);
        Assert.IsTrue(all.Contains("example.com"));
        Assert.IsTrue(all.Contains("test.org"));
        Assert.IsTrue(all.Contains("demo.net"));
    }

    #endregion
}

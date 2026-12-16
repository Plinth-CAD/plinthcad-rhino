using PlinthRhino.Logic;
using Xunit;

namespace PlinthRhino.Tests;

public class PlinthInfoTests
{
    [Fact]
    public void UserAgentCarriesVersionsOnly() =>
        Assert.Equal("PlinthForRhino/0.1.0-alpha Rhino/8.21", PlinthInfo.UserAgent(" 0.1.0-alpha ", "8.21"));

    [Theory]
    [InlineData("", "8")]
    [InlineData("0.1.0", " ")]
    public void UserAgentRejectsBlankVersions(string plugin, string rhino) =>
        Assert.Throws<ArgumentException>(() => PlinthInfo.UserAgent(plugin, rhino));
}

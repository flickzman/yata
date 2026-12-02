using Yata.Services;

namespace Yata.Tests;

/// <summary>Fork: program names for "Show over these apps".</summary>
public class ShowOverAppsTests
{
    [Theory]
    [InlineData("firefox", "firefox")]
    [InlineData("Firefox.exe", "firefox")]
    [InlineData(" \"C:\\Program Files\\Mozilla Firefox\\firefox.exe\" ", "firefox")]
    [InlineData("Code", "code")]
    public void Names_are_normalized(string typed, string expected) =>
        Assert.Equal(expected, FullscreenWatcher.Normalize(typed));

    [Fact]
    public void Exceptions_match_however_they_were_typed()
    {
        var list = new[] { "Spotify.exe", "code" };
        Assert.True(FullscreenWatcher.IsException(list, "spotify"));
        Assert.True(FullscreenWatcher.IsException(list, "code"));
        Assert.False(FullscreenWatcher.IsException(list, "firefox"));
        Assert.False(FullscreenWatcher.IsException(list, null));
        Assert.False(FullscreenWatcher.IsException(null, "code"));
    }
}

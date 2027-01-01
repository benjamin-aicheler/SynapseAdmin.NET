using SynapseAdmin.Demo.Snapshot;
using Xunit;

namespace SynapseAdmin.Demo.Tests;

public class SitePathsTests
{
    private readonly SitePaths _paths = new(["$demo-lobby-4"]);

    [Theory]
    [InlineData("", "")]
    [InlineData("/", "")]
    [InlineData("rooms", "rooms")]
    [InlineData("/users", "users")]
    [InlineData("/users/%40alice%3Aexample.org", "users/alice")]
    [InlineData("/rooms/%21book-club%3Aexample.org", "rooms/book-club")]
    [InlineData("/rooms/%21book-club%3Aexample.org/gallery", "rooms/book-club/gallery")]
    [InlineData("/event-forensics?eventId=%24demo-lobby-4", "event-forensics/demo-lobby-4")]
    public void ToFolder_MapsPreparedPages(string url, string folder) => Assert.Equal(folder, _paths.ToFolder(url));

    [Theory]
    [InlineData("/event-forensics?eventId=%24demo-lobby-1")]
    [InlineData("login")]
    [InlineData("/Auth/SignOutAction")]
    [InlineData("/Media/Download?mxc=mxc%3A%2F%2Fexample.org%2Flobby-1")]
    [InlineData("/users/alice")]
    public void ToFolder_ReturnsNullForPagesTheDemoDoesNotHave(string url) => Assert.Null(_paths.ToFolder(url));

    [Fact]
    public void ToFolder_WithOnlyIds_LeavesOutOtherUsersAndRooms()
    {
        var paths = new SitePaths([], new HashSet<string> { "@alice:example.org" });

        Assert.Equal("users/alice", paths.ToFolder("/users/%40alice%3Aexample.org"));
        Assert.Null(paths.ToFolder("/users/%40bob%3Aexample.org"));
        Assert.Equal("users", paths.ToFolder("/users"));
    }

    [Fact]
    public void ToTabFolder_KeepsTheFirstTabOnThePageItself()
    {
        Assert.Equal("rooms/lobby", SitePaths.ToTabFolder("rooms/lobby", 0, "Messages"));
        Assert.Equal("rooms/lobby/state-events", SitePaths.ToTabFolder("rooms/lobby", 2, "STATE EVENTS"));
    }

    [Theory]
    [InlineData("", "", "./")]
    [InlineData("", "rooms", "./rooms/")]
    [InlineData("rooms/lobby", "", "../../")]
    [InlineData("rooms/lobby", "users/alice", "../../users/alice/")]
    public void ToRelativeLink_ClimbsToTheSiteRoot(string from, string target, string link) =>
        Assert.Equal(link, SitePaths.ToRelativeLink(from, target));

    [Fact]
    public void ToRelativeLink_ForAFile_HasNoTrailingSlash() =>
        Assert.Equal("../media/lobby-1.svg", SitePaths.ToRelativeLink("rooms", "media/lobby-1.svg", isFile: true));

    [Fact]
    public void MediaIdOf_ReadsTheIdFromTheMxcUri()
    {
        Assert.Equal("lobby-1", SitePaths.MediaIdOf("/Media/Preview?mxc=mxc%3A%2F%2Fexample.org%2Flobby-1&mimeType=image%2Fpng"));
        Assert.Null(SitePaths.MediaIdOf("/rooms"));
    }
}

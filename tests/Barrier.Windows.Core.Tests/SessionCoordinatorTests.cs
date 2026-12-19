using Xunit;
using Barrier.Windows.Core.Models;
using Barrier.Windows.Core.Services;

namespace Barrier.Windows.Core.Tests;

public class SessionCoordinatorTests
{
    [Fact]
    public void PersistsStrictSessionAndFreezesAllowLists()
    {
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var coordinator = new SessionCoordinator(file);
            var session = coordinator.StartStrictSession(TimeSpan.FromMinutes(30),
                new[] { Path.Combine(Path.GetTempPath(), "editor.exe") },
                new[] { "github.com" });
            var loaded = coordinator.Load();
            Assert.NotNull(loaded);
            Assert.Equal(session.Id, loaded!.Id);
            Assert.True(loaded.IsStrict);
            Assert.Equal(new[] { "github.com" }, loaded.AllowedWebsiteDomains);
            Assert.Equal(SessionStatus.Active, loaded.Status);
        }
        finally { if (File.Exists(file)) File.Delete(file); }
    }

    [Fact]
    public void DoesNotReplaceAnActiveStrictSession()
    {
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var coordinator = new SessionCoordinator(file);
            coordinator.StartStrictSession(TimeSpan.FromMinutes(20),
                new[] { Path.Combine(Path.GetTempPath(), "editor.exe") },
                new[] { "github.com" });
            Assert.Throws<InvalidOperationException>(() => coordinator.StartStrictSession(
                TimeSpan.FromMinutes(20), new[] { Path.Combine(Path.GetTempPath(), "editor.exe") },
                new[] { "microsoft.com" }));
        }
        finally { if (File.Exists(file)) File.Delete(file); }
    }
}

using Xunit;
using Barrier.Windows.Core.Models;
using Barrier.Windows.Core.Services;
using System.Text.Json;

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
            Assert.Contains("\"SchemaVersion\": 1", File.ReadAllText(file));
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

    [Fact]
    public void MigratesLegacySessionFileToCurrentSchema()
    {
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var now = DateTimeOffset.UtcNow;
            var legacy = new FocusSession(
                Guid.NewGuid(), now, now.AddMinutes(30),
                new[] { Path.Combine(Path.GetTempPath(), "editor.exe") },
                new[] { "github.com" }, true);
            File.WriteAllText(file, JsonSerializer.Serialize(legacy));

            var loaded = new SessionCoordinator(file).Load();

            Assert.Equal(legacy.Id, loaded!.Id);
            Assert.Contains("\"SchemaVersion\": 1", File.ReadAllText(file));
        }
        finally { if (File.Exists(file)) File.Delete(file); }
    }

    [Fact]
    public void RejectsUnsupportedSessionSchemaWithoutOverwritingIt()
    {
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        const string unsupported = "{\"SchemaVersion\":99,\"Session\":{}}";
        try
        {
            File.WriteAllText(file, unsupported);

            Assert.Throws<InvalidDataException>(() => new SessionCoordinator(file).Load());
            Assert.Equal(unsupported, File.ReadAllText(file));
        }
        finally { if (File.Exists(file)) File.Delete(file); }
    }
}

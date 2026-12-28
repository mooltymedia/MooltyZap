using System.IO.Compression;
using MooltyZap.Core.Updates;

namespace MooltyZap.Tests.Updates;

public sealed class UpdateFilesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "mooltyzap-tests", Guid.NewGuid().ToString("N"));
    private readonly string _source;
    private readonly string _target;

    public UpdateFilesTests()
    {
        _source = Directory.CreateDirectory(Path.Combine(_root, "source")).FullName;
        _target = Directory.CreateDirectory(Path.Combine(_root, "target")).FullName;
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Replace_ReplacesProgramFilesAndKeepsUserFiles()
    {
        Write(_source, "MooltyZap.exe", "new");
        Write(_source, "added.dll", "new");
        Write(_source, "config.json", "new");
        Write(_source, "mooltyzap.db", "new");
        Write(_target, "MooltyZap.exe", "old");
        Write(_target, "config.json", "mine");
        Write(_target, "mooltyzap.db", "mine");

        UpdateFiles.Replace(_source, Path.Combine(_target, "MooltyZap.exe"));

        Assert.Equal("new", Read("MooltyZap.exe"));
        Assert.Equal("new", Read("added.dll"));
        Assert.Equal("mine", Read("config.json"));
        Assert.Equal("mine", Read("mooltyzap.db"));
        Assert.Equal(4, Directory.GetFiles(_target).Length);
    }

    [Fact]
    public void Replace_KeepsTheNameOfARenamedExecutable()
    {
        Write(_source, "MooltyZap.exe", "new");
        Write(_target, "Jeu.exe", "old");

        UpdateFiles.Replace(_source, Path.Combine(_target, "Jeu.exe"));

        Assert.Equal("new", Read("Jeu.exe"));
        Assert.Single(Directory.GetFiles(_target));
    }

    [Fact]
    public void Replace_RenewsThePictures()
    {
        Write(_source, "MooltyZap.exe", "new");
        Write(_target, "MooltyZap.exe", "old");
        var source = Directory.CreateDirectory(Path.Combine(_source, "Images")).FullName;
        var target = Directory.CreateDirectory(Path.Combine(_target, "Images")).FullName;
        Write(source, "Q1.jpg", "new");
        Write(source, "Q2.jpg", "new");
        Write(target, "Q1.jpg", "old");
        Write(target, "Q9.jpg", "old");

        UpdateFiles.Replace(_source, Path.Combine(_target, "MooltyZap.exe"));

        Assert.Equal(["Q1.jpg", "Q2.jpg"], Directory.GetFiles(target).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.All(Directory.GetFiles(target), path => Assert.Equal("new", File.ReadAllText(path)));
    }

    [Fact]
    public void Replace_WhenAFileIsLocked_RestoresEverything()
    {
        Write(_source, "MooltyZap.exe", "new");
        Write(_source, "added.dll", "new");
        Write(_source, "locked.dll", "new");
        Write(_target, "MooltyZap.exe", "old");
        Write(_target, "locked.dll", "old");

        using (new FileStream(Path.Combine(_target, "locked.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.ThrowsAny<IOException>(() => UpdateFiles.Replace(_source, Path.Combine(_target, "MooltyZap.exe")));
        }

        Assert.Equal("old", Read("MooltyZap.exe"));
        Assert.Equal("old", Read("locked.dll"));
        Assert.Equal(2, Directory.GetFiles(_target).Length);
    }

    [Fact]
    public void Extract_ReturnsTheExecutable()
    {
        Write(_source, "MooltyZap.exe", "new");
        var archivePath = Path.Combine(_root, "MooltyZap-4.2.0-portable.zip");
        ZipFile.CreateFromDirectory(_source, archivePath);

        var executablePath = UpdateFiles.Extract(archivePath);

        Assert.Equal(Path.Combine(_root, "MooltyZap-4.2.0-portable", "MooltyZap.exe"), executablePath);
        Assert.Equal("new", File.ReadAllText(executablePath));
    }

    [Fact]
    public void Extract_WithoutTheExecutable_Fails()
    {
        Write(_source, "other.txt", "x");
        var archivePath = Path.Combine(_root, "MooltyZap-4.2.0-portable.zip");
        ZipFile.CreateFromDirectory(_source, archivePath);

        Assert.Throws<UpdateCorruptedException>(() => UpdateFiles.Extract(archivePath));
    }

    [Fact]
    public void Clear_RemovesOnlyTheUpdates()
    {
        Write(Directory.CreateDirectory(UpdateFiles.DirectoryIn(_target)).FullName, "MooltyZap.zip", "x");
        Write(_target, "mooltyzap.db", "mine");

        UpdateFiles.Clear(_target);
        UpdateFiles.Clear(_target);

        Assert.False(Directory.Exists(UpdateFiles.DirectoryIn(_target)));
        Assert.Equal("mine", Read("mooltyzap.db"));
    }

    [Theory]
    [InlineData("MooltyZap.dll", null)]
    [InlineData("unins000.exe", InstallationKind.Setup)]
    [InlineData("wpfgfx_cor3.dll", InstallationKind.PortableWithRuntime)]
    [InlineData("e_sqlite3.dll", InstallationKind.PortableWithoutRuntime)]
    public void Detect_ReadsTheKindFromTheFiles(string fileName, InstallationKind? expected)
    {
        Write(_target, "MooltyZap.exe", "x");
        Write(_target, fileName, "x");

        Assert.Equal(expected, InstallationKinds.Detect(_target));
    }

    [Fact]
    public void Command_RoundTrips()
    {
        var command = new UpdateCommand(Path.Combine(_target, "MooltyZap.exe"), 42, ["--MooltyZap:Sounds", "false"]);

        var parsed = UpdateCommand.Parse(command.ToArguments());

        Assert.NotNull(parsed);
        Assert.Equal(command.ExecutablePath, parsed.ExecutablePath);
        Assert.Equal(42, parsed.ProcessId);
        Assert.Equal(command.Arguments, parsed.Arguments);
        Assert.Null(UpdateCommand.Parse([]));
        Assert.Null(UpdateCommand.Parse(["--install-update", "MooltyZap.exe", "42"]));
        Assert.Null(UpdateCommand.Parse(["--MooltyZap:Sounds", "false", "x"]));
    }

    private static void Write(string directory, string name, string content) => File.WriteAllText(Path.Combine(directory, name), content);

    private string Read(string name) => File.ReadAllText(Path.Combine(_target, name));
}

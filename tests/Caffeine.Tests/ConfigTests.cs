namespace Caffeine.Tests;

internal static class ConfigTests
{
    public static void MissingFileLoadsAsUnconfigured()
    {
        using var temp = new TempDirectory();
        var store = new ConfigStore(Path.Combine(temp.DirectoryPath, "missing.json"));

        AppConfig config = store.Load();

        Assert.Equal(null, config.TargetPath);
        Assert.Equal(null, config.TargetFileName);
        Assert.Equal(null, config.TargetProcessName);
    }

    public static void SaveCreatesDirectoryAndRoundTripsPath()
    {
        using var temp = new TempDirectory();
        string file = Path.Combine(temp.DirectoryPath, "nested", "deeper", "config.json");
        string target = @"C:\Program Files\My App\example.exe";
        var store = new ConfigStore(file);

        store.Save(new AppConfig { TargetPath = target });

        Assert.True(File.Exists(file));
        Assert.False(File.Exists(file + ".tmp"));
        string json = File.ReadAllText(file);
        Assert.Contains("\"targetPath\"", json);
        Assert.Contains("example.exe", json);

        AppConfig loaded = store.Load();
        Assert.Equal(target, loaded.TargetPath);
        Assert.Equal("example.exe", loaded.TargetFileName);
        Assert.Equal("example", loaded.TargetProcessName);
    }

    public static void SaveOverwritesExistingConfiguration()
    {
        using var temp = new TempDirectory();
        string file = Path.Combine(temp.DirectoryPath, "config.json");
        var store = new ConfigStore(file);

        store.Save(new AppConfig { TargetPath = @"C:\Apps\first.exe" });
        store.Save(new AppConfig { TargetPath = @"C:\Apps\second.exe" });

        AppConfig loaded = store.Load();
        Assert.Equal(@"C:\Apps\second.exe", loaded.TargetPath);
        Assert.False(File.Exists(file + ".tmp"));
    }

    public static void MalformedFilesLoadAsUnconfigured()
    {
        using var temp = new TempDirectory();
        string file = Path.Combine(temp.DirectoryPath, "config.json");
        var store = new ConfigStore(file);
        string[] badContents =
        {
            "",
            "{",
            "null",
            "[]",
            "{\"targetPath\": 42}",
            "not json at all",
        };

        foreach (string contents in badContents)
        {
            File.WriteAllText(file, contents);
            AppConfig config = store.Load();
            Assert.Equal(null, config.TargetPath);
            Assert.Equal(null, config.TargetFileName);
            Assert.Equal(null, config.TargetProcessName);
        }
    }

    public static void LoadAcceptsHandEditedJson()
    {
        using var temp = new TempDirectory();
        string file = Path.Combine(temp.DirectoryPath, "config.json");
        File.WriteAllText(
            file,
            "{\n  // hand edited\n  \"TargetPath\": \"C:\\\\Tools\\\\demo.exe\",\n}\n");

        AppConfig loaded = new ConfigStore(file).Load();

        Assert.Equal(@"C:\Tools\demo.exe", loaded.TargetPath);
        Assert.Equal("demo.exe", loaded.TargetFileName);
        Assert.Equal("demo", loaded.TargetProcessName);
    }

    public static void ProcessNameIsDerivedFromFileName()
    {
        var typical = new AppConfig { TargetPath = @"C:\Apps\Example Game.exe" };
        Assert.Equal("Example Game.exe", typical.TargetFileName);
        Assert.Equal("Example Game", typical.TargetProcessName);

        var padded = new AppConfig { TargetPath = "  example.exe  " };
        Assert.Equal("example.exe", padded.TargetFileName);
        Assert.Equal("example", padded.TargetProcessName);

        Assert.Equal(null, new AppConfig().TargetProcessName);
        Assert.Equal(null, new AppConfig { TargetPath = "   " }.TargetProcessName);
        Assert.Equal(null, new AppConfig { TargetPath = @"C:\Apps\" }.TargetFileName);
        Assert.Equal(null, new AppConfig { TargetPath = @".exe" }.TargetProcessName);
    }
}

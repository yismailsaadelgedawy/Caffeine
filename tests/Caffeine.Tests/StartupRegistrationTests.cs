using Microsoft.Win32;

namespace Caffeine.Tests;

internal static class StartupRegistrationTests
{
    public static void BuildCommandQuotesTheExecutablePath()
    {
        Assert.Equal(
            "\"C:\\Program Files\\Caffeine\\Caffeine.exe\"",
            StartupRegistration.BuildCommand(@"C:\Program Files\Caffeine\Caffeine.exe"));
        Assert.Equal("\"C:\\Caffeine.exe\"", StartupRegistration.BuildCommand(@"C:\Caffeine.exe"));
    }

    public static void MissingValueIsNotEnabled()
    {
        string keyPath = UniqueTestKeyPath();
        try
        {
            var registration = new StartupRegistration(keyPath, "Missing");
            Assert.False(registration.IsEnabled());
        }
        finally
        {
            DeleteTestKey(keyPath);
        }
    }

    public static void EnableAndDisableRoundTripInThrowawayKey()
    {
        string keyPath = UniqueTestKeyPath();
        try
        {
            var registration = new StartupRegistration(keyPath, "CaffeineTest");
            Assert.False(registration.IsEnabled());

            registration.Enable();
            Assert.True(registration.IsEnabled());

            using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath))
            {
                Assert.NotNull(key);
                Assert.Equal(
                    StartupRegistration.BuildCommand(Environment.ProcessPath!),
                    (string?)key.GetValue("CaffeineTest"));
                Assert.Equal(RegistryValueKind.String, key.GetValueKind("CaffeineTest"));
            }

            registration.Disable();
            Assert.False(registration.IsEnabled());

            // Disabling again is harmless.
            registration.Disable();
            Assert.False(registration.IsEnabled());
        }
        finally
        {
            DeleteTestKey(keyPath);
        }
    }

    public static void EmptyValueIsNotEnabled()
    {
        string keyPath = UniqueTestKeyPath();
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath))
            {
                key.SetValue("Empty", "", RegistryValueKind.String);
            }

            Assert.False(new StartupRegistration(keyPath, "Empty").IsEnabled());
        }
        finally
        {
            DeleteTestKey(keyPath);
        }
    }

    private static string UniqueTestKeyPath()
    {
        return @"Software\Caffeine.Tests." + Guid.NewGuid().ToString("N");
    }

    private static void DeleteTestKey(string keyPath)
    {
        Registry.CurrentUser.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
    }
}

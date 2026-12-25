using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Caffeine.Tests;

internal static class TestRunner
{
    private static int _passed;
    private static int _failed;

    public static void Run(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine("PASS  " + name);
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine("FAIL  " + name);
            Console.WriteLine("      " + ex.Message.Replace("\n", "\n      "));
        }
    }

    public static int Finish()
    {
        Console.WriteLine();
        Console.WriteLine($"{_passed} passed, {_failed} failed");
        return _failed == 0 ? 0 : 1;
    }
}

internal static class Assert
{
    public static void Equal<T>(T expected, T actual, [CallerArgumentExpression(nameof(actual))] string? expression = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new Exception($"{expression}: expected <{Format(expected)}>, got <{Format(actual)}>");
        }
    }

    public static void True(bool condition, [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (!condition)
        {
            throw new Exception($"{expression}: expected true");
        }
    }

    public static void False(bool condition, [CallerArgumentExpression(nameof(condition))] string? expression = null)
    {
        if (condition)
        {
            throw new Exception($"{expression}: expected false");
        }
    }

    public static void NotNull([NotNull] object? value, [CallerArgumentExpression(nameof(value))] string? expression = null)
    {
        if (value is null)
        {
            throw new Exception($"{expression}: expected non-null");
        }
    }

    public static void Contains(string expectedSubstring, string actual, [CallerArgumentExpression(nameof(actual))] string? expression = null)
    {
        if (!actual.Contains(expectedSubstring, StringComparison.Ordinal))
        {
            throw new Exception($"{expression}: expected to contain <{expectedSubstring}>, got <{actual}>");
        }
    }

    public static void DoesNotContain(string unexpectedSubstring, string actual, [CallerArgumentExpression(nameof(actual))] string? expression = null)
    {
        if (actual.Contains(unexpectedSubstring, StringComparison.Ordinal))
        {
            throw new Exception($"{expression}: expected not to contain <{unexpectedSubstring}>, got <{actual}>");
        }
    }

    private static string Format<T>(T value)
    {
        return value is null ? "null" : value.ToString() ?? "";
    }
}

/// <summary>A throwaway directory under the user's temp folder, deleted on dispose.</summary>
internal sealed class TempDirectory : IDisposable
{
    public TempDirectory()
    {
        DirectoryPath = Path.Combine(Path.GetTempPath(), "Caffeine.Tests." + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DirectoryPath);
    }

    public string DirectoryPath { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(DirectoryPath, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

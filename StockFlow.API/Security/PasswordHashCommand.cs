using System.Text;
using StockFlow.BLL.Security;

namespace StockFlow.API.Security;

internal static class PasswordHashCommand
{
    public static bool TryRun(string[] args)
    {
        if (!args.Contains("--hash-password", StringComparer.Ordinal)) return false;
        if (Console.IsInputRedirected) throw new InvalidOperationException("Use an interactive terminal to generate the password hash.");
        Console.Write("Password (at least 12 characters, at most 72 UTF-8 bytes): ");
        var buffer = new StringBuilder();
        while (true)
        {
            var pressed = Console.ReadKey(intercept: true);
            if (pressed.Key == ConsoleKey.Enter) break;
            if (pressed.Key == ConsoleKey.Backspace) { if (buffer.Length > 0) buffer.Length--; }
            else if (!char.IsControl(pressed.KeyChar)) buffer.Append(pressed.KeyChar);
        }
        Console.WriteLine();
        Console.WriteLine(PasswordCodec.HashRandom(buffer.ToString()));
        return true;
    }
}

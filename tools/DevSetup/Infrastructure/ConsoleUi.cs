using System.Text;

namespace DevSetup.Infrastructure;

public static class ConsoleUi
{
    public static void Heading(string text)
    {
        Console.WriteLine();
        Console.WriteLine($"== {text}");
    }

    public static void Step(string text) => Console.WriteLine($"   {text}");

    public static void Ok(string text) => Write("   OK    ", ConsoleColor.Green, text);

    public static void Skipped(string text) => Write("   SKIP  ", ConsoleColor.DarkGray, text);

    public static void Warning(string text) => Write("   WARN  ", ConsoleColor.Yellow, text);

    public static void Failed(string text) => Write("   FAIL  ", ConsoleColor.Red, text);

    public static bool Confirm(string prompt, string expectedAnswer)
    {
        Console.Write($"   {prompt} Type '{expectedAnswer}' to continue: ");
        return string.Equals(Console.ReadLine()?.Trim(), expectedAnswer, StringComparison.Ordinal);
    }

    public static string ReadSecret(string prompt)
    {
        Console.Write($"   {prompt}: ");
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? string.Empty;
        }

        var secret = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return secret.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (secret.Length > 0)
                {
                    secret.Length--;
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                secret.Append(key.KeyChar);
            }
        }
    }

    private static void Write(string label, ConsoleColor color, string text)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(label);
        Console.ForegroundColor = previous;
        Console.WriteLine(text);
    }
}

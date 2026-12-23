using System.Text;

namespace DugunSalonTakip.Operator;

/// <summary>Asks for a password without showing it; from redirected input, takes the first line.</summary>
internal static class PasswordPrompt
{
    public static string Read()
    {
        if (Console.IsInputRedirected)
        {
            using var input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8);
            return input.ReadLine() ?? "";
        }

        Console.Write("Geçici parola (yazarken görünmez): ");
        var password = new StringBuilder();
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                // A character outside the basic plane takes two places.
                var last = password.Length > 1 && char.IsLowSurrogate(password[^1]) ? 2 : 1;
                password.Length = Math.Max(0, password.Length - last);
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }

        Console.WriteLine();
        return password.ToString();
    }
}

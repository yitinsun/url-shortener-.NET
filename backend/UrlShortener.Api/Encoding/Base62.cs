namespace UrlShortener.Api.Encoding;

public static class Base62
{
    public const string Alphabet = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private static readonly Dictionary<char, int> Index = Alphabet
        .Select((character, index) => (character, index))
        .ToDictionary(pair => pair.character, pair => pair.index);

    public static string Encode(long value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "id must be non-negative");
        }

        if (value == 0)
        {
            return "0";
        }

        var characters = new Stack<char>();
        var remaining = value;
        while (remaining > 0)
        {
            characters.Push(Alphabet[(int)(remaining % 62)]);
            remaining /= 62;
        }

        return new string(characters.ToArray());
    }

    public static long Decode(string code)
    {
        if (string.IsNullOrEmpty(code))
        {
            throw new ArgumentException("short code is empty", nameof(code));
        }

        long total = 0;
        foreach (var character in code)
        {
            if (!Index.TryGetValue(character, out var digit))
            {
                throw new ArgumentException("short code is not Base62", nameof(code));
            }

            total = checked(total * 62 + digit);
        }

        return total;
    }
}

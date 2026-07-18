namespace NetNotion.Domain.Common;

public static class FractionalIndex
{
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

    public static string Between(string? previous, string? next)
    {
        previous ??= string.Empty;
        next ??= string.Empty;

        var result = string.Empty;
        var index = 0;

        while (true)
        {
            var prevDigit = index < previous.Length ? Alphabet.IndexOf(previous[index]) : 0;
            var nextDigit = index < next.Length ? Alphabet.IndexOf(next[index]) : Alphabet.Length - 1;

            if (prevDigit < 0 || nextDigit < 0)
            {
                throw new DomainException("Sort keys may only contain base62 characters.");
            }

            if (nextDigit - prevDigit > 1)
            {
                var middle = (prevDigit + nextDigit) / 2;
                return result + Alphabet[middle];
            }

            result += Alphabet[prevDigit];
            index++;
        }
    }
}

using UrlShortener.Api.Encoding;

namespace UrlShortener.Api.Tests.Encoding;

public class Base62Tests
{
    [Fact]
    public void Pivot_is_five_to_seven_alphanumeric_characters()
    {
        var code = Base62.Encode(56800235);

        Assert.Matches("^[0-9A-Za-z]+$", code);
        Assert.InRange(code.Length, 5, 7);
    }

    [Fact]
    public void Alphabet_excludes_plus_and_slash()
    {
        var code = Base62.Encode(long.MaxValue);

        Assert.DoesNotContain('+', code);
        Assert.DoesNotContain('/', code);
    }

    [Fact]
    public void Max_signed_64_bit_round_trips()
    {
        var code = Base62.Encode(long.MaxValue);

        Assert.Equal(long.MaxValue, Base62.Decode(code));
    }

    [Fact]
    public void Random_positive_ids_round_trip()
    {
        var random = new Random(56800235);
        for (var index = 0; index < 40; index++)
        {
            var id = random.NextInt64(1, long.MaxValue);
            Assert.Equal(id, Base62.Decode(Base62.Encode(id)));
        }
    }
}

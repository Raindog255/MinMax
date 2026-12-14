using MinMax.Application;

namespace MinMax.Tests;

public class AuthTokensTests
{
    [Fact]
    public void Invite_codes_are_unique_and_prefixed()
    {
        var a = AuthTokens.CreateInviteCode();
        var b = AuthTokens.CreateInviteCode();

        Assert.StartsWith("mm-", a);
        Assert.StartsWith("mm-", b);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Access_token_hash_is_stable_and_hex()
    {
        var token = AuthTokens.CreateAccessToken();
        var hash1 = AuthTokens.HashToken(token);
        var hash2 = AuthTokens.HashToken(token);

        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1, hash2);
        Assert.Matches("^[0-9a-f]+$", hash1);
        Assert.NotEqual(hash1, AuthTokens.HashToken(token + "x"));
    }
}

using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SampleSense.Infrastructure.Identity;

namespace SampleSense.Tests.UnitTests.Identity;

public class JwtTokenGeneratorTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        SigningKey = "unit-test-signing-key-that-is-at-least-32-bytes",
        ExpiryMinutes = 60,
    };

    [Fact]
    public async Task Create_IssuesValidTokenWithUserAndRoleClaims()
    {
        var now = DateTimeOffset.UtcNow;
        var generator = new JwtTokenGenerator(Microsoft.Extensions.Options.Options.Create(Options), new FakeTimeProvider(now));
        var user = new ApplicationUser { Id = Guid.NewGuid(), Email = "tech@samplesense.test", FullName = "Lab Tech" };

        var (token, expiresAt) = generator.Create(user, ["LabTechnician", "Viewer"]);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = JwtTokenGenerator.CreateSigningKey(Options.SigningKey),
        });

        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.Equal(user.Id.ToString(), result.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal(
            ["LabTechnician", "Viewer"],
            result.ClaimsIdentity.FindAll(JwtTokenGenerator.RoleClaim).Select(c => c.Value).Order());
        Assert.Equal(now.UtcDateTime.AddMinutes(60), expiresAt, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Token_SignedWithDifferentKey_IsRejected()
    {
        var generator = new JwtTokenGenerator(Microsoft.Extensions.Options.Options.Create(Options), TimeProvider.System);
        var (token, _) = generator.Create(new ApplicationUser { Id = Guid.NewGuid(), Email = "a@b.c", FullName = "A" }, []);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer,
            ValidAudience = Options.Audience,
            IssuerSigningKey = JwtTokenGenerator.CreateSigningKey("a-completely-different-signing-key-32-bytes+"),
        });

        Assert.False(result.IsValid);
    }
}

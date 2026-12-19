using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskHub.Domain.Users;
using TaskHub.Infrastructure.Security;
using TaskHub.Tests.Application;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Infrastructure;

public class SecurityTests
{
    private static readonly JwtOptions ValidOptions = new()
    {
        Issuer = "taskhub-tests",
        Audience = "taskhub-tests-clients",
        SigningKey = "chave-de-teste-com-pelo-menos-32-bytes!!",
        ExpirationMinutes = 30,
    };

    [Fact]
    public void PasswordHasher_VerifiesOnlyTheOriginalPassword()
    {
        var hasher = new IdentityPasswordHasher();

        var hash = hasher.Hash("SenhaForte1");

        Assert.NotEqual("SenhaForte1", hash);
        Assert.True(hasher.Verify(hash, "SenhaForte1"));
        Assert.False(hasher.Verify(hash, "senhaforte1"));
    }

    [Fact]
    public void PasswordHasher_UsesRandomSalt()
    {
        var hasher = new IdentityPasswordHasher();

        Assert.NotEqual(hasher.Hash("SenhaForte1"), hasher.Hash("SenhaForte1"));
    }

    [Fact]
    public void Jwt_ExpiresAfterConfiguredMinutes()
    {
        var provider = new JwtAccessTokenProvider(Options.Create(ValidOptions), new FixedTimeProvider(Now));

        var token = provider.Create(NewUser());

        Assert.Equal(Now.AddMinutes(ValidOptions.ExpirationMinutes), token.ExpiresAt);
    }

    [Fact]
    public async Task Jwt_IsValidForConfiguredIssuerAudienceAndKey_AndCarriesClaims()
    {
        var user = NewUser(UserRole.Admin);
        var token = new JwtAccessTokenProvider(Options.Create(ValidOptions), TimeProvider.System).Create(user);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Value, ValidationParameters(ValidOptions.SigningKey));

        Assert.True(result.IsValid, result.Exception?.Message);
        Assert.Equal(user.Id.ToString(), result.Claims[TaskHubClaims.UserId]);
        Assert.Equal(user.Email, result.Claims[TaskHubClaims.Email]);
        Assert.Equal("Admin", result.Claims[TaskHubClaims.Role]);
    }

    [Fact]
    public async Task Jwt_SignedWithAnotherKey_IsRejected()
    {
        var token = new JwtAccessTokenProvider(Options.Create(ValidOptions), TimeProvider.System).Create(NewUser());

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token.Value,
            ValidationParameters("outra-chave-qualquer-com-mais-de-32-bytes"));

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("", "aud", "chave-de-teste-com-pelo-menos-32-bytes!!", 30)]
    [InlineData("iss", "", "chave-de-teste-com-pelo-menos-32-bytes!!", 30)]
    [InlineData("iss", "aud", "curta-demais", 30)]
    [InlineData("iss", "aud", "chave-de-teste-com-pelo-menos-32-bytes!!", 0)]
    public void JwtOptionsValidator_RejectsIncompleteOrWeakConfiguration(string issuer, string audience, string key, int minutes)
    {
        var options = new JwtOptions { Issuer = issuer, Audience = audience, SigningKey = key, ExpirationMinutes = minutes };

        Assert.True(new JwtOptionsValidator().Validate(null, options).Failed);
    }

    [Fact]
    public void JwtOptionsValidator_AcceptsValidConfiguration()
    {
        Assert.True(new JwtOptionsValidator().Validate(null, ValidOptions).Succeeded);
    }

    private static User NewUser(UserRole role = UserRole.User) =>
        User.Create("Ana", "ana@mail.com", "hash", role, Now);

    private static TokenValidationParameters ValidationParameters(string signingKey) => new()
    {
        ValidIssuer = ValidOptions.Issuer,
        ValidAudience = ValidOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
    };
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using TaskHub.Application.Users;
using TaskHub.Application.Users.Register;
using TaskHub.Application.Users.UpdateProfile;
using TaskHub.Domain.Users;
using TaskHub.Infrastructure.Security;
using TaskHub.Tests.Application;
using static TaskHub.Tests.Integration.ApiTestClient;

namespace TaskHub.Tests.Integration;

[Collection(IntegrationTestGroup.Name)]
[Trait("Category", "Integration")]
public class AuthEndpointsTests(TaskHubApiFactory factory)
{
    [Fact]
    public async Task Register_CreatesRegularUserAndPointsToMe()
    {
        var client = factory.CreateClient();
        var email = UniqueEmail();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("Ana", email.ToUpperInvariant(), Password), Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/v1/auth/me", response.Headers.Location?.AbsolutePath);
        var user = await response.ReadAsync<UserResponse>();
        Assert.Equal(email, user.Email);
        Assert.Equal(UserRole.User, user.Role);
    }

    [Fact]
    public async Task Register_WithEmailInUse_Returns409WithCode()
    {
        var client = factory.CreateClient();
        var email = UniqueEmail();
        await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("Ana", email, Password), Json);

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("Outra", email, Password), Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("user.email_in_use", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Register_WithWeakPassword_Returns400WithFieldError()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("Ana", UniqueEmail(), "fraca"), Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (problem, code) = await response.ReadProblemAsync();
        Assert.Equal("validation_failed", code);
        Assert.Contains("\"password\"", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal(400, problem.Status);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var (_, user) = await factory.CreateAuthenticatedClientAsync();

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/login", new { email = user.Email, password = "Errada123" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("auth.invalid_credentials", (await response.ReadProblemAsync()).Code);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsTheTokenOwner()
    {
        var (client, user) = await factory.CreateAuthenticatedClientAsync();

        var me = await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<UserResponse>();

        Assert.Equal(user.Id, me.Id);
    }

    [Fact]
    public async Task UpdateMe_ChangesTheName()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PutAsJsonAsync("/api/v1/auth/me", new UpdateProfileRequest("Nome Novo"), Json);

        Assert.Equal("Nome Novo", (await response.ReadAsync<UserResponse>()).Name);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401ProblemDetails()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTamperedToken_Returns401()
    {
        var (client, _) = await factory.CreateAuthenticatedClientAsync();
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token[..^4] + "AAAA");

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithExpiredToken_Returns401()
    {
        var (_, user) = await factory.CreateAuthenticatedClientAsync();

        // Token legítimo (mesma chave, emissor e audiência) emitido há duas horas, com validade de 60 min.
        var expired = IssueToken(user, issuedAt: DateTimeOffset.UtcNow.AddHours(-2), issuer: TaskHubApiFactory.JwtIssuer);

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetMeAsync(expired)).StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTokenFromAnotherIssuer_Returns401()
    {
        var (_, user) = await factory.CreateAuthenticatedClientAsync();

        var foreign = IssueToken(user, issuedAt: DateTimeOffset.UtcNow, issuer: "outro-emissor");

        Assert.Equal(HttpStatusCode.Unauthorized, (await GetMeAsync(foreign)).StatusCode);
    }

    [Fact]
    public async Task HealthReady_ReachesTheDatabase()
    {
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().GetAsync("/health/ready")).StatusCode);
    }

    private static string IssueToken(UserResponse user, DateTimeOffset issuedAt, string issuer)
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = issuer,
            Audience = TaskHubApiFactory.JwtAudience,
            SigningKey = TaskHubApiFactory.JwtSigningKey,
            ExpirationMinutes = 60,
        });

        var domainUser = User.Create(user.Name, user.Email, "hash", user.Role, issuedAt);

        return new JwtAccessTokenProvider(options, new FixedTimeProvider(issuedAt)).Create(domainUser).Value;
    }

    private async Task<HttpResponseMessage> GetMeAsync(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.GetAsync("/api/v1/auth/me");
    }
}

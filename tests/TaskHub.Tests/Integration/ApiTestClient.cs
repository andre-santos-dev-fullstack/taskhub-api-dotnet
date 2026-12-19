using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using TaskHub.Application.Users;
using TaskHub.Application.Users.Login;
using TaskHub.Application.Users.Register;

namespace TaskHub.Tests.Integration;

/// <summary>Atalhos para os testes falarem com a API como um cliente real.</summary>
internal static class ApiTestClient
{
    public const string Password = "SenhaForte1";

    /// <summary>Mesmas opções de JSON da API: camelCase e enums por nome.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>E-mail único por chamada: isola os dados de cada teste no banco compartilhado.</summary>
    public static string UniqueEmail(string prefix = "user") => $"{prefix}-{Guid.NewGuid():N}@taskhub.test";

    public static async Task<(HttpClient Client, UserResponse User)> CreateAuthenticatedClientAsync(
        this TaskHubApiFactory factory,
        string? email = null)
    {
        var client = factory.CreateClient();
        email ??= UniqueEmail();

        var registered = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterUserRequest("Usuário de Teste", email, Password), Json);
        registered.EnsureSuccessStatusCode();

        var auth = await client.LoginAsync(email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        return (client, auth.User);
    }

    public static async Task<HttpClient> CreateAdminClientAsync(this TaskHubApiFactory factory)
    {
        var client = factory.CreateClient();
        var auth = await client.LoginAsync(TaskHubApiFactory.AdminEmail, TaskHubApiFactory.AdminPassword);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    public static async Task<AuthResponse> LoginAsync(this HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, password), Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponse>(Json))!;
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    /// <summary>Lê o ProblemDetails e o código de erro estável (<c>code</c>) da resposta.</summary>
    public static async Task<(ProblemDetails Problem, string? Code)> ReadProblemAsync(this HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = (await response.Content.ReadFromJsonAsync<ProblemDetails>(Json))!;
        var code = problem.Extensions.TryGetValue("code", out var value) ? value?.ToString() : null;

        return (problem, code);
    }
}

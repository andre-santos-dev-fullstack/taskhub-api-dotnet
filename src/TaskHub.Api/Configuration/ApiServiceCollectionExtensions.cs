using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TaskHub.Api.ErrorHandling;
using TaskHub.Api.Security;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Infrastructure.Persistence;
using TaskHub.Infrastructure.Security;

namespace TaskHub.Api.Configuration;

/// <summary>Registro das dependências próprias da camada HTTP.</summary>
internal static class ApiServiceCollectionExtensions
{
    public const string ReadyTag = "ready";
    private const string BearerSchemeId = "Bearer";

    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services
            .AddControllers()
            .AddJsonOptions(options =>
                // Enums trafegam pelo nome ("InProgress"), não pelo número: o contrato fica legível
                // e não quebra se a ordem dos membros do enum mudar.
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
                context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            });
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        AddAuthentication(services);
        AddSwagger(services);

        services.AddHealthChecks()
            .AddDbContextCheck<TaskHubDbContext>(name: "postgresql", tags: [ReadyTag]);

        return services;
    }

    private static void AddAuthentication(IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Os parâmetros de validação saem das mesmas JwtOptions usadas para emitir o token
        // (já validadas na inicialização), então emissor e validador nunca divergem.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                // Mantém as claims com os nomes curtos do token ("sub", "role"), sem a conversão
                // automática para as URIs longas do WS-Federation.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CreateSigningKey(),

                    // Aceitar só o algoritmo emitido impede ataques de troca de algoritmo no header.
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,

                    // O padrão é 5 minutos de tolerância; 30 segundos bastam para diferenças de relógio.
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = TaskHubClaims.Name,
                    RoleClaimType = TaskHubClaims.Role,
                };
            });

        // Seguro por padrão: todo endpoint exige usuário autenticado, a menos que declare
        // [AllowAnonymous]. Esquecer um [Authorize] não deixa um endpoint aberto.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }

    private static void AddSwagger(IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "TaskHub API",
                Version = "v1",
                Description = "API REST de projetos e tarefas: Clean Architecture, SOLID e JWT em .NET 10.",
            });

            options.AddSecurityDefinition(BearerSchemeId, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Cole o accessToken devolvido por POST /api/v1/auth/login.",
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(BearerSchemeId, document)] = [],
            });

            // Os comentários XML dos controllers e dos DTOs viram a documentação do Swagger.
            foreach (var assembly in new[] { typeof(Program).Assembly, typeof(Application.DependencyInjection).Assembly })
            {
                var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}.xml");

                if (File.Exists(xmlPath))
                {
                    options.IncludeXmlComments(xmlPath);
                }
            }
        });
    }
}

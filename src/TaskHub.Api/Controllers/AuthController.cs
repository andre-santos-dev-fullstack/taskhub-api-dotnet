using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskHub.Application.Users;
using TaskHub.Application.Users.GetCurrentUser;
using TaskHub.Application.Users.Login;
using TaskHub.Application.Users.Register;
using TaskHub.Application.Users.UpdateProfile;

namespace TaskHub.Api.Controllers;

/// <summary>Cadastro, login e perfil do usuário autenticado.</summary>
[Route($"{V1}/auth")]
public sealed class AuthController : ApiControllerBase
{
    /// <summary>Cadastra um usuário com o papel User.</summary>
    /// <response code="201">Usuário criado.</response>
    /// <response code="400">Dados inválidos ou senha fraca.</response>
    /// <response code="409">E-mail já cadastrado.</response>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponse>> Register(
        RegisterUserRequest request,
        [FromServices] RegisterUserHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Me), null, result.Value)
            : Problem(result.Error);
    }

    /// <summary>Autentica e devolve um access token JWT.</summary>
    /// <response code="200">Credenciais válidas.</response>
    /// <response code="401">E-mail ou senha inválidos.</response>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        LoginRequest request,
        [FromServices] LoginHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(request, cancellationToken));

    /// <summary>Dados do usuário dono do token.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> Me(
        [FromServices] GetCurrentUserHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(cancellationToken));

    /// <summary>Atualiza o perfil do usuário dono do token.</summary>
    [HttpPut("me")]
    [ProducesResponseType<UserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserResponse>> UpdateMe(
        UpdateProfileRequest request,
        [FromServices] UpdateProfileHandler handler,
        CancellationToken cancellationToken) =>
        OkOrProblem(await handler.HandleAsync(request, cancellationToken));
}

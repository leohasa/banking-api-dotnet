using Banking.Identity.UseCases.Login.Core;
using FastEndpoints;
using FluentValidation;
using Riok.Mapperly.Abstractions;

namespace Banking.Identity.UseCases.Login.Http;

/// <summary>The only public write route: exchanges username and password for a signed JWT.</summary>
internal sealed class LoginEndpoint(LoginUseCase useCase, TimeProvider timeProvider)
    : Endpoint<LoginEndpoint.LoginRequest, LoginEndpoint.LoginResponse>
{
    public override void Configure()
    {
        Post("/api/auth/login");
        AllowAnonymous();
    }

    public override async Task HandleAsync(LoginRequest request, CancellationToken ct)
    {
        var result = await useCase.ExecuteAsync(LoginWebMapper.ToCommand(request), ct);
        await Send.OkAsync(LoginWebMapper.ToResponse(result, timeProvider.GetUtcNow()), ct);
    }

    internal sealed record LoginRequest(string Username, string Password)
    {
        // Password omitted from ToString so accidental logging never exposes it.
        public override string ToString() => $"LoginRequest[username={Username}]";
    }

    internal sealed record LoginResponse(string AccessToken, string TokenType, long ExpiresIn);

    internal sealed class RequestValidator : Validator<LoginRequest>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Username)
                .NotEmpty().WithMessage("El usuario es obligatorio");
            RuleFor(r => r.Password)
                .NotEmpty().WithMessage("La contraseña es obligatoria");
        }
    }
}

[Mapper]
internal static partial class LoginWebMapper
{
    public static partial LoginCommand ToCommand(LoginEndpoint.LoginRequest request);

    public static LoginEndpoint.LoginResponse ToResponse(LoginResult result, DateTimeOffset now) =>
        ToResponseInternal(result, Math.Max((long)(result.ExpiresAt - now).TotalSeconds, 0));

    [MapValue(nameof(LoginEndpoint.LoginResponse.TokenType), "Bearer")]
    [MapperIgnoreSource(nameof(LoginResult.ExpiresAt))]
    private static partial LoginEndpoint.LoginResponse ToResponseInternal(LoginResult result, long expiresIn);
}

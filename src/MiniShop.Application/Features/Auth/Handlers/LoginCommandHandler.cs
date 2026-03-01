using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Auth.Commands;
using MiniShop.Core.Interfaces;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Auth.Handlers;

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
{
    private readonly MiniShopContext _context;
    private readonly ITokenService _tokenService;

    public LoginCommandHandler(MiniShopContext context, ITokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == request.Username, cancellationToken);
        
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid username or password");
        }

        if (!user.IsActive)
        {
            // Return same generic message to avoid confirming valid credentials to an attacker
            throw new UnauthorizedAccessException("Invalid username or password");
        }

        var token = _tokenService.GenerateToken(user);

        return new LoginResponse
        {
            UserId = user.Id,
            Username = user.Username,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role,
            Token = token
        };
    }
}

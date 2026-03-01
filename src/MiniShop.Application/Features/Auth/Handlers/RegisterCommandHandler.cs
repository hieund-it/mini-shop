using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.DTOs;
using MiniShop.Application.Features.Auth.Commands;
using MiniShop.Core.Constants;
using MiniShop.Core.Entities;
using MiniShop.Core.Exceptions;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Auth.Handlers;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, UserDTO>
{
    private readonly MiniShopContext _context;

    public RegisterCommandHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<UserDTO> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        // Pre-flight checks provide clear errors for the common (non-concurrent) path.
        // The DB unique constraint remains the definitive guard against true race conditions.
        if (await _context.Users.AnyAsync(u => u.Username.ToLower() == request.Username.ToLower(), cancellationToken))
            throw new ConflictException("Username is already taken.");

        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == request.Email.ToLower(), cancellationToken))
            throw new ConflictException("Email is already registered.");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            FullName = request.FullName,
            PasswordHash = passwordHash,
            Role = Roles.User,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            await _context.Users.AddAsync(user, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Concurrent registration slipped through the pre-flight check — DB unique constraint caught it
            throw new ConflictException("Username or email is already taken.");
        }

        return new UserDTO
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            FullName = user.FullName,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }
}

using MediatR;
using MiniShop.Application.DTOs;

namespace MiniShop.Application.Features.Auth.Commands;

public class RegisterCommand : IRequest<UserDTO>
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

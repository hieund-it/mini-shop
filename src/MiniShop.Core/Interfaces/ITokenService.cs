using MiniShop.Core.Entities;

namespace MiniShop.Core.Interfaces;

/// <summary>
/// Token generation contract. Defined in Core alongside INotificationService so Application
/// handlers can reference it without depending on Infrastructure.
/// </summary>
public interface ITokenService
{
    string GenerateToken(User user);
}

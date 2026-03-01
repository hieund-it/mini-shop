using MediatR;
using Microsoft.EntityFrameworkCore;
using MiniShop.Application.Features.Products.Commands;
using MiniShop.Core.Entities;
using MiniShop.Core.Exceptions;
using MiniShop.Infrastructure.Context;

namespace MiniShop.Application.Features.Products.Handlers;

public class DeleteProductCommandHandler : IRequestHandler<DeleteProductCommand, bool>
{
    private readonly MiniShopContext _context;

    public DeleteProductCommandHandler(MiniShopContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await _context.Products.FindAsync(new object[] { request.Id }, cancellationToken);
        if (product == null)
            throw new NotFoundException(nameof(Product), request.Id);

        // Pre-check FK constraint: product cannot be deleted while OrderItems reference it
        var hasOrders = await _context.OrderItems
            .AnyAsync(oi => oi.ProductId == request.Id, cancellationToken);
        if (hasOrders)
            throw new ConflictException($"Product '{product.Name}' cannot be deleted because it is referenced by existing orders.");

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}

using FluentValidation;
using MediatR;

namespace MiniShop.Application.Behaviors;

/// <summary>
/// MediatR pipeline behavior that runs FluentValidation validators before handlers.
/// Throws ValidationException if any rule fails, caught by exception middleware.
/// </summary>
public class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);
        // Run validators sequentially to avoid concurrent async DB calls on the same scoped DbContext
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors.Where(f => f != null));
        }

        if (failures.Count != 0)
            throw new ValidationException(failures);

        return await next();
    }
}

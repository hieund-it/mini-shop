# Code Standards & Conventions

**Last Updated**: 2026-03-01
**Version**: 1.0.0
**Applicable To**: All source code in src/

## Overview

MiniShop follows industry-standard C# conventions combined with Clean Architecture principles. These standards ensure code is readable, maintainable, and consistent across all layers.

## Naming Conventions

### General Rules
| Element | Convention | Example |
|---------|-----------|---------|
| Classes | PascalCase | `UserService`, `CreateProductCommand` |
| Interfaces | I + PascalCase | `ITokenService`, `INotificationService` |
| Methods | PascalCase | `GetUserById()`, `ValidateEmail()` |
| Properties | PascalCase | `FirstName`, `OrderStatus` |
| Parameters | camelCase | `userId`, `productName` |
| Local Variables | camelCase | `totalAmount`, `isValid` |
| Constants | PascalCase | `MaxRequestSize`, `DefaultPageSize` |
| Private Fields | _camelCase | `_logger`, `_context` |
| Enums | PascalCase | `OrderStatus`, `NotificationType` |
| Enum Values | PascalCase | `OrderStatus.Pending`, `NotificationType.NewOrderCreated` |

### Project Structure Naming

**Projects**: `MiniShop.{LayerName}`
- `MiniShop.Core` (Domain)
- `MiniShop.Application` (CQRS)
- `MiniShop.Infrastructure` (Data/Services)
- `MiniShop.Presentation` (API)
- `MiniShop.Setup` (Console)

**Folders in Application**:
- `Features/{FeatureName}/{Commands|Queries|Handlers}/`
- `DTOs/`
- `Behaviors/`
- `Validators/`

**Folders in Presentation**:
- `Presentation/Controllers/`
- `Middleware/`
- `Properties/`

## Code Organization

### Class Structure Order
```csharp
public class UserService
{
    // 1. Namespaces (top of file)
    using System;
    using Microsoft.EntityFrameworkCore;
    using MiniShop.Core.Interfaces;

    // 2. Constants
    private const int MaxLoginAttempts = 5;

    // 3. Static fields
    private static readonly ILogger Logger;

    // 4. Private fields
    private readonly ITokenService _tokenService;

    // 5. Properties
    public string Name { get; set; }
    public int Id { get; private set; }

    // 6. Constructors
    public UserService(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    // 7. Public methods
    public async Task<User> GetUserAsync(int id)
    {
        // Implementation
    }

    // 8. Private methods
    private bool ValidateCredentials(string password)
    {
        // Implementation
    }
}
```

## Clean Architecture Layer Guidelines

### Core Layer (MiniShop.Core)
- **Content**: Entities, enums, interfaces, exceptions, constants
- **No Dependencies**: Only core C# libraries
- **Immutability**: Prefer immutable entities where practical
- **Examples**:
  ```csharp
  public class User
  {
      public Guid Id { get; set; }
      public string Username { get; set; } // Required
      public string Email { get; set; } // Required, unique
      public string PasswordHash { get; set; } // Never store plaintext
      public string FullName { get; set; }
      public string Role { get; set; } // Admin or User
      public DateTime CreatedAt { get; set; }
      public DateTime UpdatedAt { get; set; }
  }
  ```

### Application Layer (MiniShop.Application)
- **Content**: Commands, queries, handlers, validators, DTOs
- **Dependencies**: Core + MediatR + FluentValidation
- **CQRS**: Separate command (mutation) and query (read) paths
- **Examples**:
  ```csharp
  // Command: mutation
  public class CreateProductCommand : IRequest<ProductDTO>
  {
      public string Name { get; set; }
      public decimal Price { get; set; }
      public int StockQuantity { get; set; }
  }

  // Query: read
  public class GetProductByIdQuery : IRequest<ProductDTO>
  {
      public Guid ProductId { get; set; }
  }

  // Handler
  public class CreateProductCommandHandler
      : IRequestHandler<CreateProductCommand, ProductDTO>
  {
      public async Task<ProductDTO> Handle(
          CreateProductCommand request,
          CancellationToken cancellationToken)
      {
          // Implementation
          return productDTO;
      }
  }
  ```

### Infrastructure Layer (MiniShop.Infrastructure)
- **Content**: EF Core context, services, repositories, middleware, logging
- **Dependencies**: Core + Application + EF Core + external libraries
- **Responsibility**: Implement interfaces defined in Core

### Presentation Layer (MiniShop.Presentation)
- **Content**: Controllers, middleware, DI configuration
- **Dependencies**: All layers
- **Controllers**: Thin (delegate to MediatR handlers)

## CQRS Pattern Rules

### Commands (Write Operations)
- Inherit `IRequest<TResponse>`
- Named with `Command` suffix: `CreateOrderCommand`, `UpdateProductCommand`
- One command per write operation
- Handlers validate and persist to database
- Return DTO response for client

### Queries (Read Operations)
- Inherit `IRequest<TResponse>`
- Named with `Query` suffix: `GetProductByIdQuery`, `GetAllOrdersQuery`
- Return DTOs (never entities)
- Optimized for retrieval (minimal projections)

## Validation Standards

### FluentValidation Usage
```csharp
public class CreateOrderValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.Items)
            .NotEmpty()
            .WithMessage("Order must contain at least one item");

        RuleFor(x => x.Items)
            .ForEach(item => item.RuleFor(i => i.Quantity)
                .GreaterThan(0)
                .WithMessage("Quantity must be positive"));
    }
}
```

## Entity Design

### Requirements for All Entities
```csharp
public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } // Required
    public string Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
```

### Entity Constraints
- **Primary Keys**: Guid (distributed-friendly)
- **Timestamps**: CreatedAt (UTC), UpdatedAt (UTC)
- **Unique Constraints**: Username, Email on User
- **Foreign Keys**: Enforced at DB level
- **Required Fields**: Annotated with comments
- **Soft Deletes**: Not used (hard delete or status enum)

## Dependency Injection

### Registration (Program.cs)
```csharp
// Scrutor auto-scanning
builder.Services.Scan(scan => scan
    .FromAssemblyOf<ITokenService>()
    .AddClasses(classes => classes.AssignableTo<ITokenService>())
    .AsImplementedInterfaces()
    .WithScoped());

// Explicit registration
builder.Services.AddScoped<INotificationService, SignalRNotificationService>();
builder.Services.AddScoped<ApplicationDbContext>();
```

### Lifetime Guidelines
| Lifetime | Usage | Example |
|----------|-------|---------|
| Singleton | Configuration, logger factory | `IConfiguration`, `ILoggerFactory` |
| Scoped | DbContext, services per request | `ApplicationDbContext`, services |
| Transient | Stateless utilities | Helper classes |

## Error Handling

### Custom Exceptions
```csharp
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}

public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
```

## Logging Standards

### Serilog Setup
```csharp
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}")
    .WriteTo.File(logPath,
        outputTemplate: "[{Timestamp:HH:mm:ss}] [{Level:u3}] {Message:lj}{NewLine}",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 10)
    .CreateLogger();
```

### Logging Practices
```csharp
// Good: structured logging
_logger.LogInformation("User {UserId} created order {OrderId}", userId, orderId);

// Avoid: string interpolation
_logger.LogInformation($"User {userId} created order {orderId}");

// Never log: passwords, API keys, PII, or sensitive data
```

## Database & EF Core Standards

### DbContext Configuration
```csharp
public class ApplicationDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Product> Products { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Unique constraints
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        // Composite indexes
        modelBuilder.Entity<Notification>()
            .HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });

        // Required fields
        modelBuilder.Entity<Product>()
            .Property(p => p.Name)
            .IsRequired();
    }
}
```

### Migration Standards
- One migration per logical feature
- Descriptive names: `AddNotificationsTable`, `AddPromotions`
- Include both Up and Down migrations
- Test migrations locally before commit
- Never modify existing migrations

## Async/Await Conventions

### Rules
```csharp
// Always use async for I/O operations
public async Task<Product> GetProductAsync(Guid id)
{
    return await _context.Products.FindAsync(id);
}

// Async methods end with Async suffix
public async Task<IEnumerable<Product>> GetAllProductsAsync()
{
    return await _context.Products.ToListAsync();
}

// Include CancellationToken parameter
public async Task<Product> GetProductAsync(
    Guid id,
    CancellationToken cancellationToken = default)
{
    return await _context.Products.FindAsync(new object[] { id }, cancellationToken);
}
```

## Security Best Practices

### Password Handling
```csharp
// Hash passwords with BCrypt
var hash = BCrypt.Net.BCrypt.HashPassword(plainPassword);

// Verify passwords
bool isValid = BCrypt.Net.BCrypt.Verify(plainPassword, hash);

// Never log passwords; never store plaintext
```

### JWT Handling
```csharp
// Never hardcode secrets
var secret = Configuration["Jwt:Secret"];

// Validate secret length in production
if (secret.Length < 32 && !isDevelopment)
    throw new InvalidOperationException("JWT secret too short");

// Include necessary claims only
var claims = new[]
{
    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
    new Claim(ClaimTypes.Name, user.Username),
    new Claim(ClaimTypes.Email, user.Email),
    new Claim("FullName", user.FullName),
    new Claim(ClaimTypes.Role, user.Role)
};
```

### Input Validation
```csharp
// Always validate input
RuleFor(x => x.Email)
    .NotEmpty()
    .EmailAddress()
    .WithMessage("Valid email required");

// Sanitize HTML
RuleFor(x => x.Description)
    .Must(x => !ContainsHtml(x))
    .WithMessage("HTML tags not allowed");
```

## Comments & Documentation

### XML Documentation
```csharp
/// <summary>
/// Creates a new product in the database.
/// </summary>
/// <param name="command">The product creation command</param>
/// <param name="cancellationToken">Cancellation token</param>
/// <returns>The created product DTO</returns>
public async Task<ProductDTO> Handle(
    CreateProductCommand command,
    CancellationToken cancellationToken)
{
    // Implementation
}
```

### Inline Comments
```csharp
// Use for WHY, not WHAT
// Atomic decrement prevents race conditions on stock
await _context.Products
    .Where(p => p.Id == productId && p.StockQuantity >= quantity)
    .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity,
        p => p.StockQuantity - quantity));
```

## Testing Standards

### Unit Test Naming
```csharp
public class CreateProductCommandHandlerTests
{
    // Pattern: MethodName_Condition_ExpectedResult
    [Fact]
    public async Task Handle_ValidCommand_ReturnsProductDTO()
    {
        // Arrange
        var handler = new CreateProductCommandHandler(_mockContext.Object);
        var command = new CreateProductCommand { Name = "Test", Price = 10m };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Test", result.Name);
    }
}
```

## File Size Guidelines

### Limits
- **Code Files**: Max 200 lines (consider splitting if larger)
- **Test Files**: Max 300 lines (one test class per entity/handler)
- **Controllers**: Max 100 lines (thin controllers with MediatR delegation)

### When to Split
- Class exceeds 200 lines → extract into separate files
- Multiple concerns → separate interfaces/implementations
- Test file exceeds 300 lines → split by handler/entity

## Git & Commit Standards

### Conventional Commits
```
feat: add product creation endpoint
fix: resolve order status update bug
docs: update deployment guide
refactor: simplify validation behavior
test: add integration tests for auth
chore: update dependencies
```

### Commit Best Practices
- One logical change per commit
- Tests pass before committing
- No hardcoded secrets (API keys, passwords)
- Descriptive messages (no "fix bug" or "update")

## Pre-commit Checklist

Before committing code:
- [ ] Code compiles without errors
- [ ] All tests pass
- [ ] No hardcoded secrets (API keys, passwords)
- [ ] Logging doesn't expose PII
- [ ] Comments are helpful and accurate
- [ ] Naming follows conventions
- [ ] No unused imports or variables
- [ ] Code follows layer responsibilities
- [ ] Error handling implemented

## Code Review Guidelines

Reviewers check:
1. **Architecture**: Follows Clean Architecture + CQRS
2. **Naming**: Clear, follows conventions
3. **Testing**: Unit tests present and comprehensive
4. **Security**: No vulnerabilities, secrets protected
5. **Performance**: No N+1 queries, efficient algorithms
6. **Documentation**: Comments explain WHY, not WHAT
7. **Maintainability**: Code is readable for future developers

---

**Last Review**: 2026-03-01
**Maintained By**: Development Team
**Next Update**: When patterns change or new standards emerge

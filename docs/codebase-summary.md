# Codebase Summary

**Last Updated**: 2026-03-01
**Version**: 1.0.0
**Repository**: Local development
**Language**: C# .NET 8.0

## Overview

MiniShop is a Clean Architecture ASP.NET Core Web API implementing CQRS pattern. The codebase is organized into four layers (Core, Application, Infrastructure, Presentation) plus a setup console application, all backing an e-commerce platform with order management, real-time notifications, and security-first design.

## Project Structure

```
mini-shop/
├── src/
│   ├── MiniShop.Core/              # Domain layer (entities, interfaces, exceptions)
│   ├── MiniShop.Application/       # CQRS layer (commands, queries, handlers, validators)
│   ├── MiniShop.Infrastructure/    # Data layer (EF Core, Auth, Notifications, Logging)
│   ├── MiniShop.Presentation/      # API layer (Controllers, DI, middleware)
│   └── MiniShop.Setup/             # Console pre-flight validator
├── tests/
│   └── MiniShop.Tests/             # Unit and integration tests (xUnit, Moq)
├── docs/                           # Project documentation
├── plans/                          # Development plans and reports
├── Dockerfile                      # Multi-stage build for containerization
├── docker-compose.yml              # Local development environment
├── mini-shop.sln                   # Solution file
└── README.md                       # Project overview
```

## Layer Breakdown

### MiniShop.Core (Domain Layer)
**Purpose**: Entities, domain logic, interfaces, and exceptions
**Key Components**:
- **Entities**: User, Product, Order, OrderItem, Notification, Promotion
- **Enums**: OrderStatus (Pending, Confirmed, Shipped, Delivered, Cancelled), NotificationType
- **Interfaces**: ITokenService, INotificationService
- **Exceptions**: NotFoundException, ConflictException, ForbiddenException
- **Constants**: Roles class (Admin, User)

**Characteristics**:
- No external dependencies (pure C#)
- Immutable where possible
- Self-documenting through XML comments
- Entities include audit timestamps (CreatedAt, UpdatedAt)

### MiniShop.Application (CQRS Layer)
**Purpose**: Commands, queries, handlers, validators, DTOs
**Key Components**:

**Features**:
- **Auth**: LoginCommand, RegisterCommand + handlers
- **Products**: CreateProduct, UpdateProduct, DeleteProduct, GetProductById, GetAllProducts
- **Orders**: CreateOrder, UpdateOrder, DeleteOrder, GetOrderById, GetAllOrders
- **Notifications**: MarkNotificationRead, MarkAllNotificationsRead, DeleteNotification, GetNotifications
- **Promotions**: CreatePromotion

**Patterns**:
- MediatR 11.1.0 for command/query dispatch
- FluentValidation for input validation
- ValidationBehavior pipeline ensures validation before handler execution
- DTOs for API contracts (AuthDTO, ProductDTO, OrderDTO, NotificationDTO, PromotionDTO)
- OrderDtoMapper for manual DTO mapping
- HTML sanitization in validators (XSS prevention)

**Data Transfer**:
- OrderDTO: server calculates TotalAmount from items (never from client)
- NotificationDTO: paginated responses
- AuthDTO: supports login/register flows
- ProductDTO: includes stock and pricing

### MiniShop.Infrastructure (Data Layer)
**Purpose**: EF Core context, authentication, notifications, logging, middleware
**Key Components**:

**Database**:
- ApplicationDbContext with EF Core 8.0
- SQL Server 2022 provider
- 4 migrations applied: InitialCreate, AddUsersTable, AddPromotions, AddNotificationsAndOrderUserId
- Code-First migration strategy

**Authentication**:
- JwtTokenService: generates HS256 tokens with 5 claims
- JWT secret enforced minimum 32 chars in production
- Configurable token expiry (default 60 minutes)
- Claims: NameIdentifier, Name, Email, FullName, Role

**Notifications**:
- SignalRNotificationService: persists to DB, broadcasts via SignalR
- NotificationHub at /hubs/notifications (JWT auth via query string)
- Group-based messaging (admin group, per-user groups)

**Rate Limiting**:
- RedisRateLimitingMiddleware: distributed rate limiting (optional)
- InMemoryRateLimitingMiddleware: fallback when Redis unavailable
- Policies: login 6/min, global 100/min per IP

**Middleware Pipeline Order**:
1. Serilog request logging
2. Setup validation (env/config)
3. Correlation ID injection
4. Forwarded headers
5. Exception handling
6. HTTPS redirect
7. Body size limit
8. Rate limiting
9. CORS
10. Security headers (prod only)
11. Authentication
12. Authorization
13. Controllers
14. SignalR hubs

**Seeders**:
- DatabaseSeeder: 5K products, 500K orders (dev only)
- Batch inserts for performance

**Logging**:
- Serilog with console and file sinks
- Rolling daily logs, 10-day retention
- Structured logging with correlation IDs
- EF Core queries logged at Warning level

### MiniShop.Presentation (API Layer)
**Purpose**: Web API controllers, dependency injection, configuration
**Key Components**:

**Controllers** (route: api/[controller]):
- AuthController: POST /login, POST /register
- ProductsController: GET /, POST / (admin), GET /{id}, PUT /{id} (admin), DELETE /{id} (admin)
- OrdersController: GET / (role-filtered), POST /, GET /{id} (owner/admin), PUT /{id} (owner/admin), DELETE /{id} (owner/admin)
- NotificationsController: GET / (paginated), PUT /{id}/read, PUT /read-all, DELETE /{id}
- PromotionsController: POST / (admin)

**Configuration**:
- Scrutor 4.2.2: auto-scanning dependency registration
- Scoped DbContext per request
- Services registered by interface
- Swagger/OpenAPI enabled for documentation

**Program.cs**:
- Serilog logging setup with rolling files
- Environment validation before startup
- JWT configuration with fail-fast for production
- CORS whitelist configuration
- Request body size limit (10 MB)
- Security headers (prod)
- Database migration on startup

### MiniShop.Setup (Console Validator)
**Purpose**: Pre-flight validation before API startup
**Features**:
- Spectre.Console TUI
- Checkers: Environment, Configuration, Database, Health
- Interactive wizard for connection string setup
- JWT secret validation
- Exit code 0 (success) or 1 (failure)

## Technology Dependencies

### Core Frameworks
- .NET 8.0 SDK/Runtime
- ASP.NET Core 8.0
- Entity Framework Core 8.0.0

### NuGet Packages
| Package | Version | Purpose |
|---------|---------|---------|
| MediatR | 11.1.0 | CQRS command/query dispatch |
| FluentValidation | 11.8.1 | Input validation |
| Scrutor | 4.2.2 | DI auto-scanning |
| System.IdentityModel.Tokens.Jwt | 8.15.0 | JWT operations |
| BCrypt.Net-Next | 4.0.3 | Password hashing |
| Serilog | 4.2.0 | Structured logging |
| StackExchange.Redis | 2.11.0 | Rate limiting & cache |
| Swashbuckle.AspNetCore | 6.4.0 | Swagger API docs |

### Testing
- xUnit 2.9.2: unit test framework
- Moq 4.20.70: mocking library
- InMemory EF provider: in-memory database testing
- Testcontainers 1.7.0: Docker container testing
- AspNetCore.Mvc.Testing: integration testing

## Database Schema

### Tables

**Users**
- Id (PK): GUID
- Username (unique): string
- Email (unique): string
- PasswordHash: string (BCrypt)
- FullName: string
- Role: string (Admin/User)
- CreatedAt, UpdatedAt: DateTime

**Products**
- Id (PK): GUID
- Name: string
- Description: string
- Price: decimal
- StockQuantity: int
- CreatedAt, UpdatedAt: DateTime

**Orders**
- Id (PK): GUID
- UserId (FK): GUID
- Status: string (Pending/Confirmed/Shipped/Delivered/Cancelled)
- TotalAmount: decimal (calculated)
- CreatedAt, UpdatedAt: DateTime

**OrderItems**
- Id (PK): GUID
- OrderId (FK): GUID
- ProductId (FK): GUID
- Quantity: int
- UnitPrice: decimal
- CreatedAt, UpdatedAt: DateTime

**Notifications**
- Id (PK): GUID
- UserId (FK): GUID
- Type: string
- Message: string
- IsRead: bool
- Composite Index: (UserId, IsRead, CreatedAt)
- CreatedAt, UpdatedAt: DateTime

**Promotions**
- Id (PK): GUID
- Name: string
- Description: string
- DiscountPercent: decimal
- CreatedAt, UpdatedAt: DateTime

## API Endpoints

| Method | Endpoint | Auth | Role | Purpose |
|--------|----------|------|------|---------|
| POST | /api/auth/login | N | N | Login (6/min rate limit) |
| POST | /api/auth/register | N | N | Register new user |
| GET | /api/products | Y | * | List all products |
| POST | /api/products | Y | Admin | Create product |
| GET | /api/products/{id} | Y | * | Get product details |
| PUT | /api/products/{id} | Y | Admin | Update product |
| DELETE | /api/products/{id} | Y | Admin | Delete product |
| GET | /api/orders | Y | * | List user's orders (admin sees all) |
| POST | /api/orders | Y | User | Create order |
| GET | /api/orders/{id} | Y | * | Get order (owner/admin) |
| PUT | /api/orders/{id} | Y | * | Update order (owner/admin) |
| DELETE | /api/orders/{id} | Y | * | Cancel order (owner/admin) |
| GET | /api/notifications | Y | * | List notifications (paginated) |
| PUT | /api/notifications/{id}/read | Y | * | Mark notification as read |
| PUT | /api/notifications/read-all | Y | * | Mark all as read |
| DELETE | /api/notifications/{id} | Y | * | Delete notification |
| POST | /api/promotions | Y | Admin | Create promotion |
| WS | /hubs/notifications | JWT | * | SignalR real-time notifications |

## Key Design Patterns

### Clean Architecture
- **Core**: Domain entities and interfaces (no dependencies)
- **Application**: Business logic and use cases (depends on Core)
- **Infrastructure**: Data access and external services (depends on Core/Application)
- **Presentation**: API and UI (depends on all)

### CQRS (Command Query Responsibility Segregation)
- Commands: CreateOrderCommand, UpdateProductCommand (mutations)
- Queries: GetProductByIdQuery, GetAllOrdersQuery (reads)
- Single responsibility for each handler

### Dependency Injection
- Scoped DbContext
- Transient services (stateless)
- Singleton for configuration
- Scrutor auto-registration by interface

### Repository Pattern (Implicit)
- DbContext acts as repository
- Entity services abstracted via interfaces

## Security Implementation

### Authentication
- JWT with HS256 algorithm
- Claims: NameIdentifier (userId), Name, Email, FullName, Role
- Token expiry: 60 minutes (configurable)
- Secret: min 32 chars in production, fail-fast validation

### Authorization
- Role-based access control
- Authorize attribute on controllers
- Order ownership validation (users can only see/modify own orders)

### Input Validation
- FluentValidation rules per command/query
- HTML sanitization (HtmlEncoder) to prevent XSS
- Email and phone regex patterns
- Required field checks

### Data Protection
- BCrypt password hashing (salted, 10 rounds default)
- Passwords never logged
- Connection string from environment
- Request body size limited (10 MB)

### Network Security
- HTTPS enforced in production
- CORS whitelist
- Security headers: HSTS (prod), X-Frame-Options, X-Content-Type-Options, CSP
- Correlation ID for request tracing
- Rate limiting: login 6/min, global 100/min per IP

## Performance Considerations

### Database
- Composite index on Notification (UserId, IsRead, CreatedAt)
- Atomic stock updates with WHERE guard
- Connection pooling via EF Core
- Lazy loading disabled (explicit includes)

### Caching
- Optional Redis for distributed rate limiting
- In-memory fallback
- No HTTP caching policies (API-first)

### Scaling
- Stateless API (horizontal scaling)
- SignalR groups for efficient broadcasting
- Database transactions for consistency
- Batch operations for seeding

## Testing Strategy

### Unit Tests
- Command/query handler logic
- Validator rules
- Service methods

### Integration Tests
- Full request/response pipeline
- InMemory database
- Testcontainers for SQL Server
- AspNetCore.Mvc.Testing for HTTP clients

### Coverage
- Target: >80% across application layer
- Focus: happy path + error scenarios
- Edge cases: concurrent orders, race conditions

## Deployment

### Docker
- Multi-stage build (SDK → runtime)
- Base image: mcr.microsoft.com/dotnet/aspnet:8.0
- Assembly: MiniShop.Presentation.dll (see known issues)
- Exposed ports: 80, 443
- Environment: Production

### Docker Compose (Development)
- SQL Server 2022 service
- MiniShop API service
- Shared network bridge
- Volume for SQL data persistence
- Environment: Development (see known issues)

### Configuration
- appsettings.json: defaults
- appsettings.Production.json: prod overrides
- Environment variables: secrets, connection strings
- Docker .env: compose overrides

## Known Issues & Technical Debt

| Issue | Impact | Severity | Status |
|-------|--------|----------|--------|
| Dockerfile references MiniShop.dll (should be MiniShop.Presentation.dll) | Container fails to start | High | Identified |
| docker-compose hardcoded SA password | Security risk | High | Identified |
| No API versioning strategy | Breaking changes risk | Medium | Planned |
| Rate limiting IP-based (no distributed client tracking) | Inaccurate across proxies | Low | Acceptable |
| release-manifest.json (470KB) purpose unclear | Maintenance confusion | Low | To investigate |

## Code Statistics

- **Solution Projects**: 5 (Core, Application, Infrastructure, Presentation, Setup)
- **Test Projects**: 1 (xUnit)
- **Layers**: 4 (Clean Architecture)
- **Controllers**: 5 (Auth, Products, Orders, Notifications, Promotions)
- **Commands**: 10+
- **Queries**: 5+
- **Entities**: 6 (User, Product, Order, OrderItem, Notification, Promotion)

## Development Workflow

1. **Create feature branch** from main
2. **Write tests** first (TDD optional but recommended)
3. **Implement feature** in Application/Infrastructure layers
4. **Add controller** endpoints in Presentation
5. **Run tests**: `dotnet test`
6. **Build Release**: `dotnet build -c Release`
7. **Commit**: Conventional commits
8. **Push & PR**: Feature branch to main

## Next Steps for Developers

1. Clone repository
2. Update `appsettings.json` with local connection string
3. Run `dotnet ef database update` (apply migrations)
4. Run `dotnet run` (start API)
5. Navigate to https://localhost:5001/swagger
6. Review CLAUDE.md for development rules

---

**Last Review**: 2026-03-01
**Maintained By**: Development Team

# System Architecture

**Last Updated**: 2026-03-01
**Version**: 1.0.0
**Project**: MiniShop
**Architecture Pattern**: Clean Architecture + CQRS

## Overview

MiniShop implements a layered Clean Architecture with CQRS pattern for an e-commerce order management platform. The system is designed for scalability, maintainability, and security, with clear separation of concerns across four distinct layers plus infrastructure services.

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────┐
│        Presentation Layer (ASP.NET Core API)            │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Controllers (Auth, Products, Orders, etc.)       │  │
│  │ ├─ AuthController                                │  │
│  │ ├─ ProductsController                            │  │
│  │ ├─ OrdersController                              │  │
│  │ ├─ NotificationsController                       │  │
│  │ └─ PromotionsController                          │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Middleware Pipeline                              │  │
│  │ ├─ Serilog Logging                               │  │
│  │ ├─ Exception Handling                            │  │
│  │ ├─ Rate Limiting                                 │  │
│  │ ├─ CORS & Security Headers                       │  │
│  │ └─ Authentication/Authorization                  │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                           ↓ (MediatR)
┌─────────────────────────────────────────────────────────┐
│       Application Layer (CQRS - Commands & Queries)     │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Commands (Write Operations)                      │  │
│  │ ├─ CreateProductCommand                          │  │
│  │ ├─ CreateOrderCommand                            │  │
│  │ ├─ CreatePromotionCommand                        │  │
│  │ └─ [CommandHandlers]                             │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Queries (Read Operations)                        │  │
│  │ ├─ GetProductByIdQuery                           │  │
│  │ ├─ GetAllOrdersQuery                             │  │
│  │ ├─ GetNotificationsQuery                         │  │
│  │ └─ [QueryHandlers]                               │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Cross-cutting Concerns                           │  │
│  │ ├─ ValidationBehavior (Pipeline)                 │  │
│  │ ├─ FluentValidation Validators                   │  │
│  │ └─ DTOs & Mapping                                │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                           ↓
┌─────────────────────────────────────────────────────────┐
│     Infrastructure Layer (Data & External Services)     │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Data Access (EF Core)                            │  │
│  │ ├─ ApplicationDbContext                          │  │
│  │ ├─ Migrations (4 applied)                        │  │
│  │ └─ SQL Server 2022                               │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Services Implementation                          │  │
│  │ ├─ JwtTokenService (Authentication)              │  │
│  │ ├─ SignalRNotificationService (Real-time)        │  │
│  │ ├─ RateLimitingMiddleware (Security)             │  │
│  │ └─ DatabaseSeeder (Development)                  │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │ External Integrations                            │  │
│  │ ├─ SignalR Hub (/hubs/notifications)             │  │
│  │ ├─ Redis (Optional: Rate Limiting)               │  │
│  │ └─ Serilog (Logging)                             │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                           ↓
┌─────────────────────────────────────────────────────────┐
│           Core Layer (Domain Logic & Rules)             │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Entities                                         │  │
│  │ ├─ User                                          │  │
│  │ ├─ Product                                       │  │
│  │ ├─ Order / OrderItem                             │  │
│  │ ├─ Notification                                  │  │
│  │ └─ Promotion                                     │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Abstractions                                     │  │
│  │ ├─ ITokenService                                 │  │
│  │ ├─ INotificationService                          │  │
│  │ └─ [Custom Interfaces]                           │  │
│  └──────────────────────────────────────────────────┘  │
│  ┌──────────────────────────────────────────────────┐  │
│  │ Exceptions & Constants                           │  │
│  │ ├─ NotFoundException                             │  │
│  │ ├─ ConflictException                             │  │
│  │ ├─ ForbiddenException                            │  │
│  │ └─ Roles (Admin, User)                           │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                           ↓
┌─────────────────────────────────────────────────────────┐
│              Data Store (SQL Server 2022)               │
│  ├─ Users (Authentication & Authorization)             │
│  ├─ Products (Catalog & Inventory)                      │
│  ├─ Orders / OrderItems (Order Management)              │
│  ├─ Notifications (Real-time Updates)                   │
│  └─ Promotions (Discounts & Rules)                      │
└─────────────────────────────────────────────────────────┘
```

## Layer Responsibilities

### Presentation Layer
**Responsibility**: HTTP API, request/response handling, user interaction
**Components**:
- **Controllers**: Route HTTP requests to CQRS handlers via MediatR
- **Middleware**: Cross-cutting concerns (logging, error handling, auth)
- **Program.cs**: DI configuration, service registration, startup setup

**Key Middleware Stack** (ordered):
1. Serilog request logging
2. Setup environment validation
3. Correlation ID injection
4. Forwarded headers (proxy support)
5. Exception handling (RFC 7807)
6. HTTPS redirection
7. Request body size limiting
8. Rate limiting
9. CORS
10. Security headers (production)
11. Authentication (JWT)
12. Authorization (roles)
13. Controllers
14. SignalR hubs

**Dependencies**: Application, Infrastructure, Core

### Application Layer
**Responsibility**: Business logic orchestration, command/query handling, validation
**Components**:
- **Commands**: Write operations (CreateOrder, UpdateProduct, etc.)
- **Queries**: Read operations (GetProductById, GetAllOrders, etc.)
- **Handlers**: Process commands/queries using services and repositories
- **Validators**: FluentValidation rules per command/query
- **Behaviors**: MediatR pipeline behaviors (validation runs before handlers)
- **DTOs**: Data transfer objects for API contracts

**CQRS Flow**:
```
HTTP Request → Controller → MediatR (Send Command/Query)
    → ValidationBehavior (runs validators)
    → Handler (executes logic)
    → Repository/Service (data access)
    → Response DTO → HTTP Response
```

**Dependencies**: Core + MediatR + FluentValidation (no Infrastructure direct)

### Infrastructure Layer
**Responsibility**: External service implementation, data persistence, logging
**Components**:
- **ApplicationDbContext**: EF Core DbContext for SQL Server
- **JwtTokenService**: JWT token generation/validation (implements ITokenService)
- **SignalRNotificationService**: Real-time notifications (implements INotificationService)
- **RateLimitingMiddleware**: IP-based rate limiting with Redis optional fallback
- **DatabaseSeeder**: Batch product/order insertion for development
- **Migrations**: Database schema versioning (4 applied)

**Key Services**:
| Service | Purpose | Lifetime |
|---------|---------|----------|
| ApplicationDbContext | EF Core ORM | Scoped |
| JwtTokenService | Token generation | Scoped |
| SignalRNotificationService | Real-time updates | Scoped |
| NotificationHub | WebSocket handler | Per connection |
| ExceptionHandlingMiddleware | Error capture | Singleton |

**Dependencies**: Core + Application + external libraries (EF, JWT, SignalR)

### Core Layer
**Responsibility**: Domain entities, interfaces, business rules, exceptions
**Components**:
- **Entities**: User, Product, Order, OrderItem, Notification, Promotion
- **Enums**: OrderStatus, NotificationType
- **Interfaces**: ITokenService, INotificationService
- **Exceptions**: NotFoundException, ConflictException, ForbiddenException
- **Constants**: Roles (Admin, User)

**Dependencies**: None (pure C#)

## Data Flow Patterns

### Order Creation Flow
```
1. POST /api/orders (CreateOrderCommand)
   ↓
2. Controller receives request → sends to MediatR
   ↓
3. ValidationBehavior validates command
   ↓
4. CreateOrderCommandHandler executes:
   a. Fetch user from database (verify authorization)
   b. Fetch products and prices
   c. Calculate total (server-side only)
   ↓
5. Atomic stock decrement (WHERE guard):
   UPDATE Products SET StockQuantity = StockQuantity - ?
   WHERE Id = ? AND StockQuantity >= ?
   ↓
6. Insert Order + OrderItems in transaction
   ↓
7. Broadcast notification via SignalR
   ↓
8. Return OrderDTO with OrderId
```

### Product Update Flow (Admin-only)
```
1. PUT /api/products/{id} (UpdateProductCommand)
   ↓
2. [Authorize(Roles = "Admin")] attribute checks role
   ↓
3. ValidationBehavior validates command
   ↓
4. UpdateProductCommandHandler executes:
   a. Fetch product
   b. Check authorization (admin verified by attribute)
   c. Update properties
   d. SaveChangesAsync
   ↓
5. Broadcast notification (ProductUpdated)
   ↓
6. Return ProductDTO
```

### Real-time Notification Flow
```
1. Server-side event (Order Created, Status Changed, etc.)
   ↓
2. SignalRNotificationService.SendNotificationAsync(userId, notification)
   ↓
3. Service persists to database (Notifications table)
   ↓
4. Service broadcasts to SignalR group:
   - admin group (if admin notification)
   - {userId} group (if user-specific)
   ↓
5. Connected WebSocket clients receive real-time update
   ↓
6. Clients can also query /api/notifications for history
```

## Technology Stack Architecture

### Application Framework
```
ASP.NET Core 8.0
    ├─ Kestrel (Web Server)
    ├─ Routing & Controllers
    ├─ Dependency Injection
    └─ Configuration Management
```

### Layered Architecture
```
MediatR 11.1.0 (CQRS dispatcher)
    ├─ Command/Query routing
    ├─ Pipeline behaviors (validation, logging)
    └─ Async request handling

FluentValidation 11.8.1 (Input validation)
    ├─ Rule-based validators
    ├─ Cross-field validation
    └─ Async validation support

Scrutor 4.2.2 (DI auto-scanning)
    ├─ Interface-based registration
    └─ Assembly scanning
```

### Data Persistence
```
Entity Framework Core 8.0.0
    ├─ SQL Server 2022 provider
    ├─ Code-First migrations
    ├─ Lazy-loading disabled (performance)
    └─ Connection pooling

Database Migrations
    ├─ InitialCreate (base schema)
    ├─ AddUsersTable (auth)
    ├─ AddPromotions (discounts)
    └─ AddNotificationsAndOrderUserId (real-time)
```

### Security
```
JWT Authentication (HS256)
    ├─ System.IdentityModel.Tokens.Jwt (token ops)
    ├─ Bearer tokens
    ├─ Claim-based authorization
    └─ Role-based access control

Password Security
    ├─ BCrypt.Net-Next (salted hashing)
    └─ 10 rounds default

Rate Limiting
    ├─ RedisRateLimitingMiddleware (distributed)
    ├─ InMemoryRateLimitingMiddleware (fallback)
    └─ Fixed-window policies (6/min login, 100/min global)
```

### Real-time Communication
```
SignalR (WebSocket upgrade)
    ├─ NotificationHub (/hubs/notifications)
    ├─ Group-based messaging
    ├─ Per-user connections
    └─ JWT authentication via query string
```

### Observability
```
Serilog (Structured logging)
    ├─ Console sink
    ├─ Rolling file sink (daily, 10-day retention)
    ├─ Correlation ID tracking
    └─ Structured properties
```

### Caching & Distribution (Optional)
```
StackExchange.Redis 2.11.0
    ├─ Distributed rate limiting
    ├─ Session storage (optional)
    └─ Cache integration (optional)
```

## Database Schema

### Tables & Relationships
```
Users
├─ Id (PK: Guid)
├─ Username (unique)
├─ Email (unique)
├─ PasswordHash (BCrypt)
├─ Role (Admin/User)
└─ Timestamps

Products
├─ Id (PK: Guid)
├─ Name
├─ Price
├─ StockQuantity
└─ Timestamps

Orders
├─ Id (PK: Guid)
├─ UserId (FK: Users.Id)
├─ Status (Pending/Confirmed/Shipped/Delivered/Cancelled)
├─ TotalAmount (calculated)
└─ Timestamps

OrderItems
├─ Id (PK: Guid)
├─ OrderId (FK: Orders.Id)
├─ ProductId (FK: Products.Id)
├─ Quantity
├─ UnitPrice
└─ Timestamps

Notifications
├─ Id (PK: Guid)
├─ UserId (FK: Users.Id)
├─ Type
├─ Message
├─ IsRead
├─ Index: (UserId, IsRead, CreatedAt)
└─ Timestamps

Promotions
├─ Id (PK: Guid)
├─ Name
├─ DiscountPercent
└─ Timestamps
```

## Scalability Considerations

### Horizontal Scaling
- **Stateless API**: Servers can be load-balanced behind reverse proxy
- **Distributed Rate Limiting**: Redis backend allows multiple instances
- **SignalR Scale-Out**: Requires redis backplane (planned)
- **Database Connection Pooling**: EF Core handles automatically

### Performance Optimizations
- **Atomic Stock Updates**: WHERE clause guards prevent race conditions
- **Composite Indexes**: Notifications indexed on (UserId, IsRead, CreatedAt)
- **Lazy Loading Disabled**: Explicit .Include() for efficient queries
- **Batch Operations**: DatabaseSeeder uses batch inserts for volume
- **Async/Await**: All I/O operations non-blocking

### Caching Strategy
- **Query-Level**: DTOs returned (no entity serialization overhead)
- **Redis Optional**: Distributed cache for rate limiting
- **No HTTP Caching**: API-first (client handles caching)

## Deployment Architecture

### Docker Containerization
```
Development Environment (docker-compose.yml)
├─ SQL Server 2022 service
│  └─ MiniShopDB database
├─ MiniShop API service
│  ├─ Base: mcr.microsoft.com/dotnet/aspnet:8.0
│  ├─ Exposed: 80, 443
│  └─ Environment: Development
└─ Shared network bridge

Production Deployment (Dockerfile)
├─ Multi-stage build
│  ├─ Stage 1: SDK build (dotnet build)
│  └─ Stage 2: Runtime (aspnet runtime)
├─ Image size: ~200 MB (runtime image)
└─ Health checks: Require manual setup
```

### Configuration Management
```
appsettings.json (Defaults)
├─ Logging levels
├─ Connection strings (local)
├─ JWT settings (dev values)
└─ CORS whitelist

appsettings.Production.json (Overrides)
├─ Logging: Warning level
├─ Security headers: enabled
└─ CORS: restrictive

Environment Variables (Secrets)
├─ JWT__SECRET (required production)
├─ ConnectionStrings__DefaultConnection
├─ ASPNETCORE_ENVIRONMENT
└─ Redis connection (optional)
```

## Security Architecture

### Authentication Flow
```
1. POST /api/auth/login (username + password)
   ↓
2. Hash password with stored hash (BCrypt)
   ↓
3. If valid → Generate JWT with 5 claims
   ├─ NameIdentifier (userId)
   ├─ Name (username)
   ├─ Email
   ├─ FullName
   └─ Role (Admin/User)
   ↓
4. Return token (expiry: 60 min default)
   ↓
5. Client includes in Authorization: Bearer {token}
```

### Authorization Flow
```
1. [Authorize] attribute on protected endpoints
   ↓
2. Middleware validates JWT signature
   ↓
3. [Authorize(Roles = "Admin")] checks role claim
   ↓
4. Handler verifies resource ownership (orders, etc.)
   ↓
5. 401 Unauthorized if missing/invalid token
   ↓
6. 403 Forbidden if role/ownership mismatch
```

### Input Validation & Sanitization
```
1. FluentValidation validators per command/query
   ├─ Required fields
   ├─ Email format
   ├─ Numeric ranges
   └─ Collection sizes
   ↓
2. HTML sanitization (XSS prevention)
   ├─ Product descriptions checked
   └─ Invalid characters rejected
   ↓
3. Rate limiting
   ├─ Login endpoint: 6 attempts/minute
   └─ Global API: 100 requests/minute per IP
```

## Error Handling & Resilience

### Exception Handling
```
Try-catch in handlers
    ↓
Throw domain exceptions
    ├─ NotFoundException (404)
    ├─ ConflictException (409)
    └─ ForbiddenException (403)
    ↓
ExceptionHandlingMiddleware catches
    ↓
Return RFC 7807 Problem Details
    ├─ Status code
    ├─ Type URL
    ├─ Title
    ├─ Detail
    └─ Correlation ID
```

### Resilience Patterns
- **Database Transactions**: ACID guarantees for orders
- **Idempotent Keys**: (Not yet implemented)
- **Circuit Breaker**: (Not yet implemented)
- **Retry Logic**: (Built into EF Core provider)

## Integration Points

### Client Applications
- **Web Applications**: HTTPS API + WebSocket (SignalR)
- **Mobile Apps**: HTTPS REST API
- **Third-party APIs**: (None currently integrated)

### External Services
- **Email**: (Not yet integrated)
- **Payment Gateway**: (Not yet integrated)
- **Analytics**: (Not yet integrated)

## Known Limitations & Future Improvements

| Limitation | Current | Planned |
|-----------|---------|---------|
| API Versioning | None | v1, v2 strategies |
| Idempotency | Not implemented | Implement for safety |
| Distributed Tracing | Correlation ID only | Distributed tracing (Jaeger/DataDog) |
| SignalR Scale-out | Single instance | Redis backplane |
| Caching | None | Redis distributed cache |
| Rate Limiting | In-memory only | Full distributed (Redis) |
| CI/CD | Manual | GitHub Actions automation |
| Monitoring | Logs only | APM tools integration |

---

**Last Review**: 2026-03-01
**Maintained By**: Development Team
**Next Review**: 2026-04-01

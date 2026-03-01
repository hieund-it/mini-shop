# Project Overview & Product Development Requirements (PDR)

**Project Name**: MiniShop
**Version**: 1.0.0
**Last Updated**: 2026-03-01
**Status**: Active Development
**Language**: C# .NET 8.0
**Database**: SQL Server 2022

## Executive Summary

MiniShop is a production-ready ASP.NET Core Web API built with Clean Architecture and CQRS patterns. It demonstrates best practices for modern enterprise development, including JWT authentication, real-time notifications via SignalR, distributed rate limiting, and comprehensive order management for an e-commerce platform.

## Project Purpose

### Vision
Provide a scalable, maintainable foundation for e-commerce applications that prioritizes security, performance, and developer experience.

### Mission
Build a full-featured order management system with:
- Secure user authentication and authorization
- Product catalog management with promotional capabilities
- Real-time order processing and status notifications
- Rate-limiting and security hardening
- Comprehensive test coverage

### Value Proposition
- **Clean Architecture**: Clear separation of concerns with Core, Application, Infrastructure, and Presentation layers
- **CQRS Pattern**: Distinct command and query paths for optimal scalability
- **Real-time Updates**: SignalR integration for instant notifications
- **Security First**: JWT authentication, rate limiting, input validation, HTML sanitization
- **Production Ready**: Comprehensive logging, error handling, and deployment guides

## Target Users

### Primary Users
1. **E-commerce Businesses**: Building order management systems
2. **Development Teams**: Learning Clean Architecture and CQRS patterns
3. **Enterprises**: Requiring scalable, maintainable APIs
4. **Technical Leads**: Reference implementation for ASP.NET Core best practices

## Key Features & Capabilities

### Authentication & Authorization
- JWT-based authentication with configurable expiry
- Role-based access control (Admin, User)
- Secure password hashing with BCrypt
- Token claims: NameIdentifier, Name, Email, FullName, Role

### Product Management
- Create, read, update, delete products
- Admin-only write operations
- Product inventory tracking
- Stock-aware order processing

### Order Management
- Create orders with items and automatic total calculation
- Order status tracking (Pending, Confirmed, Shipped, Delivered, Cancelled)
- Atomic stock decrement during order creation
- Role-aware visibility (users see own orders; admins see all)
- Order cancellation with stock restoration

### Promotion System
- Create and manage promotions
- Admin-only administration
- Flexible discount model

### Notification System
- Real-time notifications via SignalR
- Notification types: NewOrderCreated, OrderStatusChanged, ProductCreatedOrUpdated, LowStockAlert
- Persistent notification storage with pagination
- Read status tracking per user
- Admin broadcast and per-user targeted delivery

### Security & Compliance
- JWT secret enforcement: minimum 32 characters in production
- Rate limiting: 6/minute for login, 100/minute global
- Distributed rate limiting support via Redis
- CORS whitelist configuration
- Request body size limit: 10 MB
- Security headers in production (HSTS, X-Frame-Options, CSP)
- HTML sanitization for XSS prevention
- Correlation ID for request tracing

### Observability
- Serilog logging to console and rolling files
- Daily rolling log files with 10-day retention
- Structured logging with correlation IDs
- Error tracking and diagnostics

## Technical Architecture

### Layered Architecture
```
Presentation (Controllers, DI)
    ↓
Application (CQRS, Handlers, Validators)
    ↓
Infrastructure (EF Core, Auth, Notifications, Logging)
    ↓
Core (Entities, Interfaces, Exceptions)
```

### Technology Stack
| Component | Technology | Version |
|-----------|-----------|---------|
| Framework | ASP.NET Core | 8.0 |
| Database | SQL Server | 2022 |
| ORM | Entity Framework Core | 8.0.0 |
| CQRS | MediatR | 11.1.0 |
| Validation | FluentValidation | 11.8.1 |
| Auth | JWT Bearer | 8.0.0 |
| Password Hash | BCrypt.Net-Next | 4.0.3 |
| Real-time | SignalR | 8.0.0 |
| Cache/Rate-limit | Redis | 2.11.0 |
| Logging | Serilog | 4.2.0 |
| API Docs | Swashbuckle | 6.4.0 |
| DI Auto-scan | Scrutor | 4.2.2 |

## Database Schema

### Entities
- **User**: Authentication and authorization; unique username/email constraints
- **Product**: Catalog with pricing and stock management
- **Order**: Order header with user association
- **OrderItem**: Line items within orders
- **Notification**: Real-time updates; indexed on UserId+IsRead+CreatedAt
- **Promotion**: Discount rules and configurations

### Key Constraints
- Composite index on Notification (UserId, IsRead, CreatedAt) for efficient queries
- Foreign keys enforce referential integrity
- Unique indexes on User.Username and User.Email
- Atomic stock updates protected by transaction guards

## Functional Requirements

### FR1: User Management
- Users can register and login
- Password securely hashed with BCrypt
- JWT tokens issued with configurable expiry
- User profile includes FullName, Email, Role

### FR2: Product Catalog
- Admin can create/update/delete products
- Users can view all products
- Products have name, price, description, stock count
- Stock levels tracked and enforced during ordering

### FR3: Order Processing
- Users can create orders selecting products and quantities
- Order total calculated server-side
- Stock atomically decremented on order creation
- Orders assigned Pending status initially
- Admin can update order status
- Users can cancel own orders

### FR4: Promotion System
- Admin creates promotions with discount rules
- Promotions associated with products or global
- Applied during order calculation

### FR5: Real-time Notifications
- Users receive instant notifications via SignalR
- Admin broadcasts system-wide notifications
- Notifications persisted for later retrieval
- Read/unread status tracking per user
- Bulk mark-as-read operation

### FR6: Role-based Access Control
- Admin role: full product/promotion/order management
- User role: view own orders, create orders
- Controllers enforce authorization on write operations

## Non-Functional Requirements

### NR1: Security
- JWT secret minimum 32 characters in production (fail-fast)
- Rate limiting: 6 login attempts/minute per IP, 100 global requests/minute
- All passwords hashed with BCrypt
- Input validation with FluentValidation + HTML sanitization
- CORS whitelist for cross-origin requests
- Request body size limit 10 MB

### NR2: Performance
- Atomic database updates prevent race conditions on stock decrement
- Indexing on frequently queried fields (UserId, OrderStatus)
- Distributed rate limiting via Redis when enabled
- In-memory fallback for rate limiting when Redis unavailable

### NR3: Reliability
- Comprehensive error handling with RFC 7807 problem details
- Correlation ID tracking for distributed debugging
- Database migrations versioned and trackable
- Serilog rolling logs with retention policy

### NR4: Maintainability
- Clean Architecture separation of concerns
- CQRS pattern for command/query clarity
- Dependency injection with Scrutor auto-scanning
- Comprehensive XML documentation in code
- Consistent naming conventions (PascalCase for public members)

### NR5: Scalability
- Stateless API design for horizontal scaling
- SignalR group-based messaging for efficient broadcasting
- Redis support for distributed rate limiting
- Connection pooling via EF Core

## Acceptance Criteria

### Core Features
- [ ] Authentication: Login/register endpoints functional with valid JWT tokens
- [ ] Products: CRUD operations work with admin authorization
- [ ] Orders: Creation, status updates, cancellation preserve data consistency
- [ ] Notifications: Real-time delivery via SignalR; persistence working
- [ ] Rate limiting: Enforced at login (6/min) and global (100/min) levels

### Security
- [ ] JWT secret enforced minimum 32 chars in production
- [ ] Passwords hashed, never stored plaintext
- [ ] Unauthorized requests return 401/403 appropriately
- [ ] HTML injection prevented via sanitization

### Quality
- [ ] Unit tests cover auth, product, order, notification handlers
- [ ] Integration tests with InMemory DB + Testcontainers
- [ ] All API endpoints documented in Swagger
- [ ] Logging captures request flow and errors

## Success Metrics

| Metric | Target | Measurement |
|--------|--------|-------------|
| API Response Time | <200ms p95 | APM tools |
| Availability | 99.9% | Uptime monitoring |
| Test Coverage | >80% | Code coverage reports |
| Security Scan | Zero critical | SAST tools |
| Deployment Time | <5 minutes | CI/CD pipeline |

## Known Issues & Mitigations

### Issue 1: Dockerfile Assembly Name
**Status**: Identified
**Problem**: Dockerfile references `MiniShop.dll` but actual assembly is `MiniShop.Presentation.dll`
**Impact**: Container startup fails
**Mitigation**: Fix Dockerfile ENTRYPOINT before deployment

### Issue 2: Default SQL Password
**Status**: Identified
**Problem**: docker-compose.yml hardcodes SA password `YourPassword@123`
**Impact**: Security risk for development/production
**Mitigation**: Override via environment variables in non-development

## Development Roadmap

### Phase 1: Foundation (Complete)
- Clean Architecture setup
- Database schema and migrations
- User authentication (JWT)
- Product management

### Phase 2: Order Management (Complete)
- Order creation and status tracking
- Real-time notifications
- Promotion system

### Phase 3: Optimization (In Progress)
- Rate limiting configuration
- Security hardening
- Comprehensive testing

### Phase 4: Deployment (Planned)
- Docker image fixes
- CI/CD pipeline
- Production deployment guide

## Integration Points

### External Services
- **SQL Server 2022**: Primary data store
- **Redis** (optional): Distributed rate limiting and caching
- **SignalR Hub**: Real-time client connections

### API Consumers
- Web applications (SPA)
- Mobile apps (via HTTPS)
- Third-party integrations

## Constraints & Assumptions

### Constraints
- Must use .NET 8.0 (end of support timeline)
- SQL Server required for production
- JWT secret stored securely (not in code)
- Rate limiting IP-based (suitable for internal networks)

### Assumptions
- Single region deployment initially
- HTTPS enforced in production
- Clockwise time synchronization for JWT validation
- Database backups managed externally

## Next Steps

1. Fix Dockerfile assembly reference
2. Implement comprehensive integration tests
3. Set up CI/CD pipeline with GitHub Actions
4. Deploy to staging environment
5. Performance load testing
6. Security audit and penetration testing

---

**Last Review**: 2026-03-01
**Next Review**: 2026-04-01
**Owner**: Development Team

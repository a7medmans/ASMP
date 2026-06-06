# ASMP Backend Foundation

Production-ready ASP.NET Core backend foundation (Modular Monolith + Clean Architecture).

## Project Structure

```
backend/src/
├── ASMP.Domain/           # Entities, Value Objects, Domain Events, Result<T>
├── ASMP.Application/      # CQRS, DTOs, Validators, Abstractions
│   ├── Abstractions/
│   │   ├── Cqrs/          # ICommand, IQuery, IDispatcher, IPipelineBehavior
│   │   └── Persistence/   # IRepository<T>, IUnitOfWork
│   ├── Common/            # ApiResponse, PagedResult, ValidationBehavior
│   └── Modules/
│       ├── Customers/     # Commands, Queries, Dtos, Mappings, Validators
│       └── Auth/
├── ASMP.Infrastructure/   # EF Core, Repositories, Dispatcher, Auth
│   ├── Persistence/
│   ├── Cqrs/
│   └── Auth/
└── ASMP.Api/              # HTTP host, Middleware, Endpoints, OpenAPI
    ├── Middleware/
    ├── Extensions/
    ├── Endpoints/
    └── OpenApi/
```

## Key Patterns

| Pattern | Implementation |
|---|---|
| Clean Architecture | Domain → Application → Infrastructure → Api |
| Repository | `IRepository<T>` + generic `Repository<T>` |
| Unit of Work | `IUnitOfWork` wraps `AsmpDbContext.SaveChangesAsync` |
| CQRS (no MediatR) | `IDispatcher` + `ICommandHandler` / `IQueryHandler` |
| Validation Pipeline | `ValidationBehavior<TRequest,TResponse>` + FluentValidation |
| Error Handling | `Result<T>` + `GlobalExceptionMiddleware` |
| Response Wrapper | `ApiResponse<T>` / `ApiPagedResponse<T>` |
| API Versioning | URL `/api/v1/...` + header `X-Api-Version` |
| Logging | Serilog (Console + File, structured, CorrelationId) |
| Database | SQL Server (prod) / SQLite (dev) via `Database:Provider` |

## Configuration

```json
// appsettings.Development.json — SQLite (default, no SQL Server required)
"Database": { "Provider": "Sqlite" }

// appsettings.Production.json — SQL Server
"Database": { "Provider": "SqlServer" }
"ConnectionStrings": {
  "DefaultConnection": "Server=...;Database=ASMP;..."
}
```

## API Response Format

```json
{
  "success": true,
  "data": { ... },
  "message": null,
  "error": null,
  "meta": {
    "correlationId": "abc123",
    "apiVersion": "1.0",
    "timestamp": "2026-05-20T10:00:00Z"
  }
}
```

Paged lists use `ApiPagedResponse` with `items`, `page`, `totalItems`, etc.

## Run

```powershell
cd backend\src\ASMP.Api
$env:ASPNETCORE_ENVIRONMENT="Development"
dotnet run --urls "http://localhost:5050"
```

- Swagger UI: http://localhost:5050/swagger-ui
- Scalar: http://localhost:5050/swagger
- Health: http://localhost:5050/health
- Ready: http://localhost:5050/health/ready

## Adding a New Module

1. **Domain** — entity in `ASMP.Domain/Modules/{Name}/`
2. **Application** — DTOs, Commands, Queries, Handlers, Validators, Mapper
3. **Infrastructure** — EF configuration in `Persistence/Configurations/`
4. **Api** — `{Name}Endpoints.cs` mapped under versioned group

Handlers are auto-registered via assembly scanning in `Application.DependencyInjection`.

## CQRS Example

```csharp
// Command
public sealed record CreateCustomerCommand(CreateCustomerRequest Request, long? UserId)
    : ICommand<Result<CustomerDetailDto>>;

// Handler (Application/Modules/Customers/Commands/)
internal sealed class CreateCustomerCommandHandler(IUnitOfWork uow) : ...

// Endpoint
var result = await dispatcher.SendAsync(new CreateCustomerCommand(req, userId), ct);
return result.ToApiCreated(ctx, location);
```

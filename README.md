# Orderx

A .NET 8 microservices-based food ordering platform built with Clean Architecture, JWT authentication, an API Gateway guard, and YARP reverse proxy.

## Architecture

```
Client
  │
  ▼
Orderx.ApiGateway (YARP Reverse Proxy — injects Api-Gateway-Guard header)
  ├──► Orderx.AuthenticationAPI   (/api/auth/**)
  ├──► Orderx.FoodItemAPI         (/api/fooditems/**)
  └──► Orderx.OrderAPI            (/api/orders/**)
           │
           └──► Orderx.SharedLibrary (JWT, GlobalException, GatewayGuard, Serilog, IGenericInterface)
```

## Solution Structure

| Project | Description | Status |
|---|---|---|
| `Orderx.SharedLibrary` | Shared middleware (`GlobalException`, `GatewayGuard`), `JWTAuthenticationScheme`, `IGenericInterface<T>`, `Response`, Serilog setup | Active |
| `Orderx.FoodItemAPI` | Food item catalog microservice (`FoodItem.Domain`, `FoodItem.Application`, `FoodItem.Infrastructure`, `FoodItem.API`) | Active |
| `Orderx.OrderAPI` | Order management microservice (`Order.Domain`, `Order.Application`, `Order.Infrastructure`, `Order.API`) | Planned (#5) |
| `Orderx.AuthenticationAPI` | User registration, login, and JWT token issuance | Planned (#6) |
| `Orderx.ApiGateway` | YARP reverse proxy routing and `Api-Gateway-Guard` header injection | Planned (#6) |

## Feature Roadmap

1. **SharedLibrary Fixes, Docs & Unit Tests** (`#2`) — Fix `GlobalException` response handling on 2xx requests, enable JWT lifetime validation, document architecture, and add `Orderx.SharedLibrary.Tests`.
2. **FoodItemAPI Persistence** (`#3`) — `FoodItem` entity, `FoodItemDTO`, `IFoodItem`, `FoodItemConversions`, `FoodItemDbContext`, `FoodItemRepository`, and unit tests.
3. **FoodItemAPI Endpoints & Integration Tests** (`#4`) — `FoodItemController` CRUD endpoints, `SharedLibrary` middleware wiring, and `WebApplicationFactory` integration tests.
4. **OrderAPI Microservice** (`#5`) — Clean Architecture `Orderx.OrderAPI` with `FoodItemAPI` HTTP client integration and tests.
5. **AuthenticationAPI & ApiGateway** (`#6`) — JWT auth service + YARP reverse proxy with gateway guard enforcement and tests.

## Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or .NET 10 SDK with .NET 8 targeting)

### Build & Test
```bash
dotnet build Orderx.SharedLibrary/Orderx.SharedLibrary.sln
dotnet build Orderx.FoodItemAPI/Orderx.FoodItemAPI.sln
dotnet test Orderx.SharedLibrary/Orderx.SharedLibrary.sln
```

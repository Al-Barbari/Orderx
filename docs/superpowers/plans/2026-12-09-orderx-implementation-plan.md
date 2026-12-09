# Orderx Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Deliver the complete Orderx microservices platform across 5 feature branches with TDD, GitHub issues, PR code reviews, fixes, and merges to `main`.

**Architecture:** Clean Architecture per microservice (`Domain`, `Application`, `Infrastructure`, `API`) sharing `Orderx.SharedLibrary`, fronted by `Orderx.ApiGateway` (YARP).

**Tech Stack:** .NET 8, ASP.NET Core Web API, Entity Framework Core 8, Serilog, JWT Bearer, YARP Reverse Proxy, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-09-orderx-roadmap-design.md`

## Global Constraints
- TargetFramework `net8.0` for all projects.
- All downstream APIs use `SharedServiceContainer.UseSharedServices()` (`GlobalException` + `GatewayGuard`).
- Every feature requires failing tests first (TDD Red-Green), full verification before PR, full code review with GitHub PR comments, and fixes before merge to `main`.

## Review Focus
- `GlobalException` must not overwrite 2xx responses or write to a response that has already started (`context.Response.HasStarted`).
- `JWTAuthenticationScheme` must validate token lifetime (`ValidateLifetime = true`) and handle missing config keys clearly.
- `GatewayGuard` must reject requests missing `Api-Gateway-Guard` with 503.
- Repositories must handle duplicate/not-found entities cleanly without leaking unhandled exceptions.
- `OrderAPI` must handle `FoodItemAPI` unavailability or missing food items gracefully.

---

### Feature 1: SharedLibrary Fixes, Docs & Unit Tests (`fix/shared-library-and-docs`, Issue #2)
- [ ] Create `Orderx.SharedLibrary/SharedLibrary.Tests/SharedLibrary.Tests.csproj` (xUnit).
- [ ] Write failing tests for `GlobalException` (200 OK pass-through, 401/403/429 ProblemDetails, unhandled exception -> 500 ProblemDetails, `TaskCanceledException` -> 408 ProblemDetails) and `GatewayGuard` (missing header -> 503, present header -> next).
- [ ] Fix `GlobalException.cs` so `ModifyHeader` is only called when an error/exception occurred and `!context.Response.HasStarted`.
- [ ] Fix `JWTAuthenticationScheme.cs` (`ValidateLifetime = true`, explicit config validation).
- [ ] Run `dotnet test Orderx.SharedLibrary/Orderx.SharedLibrary.sln` and verify all pass.

### Feature 2: FoodItemAPI Persistence (`feat/fooditem-persistence`, Issue #3)
- [ ] Incorporate `FoodItem` entity and `FoodItemDTO` from `origin/development` (and add `IFoodItem`, `FoodItemConversions`, `FoodItemDbContext`, `FoodItemRepository`, `InfrastructureServiceContainer`).
- [ ] Write failing unit tests in `Orderx.FoodItemAPI/FoodItem.Tests/FoodItem.Tests.csproj` for `FoodItemConversions` and `FoodItemRepository`.
- [ ] Implement `FoodItemConversions`, `FoodItemDbContext`, `FoodItemRepository`, and DI registration.
- [ ] Verify all unit tests pass.

### Feature 3: FoodItemAPI Endpoints & Integration Tests (`feat/fooditem-endpoints`, Issue #4)
- [ ] Write failing integration tests in `FoodItem.Tests` using `WebApplicationFactory<Program>`.
- [ ] Implement `FoodItemController` and wire `AddSharedServices` / `UseSharedServices` in `FoodItem.API/Program.cs`.
- [ ] Verify all unit and integration tests pass.

### Feature 4: OrderAPI Microservice (`feat/order-api`, Issue #5)
- [ ] Scaffold `Orderx.OrderAPI` (`Order.Domain`, `Order.Application`, `Order.Infrastructure`, `Order.API`, `Order.Tests`).
- [ ] Write failing unit + integration tests for `OrderConversions`, `OrderRepository`, `OrderService`, and `OrderController`.
- [ ] Implement all layers and verify all tests pass.

### Feature 5: AuthenticationAPI & ApiGateway (`feat/auth-and-gateway`, Issue #6)
- [ ] Scaffold `Orderx.AuthenticationAPI` (`Auth.API` + `Auth.Tests`) and `Orderx.ApiGateway` (`ApiGateway.API` + `ApiGateway.Tests`).
- [ ] Write failing tests for registration, login, JWT validation against `JWTAuthenticationScheme`, and YARP gateway routing + `Api-Gateway-Guard` header injection.
- [ ] Implement both services and verify all tests pass.

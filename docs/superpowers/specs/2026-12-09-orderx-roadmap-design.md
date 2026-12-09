# Orderx Microservices Roadmap — Design Specification

**Date:** 2026-12-09
**Status:** Approved (Autonomous Execution)

## 1. Intent & Why
`Orderx` currently contains `Orderx.SharedLibrary` (common middleware, JWT auth scheme, generic repository contract, Serilog logging) and a skeleton `Orderx.FoodItemAPI` (4 Clean Architecture projects, plus an entity/DTO commit on `origin/development`). To turn `Orderx` into a cohesive, tested, production-ready microservices platform, we need to fix existing middleware bugs in `SharedLibrary`, complete `FoodItemAPI`, add `OrderAPI`, add `AuthenticationAPI`, and front them with `ApiGateway`.

## 2. Goals
- Fix `GlobalException` in `Orderx.SharedLibrary` so 2xx responses are not overwritten by `finally`.
- Enable `ValidateLifetime = true` in `JWTAuthenticationScheme`.
- Complete `Orderx.FoodItemAPI` (Domain, Application, Infrastructure, API) with full CRUD and unit/integration tests.
- Implement `Orderx.OrderAPI` (Clean Architecture) communicating with `FoodItemAPI` via typed `HttpClient`.
- Implement `Orderx.AuthenticationAPI` (user registration, login, PBKDF2 password hashing, JWT issuance) and `Orderx.ApiGateway` (YARP reverse proxy injecting `Api-Gateway-Guard`).
- Every feature is tracked by a GitHub Issue, developed on its own branch with TDD, reviewed via PR comments, fixed, verified, and merged to `main`.

## 3. Non-Goals
- External cloud deployment (Kubernetes/Docker Compose) or production SQL Server provisioning; EF Core `UseSqlServer` remains configured for production while tests use EF Core InMemory / SQLite.
- Frontend UI client.

## 4. Technical Decisions (Our Calls)
- **Target Framework:** `net8.0` across all projects to match existing `Orderx.SharedLibrary` and `Orderx.FoodItemAPI`.
- **Testing Framework:** `xUnit` + `Microsoft.AspNetCore.Mvc.Testing` + `Microsoft.EntityFrameworkCore.InMemory`.
- **API Gateway:** `Yarp.ReverseProxy` (Microsoft's native .NET reverse proxy) injecting `Api-Gateway-Guard: true` on forwarded requests.
- **Password Hashing:** `Microsoft.AspNetCore.Identity.PasswordHasher<AppUser>` (PBKDF2) — zero extra crypto dependencies, battle-tested.

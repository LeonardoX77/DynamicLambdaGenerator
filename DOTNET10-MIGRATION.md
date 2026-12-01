# .NET 10 migration (branch `feat/net10`)

## SDK
.NET SDK **10.0.404** (LTS), installed to `~/.dotnet` with `dotnet-install.sh --channel 10.0`. `global.json` pins `10.0.100` with `rollForward: latestFeature`. All projects target `net10.0`.

## Packages (old -> new)
| Package | Old | New | Projects |
|---|---|---|---|
| Microsoft.EntityFrameworkCore (+ .SqlServer, .InMemory, .Design) | 9.0.2 | 10.0.15 | Core, Domain, WebApi, Tests |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 9.0.2 | 10.0.15 | Core |
| Microsoft.Extensions.Configuration(.Binder/.Json) | 9.0.2 | 10.0.15 | Domain |
| Microsoft.AspNetCore.Authentication.JwtBearer | 9.0.2 | 10.0.15 | WebApi |
| Microsoft.AspNetCore.Http.Abstractions / Mvc.Abstractions / Mvc.Core | 2.2.x | removed, replaced by `FrameworkReference Microsoft.AspNetCore.App` | Core |
| Microsoft.Extensions.Identity.Stores | 9.0.2 | removed (in shared framework) | Core |
| Swashbuckle.AspNetCore (+ SwaggerGen, Annotations) | 6.6.2 | 10.3.1 (Microsoft.OpenApi 2.x) | Core, WebApi |
| FluentValidation | 11.9.2 | 12.2.0 | Core, WebApi |
| Serilog / Extensions.Hosting / Settings.Configuration | 4.3.0 / 9.0.2 / 8.0.1 | 4.4.1 / 10.0.0 / 10.0.1 | WebApi |
| Microsoft.IdentityModel.Tokens, System.IdentityModel.Tokens.Jwt | 8.3.0 | 8.23.0 | WebApi |
| AutoMapper | 13.0.1 | 13.0.1 (unchanged, see caveats) | all |
| Microsoft.NET.Test.Sdk | 17.8.0 | 18.12.0 | Tests |
| xunit / xunit.runner.visualstudio | 2.5.3 / 2.5.3 | 2.9.3 / 3.1.5 | Tests |
| Moq | 4.8.0 | 4.21.0 | Tests |
| coverlet.collector / coverlet.msbuild | 6.0.0 / 6.0.2 | 10.1.1 | Tests |
| MockQueryable.Moq | 7.0.1 | 7.0.1 (7.0.3 and 10.x removed `BuildMock()`) | Tests |
| System.ComponentModel.TypeConverter | 4.3.0 | removed (in framework) | Tests |
| FluentAssertions | 6.12.0 | 6.12.0 (kept) | Tests |

## Breaking changes and fixes
- **OpenAPI (Swashbuckle 10 / Microsoft.OpenApi 2.x):** namespace `Microsoft.OpenApi.Models` -> `Microsoft.OpenApi`. `ProducesResponseTypeGenericFilter` and `ProducesResponseTypeNameFilter` (Common.Core) only needed the using change. In `StartupConfigExtensions.AddSwagger` (WebApi), security requirements now use `AddSecurityRequirement(document => ...)` with `OpenApiSecuritySchemeReference`.
- **Old ASP.NET 2.2 packages** (`Mvc.Core` etc.) dropped for the shared framework; this also removes the vulnerable Newtonsoft.Json 9.0.1 they pulled in.
- Public API of `GenericControllerBase`, `BaseService`, `BaseRepository`, dynamic expressions, sorting and paging is unchanged. The only source-visible change for consumers is the Swashbuckle/OpenApi 2.x types if they customise Swagger.

## Caveats
- **FluentAssertions 6.12.0** is Apache-2.0; v8+ needs a paid licence for commercial use, so it stays on 6.12.0.
- **AutoMapper 13.0.1** has known advisories (NU1903). Fixed versions (15.1.1+/16.1.1+) require a commercial licence key, so the upgrade is left as an owner decision. 14.0.0 still reports the same advisories.
- The `dotnet` host copied by the installer can be killed (`Killed: 9`) on macOS by a stale code-signature cache. `cp dotnet dotnet.new && mv -f dotnet.new dotnet` in `~/.dotnet` fixes it.

## Using the library from another solution
`Common.Core` is the reusable part. It holds `GenericControllerBase`, `BaseService`, `BaseRepository`, `IRepository`, `IUnitOfWork`, the dynamic query filter, paging, responses, and the identity base types. It depends on EF Core (no provider), the ASP.NET Core shared framework, FluentValidation, AutoMapper and Swashbuckle.SwaggerGen. It has **no SQL Server dependency**, so the consumer picks the provider (`UseSqlServer`, `UseNpgsql`, ...).

```xml
<ItemGroup>
  <ProjectReference Include="..\DynamicLambdaGenerator-net10\Common.Core\Common.Core.csproj" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.15" /> <!-- your provider -->
</ItemGroup>
```
`Common.Domain` (sample entities, SqlServer, migrations), `Common.Business` and `Common.WebApi` are samples and should not be referenced. Register your controller filters with `c.OperationFilter<ProducesResponseTypeGenericFilter>()` when using Swagger.

## Verification
`dotnet build` and `dotnet test` on the whole solution (net10.0): 206 tests passed, 0 failed, 0 build errors (only NU1903 AutoMapper and CS8632 nullable warnings).

## Merge from master
`master` was merged into `feat/net10` before the migration landed. It brings the dynamic query filter refactor: `DynamicFiltersConfiguration` moved to `Common.Core` with `FilterOperationAttribute`, `FilterLogicOperator` and `FalseDynamicExpression`, plus new tests under `Common.Tests/Bugs` and `Common.Tests/DynamicQueryFilter`. The merge was clean and the new files compile on net10 with the updated packages without changes.

## Reusability check
`GenericControllerBase`, `BaseService`, `BaseRepository` and the dynamic filters all live in `Common.Core` (`Generic/Controllers`, `Generic/Services`, `Generic/Repository`, `Generic/DynamicQueryFilter`). `Common.Core` has no SQL Server reference, so no split was needed.

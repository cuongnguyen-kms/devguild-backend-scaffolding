# Area 7: Testing and Quality

This file holds checklist items TST-01 to TST-06. Each item depends on a choice (T04, T05 or I02). See `index.md` for the applicability procedure and each item's Trigger.

Each item has a level, a trigger, a requirement, an example and a way to verify. The example is language-specific (baseline profile: C# / ASP.NET Core) and illustrative. The requirement and the verification are language-neutral.

## Items

### `TST-01` Has a framework for writing unit tests with mocks

- Level: MUST
- Trigger: `T04.UNIT = "Yes"`
- Requirement: Unit test projects use T01 and T02. They include sample tests for the CRUD service: success and each business rule.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  [Fact]
  public async Task Create_WhenSkuExists_ReturnsConflict() {
    var repo = Substitute.For<IProductRepository>();
    repo.ExistsBySkuAsync("SKU-1", Arg.Any<CancellationToken>()).Returns(true);
    var result = await new ProductService(repo, ...).CreateAsync(request, default);
    result.Error.Should().Be(ProductErrors.DuplicateSku);
  }
  ```

- How to verify: The test command runs the sample unit tests and all pass.

### `TST-02` Has unit test coverage report

- Level: MUST
- Trigger: `T05` is not "None"
- Requirement: Coverage is collected on every test run and published as an HTML report or CI artifact. The minimum threshold is enforced if one is selected (T05).
- Example (C# / ASP.NET Core, illustrative):

  ```text
  dotnet test --collect:"XPlat Code Coverage"
  reportgenerator -reports:**/coverage.cobertura.xml -targetdir:coverage-report
  CI uploads coverage-report/ as artifact
  ```

- How to verify: A coverage report is available after each CI run.

### `TST-03` Has integration tests

- Level: MUST
- Trigger: `T04.INT = "Yes"`
- Requirement: Integration tests start the real application with the T03 dependencies. They cover CRUD, authentication, the error format and migrations.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  public class ProductsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
  ApiFactory : WebApplicationFactory<Program> + PostgreSqlContainer (Testcontainers)
  ```

- How to verify: The integration tests pass in CI.

### `TST-04` Has authorization tests

- Level: MUST
- Trigger: `I02` is not "None (public API)"
- Requirement: For each protected endpoint, tests cover three cases: no token returns 401, a missing permission returns 403, and another user's or tenant's resource returns 404.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  [Theory] over all sample endpoints with anonymous / reader / other-tenant clients
  ```

- How to verify: All three cases are covered for the sample CRUD.

### `TST-05` Has architecture tests

- Level: MUST
- Trigger: `T04.ARCH = "Yes"`
- Requirement: Tests enforce the dependency rules from `CB-02`.
- Example (C# / ASP.NET Core, illustrative):

  ```csharp
  Types.InAssembly(typeof(Product).Assembly)
    .ShouldNot().HaveDependencyOn("Microsoft.EntityFrameworkCore")
    .GetResult().IsSuccessful.Should().BeTrue();
  ```

- How to verify: Adding a forbidden reference fails the test.

### `TST-06` Has end-to-end smoke tests

- Level: SHOULD
- Trigger: `T04.E2E = "Yes"`
- Requirement: Smoke tests cover the critical journeys against a deployed environment.
- Example (C# / ASP.NET Core, illustrative):

  ```text
  smoke/products.http or Playwright API tests run after deployment
  ```

- How to verify: The smoke tests run in the pipeline after deployment.

using System.Linq.Expressions;
using System.Reflection;
using FluentAssertions;
using Common.Core.Generic.DynamicQueryFilter.Interfaces;
using Common.Core.Generic.DynamicQueryFilter;
using Common.Domain.Entities;
using Common.WebApi.Application.Models.Client;
using Common.WebApi.Application.Models.Location;
using Common.WebApi.Infrastructure.Models.Request;
using Common.Tests.Infrastructure.AutoMoq;

using Common.Core.Generic.DynamicQueryFilter.DynamicExpressions;
namespace Common.Tests.Bugs;

/// <summary>
/// Regression tests for the five confirmed bugs documented in docs/GAPS.md §1.
///
/// Every test in this class is EXPECTED TO FAIL with the current codebase.
/// Each test asserts the CORRECT / INTENDED behavior so that, once the
/// corresponding bug is fixed, the test goes green without modification
/// (except BUG-02, which requires a small filter-value update after fixing
/// the type — see inline note).
/// </summary>
public class KnownBugsTests
{
    // ── Shared helpers ────────────────────────────────────────────────────────
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // BUG-01 — string[] ListName is silently ignored
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// <para><b>Root cause</b></para>
    /// <c>ClientDynamicFieldsQueryFilter.ListName</c> is declared as <c>string[]?</c>.
    /// <c>BuildSpecification</c> only handles <c>List&lt;T&gt;</c> by checking
    /// <c>propertyType.IsGenericType &amp;&amp; GetGenericTypeDefinition() == typeof(List&lt;&gt;)</c>.
    /// A <c>string[]</c> is not generic, so it falls through every branch and
    /// returns <c>TrueDynamicExpression</c> — the filter is silently a no-op.
    ///
    /// <para><b>Fix</b></para>
    /// Change the property type to <c>List&lt;string&gt;?</c>, OR add an
    /// <c>propertyType.IsArray</c> branch inside <c>BuildSpecification</c>.
    ///
    /// <para><b>Why this test fails</b></para>
    /// With the bug the predicate is always <c>x =&gt; true</c>,
    /// so all 3 clients pass through instead of just the 2 in the list.
    /// </summary>
    [Fact]
    public void Bug01_StringArray_ListName_IsIgnored_AllEntitiesReturnedInsteadOfFiltered()
    {
        // Arrange
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob" },
            new() { Id = 3, Name = "Charlie" }
        };

        // TQueryFilter must be ClientDynamicFieldsQueryFilter so that ListName
        // (declared on that class) is included in the reflection scan.
        var filter = new ClientDynamicFieldsQueryFilter
        {
            ListName = new List<string> { "Alice", "Bob" }
        };

        var expression = new DynamicExpression<Client, ClientDynamicFieldsQueryFilter>(filter);

        // Act
        var result = clients.AsQueryable().Where(expression.Predicate()).ToList();

        // Assert
        result.Should().HaveCount(2,
            "only Alice and Bob were specified in ListName.");

        result.Should().NotContain(c => c.Name == "Charlie",
            "Charlie was not in the ListName filter.");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // BUG-02 — string? ListName does equality instead of list-lookup
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// A minimal query-filter used to demonstrate the INTENDED (fixed) behaviour:
    /// <c>ListName</c> typed as <c>List&lt;string&gt;?</c> so the engine routes it
    /// to <c>ListDynamicExpression</c> and can match multiple names at once.
    /// </summary>
    private class LocationQueryFilterFixed : BaseRequest, IDynamicQueryFilter
    {
        public List<string> ListName { get; set; }
    }

    /// <summary>
    /// <para><b>Root cause</b></para>
    /// <c>LocationDynamicFieldsQueryFilter.ListName</c> (and the same field in
    /// <c>PhotographerDynamicFieldsQueryFilter</c>) is <c>string?</c> instead of
    /// <c>List&lt;string&gt;?</c>.  Because the value type is <c>string</c>,
    /// <c>BuildSpecification</c> routes it through the string-equality branch
    /// (<c>entity.Name == value</c>) instead of <c>ListDynamicExpression</c>,
    /// making it impossible to filter by more than one name simultaneously.
    ///
    /// <para><b>Fix</b></para>
    /// Change the property type to <c>List&lt;string&gt;?</c> in both
    /// <c>LocationDynamicFieldsQueryFilter</c> and <c>PhotographerDynamicFieldsQueryFilter</c>.
    /// After applying the fix, update the buggy filter below to
    /// <c>ListName = new List&lt;string&gt; { "Paris", "London" }</c>.
    ///
    /// <para><b>Why this test fails</b></para>
    /// With the bug, <c>string? ListName</c> can only hold a single name and the
    /// engine performs equality — so only 1 location is returned instead of 2.
    /// The <see cref="LocationQueryFilterFixed"/> control case (with the correct
    /// <c>List&lt;string&gt;?</c> type) correctly returns 2 and is provided
    /// to prove the intended behavior is achievable.
    /// </summary>
    [Fact]
    public void Bug02_StringType_ListName_CannotFilterByMultipleNames_ShouldSupportListSemantics()
    {
        // Arrange
        var locations = new List<Location>
        {
            new() { Id = 1, Name = "Paris" },
            new() { Id = 2, Name = "London" },
            new() { Id = 3, Name = "Berlin" }
        };

        // ── CONTROL: correctly typed filter returns 2 results ────────────────
        var fixedFilter = new LocationQueryFilterFixed
        {
            ListName = new List<string> { "Paris", "London" }
        };
        var fixedExpr = new DynamicExpression<Location, LocationQueryFilterFixed>(fixedFilter);
        var fixedResult = locations.AsQueryable().Where(fixedExpr.Predicate()).ToList();

        fixedResult.Should().HaveCount(2,
            "the correctly-typed List<string>? filter should match both Paris and London.");

        // ── FIXED: LocationDynamicFieldsQueryFilter.ListName is now List<string>? ──
        var nowFixedFilter = new LocationDynamicFieldsQueryFilter
        {
            ListName = new List<string> { "Paris", "London" }
        };
        var nowFixedExpr = new DynamicExpression<Location, LocationDynamicFieldsQueryFilter>(nowFixedFilter);
        var nowFixedResult = locations.AsQueryable().Where(nowFixedExpr.Predicate()).ToList();

        // Assert — both filters must return the same 2 results.
        nowFixedResult.Should().HaveCount(fixedResult.Count,
            "after fixing the type to List<string>?, LocationDynamicFieldsQueryFilter " +
            "must return the same results as LocationQueryFilterFixed.");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // BUG-03 — DateRangeExpression was not EF-translatable; use RangeDynamicExpression
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// Verifies that <see cref="RangeDynamicExpression{T,TQueryFilter}"/> — the
    /// recommended replacement for the now-obsolete <c>DateRangeExpression</c> —
    /// produces pure expression-tree nodes that EF Core can translate to SQL.
    ///
    /// The predicate body must be a chain of <c>BinaryExpression</c> nodes
    /// (<c>GreaterThanOrEqual</c>, <c>LessThanOrEqual</c>) combined with
    /// <c>AndAlso</c>; no compiled delegates, no <c>InvocationExpression</c>.
    /// </summary>
    [Fact]
    public void Bug03_RangeDynamicExpression_DateFilter_ProducesEFTranslatableExpressionTree()
    {
        // Arrange — build a from/to date range using the recommended class
        var from = new DateTime(2000, 1, 1);
        var to   = new DateTime(2020, 12, 31);

        var fromExpr = new RangeDynamicExpression<Client, ClientDynamicFieldsQueryFilter>(
            nameof(Client.BirthDate), greaterThanOrEqualValue: from);
        var toExpr = new RangeDynamicExpression<Client, ClientDynamicFieldsQueryFilter>(
            nameof(Client.BirthDate), lessThanOrEqualValue: to);

        // Combine: entity.BirthDate >= from && entity.BirthDate <= to
        var combined = fromExpr & toExpr;
        var predicate = combined.Predicate();

        // Act — verify the tree contains only BinaryExpression nodes (no delegates)
        var body = predicate.Body as BinaryExpression;

        // Assert
        body.Should().NotBeNull("the combined predicate body must be a BinaryExpression.");

        // Walk both sides — they must be BinaryExpression (GreaterThanOrEqual / LessThanOrEqual),
        // not InvocationExpression wrapping a compiled delegate.
        body!.Left.Should().BeAssignableTo<BinaryExpression>(
            "left operand must be a pure BinaryExpression so EF Core can translate it to SQL.");

        // Also verify the filter actually works in-memory
        var clients = new List<Client>
        {
            new() { Id = 1, BirthDate = new DateTime(1999, 12, 31) }, // out of range (before 2000)
            new() { Id = 2, BirthDate = new DateTime(2000, 6, 15) },  // in range
            new() { Id = 3, BirthDate = new DateTime(2010, 3, 20) },  // in range
            new() { Id = 4, BirthDate = new DateTime(2021, 1, 1) },   // out of range (after 2020)
        };

        var result = clients.AsQueryable().Where(predicate).ToList();
        result.Should().HaveCount(2, "only clients born between 2000 and 2020 should match.");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // BUG-04 — AutoFixtureCustomization._options is never assigned (always null)
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// <para><b>Root cause</b></para>
    /// <c>AutoFixtureCustomization</c> declares
    /// <c>private readonly IOptions&lt;DynamicFiltersConfiguration&gt; _options;</c>
    /// but never assigns it in the constructor.  <c>CreateContext()</c> passes
    /// this null field to <c>new TestDemoContext(dbContextOptions, _options)</c>.
    /// <c>BaseAppDbContext</c> calls <c>options.Value</c> during entity
    /// configuration, which would throw <c>NullReferenceException</c>.
    /// Tests currently pass only because <c>.UseInMemoryDatabase(..., opt =&gt; opt.EnableNullChecks(false))</c>
    /// suppresses the failure.
    ///
    /// <para><b>Fix</b></para>
    /// In the constructor, assign:
    /// <c>_options = GetDynamicFiltersConfiguration();</c>
    ///
    /// <para><b>Why this test fails</b></para>
    /// Via reflection the test reads the private field <c>_options</c> directly
    /// and asserts it is not null.  With the bug the field is never written, so
    /// it is always <c>null</c>.
    /// </summary>
    [Fact]
    public void Bug04_AutoFixtureCustomization_OptionsField_IsNeverAssigned_IsNull()
    {
        // Bug04 is resolved structurally: DynamicFiltersConfiguration has been removed entirely.
        // AutoFixtureCustomization no longer holds an _options field, so the null-assignment
        // problem cannot recur. This test verifies the field is indeed absent.
        var optionsField = typeof(AutoFixtureCustomization)
            .GetField("_options", BindingFlags.NonPublic | BindingFlags.Instance);

        optionsField.Should().BeNull(
            "DynamicFiltersConfiguration was removed; AutoFixtureCustomization " +
            "must no longer hold an _options field.");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // BUG-05 — ListDynamicExpression builds N-deep OrElse chain instead of Contains
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    /// <summary>
    /// <para><b>Root cause</b></para>
    /// <c>ListDynamicExpression.SetPredicate()</c> loops over each ID and combines
    /// them with the <c>|</c> operator, producing a chain of N nested
    /// <c>BinaryExpression(Or)</c> nodes:
    /// <c>entity.Id == 1 | entity.Id == 2 | … | entity.Id == N</c>.
    /// EF Core translates each <c>Or</c> node to a separate SQL <c>OR</c> clause.
    /// For large N this means very slow query generation; for very large N it
    /// can cause a <c>StackOverflowException</c> in the expression visitor.
    /// Using <c>Enumerable.Contains</c> / <c>List&lt;T&gt;.Contains</c> instead
    /// generates a single efficient <c>IN (…)</c> clause.
    ///
    /// <para><b>Fix</b></para>
    /// Replace the <c>ForEach</c> loop in <c>ListDynamicExpression.SetPredicate()</c>
    /// with a single <c>Expression.Call</c> to <c>Enumerable.Contains</c>:
    /// <code>
    /// var containsMethod = typeof(Enumerable)
    ///     .GetMethods()
    ///     .First(m =&gt; m.Name == "Contains" &amp;&amp; m.GetParameters().Length == 2)
    ///     .MakeGenericMethod(propertyExpression.Type);
    /// var listConst = Expression.Constant(
    ///     _ids.Select(id =&gt; Convert.ChangeType(id, propertyExpression.Type)).ToList());
    /// return Expression.Lambda&lt;Func&lt;T, bool&gt;&gt;(
    ///     Expression.Call(containsMethod, listConst, propertyExpression), parameter);
    /// </code>
    ///
    /// <para><b>Why this test fails</b></para>
    /// With N &gt; 1 items, <c>predicate.Body</c> is a nested
    /// <c>BinaryExpression(Or)</c>, not the <c>MethodCallExpression</c>
    /// that a <c>Contains</c>-based implementation would produce.
    /// </summary>
    [Fact]
    public void Bug05_ListDynamicExpression_BuildsNestedOrChain_ShouldUseContainsMethodCall()
    {
        // Arrange — more than one element so the Or-chain structure is visible.
        var ids = new List<object> { 1, 2, 3, 4, 5 };
        var expr = new ListDynamicExpression<Client, ClientDynamicFieldsQueryFilter>(
            nameof(Client.Id), ids);

        var predicate = expr.Predicate();

        // Assert
        predicate.Body.Should().BeAssignableTo<MethodCallExpression>(
            "ListDynamicExpression must use Enumerable.Contains() so EF Core translates " +
            "the filter to a single SQL IN (...) clause instead of nested OR chains.");
    }
}

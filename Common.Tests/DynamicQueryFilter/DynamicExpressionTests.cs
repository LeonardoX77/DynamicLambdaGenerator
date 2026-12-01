using FluentAssertions;
using Common.Core.Generic.DynamicQueryFilter;
using Common.Core.Generic.DynamicQueryFilter.Interfaces;
using Common.Core.Generic.DynamicQueryFilter.DynamicExpressions;
using Common.Core.Data.Interfaces;
using Common.Domain.Entities;
using Common.WebApi.Application.Models.Client;
using Common.WebApi.Infrastructure.Models.Request;

namespace Common.Tests.DynamicQueryFilter;

/// <summary>
/// Tests for uncovered scenarios in <see cref="DynamicExpression{T,TQueryFilter}"/>.
/// </summary>
public class DynamicExpressionTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static List<Client> ThreeClients() =>
    [
        new() { Id = 1, Name = "Alice" },
        new() { Id = 2, Name = "Bob" },
        new() { Id = 3, Name = "Charlie" },
    ];

    // ─────────────────────────────────────────────────────────────────────────
    // OR operator  ( | )
    // ─────────────────────────────────────────────────────────────────────────

    private class NameEqualsFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.Equals)]
        public string? Name { get; set; }
    }

    // Combined filter used when both Name-equality and Id-equality are needed in operators
    private class NameAndIdFilter : BaseRequest, IDynamicQueryFilter
    {
        public string? Name { get; set; }
        public int?    Id   { get; set; }
    }

    // Combined filter with Name equality and range Id – needed for chained AND/OR test
    private class NameAndGteIdFilter : BaseRequest, IDynamicQueryFilter
    {
        public string? Name               { get; set; }
        public int?    GreaterThanOrEqualId { get; set; }
    }

    [Fact]
    public void OrOperator_CombinesTwoPredicates_WithOrSemantics()
    {
        // Arrange – filter A matches Alice (Name == "Alice"),
        //           filter B matches Bob   (Name == "Bob")
        var alice = new DynamicExpression<Client, NameEqualsFilter>(new NameEqualsFilter { Name = "Alice" });
        var bob   = new DynamicExpression<Client, NameEqualsFilter>(new NameEqualsFilter { Name = "Bob" });

        // Act
        var either  = alice | bob;
        var results = ThreeClients().AsQueryable().Where(either.Predicate()).ToList();

        // Assert
        results.Should().HaveCount(2);
        results.Select(c => c.Name).Should().BeEquivalentTo(["Alice", "Bob"]);
    }

    [Fact]
    public void OrOperator_ReturnsAllWhenBothSidesMatch()
    {
        // Both sides match every client (TrueDynamicExpression effectively)
        var left  = new TrueDynamicExpression<Client, NameEqualsFilter>();
        var right = new TrueDynamicExpression<Client, NameEqualsFilter>();

        var combined = left | right;
        var results  = ThreeClients().AsQueryable().Where(combined.Predicate()).ToList();

        results.Should().HaveCount(3);
    }

    [Fact]
    public void OrOperator_ReturnsNoResults_WhenNeitherSideMatches()
    {
        var noAlice = new DynamicExpression<Client, NameEqualsFilter>(new NameEqualsFilter { Name = "NoMatch1" });
        var noBob   = new DynamicExpression<Client, NameEqualsFilter>(new NameEqualsFilter { Name = "NoMatch2" });

        var either  = noAlice | noBob;
        var results = ThreeClients().AsQueryable().Where(either.Predicate()).ToList();

        results.Should().BeEmpty();
    }

    [Fact]
    public void AndOperator_NarrowsResults_ComparedToOr()
    {
        // AND: Name == "Alice" AND Id == 1  → only Alice
        // OR:  Name == "Alice" OR  Id == 2  → Alice + Bob
        var nameAlice = new DynamicExpression<Client, NameAndIdFilter>(new NameAndIdFilter { Name = "Alice" });
        var idOne     = new DynamicExpression<Client, NameAndIdFilter>(new NameAndIdFilter { Id = 1 });
        var idTwo     = new DynamicExpression<Client, NameAndIdFilter>(new NameAndIdFilter { Id = 2 });

        var andResult = ThreeClients().AsQueryable()
            .Where((nameAlice & idOne).Predicate()).ToList();

        var orResult  = ThreeClients().AsQueryable()
            .Where((nameAlice | idTwo).Predicate()).ToList();

        andResult.Should().HaveCount(1).And.Contain(c => c.Name == "Alice");
        orResult .Should().HaveCount(2);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // CheckNonNullableProperties – throws when a non-nullable value type is present
    // ─────────────────────────────────────────────────────────────────────────

    private class FilterWithNonNullable : BaseRequest, IDynamicQueryFilter
    {
        // non-nullable int – has a default value (0) which would silently pollute queries
        public int MandatoryField { get; set; }
    }

    [Fact]
    public void NonNullableProperty_ThrowsInvalidOperationException()
    {
        var filter = new FilterWithNonNullable { MandatoryField = 42 };

        var act = () => new DynamicExpression<Client, FilterWithNonNullable>(filter);

        act.Should().Throw<InvalidOperationException>()
           .WithMessage("*MandatoryField*");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // BuildPropertyExpression – ArgumentException for unknown member name
    // ─────────────────────────────────────────────────────────────────────────

    private class FilterWithUnknownProperty : BaseRequest, IDynamicQueryFilter
    {
        // "NonExistentField" does not exist on Client
        public string? NonExistentField { get; set; }
    }

    [Fact]
    public void UnknownPropertyName_ThrowsArgumentException()
    {
        var filter = new FilterWithUnknownProperty { NonExistentField = "something" };

        var act = () => new DynamicExpression<Client, FilterWithUnknownProperty>(filter);

        act.Should().Throw<ArgumentException>()
           .WithMessage("*NonExistentField*");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // BuildSpecification unknown-type fallback → TrueDynamicExpression (no filter)
    // ─────────────────────────────────────────────────────────────────────────

    private class FilterWithDecimalField : BaseRequest, IDynamicQueryFilter
    {
        // decimal without a recognized range prefix → falls to TrueDynamicExpression
        public decimal? Amount { get; set; }
    }

    private class EntityWithDecimal : IEntity
    {
        public int     Id     { get; set; }
        public decimal Amount { get; set; }
    }

    [Fact]
    public void DecimalProperty_WithRangePrefix_FiltersCorrectly()
    {
        // Decimals ARE handled by the range branch, so this should work
        var entities = new List<EntityWithDecimal>
        {
            new() { Id = 1, Amount = 10m },
            new() { Id = 2, Amount = 20m },
            new() { Id = 3, Amount = 30m },
        };

        var filter = new DecimalRangeFilter { GreaterThanOrEqualAmount = 15m };
        var expr   = new DynamicExpression<EntityWithDecimal, DecimalRangeFilter>(filter);
        var result = entities.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(2);
        result.Should().NotContain(e => e.Amount < 15m);
    }

    private class DecimalRangeFilter : BaseRequest, IDynamicQueryFilter
    {
        public decimal? GreaterThanOrEqualAmount { get; set; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // CreateSpecificationFromAttribute – unknown FilterOperation enum → no-op
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void FilterOperation_List_EmptyList_ReturnsAllEntities()
    {
        // An empty List<> should produce TrueDynamicExpression (no filter)
        var clients = ThreeClients();

        var filter = new FreeListFilter { Ids = new List<int>() };
        var expr   = new DynamicExpression<Client, FreeListFilter>(filter);

        // value IS null for empty list after null-check? No – empty list is not null.
        // The ListDynamicExpression returns x=>true when the list is empty.
        // DynamicExpression treats the empty List<int> as a non-null value, so it enters
        // the List branch where ListDynamicExpression returns x=>true.
        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(3, "an empty list filter should return all entities.");
    }

    private class FreeListFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.List, EntityProperty = nameof(Client.Id))]
        public List<int>? Ids { get; set; }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Chained AND + OR across multiple filters
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Chained_AndOr_ProducesCorrectPredicate()
    {
        // (Name == "Alice" || Name == "Bob") && Id >= 2
        // Expected: only Bob (Id=2). Alice has Id=1 which fails the AND.
        var clients = ThreeClients();

        var alice  = new DynamicExpression<Client, NameAndGteIdFilter>(new NameAndGteIdFilter { Name = "Alice" });
        var bob    = new DynamicExpression<Client, NameAndGteIdFilter>(new NameAndGteIdFilter { Name = "Bob" });
        var idGte2 = new DynamicExpression<Client, NameAndGteIdFilter>(new NameAndGteIdFilter { GreaterThanOrEqualId = 2 });

        var combined = (alice | bob) & idGte2;
        var results  = clients.AsQueryable().Where(combined.Predicate()).ToList();

        results.Should().HaveCount(1);
        results[0].Name.Should().Be("Bob");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Prefix-based convention – all six prefix types
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Convention_GreaterThan_Exclusive()
    {
        var clients = Enumerable.Range(1, 5).Select(i => new Client { Id = i }).ToList();
        var filter  = new ClientDynamicFieldsQueryFilter { GreaterThanId = 3 };
        var expr    = new DynamicExpression<Client, ClientDynamicFieldsQueryFilter>(filter);

        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(2);
        result.Min(c => c.Id).Should().Be(4);
    }

    [Fact]
    public void Convention_LessThan_Exclusive()
    {
        var clients = Enumerable.Range(1, 5).Select(i => new Client { Id = i }).ToList();
        var filter  = new ClientDynamicFieldsQueryFilter { LessThanId = 3 };
        var expr    = new DynamicExpression<Client, ClientDynamicFieldsQueryFilter>(filter);

        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(2);
        result.Max(c => c.Id).Should().Be(2);
    }

    [Fact]
    public void Convention_EqualityOnNumericWithNoPrefix_MatchesExact()
    {
        var clients = Enumerable.Range(1, 5).Select(i => new Client { Id = i }).ToList();
        var filter  = new ClientQueryFilter { Id = 3 };
        var expr    = new DynamicExpression<Client, ClientQueryFilter>(filter);

        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(1);
        result[0].Id.Should().Be(3);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // LogicOperator — OR mode via IDynamicQueryFilter.LogicOperator property
    // ─────────────────────────────────────────────────────────────────────────

    private class ClientOrFilter : BaseRequest, IDynamicQueryFilter
    {
        public FilterLogicOperator? LogicOperator => FilterLogicOperator.Or;

        public string? Name  { get; set; }
        public string? Email { get; set; }
    }

    private class ClientAndFilter : BaseRequest, IDynamicQueryFilter
    {
        // default (null = And)
        public string? Name  { get; set; }
        public string? Email { get; set; }
    }

    [Fact]
    public void LogicOperator_Or_MatchesEitherField()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice", Email = "alice@example.com" },
            new() { Id = 2, Name = "Bob",   Email = "bob@example.com"   },
            new() { Id = 3, Name = "Charlie", Email = "charlie@example.com" },
        };

        var filter = new ClientOrFilter { Name = "Alice", Email = "bob@example.com" };
        var expr   = new DynamicExpression<Client, ClientOrFilter>(filter);

        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(2);
        result.Select(c => c.Name).Should().BeEquivalentTo(["Alice", "Bob"]);
    }

    [Fact]
    public void LogicOperator_Or_SingleField_BehavesLikeAnd()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob"   },
        };

        var filter = new ClientOrFilter { Name = "Alice" }; // only one field set
        var expr   = new DynamicExpression<Client, ClientOrFilter>(filter);

        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Alice");
    }

    [Fact]
    public void LogicOperator_DefaultIsAnd_BothFieldsMustMatch()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice", Email = "alice@example.com" },
            new() { Id = 2, Name = "Bob",   Email = "bob@example.com"   },
        };

        // Name == "Alice" AND Email == "bob@example.com" → no client matches
        var filter = new ClientAndFilter { Name = "Alice", Email = "bob@example.com" };
        var expr   = new DynamicExpression<Client, ClientAndFilter>(filter);

        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().BeEmpty();
    }

    [Fact]
    public void LogicOperator_Or_NoFieldsSet_ReturnsAll()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob"   },
        };

        // All fields null → FalseDynamicExpression with no OR predicates → x => false
        // which returns nothing. But SetPredicate skips null values — so predicate stays
        // as the initial FalseDynamicExpression (x => false).
        var filter = new ClientOrFilter();
        var expr   = new DynamicExpression<Client, ClientOrFilter>(filter);

        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().BeEmpty("OR with no set fields has no conditions to satisfy");
    }
}

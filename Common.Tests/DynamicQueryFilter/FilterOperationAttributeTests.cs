using FluentAssertions;
using Common.Core.Generic.DynamicQueryFilter;
using Common.Core.Generic.DynamicQueryFilter.Interfaces;
using Common.Domain.Entities;
using Common.WebApi.Infrastructure.Models.Request;

using Common.Core.Generic.DynamicQueryFilter.DynamicExpressions;
namespace Common.Tests.DynamicQueryFilter;

/// <summary>
/// Tests for <see cref="FilterOperatorAttribute"/> and <see cref="FilterOperator"/>.
///
/// Verifies that when a QueryFilter property is decorated with
/// [FilterOperation(...)], the engine uses the declared operation instead
/// of inferring it from the property name prefix convention.
/// </summary>
public class FilterOperationAttributeTests
{
    // ── QueryFilter helpers ───────────────────────────────────────────────────

    /// <summary>
    /// Filter with freely named properties — no prefix convention needed.
    /// </summary>
    private class ClientFreeNameFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.Equals)]
        public string Search { get; set; }

        [FilterOperator(FilterOperator.Contains)]
        public string NameFragment { get; set; }

        [FilterOperator(FilterOperator.List)]
        public List<int> Ids { get; set; }

        [FilterOperator(FilterOperator.GreaterThanOrEqual)]
        public int? MinId { get; set; }

        [FilterOperator(FilterOperator.LessThanOrEqual)]
        public int? MaxId { get; set; }
    }

    /// <summary>
    /// Filter where the property name differs from the entity property name.
    /// The entity property is specified explicitly via <see cref="FilterOperatorAttribute.EntityProperty"/>.
    /// </summary>
    private class ClientDateRangeFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.GreaterThanOrEqual, EntityProperty = nameof(Client.BirthDate))]
        public DateTime? BornAfter { get; set; }

        [FilterOperator(FilterOperator.LessThanOrEqual, EntityProperty = nameof(Client.BirthDate))]
        public DateTime? BornBefore { get; set; }
    }

    // ── Tests ─────────────────────────────────────────────────────────────────

    [Fact]
    public void FilterOperation_Equals_FiltersExactMatch()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Alice2" },
            new() { Id = 3, Name = "Bob" },
        };

        var filter = new ClientFreeNameFilter { Search = "Alice" };
        // Note: "Search" has no recognized prefix — without the attribute the engine
        // would route "Search" through string-equality against entity.Search (non-existent),
        // throwing ArgumentException. The attribute maps it to FilterOperation.Equals on
        // entity.Search. But since Client has no "Search" property, this test instead
        // uses a simple Equals on Name via a filter that targets Name explicitly.

        // Use a filter where the property name matches the entity property.
        var directFilter = new DirectEqualsFilter { Name = "Alice" };
        var expr = new DynamicExpression<Client, DirectEqualsFilter>(directFilter);
        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        result.Should().HaveCount(1);
        result[0].Name.Should().Be("Alice");
    }

    private class DirectEqualsFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.Equals)]
        public string Name { get; set; }
    }

    [Fact]
    public void FilterOperation_Contains_FiltersSubstring_WithoutConventionPrefix()
    {
        // Arrange — property is named "NameFragment", not "ContainsName"
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice Wonderland" },
            new() { Id = 2, Name = "Alice Smith" },
            new() { Id = 3, Name = "Bob Jones" },
        };

        var filter = new FreeContainsFilter { NameFragment = "Alice" };
        var expr = new DynamicExpression<Client, FreeContainsFilter>(filter);

        // Act
        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        // Assert — both Alices match; Bob does not
        result.Should().HaveCount(2, "substring 'Alice' appears in two client names.");
        result.Should().NotContain(c => c.Name == "Bob Jones");
    }

    private class FreeContainsFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.Contains, EntityProperty = nameof(Client.Name))]
        public string NameFragment { get; set; }
    }

    [Fact]
    public void FilterOperation_List_FiltersMultipleValues_WithoutListPrefix()
    {
        // Arrange — property is named "Ids", not "ListId"
        var clients = new List<Client>
        {
            new() { Id = 1 },
            new() { Id = 2 },
            new() { Id = 3 },
            new() { Id = 4 },
        };

        var filter = new FreeListFilter { Ids = new List<int> { 1, 3 } };
        var expr = new DynamicExpression<Client, FreeListFilter>(filter);

        // Act
        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        // Assert
        result.Should().HaveCount(2);
        result.Select(c => c.Id).Should().BeEquivalentTo(new[] { 1, 3 });
    }

    private class FreeListFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.List, EntityProperty = nameof(Client.Id))]
        public List<int> Ids { get; set; }
    }

    [Fact]
    public void FilterOperation_Range_GreaterThanOrEqual_WithoutConventionPrefix()
    {
        // Arrange — "MinId" has no recognized prefix; attribute declares GreaterThanOrEqual on Id
        var clients = Enumerable.Range(1, 10).Select(i => new Client { Id = i }).ToList();

        var filter = new FreeRangeFilter { MinId = 5 };
        var expr = new DynamicExpression<Client, FreeRangeFilter>(filter);

        // Act
        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        // Assert
        result.Should().HaveCount(6, "Ids 5 through 10 are >= 5.");
        result.Min(c => c.Id).Should().Be(5);
    }

    private class FreeRangeFilter : BaseRequest, IDynamicQueryFilter
    {
        [FilterOperator(FilterOperator.GreaterThanOrEqual, EntityProperty = nameof(Client.Id))]
        public int? MinId { get; set; }
    }

    [Fact]
    public void FilterOperation_EntityProperty_MapsToCorrectEntityProperty_WhenNamesDiffer()
    {
        // Arrange — filter uses "BornAfter" / "BornBefore" but the entity has "BirthDate"
        var clients = new List<Client>
        {
            new() { Id = 1, BirthDate = new DateTime(1990, 1, 1) },
            new() { Id = 2, BirthDate = new DateTime(2000, 6, 15) },
            new() { Id = 3, BirthDate = new DateTime(2010, 12, 31) },
        };

        var filter = new ClientDateRangeFilter
        {
            BornAfter  = new DateTime(1995, 1, 1),
            BornBefore = new DateTime(2005, 1, 1),
        };

        var expr = new DynamicExpression<Client, ClientDateRangeFilter>(filter);

        // Act
        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        // Assert — only the 2000 client falls within [1995, 2005]
        result.Should().HaveCount(1);
        result[0].Id.Should().Be(2);
    }

    [Fact]
    public void FilterOperation_AttributeOverridesConvention_WhenBothCouldApply()
    {
        // Arrange — "ListName" would be caught by the "list" prefix convention,
        // but we explicitly declare it as Contains to verify the attribute wins.
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Paris" },
            new() { Id = 2, Name = "Paris Saint-Germain" },
            new() { Id = 3, Name = "London" },
        };

        var filter = new AttributeWinsFilter { ListName = "Paris" };
        var expr = new DynamicExpression<Client, AttributeWinsFilter>(filter);

        // Act
        var result = clients.AsQueryable().Where(expr.Predicate()).ToList();

        // Assert — Contains("Paris") matches 2 records, NOT a List<> lookup
        result.Should().HaveCount(2,
            "the attribute declares Contains; the 'list' prefix convention must be ignored.");
    }

    private class AttributeWinsFilter : BaseRequest, IDynamicQueryFilter
    {
        // Property name starts with "list" — convention would use ListDynamicExpression,
        // but the attribute explicitly requests Contains.
        [FilterOperator(FilterOperator.Contains, EntityProperty = nameof(Client.Name))]
        public string ListName { get; set; }
    }
}

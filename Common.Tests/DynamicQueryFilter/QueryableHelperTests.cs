using FluentAssertions;
using MockQueryable.Moq;
using Common.Core.Generic.QueryLanguage;
using Common.Domain.Entities;
using Common.WebApi.Infrastructure.Models.Request;

namespace Common.Tests.DynamicQueryFilter;

/// <summary>
/// Tests for uncovered scenarios in <see cref="QueryableHelper{T}"/>.
/// </summary>
public class QueryableHelperTests
{
    // ── helpers ───────────────────────────────────────────────────────────────

    private static List<Client> NamedClients() =>
    [
        new() { Id = 1, Name = "Charlie" },
        new() { Id = 2, Name = "Alice" },
        new() { Id = 3, Name = "Bob" },
    ];

    private class SimplePagination : BaseRequest
    {
        public SimplePagination(string sortingFields) => SortingFields = sortingFields;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Single-field ascending (already covered, baseline)
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ApplySorting_SingleField_Ascending_SortsCorrectly()
    {
        var query  = NamedClients().AsQueryable().BuildMock();
        var sorted = QueryableHelper<Client>.ApplySorting(query, new SimplePagination(nameof(Client.Name)));
        var result = sorted.ToList();

        result.Select(c => c.Name).Should().BeInAscendingOrder();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Single-field descending  →  "field desc"
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ApplySorting_SingleField_Descending_SortsCorrectly()
    {
        var query  = NamedClients().AsQueryable().BuildMock();
        var sorted = QueryableHelper<Client>.ApplySorting(query, new SimplePagination("Name desc"));
        var result = sorted.ToList();

        result.Select(c => c.Name).Should().BeInDescendingOrder();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Explicit "asc" suffix  →  "field asc"
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ApplySorting_ExplicitAscSuffix_SortsAscending()
    {
        var query  = NamedClients().AsQueryable().BuildMock();
        var sorted = QueryableHelper<Client>.ApplySorting(query, new SimplePagination("Name asc"));
        var result = sorted.ToList();

        result.Select(c => c.Name).Should().BeInAscendingOrder();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Multi-field sort  →  "field1, field2 desc"  (hits ThenBy / ThenByDescending)
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ApplySorting_MultipleFields_SecondFieldBreaksTies()
    {
        // Two clients with the same Name but different Id
        var clients = new List<Client>
        {
            new() { Id = 3, Name = "Alice" },
            new() { Id = 1, Name = "Alice" },
            new() { Id = 2, Name = "Bob" },
        };

        var query  = clients.AsQueryable().BuildMock();
        // Primary: Name ascending, Secondary: Id ascending
        var sorted = QueryableHelper<Client>.ApplySorting(query, new SimplePagination("Name, Id"));
        var result = sorted.ToList();

        // Both Alices come first, sorted by Id
        result[0].Id.Should().Be(1);
        result[1].Id.Should().Be(3);
        result[2].Name.Should().Be("Bob");
    }

    [Fact]
    public void ApplySorting_MultipleFields_SecondFieldDescending()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "Alice" },
            new() { Id = 3, Name = "Alice" },
            new() { Id = 2, Name = "Bob" },
        };

        var query  = clients.AsQueryable().BuildMock();
        // Primary: Name asc, Secondary: Id desc → Alices: 3 then 1
        var sorted = QueryableHelper<Client>.ApplySorting(query, new SimplePagination("Name, Id desc"));
        var result = sorted.ToList();

        result[0].Id.Should().Be(3);
        result[1].Id.Should().Be(1);
        result[2].Name.Should().Be("Bob");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // No sorting when SortingFields is empty / null
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ApplySorting_EmptySortingFields_ReturnsOriginalOrder()
    {
        var clients = NamedClients();
        var query   = clients.AsQueryable().BuildMock();
        var sorted  = QueryableHelper<Client>.ApplySorting(query, new SimplePagination(string.Empty));
        var result  = sorted.ToList();

        // Order unchanged
        result.Select(c => c.Id).Should().BeEquivalentTo(
            clients.Select(c => c.Id), options => options.WithStrictOrdering());
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Case-insensitive "DESC" / "ASC" suffix
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ApplySorting_UpperCaseDescSuffix_SortsDescending()
    {
        var query  = NamedClients().AsQueryable().BuildMock();
        var sorted = QueryableHelper<Client>.ApplySorting(query, new SimplePagination("Name DESC"));
        var result = sorted.ToList();

        result.Select(c => c.Name).Should().BeInDescendingOrder();
    }
}

namespace Common.Core.Generic.DynamicQueryFilter.Interfaces
{
    /// <summary>
    /// Marker interface for query-filter DTOs used by <c>DynamicExpression&lt;T, TQueryFilter&gt;</c>.
    /// </summary>
    public interface IDynamicQueryFilter
    {
        /// <summary>
        /// Controls how the individual field predicates are combined.
        /// Override in a concrete filter to switch to OR logic:
        /// <code>
        /// public FilterLogicOperator? LogicOperator => FilterLogicOperator.Or;
        /// </code>
        /// Defaults to <see langword="null"/> which is treated as <see cref="FilterLogicOperator.And"/>.
        /// </summary>
        FilterLogicOperator? LogicOperator => null;
    }
}
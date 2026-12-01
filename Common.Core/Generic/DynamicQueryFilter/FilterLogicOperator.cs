namespace Common.Core.Generic.DynamicQueryFilter
{
    /// <summary>
    /// Controls how the individual field predicates generated from an <see cref="Interfaces.IDynamicQueryFilter"/>
    /// are combined by <c>DynamicExpression&lt;T, TQueryFilter&gt;</c>.
    /// </summary>
    public enum FilterLogicOperator
    {
        /// <summary>All predicates must be satisfied (SQL <c>AND</c>). This is the default.</summary>
        And,

        /// <summary>At least one predicate must be satisfied (SQL <c>OR</c>).</summary>
        Or
    }
}

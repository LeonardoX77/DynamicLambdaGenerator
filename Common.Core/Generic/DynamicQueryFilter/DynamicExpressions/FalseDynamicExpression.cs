using Common.Core.Generic.DynamicQueryFilter.Interfaces;

namespace Common.Core.Generic.DynamicQueryFilter.DynamicExpressions
{
    /// <summary>
    /// Identity element for OR chains: starts with <c>x =&gt; false</c> so the
    /// first real predicate wins (<c>false | p == p</c>).
    /// </summary>
    public class FalseDynamicExpression<T, TQueryFilter> : DynamicExpression<T, TQueryFilter>
    where T : class, new()
    where TQueryFilter : class, IDynamicQueryFilter, new()
    {
        public FalseDynamicExpression() : base(x => false) { }
    }
}

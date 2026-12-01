namespace Common.Core.Generic.DynamicQueryFilter
{
    /// <summary>
    /// Declares which filter operation a QueryFilter property represents.
    /// When present this attribute takes precedence over the name-prefix convention
    /// (e.g. "Contains", "LessThanOrEqual", "List", …) so the property can be
    /// named freely.
    /// </summary>
    /// <example>
    /// <code>
    /// public class ClientQueryFilter : IDynamicQueryFilter
    /// {
    ///     // Convention-free naming — no "ContainsName" prefix required
    ///     [FilterOperation(FilterOperation.Contains)]
    ///     public string? Search { get; set; }
    ///
    ///     // Filter property name differs from entity property name
    ///     [FilterOperation(FilterOperation.GreaterThanOrEqual, EntityProperty = nameof(Client.BirthDate))]
    ///     public DateTime? BornAfter { get; set; }
    ///
    ///     // Multi-value IN filter without the "List" prefix
    ///     [FilterOperation(FilterOperation.List)]
    ///     public List&lt;int&gt;? Ids { get; set; }
    /// }
    /// </code>
    /// </example>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class FilterOperatorAttribute : Attribute
    {
        /// <summary>
        /// The filter operation to apply to this property.
        /// </summary>
        public FilterOperator Operation { get; }

        /// <summary>
        /// Optional. Name of the entity property to filter on.
        /// Defaults to the filter property's own name when not specified.
        /// </summary>
        public string EntityProperty { get; set; }

        public FilterOperatorAttribute(FilterOperator operation)
        {
            Operation = operation;
        }
    }

    /// <summary>
    /// The operation that <see cref="FilterOperatorAttribute"/> will apply when building
    /// the dynamic expression for a QueryFilter property.
    /// </summary>
    public enum FilterOperator
    {
        /// <summary>Exact equality: <c>entity.Property == value</c></summary>
        Equals,

        /// <summary>Substring match: <c>entity.Property.Contains(value)</c></summary>
        Contains,

        /// <summary>Multi-value match translated to SQL <c>IN (...)</c></summary>
        List,

        /// <summary>Range: <c>entity.Property &gt; value</c></summary>
        GreaterThan,

        /// <summary>Range: <c>entity.Property &gt;= value</c></summary>
        GreaterThanOrEqual,

        /// <summary>Range: <c>entity.Property &lt; value</c></summary>
        LessThan,

        /// <summary>Range: <c>entity.Property &lt;= value</c></summary>
        LessThanOrEqual,
    }
}

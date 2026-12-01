namespace Common.Core.Generic.DynamicQueryFilter
{
    /// <summary>
    /// Configures the name prefixes used by <see cref="DynamicExpressions.DynamicExpression{T,TQueryFilter}"/>
    /// to resolve filter properties by convention.
    /// <para>
    /// Register the section in <c>appsettings.json</c> and call
    /// <see cref="Apply"/> at startup (e.g. inside <c>AddConfigurations</c>).
    /// Properties decorated with <c>[FilterOperation]</c> always take precedence
    /// over the prefix convention regardless of this configuration.
    /// </para>
    /// </summary>
    public class DynamicFiltersConfiguration
    {
        // ── Defaults match the values that were previously hardcoded ──────────

        /// <summary>Prefix for IN-list filters (e.g. <c>ListId</c>). Default: <c>list</c>.</summary>
        public string ListFieldName { get; set; } = "List";

        /// <summary>Prefix for substring filters (e.g. <c>ContainsName</c>). Default: <c>Contains</c>.</summary>
        public string ContainsFieldName { get; set; } = "Contains";

        /// <summary>Prefix for <c>&gt;=</c> range filters (e.g. <c>GreaterThanOrEqualId</c>). Default: <c>GreaterThanOrEqual</c>.</summary>
        public string GreaterThanOrEqualFieldName { get; set; } = "GreaterThanOrEqual";

        /// <summary>Prefix for <c>&gt;</c> range filters (e.g. <c>GreaterThanId</c>). Default: <c>GreaterThan</c>.</summary>
        public string GreaterThanFieldName { get; set; } = "GreaterThan";

        /// <summary>Prefix for <c>&lt;=</c> range filters (e.g. <c>LessThanOrEqualId</c>). Default: <c>LessThanOrEqual</c>.</summary>
        public string LessThanOrEqualFieldName { get; set; } = "LessThanOrEqual";

        /// <summary>Prefix for <c>&lt;</c> range filters (e.g. <c>LessThanId</c>). Default: <c>LessThan</c>.</summary>
        public string LessThanFieldName { get; set; } = "LessThan";

        // ── Static accessor used by DynamicExpression (instantiated via new, not DI) ─

        /// <summary>
        /// The active configuration instance consulted by the expression engine.
        /// Starts with default values; call <see cref="Apply"/> at startup to override.
        /// </summary>
        internal static DynamicFiltersConfiguration Current { get; private set; } = new();

        /// <summary>
        /// Applies <paramref name="config"/> as the active configuration.
        /// Call this once during application startup after binding from <c>IConfiguration</c>.
        /// If <paramref name="config"/> is <c>null</c> the defaults are restored.
        /// </summary>
        public static void Apply(DynamicFiltersConfiguration config) =>
            Current = config ?? new DynamicFiltersConfiguration();
    }
}

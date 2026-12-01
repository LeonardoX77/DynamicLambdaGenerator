namespace Common.Core.Generic.Mapping
{
    /// <summary>
    /// Minimal object-mapping abstraction used by <c>BaseService</c>.
    /// Replaces the AutoMapper <c>IMapper</c>; the registered implementation dispatches
    /// to Mapster mapping delegates, see <see cref="MapperRegistry"/>.
    /// </summary>
    public interface IMapper
    {
        /// <summary>Maps <paramref name="source"/> to a new <typeparamref name="TDestination"/>.</summary>
        TDestination Map<TSource, TDestination>(TSource source);

        /// <summary>Maps <paramref name="source"/> onto an existing <paramref name="destination"/> instance.</summary>
        TDestination Map<TSource, TDestination>(TSource source, TDestination destination);

        /// <summary>Projects a query to <typeparamref name="TDestination"/> (translatable to SQL by EF Core).</summary>
        IQueryable<TDestination> ProjectTo<TSource, TDestination>(IQueryable<TSource> source);
    }
}

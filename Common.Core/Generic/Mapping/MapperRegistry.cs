using System.Collections.Concurrent;

namespace Common.Core.Generic.Mapping
{
    /// <summary>
    /// <see cref="IMapper"/> implementation that dispatches to registered Mapster
    /// mapping and projection delegates. The registry performs no runtime reflection or
    /// expression compilation.
    /// </summary>
    public sealed class MapperRegistry : IMapper
    {
        private readonly ConcurrentDictionary<(Type, Type), Delegate> _map = new();
        private readonly ConcurrentDictionary<(Type, Type), Delegate> _update = new();
        private readonly ConcurrentDictionary<(Type, Type), Delegate> _project = new();

        /// <summary>Registers a mapping for the (<typeparamref name="TSource"/>, <typeparamref name="TDestination"/>) pair.</summary>
        /// <param name="map">Creates a new destination.</param>
        /// <param name="update">Copies source onto an existing destination (optional).</param>
        /// <param name="project">Query projection (optional).</param>
        public MapperRegistry Add<TSource, TDestination>(
            Func<TSource, TDestination> map,
            Action<TSource, TDestination> update = null,
            Func<IQueryable<TSource>, IQueryable<TDestination>> project = null)
        {
            var key = (typeof(TSource), typeof(TDestination));
            _map[key] = map ?? throw new ArgumentNullException(nameof(map));
            if (update != null) _update[key] = update;
            if (project != null) _project[key] = project;
            return this;
        }

        public TDestination Map<TSource, TDestination>(TSource source)
        {
            var map = Get<Func<TSource, TDestination>>(_map, typeof(TSource), typeof(TDestination));
            return source == null ? default : map(source);
        }

        public TDestination Map<TSource, TDestination>(TSource source, TDestination destination)
        {
            if (source == null || destination == null)
                return Map<TSource, TDestination>(source);

            Get<Action<TSource, TDestination>>(_update, typeof(TSource), typeof(TDestination))(source, destination);
            return destination;
        }

        public IQueryable<TDestination> ProjectTo<TSource, TDestination>(IQueryable<TSource> source)
            => Get<Func<IQueryable<TSource>, IQueryable<TDestination>>>(_project, typeof(TSource), typeof(TDestination))(source);

        private static T Get<T>(ConcurrentDictionary<(Type, Type), Delegate> store, Type from, Type to) where T : Delegate
            => store.TryGetValue((from, to), out var d)
                ? (T)d
                : throw new InvalidOperationException($"No mapping registered from {from.Name} to {to.Name}.");
    }
}

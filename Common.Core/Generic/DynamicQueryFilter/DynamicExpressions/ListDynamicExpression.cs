using Common.Core.Generic.DynamicQueryFilter.Interfaces;
using System.Linq.Expressions;
using System.Reflection;

namespace Common.Core.Generic.DynamicQueryFilter.DynamicExpressions
{
    /// <summary>
    /// Filter by the criterion of a list of identifiers applicable to any entity.
    /// </summary>
    /// <typeparam name="T">Entity</typeparam>
    /// <typeparam name="TQueryFilter">DTO Entity</typeparam>
    public class ListDynamicExpression<T, TQueryFilter> : DynamicExpression<T, TQueryFilter>
    where T : class, new()
    where TQueryFilter : class, IDynamicQueryFilter, new()
    {
        private readonly List<object> _ids;
        private readonly string _propertyName;

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="propertyName"></param>
        /// <param name="ids">List of identifiers.</param>
        public ListDynamicExpression(string propertyName, List<object> ids)
        {
            _ids = ids;
            _propertyName = propertyName;
            _predicate = SetPredicate();
        }

        /// <inheritdoc/>
        protected override Expression<Func<T, bool>> SetPredicate()
        {
            if (_ids == null || !_ids.Any())
                return x => true;

            var parameter = Expression.Parameter(typeof(T), "entity");
            var propertyExpression = Expression.Property(parameter, _propertyName);
            var propertyType = propertyExpression.Type;

            // Build a properly-typed List<TProperty> so Enumerable.Contains is strongly typed
            var typedListType = typeof(List<>).MakeGenericType(propertyType);
            var typedList = (System.Collections.IList)Activator.CreateInstance(typedListType)!;
            foreach (var id in _ids)
                typedList.Add(Convert.ChangeType(id, propertyType));

            // Enumerable.Contains<TSource>(IEnumerable<TSource>, TSource) → translates to SQL IN (...)
            var containsMethod = typeof(Enumerable)
                .GetMethods()
                .First(m => m.Name == "Contains" && m.GetParameters().Length == 2)
                .MakeGenericMethod(propertyType);

            var listConstant = Expression.Constant(typedList, typedListType);
            var containsCall = Expression.Call(containsMethod, listConstant, propertyExpression);
            return Expression.Lambda<Func<T, bool>>(containsCall, parameter);
        }
    }
}

namespace Common.Core.Data.Context
{
    /// <summary>
    /// Marks an assembly as the domain assembly for <see cref="BaseAppDbContext"/>.
    /// Apply this attribute at assembly level in the domain project so that
    /// <see cref="BaseAppDbContext"/> can discover EF entity configurations without
    /// relying on a string-based <c>Assembly.Load</c> call.
    /// <code>
    /// // In Common.Domain (e.g. AssemblyInfo.cs):
    /// [assembly: DynamicFiltersDomainAssembly]
    /// </code>
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
    public sealed class DynamicFiltersDomainAssemblyAttribute : Attribute { }
}

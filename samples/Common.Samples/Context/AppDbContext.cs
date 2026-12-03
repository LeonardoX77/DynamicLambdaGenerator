using Common.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Common.Core.Data.Context;
using Microsoft.Extensions.Logging;


namespace Common.Core.Data.Context
{
    /// <summary>
    /// Implementacion del DbContext y del contexto de demo.
    /// </summary>
    public class AppDbContext : BaseAppDbContext
    {
        /// <summary>
        /// Constructor.
        /// </summary>
        public AppDbContext() : base() { }

        /// <summary>
        /// Constructor.
        /// </summary>
        public AppDbContext(DbContextOptions dbContextOptions) : base(dbContextOptions)
        {
        }

        public DbSet<Client> Clients { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<Photographer> Photographers { get; set; }
        public DbSet<Session> Sessions { get; set; }
    }
}

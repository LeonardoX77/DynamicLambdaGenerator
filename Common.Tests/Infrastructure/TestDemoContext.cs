using Microsoft.EntityFrameworkCore;
using Common.Core.Data.Context;

namespace Common.Tests.Infrastructure
{
    internal class TestDemoContext : AppDbContext
    {
        public TestDemoContext(DbContextOptions dbContextOptions) : base(dbContextOptions)
        {
        }
    }
}

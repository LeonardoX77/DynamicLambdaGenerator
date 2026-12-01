using AutoFixture;
using AutoFixture.AutoMoq;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Common.Core.Data.Interfaces;
using System.Reflection;

namespace Common.Tests.Infrastructure.AutoMoq
{
    /// <summary>
    /// Customizes the Fixture to register necessary configurations and services.
    /// </summary>
    public class AutoFixtureCustomization : ICustomization
    {
        public AutoFixtureCustomization() { }

        /// <summary>
        /// Customizes the Fixture to register necessary configurations and services.
        /// </summary>
        /// <param name="fixture">The Fixture to customize.</param>
        public void Customize(IFixture fixture)
        {
            fixture.Register(GetIConfiguration);
            fixture.Register(CreateContext);
            fixture.Register(CreateMapper);

            fixture.Customize(new AutoMoqCustomization());
        }

        /// <summary>
        /// Creates an instance of IUnitOfWork using an in-memory database context.
        /// </summary>
        /// <returns>The IUnitOfWork instance.</returns>
        private IUnitOfWork CreateContext()
        {
            var dbContextOptions = new DbContextOptionsBuilder<TestDemoContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString(), opt => opt.EnableNullChecks(false))
                .Options;

            return new TestDemoContext(dbContextOptions);
        }

        /// <summary>
        /// Creates an instance of IMapper configured with the assembly of the WebAPI project.
        /// </summary>
        /// <returns>The IMapper instance.</returns>
        public IMapper CreateMapper()
        {
            var assemblyName = "Common.WebApi";
            var webApiAssembly = Assembly.Load(assemblyName);

            if (webApiAssembly == null)
            {
                throw new InvalidOperationException("WebAPI assembly not found.");
            }

            return new MapperConfiguration(cfg => cfg.AddProfile(new MappingProfile(webApiAssembly))).CreateMapper();
        }

        /// <summary>
        /// Retrieves the application configuration from appsettings.json and environment variables.
        /// </summary>
        /// <returns>The IConfiguration instance.</returns>
        private static IConfiguration GetIConfiguration()
            => new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: true)
                .AddEnvironmentVariables()
                .Build();
    }
}

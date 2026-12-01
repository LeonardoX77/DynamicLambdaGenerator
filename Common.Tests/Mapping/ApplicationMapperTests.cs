using Common.Core.Generic.Mapping;
using Common.Domain.Entities;
using Common.WebApi.Application.Mappings;
using Common.WebApi.Application.Models.Client;
using FluentAssertions;
using Xunit;

namespace Common.Tests.Mapping
{
    public class ApplicationMapperTests
    {
        private readonly IMapper _mapper = ApplicationMapper.CreateMapper();

        private static Client NewClient() => new()
        {
            Id = 1, Name = "Ann", Email = "a@b.c", DateCreated = new DateTime(2024, 1, 2),
            Sessions = new List<Session> { new() { Id = 7, SessionType = "Wedding", ClientId = 1 } }
        };

        [Fact]
        public void Map_ClientToResponse_MapsNestedSessions()
        {
            var dto = _mapper.Map<Client, ClientResponseDto>(NewClient());

            dto.Name.Should().Be("Ann");
            dto.Sessions.Should().ContainSingle().Which.SessionType.Should().Be("Wedding");
        }

        [Fact]
        public void Map_Null_ReturnsNull() =>
            _mapper.Map<Client, ClientResponseDto>(null).Should().BeNull();

        [Fact]
        public void Map_OntoExisting_UpdatesInstance()
        {
            var target = new Client { Id = 1, Name = "Old" };
            var result = _mapper.Map(new ClientRequestDto { Id = 1, Name = "New" }, target);

            result.Should().BeSameAs(target);
            target.Name.Should().Be("New");
        }

        [Fact]
        public void ProjectTo_Queryable_ProjectsDtos()
        {
            var list = _mapper.ProjectTo<Client, ClientResponseDto>(new[] { NewClient() }.AsQueryable()).ToList();

            list.Should().ContainSingle().Which.Sessions.Should().HaveCount(1);
        }

        [Fact]
        public void ProjectTo_ClientResponse_PreservesFieldsAndBreaksSessionClientCycle()
        {
            var client = NewClient();
            client.PhoneNumber = "555-0100";
            client.Sessions.Single().Client = client;

            var projection = _mapper.ProjectTo<Client, ClientResponseDto>(new[] { client }.AsQueryable());
            var dto = projection.Single();

            projection.Expression.ToString().Should().Contain("Select");
            dto.PhoneNumber.Should().Be("555-0100");
            dto.Sessions.Should().ContainSingle().Which.Client.Should().BeNull();
        }

        [Fact]
        public void Map_UnregisteredPair_Throws() =>
            FluentActions.Invoking(() => _mapper.Map<string, Client>("x")).Should().Throw<InvalidOperationException>();
    }
}

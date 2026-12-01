using Common.Core.Generic.Mapping;
using Common.Domain.Entities;
using Common.WebApi.Application.Models.Client;
using Common.WebApi.Application.Models.Location;
using Common.WebApi.Application.Models.Photographer;
using Common.WebApi.Application.Models.Session;
using Mapster;

namespace Common.WebApi.Application.Mappings
{
    /// <summary>
    /// Mapster mappings between entities and DTOs. Each pair retains the former profile's
    /// convention-based bidirectional mapping, including update and query-projection support.
    /// </summary>
    public static class ApplicationMapper
    {
        private static readonly TypeAdapterConfig Config = CreateConfig();

        /// <summary>Creates the singleton mapping abstraction consumed by <c>BaseService</c>.</summary>
        public static IMapper CreateMapper() => new MapperRegistry()
            .Add<Client, ClientRequestDto>(
                source => source.Adapt<ClientRequestDto>(Config),
                (source, target) => source.Adapt(target, Config),
                source => source.ProjectToType<ClientRequestDto>(Config))
            .Add<ClientRequestDto, Client>(
                source => source.Adapt<Client>(Config),
                (source, target) => source.Adapt(target, Config))
            .Add<Client, ClientResponseDto>(
                source => source.Adapt<ClientResponseDto>(Config),
                (source, target) => source.Adapt(target, Config),
                source => source.ProjectToType<ClientResponseDto>(Config))
            .Add<ClientResponseDto, Client>(
                source => source.Adapt<Client>(Config),
                (source, target) => source.Adapt(target, Config))
            .Add<Photographer, PhotographerDto>(
                source => source.Adapt<PhotographerDto>(Config),
                (source, target) => source.Adapt(target, Config),
                source => source.ProjectToType<PhotographerDto>(Config))
            .Add<PhotographerDto, Photographer>(
                source => source.Adapt<Photographer>(Config),
                (source, target) => source.Adapt(target, Config))
            .Add<Location, LocationDto>(
                source => source.Adapt<LocationDto>(Config),
                (source, target) => source.Adapt(target, Config),
                source => source.ProjectToType<LocationDto>(Config))
            .Add<LocationDto, Location>(
                source => source.Adapt<Location>(Config),
                (source, target) => source.Adapt(target, Config))
            .Add<Session, SessionRequestDto>(
                source => source.Adapt<SessionRequestDto>(Config),
                (source, target) => source.Adapt(target, Config),
                source => source.ProjectToType<SessionRequestDto>(Config))
            .Add<SessionRequestDto, Session>(
                source => source.Adapt<Session>(Config),
                (source, target) => source.Adapt(target, Config))
            .Add<Session, SessionResponseDto>(
                source => source.Adapt<SessionResponseDto>(Config),
                (source, target) => source.Adapt(target, Config),
                source => source.ProjectToType<SessionResponseDto>(Config))
            .Add<SessionResponseDto, Session>(
                source => source.Adapt<Session>(Config),
                (source, target) => source.Adapt(target, Config));

        private static TypeAdapterConfig CreateConfig()
        {
            var config = new TypeAdapterConfig();

            config.NewConfig<Client, ClientRequestDto>().TwoWays();
            config.NewConfig<Client, ClientResponseDto>().TwoWays();
            config.NewConfig<Photographer, PhotographerDto>().TwoWays();
            config.NewConfig<Location, LocationDto>().TwoWays();
            config.NewConfig<Session, SessionRequestDto>().TwoWays();

            // Preserve the existing explicit cycle break for nested session mappings.
            config.NewConfig<Session, SessionResponseDto>()
                .Ignore(destination => destination.Client);
            config.NewConfig<SessionResponseDto, Session>()
                .Ignore(destination => destination.Client);

            return config;
        }
    }
}

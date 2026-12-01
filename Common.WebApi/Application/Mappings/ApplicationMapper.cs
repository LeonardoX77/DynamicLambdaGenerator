using Common.Core.Generic.Mapping;
using Common.Domain.Entities;
using Common.WebApi.Application.Models.Client;
using Common.WebApi.Application.Models.Location;
using Common.WebApi.Application.Models.Photographer;
using Common.WebApi.Application.Models.Session;
using Riok.Mapperly.Abstractions;

namespace Common.WebApi.Application.Mappings
{
    /// <summary>
    /// Compile-time (Riok.Mapperly) mappings between entities and DTOs; replaces the former AutoMapper profile.
    /// Each pair has a forward and a reverse map, plus an "update" overload and EF-translatable projections.
    /// Cycle breaking: nested <see cref="SessionResponseDto.Client"/> is not populated when mapping from an entity,
    /// and <see cref="Session.Client"/> is not populated when mapping back from <see cref="SessionResponseDto"/>.
    /// </summary>
    [Mapper(RequiredMappingStrategy = RequiredMappingStrategy.None)]
    public static partial class ApplicationMapper
    {
        // Client <-> ClientRequestDto
        public static partial ClientRequestDto ToRequestDto(Client source);
        public static partial Client ToEntity(ClientRequestDto source);
        public static partial void Update(ClientRequestDto source, Client target);
        public static partial IQueryable<ClientRequestDto> ProjectToRequestDto(this IQueryable<Client> source);
        public static partial void Update(Client source, ClientRequestDto target);

        // Client <-> ClientResponseDto
        public static partial ClientResponseDto ToResponseDto(Client source);
        public static partial Client ToEntity(ClientResponseDto source);
        public static partial void Update(ClientResponseDto source, Client target);
        public static partial void Update(Client source, ClientResponseDto target);
        public static partial IQueryable<ClientResponseDto> ProjectToResponseDto(this IQueryable<Client> source);

        // Photographer <-> PhotographerDto
        public static partial PhotographerDto ToDto(Photographer source);
        public static partial Photographer ToEntity(PhotographerDto source);
        public static partial void Update(PhotographerDto source, Photographer target);
        public static partial void Update(Photographer source, PhotographerDto target);
        public static partial IQueryable<PhotographerDto> ProjectToDto(this IQueryable<Photographer> source);

        // Location <-> LocationDto
        public static partial LocationDto ToDto(Location source);
        public static partial Location ToEntity(LocationDto source);
        public static partial void Update(LocationDto source, Location target);
        public static partial void Update(Location source, LocationDto target);
        public static partial IQueryable<LocationDto> ProjectToDto(this IQueryable<Location> source);

        // Session <-> SessionRequestDto
        public static partial SessionRequestDto ToRequestDto(Session source);
        public static partial Session ToEntity(SessionRequestDto source);
        public static partial void Update(SessionRequestDto source, Session target);
        public static partial void Update(Session source, SessionRequestDto target);
        public static partial IQueryable<SessionRequestDto> ProjectToRequestDto(this IQueryable<Session> source);

        // Session <-> SessionResponseDto (cycle breaking, see class remarks)
        [MapperIgnoreTarget(nameof(SessionResponseDto.Client))]
        public static partial SessionResponseDto ToResponseDto(Session source);
        [MapperIgnoreTarget(nameof(Session.Client))]
        public static partial Session ToEntity(SessionResponseDto source);
        [MapperIgnoreTarget(nameof(Session.Client))]
        public static partial void Update(SessionResponseDto source, Session target);
        [MapperIgnoreTarget(nameof(SessionResponseDto.Client))]
        public static partial void Update(Session source, SessionResponseDto target);
                public static partial IQueryable<SessionResponseDto> ProjectToResponseDto(this IQueryable<Session> source);

        /// <summary>Creates the <see cref="IMapper"/> wired to the generated mappings above.</summary>
        public static IMapper CreateMapper() => new MapperRegistry()
            .Add<Client, ClientRequestDto>(ToRequestDto, Update, ProjectToRequestDto)
            .Add<ClientRequestDto, Client>(ToEntity, Update)
            .Add<Client, ClientResponseDto>(ToResponseDto, Update, ProjectToResponseDto)
            .Add<ClientResponseDto, Client>(ToEntity, Update)
            .Add<Photographer, PhotographerDto>(ToDto, Update, ProjectToDto)
            .Add<PhotographerDto, Photographer>(ToEntity, Update)
            .Add<Location, LocationDto>(ToDto, Update, ProjectToDto)
            .Add<LocationDto, Location>(ToEntity, Update)
            .Add<Session, SessionRequestDto>(ToRequestDto, Update, ProjectToRequestDto)
            .Add<SessionRequestDto, Session>(ToEntity, Update)
            .Add<Session, SessionResponseDto>(ToResponseDto, Update, ProjectToResponseDto)
            .Add<SessionResponseDto, Session>(ToEntity, Update);
    }
}

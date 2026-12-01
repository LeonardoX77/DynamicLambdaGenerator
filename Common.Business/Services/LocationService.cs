using Common.Domain.Entities;
using AutoMapper;
using Common.Core.Generic.Services;
using Common.Core.Data.Interfaces;

namespace Common.Business.Services
{
    public class LocationService : BaseService<Location, int>
    {
        public LocationService(
            IRepository<Location> repository,
            IValidationService validationService,
            IMapper mapper) : base(repository, validationService, mapper)
        {
        }
    }


}

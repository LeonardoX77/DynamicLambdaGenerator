using Common.Domain.Entities;
using Common.Core.Generic.Mapping;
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

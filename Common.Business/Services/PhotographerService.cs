using Common.Domain.Entities;
using Common.Core.Generic.Mapping;
using Common.Core.Generic.Services;
using Common.Core.Data.Interfaces;

namespace Common.Business.Services
{
    public class PhotographerService : BaseService<Photographer, int>
    {
        public PhotographerService(
            IRepository<Photographer> repository,
            IValidationService validationService,
            IMapper mapper) : base(repository, validationService, mapper)
        {
        }
    }


}

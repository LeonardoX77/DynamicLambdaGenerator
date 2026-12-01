using Common.Domain.Entities;
using AutoMapper;
using Common.Core.Generic.Services;
using Common.Core.Data.Interfaces;

namespace Common.Business.Services
{
    public class SessionService : BaseService<Session, int>
    {
        public SessionService(
            IRepository<Session> repository,
            IValidationService validationService,
            IMapper mapper) : base(repository, validationService, mapper)
        {
        }
    }


}

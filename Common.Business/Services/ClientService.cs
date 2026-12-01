using Common.Domain.Entities;
using AutoMapper;
using Common.Core.Generic.Services;
using Common.Core.Data.Interfaces;

namespace Common.Business.Services
{
    public class ClientService : BaseService<Client, int>
    {
        public ClientService(
            IRepository<Client> repository, 
            IValidationService validationService, 
            IMapper mapper) : base(repository, validationService, mapper)
        {
        }
    }

}

using AutoMapper;
using Task.Models.Domain;
using Task.Models.Entities;

namespace Task.Classes
{
    public class ConfigureMapping : Profile
    {
        public ConfigureMapping()
        {
            // Domain to Entity
            CreateMap<TaskAddEntity, TaskEntity>();
            CreateMap<TaskAddDomainEntity, TaskAddEntity>();
            CreateMap<TaskUpdateDomainEntity, TaskUpdateEntity>();
            CreateMap<TaskEntity, TaskDomainEntity>();

            // Entity to Domain
            CreateMap<TaskAddEntity, TaskAddDomainEntity>();
            CreateMap<TaskUpdateEntity, TaskUpdateDomainEntity>();
            CreateMap<TaskDomainEntity, TaskEntity>();
        }
    }
}
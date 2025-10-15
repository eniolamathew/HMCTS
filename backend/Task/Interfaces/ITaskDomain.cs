using Task.Models.Domain;

namespace Task.Interfaces
{
    public interface ITaskDomain
    {
        Task<TaskDomainEntity> AddTaskAsync(TaskAddDomainEntity task);

        Task<TaskDomainEntity> UpdateTaskAsync(TaskUpdateDomainEntity task);

        Task<IEnumerable<TaskDomainEntity>> GetAllTasksAsync();

        Task<TaskDomainEntity?> GetTaskByIdAsync(int id);

        Task<IEnumerable<TaskDomainEntity>> GetTaskByIdsAsync(List<int> ids);

        System.Threading.Tasks.Task DeleteTaskAsync(int taskId);

    }
}

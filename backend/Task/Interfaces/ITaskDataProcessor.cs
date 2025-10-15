using Task.Models.Entities;

namespace Task.Interfaces
{
    public interface ITaskDataProcessor
    {
        Task<TaskEntity?> GetAsync(int id);

        Task<TaskEntity?> AddTaskAsync(TaskAddEntity task);

        System.Threading.Tasks.Task UpdateTaskAsync(TaskUpdateEntity task);

        Task<TaskEntity> DeleteTaskAsync(int taskId);

        Task<IEnumerable<TaskEntity>> GetAllAsync();

        Task<IEnumerable<TaskEntity>> GetByIdsAsync(List<int> ids);
    }
}
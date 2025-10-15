using AutoMapper;
using Task.Interfaces;
using Task.Models.Domain;
using Task.Models.Entities;
using MicroServices.DataAccess.Interfaces;

namespace Task.Repository
{
    public class TaskRepository : ITaskDomain
    {
        private readonly IConnection DatabaseConnection;
        private readonly ITaskDataProcessor taskDataProcessor;
        private readonly IMapper mapper;

        public TaskRepository(
            IConnection connection,
            ITaskDataProcessor taskDataProcessor,
            IMapper mapper)
        {
            DatabaseConnection = connection;
            this.taskDataProcessor = taskDataProcessor;
            this.mapper = mapper;
        }

        public async Task<TaskDomainEntity> AddTaskAsync(TaskAddDomainEntity task)
        {
            TaskDomainEntity? addedTask = null;

            await DatabaseConnection.ExecuteInTransactionAsync(async () =>
            {
                var taskEntity = await taskDataProcessor.AddTaskAsync(mapper.Map<TaskAddEntity>(task));
                addedTask = mapper.Map<TaskDomainEntity>(taskEntity);
            });

            return addedTask!;
        }

        public async Task<TaskDomainEntity> UpdateTaskAsync(TaskUpdateDomainEntity task)
        {
            TaskDomainEntity? updatedTask = null;

            await DatabaseConnection.ExecuteInTransactionAsync(async () =>
            {
                await taskDataProcessor.UpdateTaskAsync(mapper.Map<TaskUpdateEntity>(task));

                var updatedPatientEntity = await taskDataProcessor.GetAsync(task.Id);

                if (updatedPatientEntity != null)
                {
                    updatedTask = mapper.Map<TaskDomainEntity>(updatedPatientEntity);
                }
            });

            if (updatedTask == null)
            {
                throw new KeyNotFoundException("The task was not found or was deleted.");
            }

            return updatedTask;
        }

        public async Task<IEnumerable<TaskDomainEntity>> GetAllTasksAsync()
        {
            IEnumerable<TaskDomainEntity> taskDomainEntities = new List<TaskDomainEntity>();

            await DatabaseConnection.ExecuteInTransactionAsync(async () =>
            {
                var taskEntities = await taskDataProcessor.GetAllAsync();
                taskDomainEntities = taskEntities.Select(p => mapper.Map<TaskDomainEntity>(p));
            });

            return taskDomainEntities!;
        }

        public async Task<IEnumerable<TaskDomainEntity>> GetTaskByIdsAsync(List<int> ids)
        {
            IEnumerable<TaskDomainEntity>? taskDomainEntities = null;

            await DatabaseConnection.ExecuteInTransactionAsync(async () =>
            {
                var taskEntities = await taskDataProcessor.GetByIdsAsync(ids) ?? new List<TaskEntity>();

                var filteredTasks = taskEntities
                    .Where(p => ids.Contains(p.Id))
                    .ToList();

                taskDomainEntities = filteredTasks.Select(p => mapper.Map<TaskDomainEntity>(p));
            });

            return taskDomainEntities!;
        }

        public async Task<TaskDomainEntity?> GetTaskByIdAsync(int id)
        {
            TaskDomainEntity? taskDomainEntity = null;

            await DatabaseConnection.ExecuteInTransactionAsync(async () =>
            {
                var taskEntity = await taskDataProcessor.GetAsync(id);

                if (taskEntity == null || taskEntity.IsDeleted)
                    return;

                taskDomainEntity = mapper.Map<TaskDomainEntity>(taskEntity);
            });

            return taskDomainEntity;
        }

        public async System.Threading.Tasks.Task DeleteTaskAsync(int taskId)
        {
            await DatabaseConnection.ExecuteInTransactionAsync(async () =>
            {
                await taskDataProcessor.DeleteTaskAsync(taskId);
            });
        }
    }
}

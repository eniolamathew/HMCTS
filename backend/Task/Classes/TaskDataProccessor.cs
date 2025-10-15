using LinqToDB;
using MicroServices.DataAccess.Interfaces;
using System;
using System.Threading.Tasks;
using Task.Interfaces;
using Task.Models.Entities;

namespace Task.Classes
{
    public class TaskDataProccessor : ITaskDataProcessor
    {
        private readonly IConnection _databaseConnection;

        public ITable<TaskEntity> Tasks => _databaseConnection.GetTable<TaskEntity>();

        public TaskDataProccessor(IConnection connection)
        {
            _databaseConnection = connection;
        }


        public async Task<TaskEntity?> GetAsync(int id)
        {
            return await Tasks.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);
        }

        public async Task<IEnumerable<TaskEntity>> GetAllAsync()
        {
            return await Tasks.Where(a => !a.IsDeleted).ToListAsync();
        }

        public async Task<TaskEntity?> AddTaskAsync(TaskAddEntity task)
        {
            var id = await _databaseConnection.InsertWithInt32IdentityAsync(task);
            return await GetAsync(id);
        }

        public async System.Threading.Tasks.Task UpdateTaskAsync(TaskUpdateEntity task)
        {
            if (task.Id <= 0)
            {
                throw new ArgumentException("Invalid task Id.");
            }

            var existingTask = await Tasks.FirstOrDefaultAsync(t => t.Id == task.Id);

            if (existingTask != null)
            {
                // Update fields directly
                existingTask.CaseNumber = task.CaseNumber;
                existingTask.Description = task.Description;
                existingTask.Title = task.Title;
                existingTask.Status = task.Status;
                existingTask.CreatedDate = task.CreatedDate;
                existingTask.IsDeleted = task.IsDeleted;

                await _databaseConnection.UpdateAsync(existingTask);
            }
            else
            {
                throw new KeyNotFoundException("Task not found.");
            }
        }

        public async Task<IEnumerable<TaskEntity>> GetByIdsAsync(List<int> ids)
        {
            return await Tasks.Where(p => ids.Contains(p.Id) && !p.IsDeleted).ToListAsync();
        }

        public async Task<TaskEntity> DeleteTaskAsync(int taskId)
        {
            await Tasks.Where(a => a.Id == taskId)
                          .Set(a => a.IsDeleted, true)
                          .UpdateAsync();

            return await Tasks.SingleAsync(a => a.Id == taskId);
        }
    }
}

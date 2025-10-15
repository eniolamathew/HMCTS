using Microsoft.AspNetCore.Mvc;
using Task.Models.Domain;
using Task.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Serilog;
using MicroServices.API.Common;

namespace Task.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TaskController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly ITaskDomain _taskRepository;

        public TaskController(ITaskDomain taskRepository, IMapper mapper)
        {
            _taskRepository = taskRepository;
            _mapper = mapper;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResult<IEnumerable<TaskDomainEntity>>>> GetAllTasks()
        {
            var tasks = await _taskRepository.GetAllTasksAsync();

            if (tasks == null || !tasks.Any())
            {
                var errorResult = ApiResultHelper.ErrorResult<IEnumerable<TaskDomainEntity>>("No tasks found", 404);
                return NotFound(errorResult);
            }

            var result = ApiResultHelper.SuccessResult(tasks);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResult<TaskDomainEntity>>> GetPlatformById(int id)
        {
            var task = await _taskRepository.GetTaskByIdAsync(id);

            if (task == null)
            {
                var errorResult = ApiResultHelper.ErrorResult<TaskDomainEntity>("Task not found", 404);
                return NotFound(errorResult);
            }

            var result = ApiResultHelper.SuccessResult(task);
            return Ok(result);
        }

        // POST api/[controller]
        [HttpPost]
        public async Task<ActionResult<ApiResult<TaskDomainEntity>>> AddTask([FromBody] TaskAddDomainEntity task)
        {
            // If the task data is invalid (null)
            if (task == null)
            {
                var errorResult = ApiResultHelper.ErrorResult<TaskDomainEntity>("Task data is required.", 400);
                return BadRequest(errorResult); 
            }

            // Add task to the repository
            var addedTask = await _taskRepository.AddTaskAsync(task);

            // Return created platform result with success message
            var result = ApiResultHelper.SuccessResult(addedTask, "Task added successfully", 201);
            return CreatedAtAction(nameof(GetPlatformById), new { id = addedTask.Id }, result);
        }


        // PUT api/[controller]/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTask(int id, [FromBody] TaskUpdateDomainEntity task)
        {
            // Validate task data
            if (task == null || task.Id != id)
            {
                var errorResult = ApiResultHelper.ErrorResult<TaskDomainEntity>("Invalid task data.", 400);
                return BadRequest(errorResult); 
            }

            // Retrieve task by ID to ensure it exists
            var existingTask = await _taskRepository.GetTaskByIdAsync(id);
            if (existingTask == null)
            {
                var errorResult = ApiResultHelper.ErrorResult<TaskDomainEntity>("Task not found", 404);
                return NotFound(errorResult);
            }

            // Update task in the repository
            await _taskRepository.UpdateTaskAsync(task);

            // Return success response
            var successResult = ApiResultHelper.SuccessResult(task, "Task updated successfully", 200);
            return Ok(successResult);
        }

        [HttpPost("getbyids")]
        public async Task<ActionResult<ApiResult<object>>> GetTasksByIds([FromBody] List<int> ids)
        {
            // Check if the IDs are null or empty
            if (ids == null || !ids.Any())
            {
                var errorResult = ApiResultHelper.ErrorResult<object>("No task IDs were provided.");
                return BadRequest(errorResult);
            }

            // Get the platform entities from the database (this could be null, so we handle it)
            var taskEntities = await _taskRepository.GetTaskByIdsAsync(ids);

            // Check if the result is null or empty
            if (taskEntities == null)
            {
                var errorResult = ApiResultHelper.ErrorResult<object>("Error retrieving tasks.");
                return BadRequest(errorResult);
            }

            var foundIds = taskEntities.Select(p => p.Id).ToList();
            var missingIds = ids.Except(foundIds).ToList();
            var taskDomainEntities = taskEntities.Select(task => _mapper.Map<TaskDomainEntity>(task)).ToList();

            var payload = new
            {
                Found = taskDomainEntities,
                Missing = missingIds
            };

            var resultMessage = missingIds != null && missingIds.Any() ? "Some tasks were not found." : null;

            var result = ApiResultHelper.SuccessResult(payload, resultMessage);

            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTask(int id)
        {
            // Retrieve task by ID to check if it exists
            var existingTask = await _taskRepository.GetTaskByIdAsync(id);
            if (existingTask == null)
            {
                var errorResult = ApiResultHelper.ErrorResult<TaskDomainEntity>("Task not found", 404);
                return NotFound(errorResult);
            }

            // Delete the task from the repository
            await _taskRepository.DeleteTaskAsync(id);

            // Return success response with no data
            var successResult = ApiResultHelper.SuccessResult<string>(null, "Task deleted successfully", 204);
            return Ok(successResult); // Return Ok with ApiResult
        }
    }
}
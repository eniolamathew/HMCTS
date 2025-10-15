using Authentication.Interfaces;
using Authentication.Models.Domain;
using AutoMapper;
using MicroServices.API.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using System.ComponentModel.DataAnnotations;

namespace Task.Controllers
{
    //[Route("api/[controller]")]
    //[ApiController]
    //public class AuthController : ControllerBase
    //{
    //    private readonly IMapper _mapper;
    //    private readonly IAuthDomain _authRepository;

    //    public AuthController(IAuthDomain authRepository, IMapper mapper)
    //    {
    //        _authRepository = authRepository;
    //        _mapper = mapper;
    //    }

    //    [HttpGet]
    //    public async Task<ActionResult<ApiResult<IEnumerable<AuthDomainEntity>>>> GetAllTasks()
    //    {
    //        var tasks = await _authRepository.GetAllUsersAsync();

    //        if (tasks == null || !tasks.Any())
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<IEnumerable<AuthDomainEntity>>("No users found", 404);
    //            return NotFound(errorResult);
    //        }

    //        var result = ApiResultHelper.SuccessResult(tasks);
    //        return Ok(result);
    //    }

    //    [HttpGet("{id}")]
    //    public async Task<ActionResult<ApiResult<AuthDomainEntity>>> GetPlatformById(int id)
    //    {
    //        var task = await _authRepository.GetUserByIdAsync(id);

    //        if (task == null)
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<AuthDomainEntity>("User not found", 404);
    //            return NotFound(errorResult);
    //        }

    //        var result = ApiResultHelper.SuccessResult(task);
    //        return Ok(result);
    //    }

    //    // POST api/[controller]
    //    [HttpPost]
    //    public async Task<ActionResult<ApiResult<AuthDomainEntity>>> AddUser([FromBody] AuthAddDomainEntity task)
    //    {
    //        // If the task data is invalid (null)
    //        if (task == null)
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<AuthDomainEntity>("User data is required.", 400);
    //            return BadRequest(errorResult);
    //        }

    //        // Add task to the repository
    //        var addedTask = await _authRepository.AddUserAsync(task);

    //        // Return created platform result with success message
    //        var result = ApiResultHelper.SuccessResult(addedTask, "User added successfully", 201);
    //        return CreatedAtAction(nameof(GetPlatformById), new { id = addedTask.Id }, result);
    //    }


    //    // PUT api/[controller]/5
    //    [HttpPut("{id}")]
    //    public async Task<IActionResult> UpdateTask(int id, [FromBody] AuthUpdateDomainEntity task)
    //    {
    //        // Validate task data
    //        if (task == null || task.Id != id)
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<TaskDomainEntity>("Invalid task data.", 400);
    //            return BadRequest(errorResult);
    //        }

    //        // Retrieve task by ID to ensure it exists
    //        var existingTask = await _authRepository.GetTaskByIdAsync(id);
    //        if (existingTask == null)
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<AuthDomainEntity>("User not found", 404);
    //            return NotFound(errorResult);
    //        }

    //        // Update task in the repository
    //        await _authRepository.UpdateUserAsync(task);

    //        // Return success response
    //        var successResult = ApiResultHelper.SuccessResult(task, "User updated successfully", 200);
    //        return Ok(successResult);
    //    }

    //    [HttpPost("getbyids")]
    //    public async Task<ActionResult<ApiResult<object>>> GetTasksByIds([FromBody] List<int> ids)
    //    {
    //        // Check if the IDs are null or empty
    //        if (ids == null || !ids.Any())
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<object>("No User IDs were provided.");
    //            return BadRequest(errorResult);
    //        }

    //        // Get the user entities from the database (this could be null, so we handle it)
    //        var userEntities = await _authRepository.GetUserByIdsAsync(ids);

    //        // Check if the result is null or empty
    //        if (userEntities == null)
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<object>("Error retrieving tasks.");
    //            return BadRequest(errorResult);
    //        }

    //        var foundIds = userEntities.Select(p => p.Id).ToList();
    //        var missingIds = ids.Except(foundIds).ToList();
    //        var userDomainEntities = userEntities.Select(task => _mapper.Map<AuthDomainEntity>(task)).ToList();

    //        var payload = new
    //        {
    //            Found = userDomainEntities,
    //            Missing = missingIds
    //        };

    //        var resultMessage = missingIds != null && missingIds.Any() ? "Some users were not found." : null;

    //        var result = ApiResultHelper.SuccessResult(payload, resultMessage);

    //        return Ok(result);
    //    }

    //    [HttpDelete("{id}")]
    //    public async Task<IActionResult> DeleteTask(int id)
    //    {
    //        // Retrieve task by ID to check if it exists
    //        var existingTask = await _authRepository.GetUserByIdAsync(id);
    //        if (existingTask == null)
    //        {
    //            var errorResult = ApiResultHelper.ErrorResult<AuthDomainEntity>("User not found", 404);
    //            return NotFound(errorResult);
    //        }

    //        // Delete the task from the repository
    //        await _authRepository.DeleteUserAsync(id);

    //        // Return success response with no data
    //        var successResult = ApiResultHelper.SuccessResult<string>(null, "User deleted successfully", 204);
    //        return Ok(successResult); // Return Ok with ApiResult
    //    }
    //}


    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IAuthDomain _authRepository;
        private readonly IAuthService _service;
        private readonly IValidator<LoginUserDto> _loginValidator;
        private readonly IValidator<CreateUserDto> _signupValidator;
        private readonly IValidator<ResetUserPasswordDto> _resetValidator;
        private readonly IValidator<ChangeUserPasswordDto> _changeValidator;

        public AuthController(
            IAuthDomain authRepository, 
            IMapper mapper
            IAuthService service,
            IValidator<LoginUserDto> loginValidator,
            IValidator<CreateUserDto> signupValidator,
            IValidator<ResetUserPasswordDto> resetValidator,
            IValidator<ChangeUserPasswordDto> changeValidator)
        {
            _authRepository = authRepository;
            _service = service;
            _loginValidator = loginValidator;
            _signupValidator = signupValidator;
            _resetValidator = resetValidator;
            _changeValidator = changeValidator;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginUserDto loginDto)
        {
            ValidationResult result = await _loginValidator.ValidateAsync(loginDto);
            if (!result.IsValid)
                return BadRequest(result.Errors.ToDictionary(x => x.PropertyName, x => x.ErrorMessage));

            var (token, isConfirmed) = await _service.LoginAsync(loginDto.Email, loginDto.Password);
            if (!isConfirmed)
                return Unauthorized(new { message = "Invalid Password" });

            return Ok(new { accesstoken = token, isUserConfirmed = isConfirmed });
        }

        [HttpPost("signup")]
        public async Task<IActionResult> Signup([FromBody] CreateUserDto createDto)
        {
            ValidationResult result = await _signupValidator.ValidateAsync(createDto);
            if (!result.IsValid)
                return BadRequest(result.Errors.ToDictionary(x => x.PropertyName, x => x.ErrorMessage));

            try
            {
                var message = await _service.RegisterAsync(createDto);
                return Ok(new { message });
            }
            catch (Exception ex)
            {
                if (ex.InnerException?.Message.Contains("duplicate key") ?? false)
                    return Conflict(new { message = "User with this email already exists" });

                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetUserPasswordDto resetDto)
        {
            ValidationResult result = await _resetValidator.ValidateAsync(resetDto);
            if (!result.IsValid)
                return BadRequest(result.Errors.ToDictionary(x => x.PropertyName, x => x.ErrorMessage));

            try
            {
                var message = await _service.ResetPasswordAsync(resetDto);
                return Ok(new { message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangeUserPasswordDto changeDto)
        {
            ValidationResult result = await _changeValidator.ValidateAsync(changeDto);
            if (!result.IsValid)
                return BadRequest(result.Errors.ToDictionary(x => x.PropertyName, x => x.ErrorMessage));

            try
            {
                var message = await _service.ChangePasswordAsync(changeDto);
                return Ok(new { message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
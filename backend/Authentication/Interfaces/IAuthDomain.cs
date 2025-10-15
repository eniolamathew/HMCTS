using Authentication.Models.Domain;

namespace Authentication.Interfaces
{
    public interface IAuthDomain
    {
        Task<AuthDomainEntity> AddUserAsync(AuthAddDomainEntity task);

        Task<AuthDomainEntity> UpdateUserAsync(AuthUpdateDomainEntity task);

        Task<IEnumerable<AuthDomainEntity>> GetAllUsersAsync();

        Task<AuthDomainEntity?> GetUseByIdAsync(int id);

        Task<IEnumerable<AuthDomainEntity>> GetUsersByIdsAsync(List<int> ids);

        System.Threading.Tasks.Task DeleteUserAsync(int taskId);
    }
}



//ValidateUser(ctx context.Context, username string)(database.ValidateuserRow, error)

//    CreateUser(ctx context.Context, params database.CreateUserParams)(int32, error)

//    GetUserByID(ctx context.Context, userID int32)(database.GetUserByIDRow, error)

//    GetUsers(ctx context.Context)([]database.GetUsersRow, error)

//    UpdateUserPassword(ctx context.Context, params database.UpdateUserPasswordParams)(database.User, error)

//    GetUserByEmail(ctx context.Context, userEmail string)(database.GetUserByEmailRow, error)

//    UserProfile(ctx context.Context, params database.CreateUserProfileParams)(int32, error)

//    GetUserProfileByEmail(ctx context.Context, email string)(database.Usersprofile, error)

//    UpdateUserProfile(ctx context.Context, params database.UpdateUserProfileParams)(string, error) 
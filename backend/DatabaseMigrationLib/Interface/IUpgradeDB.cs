using System.Threading.Tasks;
using DatabaseMigrationLib.Classes;

namespace DatabaseMigrationLib.Interface
{
    public interface IUpgradeDB
    {
        Task<string?> UpgradeAsync(); 
        Task<List<MigrationRecord>> GetMigrationStatus(); 
        Task<string?> GenerateStatusReport(); 
    }
}

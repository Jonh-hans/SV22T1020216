using Dapper;
using SV22T1020216.DataLayers.Interfaces;
using SV22T1020216.Models.DataDictionary;

namespace SV22T1020216.DataLayers.SQLServer
{
    public class ProvinceRepository : BaseRepository, IDataDictionaryRepository<Province>
    {
        public ProvinceRepository(string connectionString) : base(connectionString) { }

        public async Task<List<Province>> ListAsync()
        {
            using var conn = OpenConnection();
            return (await conn.QueryAsync<Province>(
                "SELECT * FROM Provinces ORDER BY ProvinceName")).ToList();
        }
    }
}

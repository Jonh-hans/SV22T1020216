using SV22T1020216.DataLayers.SQLServer;
using SV22T1020216.Models.DataDictionary;

namespace SV22T1020216.BusinessLayer
{
    public static class DictionaryDataService
    {
        // Cache Provinces — dữ liệu tĩnh, không đổi trong suốt vòng đời app
        private static List<Province>? _provinceCache;

        public static async Task<List<Province>> ListProvincesAsync()
        {
            if (_provinceCache != null)
                return _provinceCache;

            _provinceCache = await new ProvinceRepository(
                Configuration.ConnectionString).ListAsync();
            return _provinceCache;
        }
    }
}

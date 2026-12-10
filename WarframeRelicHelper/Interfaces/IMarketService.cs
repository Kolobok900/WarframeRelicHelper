using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace WarframeRelicHelper.Interfaces
{
    public interface IMarketService
    {
        void Initialize(CookieContainer cookieContainer, string userAgent);

        int GetAllPrimeItems(string cleanJson);

        Task<int?> GetLowestPriceAsync(string slug);

        Task<(int? Platinum, int Ducats)?> GetPriceByRawNameAsync(string ocrText);
    }
}

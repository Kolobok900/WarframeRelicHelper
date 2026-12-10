using JsonModel;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using FuzzySharp;
using System.Collections.Concurrent;
using WarframeRelicHelper.Interfaces;

namespace WarframeRelicHelper
{
    public class MarketService : IMarketService
    {
        private Dictionary<string, (string Slug, int Ducats)> _primeItems = new();
        private HttpClient _httpClient = new();
        private readonly ConcurrentDictionary<string, (int? Price, DateTime CachedAt)> _priceCache = new();
        private readonly SemaphoreSlim _rateLimiter = new(2, 2);

        public void Initialize(CookieContainer cookieContainer, string userAgent)
        {
            var baseUri = new Uri("https://api." + "warframe.market" + "/v2/");
            var handler = new HttpClientHandler { CookieContainer = cookieContainer };
            _httpClient = new HttpClient(handler) { BaseAddress = baseUri };
            _httpClient.DefaultRequestHeaders.Add("User-Agent", userAgent);
            _httpClient.DefaultRequestHeaders.Add("Platform", "pc");
            _httpClient.DefaultRequestHeaders.Add("Language", "en");
        }

        public int GetAllPrimeItems(string cleanJson)
        {
            var itemResponse = JsonSerializer.Deserialize<V2ItemsResponse>(cleanJson);
            if (itemResponse?.Data != null)
            {
                _primeItems = itemResponse.Data
                    .Where(i => i.Tags != null && i.Tags.Contains("prime") && !i.Slug.EndsWith("_set")
                    && (i.Tags.Contains("component") || i.Tags.Contains("blueprint") || (i.Ducats ?? 0) > 0))
                    .ToDictionary(i => i.I18n.En.Name.ToLowerInvariant(), i => (i.Slug, i.Ducats ?? 0));
            }
            var count = _primeItems.Count;

            return count;
        }

        public async Task<int?> GetLowestPriceAsync(string slug)
        {
            if (_priceCache.TryGetValue(slug, out var cached))
            {
                if (DateTime.UtcNow - cached.CachedAt < TimeSpan.FromMinutes(10))
                {
                    return cached.Price;
                }
            }

            await _rateLimiter.WaitAsync();

            try
            { 
                var orders = await _httpClient.GetFromJsonAsync<V2OrdersResponse>($"orders/item/{slug}");
                var topPrices = orders?.Data?
                    .Where(o => o.Type == "sell" && o.User.Status == "ingame")
                    .OrderBy(o => o.Platinum)
                    .Select(o => o.Platinum)
                    .Take(3).ToList();

                int? result = null;
                if (topPrices != null && topPrices.Count > 0)
                {
                    result = (int?)Math.Round(topPrices.Average());
                }

                _priceCache[slug] = (result, DateTime.UtcNow);

                return result;
            }
            finally
            {
                _rateLimiter?.Release();
            }
        }

        public async Task<(int? Platinum, int Ducats)?> GetPriceByRawNameAsync(string ocrText)
        {
            if(string.IsNullOrWhiteSpace(ocrText)) return null;

            if (ocrText.Contains("forma", StringComparison.OrdinalIgnoreCase))
            {
                return (0,0);
            }

            var item = Process.ExtractOne(ocrText.ToLowerInvariant(), _primeItems.Keys);

            if (item != null && item.Score >= 85)
            {
                var itemData = _primeItems[item.Value];
                var platinum = await GetLowestPriceAsync(itemData.Slug);
                return (platinum, itemData.Ducats);
            }
            return null;
        }
    }
}

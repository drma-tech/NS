using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Caching.Distributed;
using NS.API.Core.ScrapingHelper;
using NS.Common.Models.GlobalConflicts;
using NS.Common.Models.Holiday;
using NS.Common.Models.News;
using NS.Common.Models.Weather;
using System.Text.Json;

namespace NS.API.Functions.Anonymous;

public class CacheFunction(CosmosCacheRepository cacheRepo, IDistributedCache cache, IHttpClientFactory factory)
{
    [Function("CacheNewsTopic")]
    public async Task<HttpResponseData?> CacheNewsTopic([HttpTrigger(AuthorizationLevel.Anonymous, Method.Get, Route = "public/cache/news/topic/{topic}/{mode}")]
        HttpRequestData req, string topic, string mode, CancellationToken cancellationToken)
    {
        var cacheKey = $"news-{topic.ToSlug()}-{mode}";

        var doc = await KeyedAsyncLock.GetOrCreateAsync(
        cacheKey,
        async cancellationToken => await cache.Get<NewsCache>(cacheKey, cancellationToken),
        async cancellationToken => await cacheRepo.ReadItemAsync<NewsCache>(new CacheIdentity(cacheKey), cancellationToken),
        async cancellationToken =>
        {
            var client = factory.CreateClient("rapidapi");
            var obj = await client.GetNewsByGoogleNews<GoogleNews>(topic, cancellationToken);

            if (string.Equals(mode, "compact", StringComparison.OrdinalIgnoreCase))
            {
                var compactModels = new NewsModel();

                foreach (var item in obj?.news_articles?.Take(10) ?? [])
                {
                    compactModels.Items.Add(new NewsModelItem(Guid.NewGuid().ToString(), item.title, null, item.image, item.url, item.date));
                }

                return await cacheRepo.CreateItemAsync(new NewsCache(cacheKey, compactModels));
            }
            else
            {
                var fullModels = new NewsModel();

                foreach (var item in obj?.news_articles ?? [])
                {
                    fullModels.Items.Add(new NewsModelItem(Guid.NewGuid().ToString(), item.title, null, item.image, item.url, item.date));
                }

                return await cacheRepo.CreateItemAsync(new NewsCache(cacheKey, fullModels));
            }
        },
        async (value, cancellationToken) => await SaveCache(value, cacheKey, TtlCache.TwoWeeks, cancellationToken),
        cancellationToken);

        return await req.CreateResponse(doc, TtlCache.TwoWeeks, CacheMode.Public, cancellationToken);
    }

    [Function("CacheNewsRegion")]
    public async Task<HttpResponseData?> CacheNewsRegion([HttpTrigger(AuthorizationLevel.Anonymous, Method.Get, Route = "public/cache/news/region/{region}/{mode}")]
        HttpRequestData req, string region, string mode, CancellationToken cancellationToken)
    {
        var cacheKey = $"news-{region.ToSlug()}-{mode}";

        var doc = await KeyedAsyncLock.GetOrCreateAsync(
        cacheKey,
        async cancellationToken => await cache.Get<NewsCache>(cacheKey, cancellationToken),
        async cancellationToken => await cacheRepo.ReadItemAsync<NewsCache>(new CacheIdentity(cacheKey), cancellationToken),
        async cancellationToken =>
        {
            var rootPath = Environment.GetEnvironmentVariable("AzureWebJobsScriptRoot") ?? Environment.GetEnvironmentVariable("HOME") + "/site/wwwroot";

            var path = Path.Combine(rootPath, "data", "regions.json");

            var jsonContent = await File.ReadAllTextAsync(path, cancellationToken);
            var regions = JsonSerializer.Deserialize<AllRegions>(jsonContent);
            var objRegion = regions?.GetByCode(region);

            var client = factory.CreateClient("rapidapi");
            var obj = await client.GetNewsByGoogleNews<GoogleNews>(objRegion?.name, cancellationToken);

            if (string.Equals(mode, "compact", StringComparison.OrdinalIgnoreCase))
            {
                var compactModels = new NewsModel();

                foreach (var item in obj?.news_articles?.Take(10) ?? [])
                {
                    compactModels.Items.Add(new NewsModelItem(Guid.NewGuid().ToString(), item.title, null, item.image, item.url, item.date));
                }

                return await cacheRepo.CreateItemAsync(new NewsCache(cacheKey, compactModels));
            }
            else
            {
                var fullModels = new NewsModel();

                foreach (var item in obj?.news_articles ?? [])
                {
                    fullModels.Items.Add(new NewsModelItem(Guid.NewGuid().ToString(), item.title, null, item.image, item.url, item.date));
                }

                return await cacheRepo.CreateItemAsync(new NewsCache(cacheKey, fullModels));
            }
        },
        async (value, cancellationToken) => await SaveCache(value, cacheKey, TtlCache.TwoWeeks, cancellationToken),
        cancellationToken);

        return await req.CreateResponse(doc, TtlCache.TwoWeeks, CacheMode.Public, cancellationToken);
    }

    [Function("CacheWeather")]
    public async Task<HttpResponseData?> CacheWeather([HttpTrigger(AuthorizationLevel.Anonymous, Method.Get, Route = "public/cache/weather/{city}/{mode}")]
        HttpRequestData req, string city, string mode, CancellationToken cancellationToken)
    {
        var cacheKey = $"weather-{city.ToSlug()}-{mode}";

        var doc = await KeyedAsyncLock.GetOrCreateAsync(
        cacheKey,
        async cancellationToken => await cache.Get<WeatherCache>(cacheKey, cancellationToken),
        async cancellationToken => await cacheRepo.ReadItemAsync<WeatherCache>(new CacheIdentity(cacheKey), cancellationToken),
        async cancellationToken =>
        {
            //var countries = EnumHelper.GetListCountry<Country>();
            //var country = countries!.Single(f => f.Value.ToString().Equals(region, StringComparison.OrdinalIgnoreCase));

            var now = DateTime.Now;
            var today = now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var month1 = new DateTime(now.AddMonths(1).Year, now.AddMonths(1).Month, 15, 0, 0, 0, DateTimeKind.Utc).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var month2 = new DateTime(now.AddMonths(2).Year, now.AddMonths(2).Month, 15, 0, 0, 0, DateTimeKind.Utc).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

            var client = factory.CreateClient("rapidapi");
            var objToday = await client.GetWeatherByWeatherApi<WeatherApi>("forecast", city, today, cancellationToken);
            var objMonth1 = await client.GetWeatherByWeatherApi<WeatherApi>("future", city, month1, cancellationToken);
            var objMonth2 = await client.GetWeatherByWeatherApi<WeatherApi>("future", city, month2, cancellationToken);

            var current = objToday?.current;
            var forecast1 = objMonth1?.forecast?.forecastday?.FirstOrDefault();
            var forecast2 = objMonth2?.forecast?.forecastday?.FirstOrDefault();

            if (string.Equals(mode, "compact", StringComparison.OrdinalIgnoreCase))
            {
                var compactModels = new WeatherModel
                {
                    Current = new MonthlyWeather()
                    {
                        temp_c = current?.temp_c,
                        temp_f = current?.temp_f,
                        feels_like_c = current?.feelslike_c,
                        feels_like_f = current?.feelslike_f,
                        condition_text = current?.condition?.text,
                        condition_icon = current?.condition?.icon,
                    },
                    Month1 = new MonthlyWeather()
                    {
                        temp_c = forecast1?.day?.avgtemp_c,
                        temp_f = forecast1?.day?.avgtemp_f,
                        feels_like_c = (forecast1?.day?.maxtemp_c + forecast1?.day?.mintemp_c) / 2,
                        feels_like_f = (forecast1?.day?.maxtemp_f + forecast1?.day?.mintemp_f) / 2,
                        condition_text = forecast1?.day?.condition?.text,
                        condition_icon = forecast1?.day?.condition?.icon,
                    },
                    Month2 = new MonthlyWeather()
                    {
                        temp_c = forecast2?.day?.avgtemp_c,
                        temp_f = forecast2?.day?.avgtemp_f,
                        feels_like_c = (forecast2?.day?.maxtemp_c + forecast2?.day?.mintemp_c) / 2,
                        feels_like_f = (forecast2?.day?.maxtemp_f + forecast2?.day?.mintemp_f) / 2,
                        condition_text = forecast2?.day?.condition?.text,
                        condition_icon = forecast2?.day?.condition?.icon,
                    }
                };

                return await cacheRepo.CreateItemAsync(new WeatherCache(cacheKey, compactModels));
            }
            else
            {
                //var fullModels = new WeatherModel
                //{
                //    Current = new MonthlyWeather()
                //    {
                //        temp_c = obj?.current?.temp_c,
                //        cloud = obj?.current?.cloud
                //    }
                //};

                //doc = await cacheRepo.CreateItemAsync(new WeatherCache(fullModels, cacheKey), cancellationToken);

                return new WeatherCache(cacheKey, new WeatherModel());
            }
        },
        async (value, cancellationToken) => await SaveCache(value, cacheKey, TtlCache.TwoWeeks, cancellationToken),
        cancellationToken);

        return await req.CreateResponse(doc, TtlCache.TwoWeeks, CacheMode.Public, cancellationToken);
    }

    [Function("CacheHoliday")]
    public async Task<HttpResponseData?> CacheHoliday([HttpTrigger(AuthorizationLevel.Anonymous, Method.Get, Route = "public/cache/holiday/{region}")]
        HttpRequestData req, string region, CancellationToken cancellationToken)
    {
        var cacheKey = $"holiday-{region.ToSlug()}";

        var doc = await KeyedAsyncLock.GetOrCreateAsync(
        cacheKey,
        async cancellationToken => await cache.Get<HolidayCache>(cacheKey, cancellationToken),
        async cancellationToken => await cacheRepo.ReadItemAsync<HolidayCache>(new CacheIdentity(cacheKey), cancellationToken),
        async cancellationToken =>
        {
            var client = factory.CreateClient("generic");
            var key = "UZDa3kc5hDkg9S9iK0UECZ5onRToQaio"; //todo: free api key, but protect anyway
            var url = $"https://calendarific.com/api/v2/holidays?&api_key={key}&country={region}&year={DateTime.Now.Year}";
            var fullModels = new HolidayModel();

            try
            {
                var obj = await client.GetApiData<HolidayData>(url, cancellationToken);

                foreach (var item in obj?.response?.holidays?.Where(p => string.Equals(p.locations, "All", StringComparison.OrdinalIgnoreCase) && string.Equals(p.states?.ToString(), "All", StringComparison.OrdinalIgnoreCase)) ?? [])
                {
                    var date = item.date!.datetime;
                    fullModels.Items.Add(new HolidayModelItem(item.name, item.description, new DateTime(date!.year, date.month, date.day, 0, 0, 0, DateTimeKind.Utc), item.type?.LastOrDefault()));
                }
            }
            catch (JsonException)
            {
                // invalid region return different json structure, so just ignore it
            }

            return await cacheRepo.CreateItemAsync(new HolidayCache(cacheKey, fullModels));
        },
        async (value, cancellationToken) => await SaveCache(value, cacheKey, TtlCache.OneMonth, cancellationToken),
        cancellationToken);

        return await req.CreateResponse(doc, TtlCache.OneMonth, CacheMode.Public, cancellationToken);
    }

    [Function("CacheGlobalConflicts")]
    public async Task<HttpResponseData?> CacheGlobalConflicts([HttpTrigger(AuthorizationLevel.Anonymous, Method.Get, Route = "public/cache/global-conflicts")]
        HttpRequestData req, CancellationToken cancellationToken)
    {
        var cacheKey = $"global-conflicts";

        var doc = await KeyedAsyncLock.GetOrCreateAsync(
        cacheKey,
        async cancellationToken => await cache.Get<GlobalConflictsCache>(cacheKey, cancellationToken),
        async cancellationToken => await cacheRepo.ReadItemAsync<GlobalConflictsCache>(new CacheIdentity(cacheKey), cancellationToken),
        async cancellationToken =>
        {
            var obj = await ScrapingConflicts.GetConflicts(factory);

            var newModel = new GlobalConflictsModel();

            foreach (var item in obj?.Items ?? new HashSet<GlobalConflictsItem>())
            {
                newModel.Items.Add(item);
            }

            return await cacheRepo.CreateItemAsync(new GlobalConflictsCache(cacheKey, newModel));
        },
        async (value, cancellationToken) => await SaveCache(value, cacheKey, TtlCache.OneWeek, cancellationToken),
        cancellationToken);

        return await req.CreateResponse(doc, TtlCache.OneWeek, CacheMode.Public, cancellationToken);
    }

    private async Task SaveCache<TData>(CacheDocumentData<TData>? doc, string cacheKey, TtlCache ttl, CancellationToken cancellationToken) where TData : class, new()
    {
        if (doc != null)
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(doc);
            await cache.SetAsync(cacheKey, bytes, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds((int)ttl) }, cancellationToken);
        }
    }
}
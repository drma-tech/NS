using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using NS.Common.Core.Types;

namespace NS.API.Functions.Auth;

public class WishListFunction(CosmosMainRepository repo)
{
    [Function("WishListGet")]
    public async Task<HttpResponseData?> WishListGet(
        [HttpTrigger(AuthorizationLevel.Anonymous, Method.Get, Route = "wishlist/get")] HttpRequestData req, CancellationToken cancellationToken)
    {
        var userId = await req.GetUserIdAsync();

        var doc = await repo.ReadItemAsync<WishList>(new MainIdentity(MainType.WishList, userId), cancellationToken);

        return await req.CreateResponse(doc, TtlCache.OneDay, CacheMode.Private, cancellationToken);
    }

    [Function("WishListAdd")]
    public async Task<WishList?> WishListAdd(
        [HttpTrigger(AuthorizationLevel.Anonymous, Method.Post, Route = "wishlist/add")] HttpRequestData req, CancellationToken cancellationToken)
    {
        var userId = await req.GetUserIdAsync();
        var body = await req.GetBody<WishListEntry>(cancellationToken: cancellationToken);

        var obj = await repo.ReadItemAsync<WishList>(new MainIdentity(MainType.WishList, userId), cancellationToken);

        obj ??= new WishList(userId);

        obj.Items.Add(body);

        return await repo.UpsertItemAsync(obj);
    }

    [Function("WishListUpdate")]
    public async Task<WishList?> WishListUpdate(
    [HttpTrigger(AuthorizationLevel.Anonymous, Method.Post, Route = "wishlist/update")] HttpRequestData req, CancellationToken cancellationToken)
    {
        var userId = await req.GetUserIdAsync();
        var body = await req.GetBody<WishListEntry>(cancellationToken: cancellationToken);

        var obj = await repo.ReadItemAsync<WishList>(new MainIdentity(MainType.WishList, userId), cancellationToken);

        var dbEntry = obj!.Items.Single(x => string.Equals(x.Id, body.Id, StringComparison.OrdinalIgnoreCase));

        dbEntry.RegionCode = body.RegionCode;
        dbEntry.CityCode = body.CityCode;
        dbEntry.RegionName = body.RegionName;
        dbEntry.CityName = body.CityName;
        dbEntry.Phase = body.Phase;
        dbEntry.CheckList = body.CheckList;
        dbEntry.ExperienceTags = body.ExperienceTags;
        dbEntry.IntentionTags = body.IntentionTags;
        dbEntry.ConditionsTags = body.ConditionsTags;
        dbEntry.AlertsTags = body.AlertsTags;

        return await repo.UpsertItemAsync(obj);
    }
}
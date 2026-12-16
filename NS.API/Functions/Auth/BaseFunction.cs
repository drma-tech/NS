using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using NS.Common.Core.Requests;
using NS.Common.Core.Types;

namespace NS.API.Functions.Auth;

public class BaseFunction(CosmosMainRepository repo, CosmosColdRepository repoCold)
{
    [Function("DocRemove")]
    public async Task<HttpResponseData?> DocRemove(
         [HttpTrigger(AuthorizationLevel.Anonymous, Method.Post, Route = "base/remove/{doc}")] HttpRequestData req, string doc, CancellationToken cancellationToken)
    {
        var userId = await req.GetUserIdAsync();

        if (doc == "principal")
        {
            await UserService.DeleteUser(repo, userId, deleteClerk: true, cancellationToken);
            await EventService.DeleteEvents(repoCold, userId);
            await LoginService.DeleteLogins(repoCold, userId);
        }
        else if (doc == "clerk")
        {
            await UserService.DeleteClerkUser(userId);
        }
        else if (doc == "wishlist")
        {
            var request = await req.GetRequest<RemoveRequest>(cancellationToken);
            var obj = await repo.ReadItemAsync<WishList>(new MainIdentity(MainType.WishList, userId), cancellationToken);

            obj ??= new WishList(userId);

            var item = obj.Items.FirstOrDefault(x => string.Equals(x.Id, request?.Param1, StringComparison.OrdinalIgnoreCase));
            if (item != null)
            {
                obj.Items.Remove(item);
                obj = await repo.UpsertItemAsync(obj);
            }

            return await req.CreateResponse(obj, TtlCache.OneHour, CacheMode.Private, cancellationToken);
        }
        else if (doc == "travel-history")
        {
            var request = await req.GetRequest<RemoveRequest>(cancellationToken);
            var obj = await repo.ReadItemAsync<TravelHistory>(new MainIdentity(MainType.TravelHistory, userId), cancellationToken);

            obj ??= new TravelHistory(userId);

            var item = obj.Items.FirstOrDefault(x => string.Equals(x.Id, request?.Param1, StringComparison.OrdinalIgnoreCase));
            if (item != null)
            {
                obj.Items.Remove(item);
                obj = await repo.UpsertItemAsync(obj);
            }

            obj = await repo.UpsertItemAsync(obj);

            return await req.CreateResponse(obj, TtlCache.OneHour, CacheMode.Private, cancellationToken);
        }
        else if (doc == "next-destinations")
        {
            var request = await req.GetRequest<RemoveRequest>(cancellationToken);
            var obj = await repo.ReadItemAsync<NextDestinations>(new MainIdentity(MainType.NextDestinations, userId), cancellationToken);

            obj ??= new NextDestinations(userId);

            var item = obj.Items.FirstOrDefault(x => string.Equals(x.Id, request?.Param1, StringComparison.OrdinalIgnoreCase));
            if (item != null)
            {
                obj.Items.Remove(item);
                obj = await repo.UpsertItemAsync(obj);
            }

            obj = await repo.UpsertItemAsync(obj);

            return await req.CreateResponse(obj, TtlCache.OneHour, CacheMode.Private, cancellationToken);
        }

        return null;
    }
}
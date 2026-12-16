using Microsoft.Azure.Cosmos.Linq;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using NS.Common.Core.Types;
using NS.Common.Models.Auth;

namespace NS.API.Functions.External;

public class JobFunction(IHttpClientFactory factory, CosmosMainRepository repoMain, CosmosColdRepository coldRepo)
{
    //[Function("NotifyInactiveUsers")]
    //public async Task NotifyInactiveUsers([HttpTrigger(AuthorizationLevel.Anonymous, Method.Post, Route = "job/notify-inactive-users")] HttpRequestData req, CancellationToken cancellationToken)
    //{
    //    var docs = await coldRepo.Query<AuthLogin>(ColdType.Login,
    //        p => (!p.Notified.IsDefined() || !p.Notified) && (!p.Accesses.IsDefined() || !p.Accesses.Any() || p.Accesses.Max(a => a.Date) < DateTimeOffset.UtcNow.AddMonths(-3)),
    //        p => p.Take(100), cancellationToken);

    //    var users = await UserService.ListClerkUsers([.. docs.Select(d => d.Identity.RawId!)]);

    //    foreach (var doc in docs)
    //    {
    //        var userId = doc.Identity.RawId;
    //        var principal = await repoMain.ReadItemAsync<AuthPrincipal>(new MainIdentity(MainType.Principal, userId), cancellationToken) ?? throw new InvestigationException("AuthPrincipal null");

    //        if (principal.GetActiveSubscription() != null) continue; //ignore premium users

    //        doc.Notified = true;
    //        await coldRepo.UpsertItemAsync(doc);

    //        var user = users.UserList!.FirstOrDefault(u => string.Equals(u.Id, userId, StringComparison.OrdinalIgnoreCase)) ?? throw new InvestigationException("Clerk user not found");

    //        var zepto = new ZeptoMailClient(factory, ApiStartup.Configurations.ZeptoMail!.ApiKey!);
    //        if (user.EmailAddresses.NotEmpty())
    //        {
    //            _ = zepto.SendInactiveTemplate(userId!, user.EmailAddresses[0].EmailAddressValue, user.FirstName, cancellationToken);
    //        }
    //    }
    //}

    //[Function("DeleteInactiveUsers")]
    //public async Task DeleteInactiveUsers([HttpTrigger(AuthorizationLevel.Anonymous, Method.Post, Route = "job/delete-inactive-users")] HttpRequestData req, CancellationToken cancellationToken)
    //{
    //    var docs = await coldRepo.Query<AuthLogin>(ColdType.Login,
    //        p => !p.Accesses.IsDefined() || !p.Accesses.Any() || p.Accesses.Max(a => a.Date) < DateTimeOffset.UtcNow.AddMonths(-6),
    //        p => p.Take(100), cancellationToken);

    //    foreach (var doc in docs)
    //    {
    //        var userId = doc.Identity.RawId;
    //        var principal = await repoMain.ReadItemAsync<AuthPrincipal>(new MainIdentity(MainType.Principal, userId), cancellationToken) ?? throw new InvestigationException("AuthPrincipal null");

    //        if (principal.GetActiveSubscription() != null) continue; //ignore premium users
    //        if (!doc.Notified)
    //        {
    //            throw new InvestigationException($"User {userId} has not been notified before deletion.");
    //        }

    //        await UserService.DeleteUser(repoMain, userId, deleteClerk: true, cancellationToken);
    //        await EventService.DeleteEvents(coldRepo, userId);
    //        await LoginService.DeleteLogins(coldRepo, userId);
    //    }
    //}
}
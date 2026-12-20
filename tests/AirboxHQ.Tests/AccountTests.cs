using System.Net;
using Airbox;
using Xunit;

namespace AirboxHQ.Tests;

public class AccountTests
{
    private const string LinkJson = "{\"url\":\"https://airboxhq.dev/connect/abc\",\"expires_at\":\"2026-12-26T10:00:00Z\",\"connected_channels\":[\"whatsapp\"],\"created_at\":\"2026-12-19T10:00:00Z\"}";

    private const string StepJson = "{\"step\":\"claim\",\"by\":\"person\",\"done\":false,\"title\":\"Claim the workspace\",\"description\":\"A person claims it.\",\"page\":\"/area/claim\",\"url\":null,\"endpoint\":null}";

    private static (AirboxClient Client, FakeHandler Handler) Make(FakeHandler handler) =>
        (new AirboxClient("key_test", "https://api.example/v1/", new HttpClient(handler)), handler);

    private static (AirboxAccountClient Client, FakeHandler Handler) MakeAccount(FakeHandler handler) =>
        (new AirboxAccountClient("abx_acct_secret", "https://api.example/v1/", new HttpClient(handler)), handler);

    [Fact]
    public async Task ConnectLinkCreateSendsTheBodyAndTheIdempotencyKey()
    {
        var (client, handler) = Make(new FakeHandler(LinkJson, HttpStatusCode.Created));
        var link = await client.ConnectLink.CreateAsync(
            new ConnectLinkParams
            {
                Language = "en",
                Phone = new ConnectLinkPhone { DisplayName = "Takhet", Category = "RETAIL", Description = "Shop" },
                Business = new ConnectLinkBusiness { Id = "123", Country = "KZ" },
            },
            new RequestOptions { IdempotencyKey = "client-1042" });

        var last = handler.Last!;
        Assert.Equal(HttpMethod.Post, last.Method);
        Assert.Equal("/v1/connect_link", last.Path);
        Assert.Equal("Bearer key_test", last.Headers["Authorization"]);
        Assert.Equal("client-1042", last.Headers["Idempotency-Key"]);
        Assert.Equal("{\"language\":\"en\",\"phone\":{\"display_name\":\"Takhet\",\"category\":\"RETAIL\",\"description\":\"Shop\"},\"business\":{\"id\":\"123\",\"country\":\"KZ\"}}", last.Text);
        Assert.Equal("https://airboxhq.dev/connect/abc", link.Url);
        Assert.Equal("2026-12-26T10:00:00Z", link.ExpiresAt);
        Assert.Equal(new[] { "whatsapp" }, link.ConnectedChannels);
        Assert.Equal("2026-12-19T10:00:00Z", link.CreatedAt);
    }

    [Fact]
    public async Task ConnectLinkCreateWithNoParamsSendsAnEmptyObjectAndNoIdempotencyKey()
    {
        var (client, handler) = Make(new FakeHandler(LinkJson, HttpStatusCode.Created));
        await client.ConnectLink.CreateAsync();

        Assert.Equal("{}", handler.Last!.Text);
        Assert.False(handler.Last.Headers.ContainsKey("Idempotency-Key"));
    }

    [Fact]
    public async Task ConnectLinkGetAndRevoke()
    {
        var (client, handler) = Make(new FakeHandler(LinkJson));
        var link = await client.ConnectLink.GetAsync();

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("/v1/connect_link", handler.Last.Path);
        Assert.Equal("https://airboxhq.dev/connect/abc", link.Url);

        var (revoking, revokeHandler) = Make(new FakeHandler("", HttpStatusCode.NoContent));
        await revoking.ConnectLink.RevokeAsync();

        Assert.Equal(HttpMethod.Delete, revokeHandler.Last!.Method);
        Assert.Equal("/v1/connect_link", revokeHandler.Last.Path);
    }

    [Fact]
    public async Task WorkspaceGetReadsTheCurrentWorkspace()
    {
        var (client, handler) = Make(new FakeHandler("{\"workspace\":{\"id\":\"ws_1\",\"name\":\"Takhet\"},\"claim_by\":null,\"live\":false,\"to_go_live\":[" + StepJson + "]}"));
        var workspace = await client.Workspace.GetAsync();

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("/v1/workspace", handler.Last.Path);
        Assert.Equal("ws_1", workspace.Workspace!.Id);
        Assert.Equal("Takhet", workspace.Workspace.Name);
        Assert.Null(workspace.ClaimBy);
        Assert.False(workspace.Live);
        Assert.Equal("claim", workspace.ToGoLive[0].Step);
        Assert.Equal("person", workspace.ToGoLive[0].By);
        Assert.False(workspace.ToGoLive[0].Done);
        Assert.Null(workspace.ToGoLive[0].Url);
    }

    [Fact]
    public void TheWorkspaceClientRefusesAnAccountKey()
    {
        var error = Assert.Throws<ArgumentException>(() => new AirboxClient("abx_acct_secret"));

        Assert.Contains("Use AirboxAccountClient for an account key", error.Message);
    }

    [Fact]
    public async Task AWorkspaceKeyRequiredErrorCarriesItsCode()
    {
        var (client, _) = Make(new FakeHandler("{\"error\":{\"code\":\"workspace_key_required\",\"message\":\"Use a workspace key.\",\"request_id\":\"req_w\"}}", HttpStatusCode.Forbidden));
        var error = await Assert.ThrowsAsync<AirboxException>(() => client.Workspace.GetAsync());

        Assert.Equal("workspace_key_required", error.Code);
        Assert.Equal(403, error.Status);
    }

    [Fact]
    public async Task AccountGetReadsTheAccount()
    {
        var (client, handler) = MakeAccount(new FakeHandler("{\"id\":\"acc_1\",\"name\":\"Agency\",\"created_at\":\"2026-12-01T10:00:00Z\",\"workspaces\":2,\"webhook\":{\"url\":null,\"events\":[\"message.received\"]}}"));
        var account = await client.GetAsync();

        Assert.Equal(HttpMethod.Get, handler.Last!.Method);
        Assert.Equal("/v1/account", handler.Last.Path);
        Assert.Equal("Bearer abx_acct_secret", handler.Last.Headers["Authorization"]);
        Assert.Equal("airbox-dotnet/0.11.0", handler.Last.Headers["User-Agent"]);
        Assert.Equal("Agency", account.Name);
        Assert.Equal(2, account.Workspaces);
        Assert.Null(account.Webhook!.Url);
        Assert.Equal(new[] { "message.received" }, account.Webhook.Events);
        Assert.Null(account.Balance);
    }

    [Fact]
    public async Task AccountGetReadsTheBalanceWhenThereIsOne()
    {
        var (client, _) = MakeAccount(new FakeHandler("{\"id\":\"acc_1\",\"name\":\"Agency\",\"created_at\":\"2026-12-01T10:00:00Z\",\"workspaces\":2,\"webhook\":{\"url\":null,\"events\":[]},\"balance\":{\"amount\":1250000,\"currency\":\"KZT\"}}"));
        var account = await client.GetAsync();

        Assert.Equal(1250000L, account.Balance!.Amount);
        Assert.Equal("KZT", account.Balance.Currency);
    }

    [Fact]
    public async Task AccountWorkspacesListReadsTheDataArray()
    {
        var (client, handler) = MakeAccount(new FakeHandler("{\"data\":[{\"id\":\"ws_1\",\"name\":\"Takhet\",\"live\":false,\"to_go_live\":[" + StepJson + "]}]}"));
        var workspaces = await client.Workspaces.ListAsync();

        Assert.Equal("/v1/account/workspaces", handler.Last!.Path);
        Assert.Single(workspaces);
        Assert.Equal("ws_1", workspaces[0].Id);
        Assert.Equal("claim", workspaces[0].ToGoLive[0].Step);
    }

    [Fact]
    public async Task AccountWorkspacesGetReadsTheChannels()
    {
        var (client, handler) = MakeAccount(new FakeHandler("{\"id\":\"ws_1\",\"name\":\"Takhet\",\"live\":false,\"to_go_live\":[],\"channels\":[{\"channel\":\"whatsapp\",\"status\":\"connected\"}]}"));
        var workspace = await client.Workspaces.GetAsync("ws_1");

        Assert.Equal("/v1/account/workspaces/ws_1", handler.Last!.Path);
        Assert.Equal("whatsapp", workspace.Channels[0].Name);
        Assert.Equal("connected", workspace.Channels[0].Status);
    }

    [Fact]
    public async Task AccountWorkspacesCreateReturnsTheKeysOnce()
    {
        var keys = "\"keys\":{\"live\":{\"id\":\"k1\",\"name\":\"live\",\"mode\":\"live\",\"key\":\"abx_live_secret\",\"created_at\":\"2026-12-19T10:00:00Z\"},\"test\":{\"id\":\"k2\",\"name\":\"test\",\"mode\":\"test\",\"key\":\"abx_test_secret\",\"created_at\":\"2026-12-19T10:00:00Z\"}}";
        var (client, handler) = MakeAccount(new FakeHandler("{\"id\":\"ws_2\",\"name\":\"Client\",\"live\":false,\"to_go_live\":[]," + keys + "}", HttpStatusCode.Created));
        var workspace = await client.Workspaces.CreateAsync("Client", new RequestOptions { IdempotencyKey = "client-1" });

        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal("/v1/account/workspaces", handler.Last.Path);
        Assert.Equal("{\"name\":\"Client\"}", handler.Last.Text);
        Assert.Equal("client-1", handler.Last.Headers["Idempotency-Key"]);
        Assert.Equal("abx_live_secret", workspace.Keys!.Live!.Key);
        Assert.Equal("test", workspace.Keys.Test!.Mode);
    }

    [Fact]
    public async Task AccountWorkspacesCreateReplayHasNoKeys()
    {
        var (client, _) = MakeAccount(new FakeHandler("{\"id\":\"ws_2\",\"name\":\"Client\",\"live\":false,\"to_go_live\":[]}", HttpStatusCode.Created));
        var workspace = await client.Workspaces.CreateAsync("Client", new RequestOptions { IdempotencyKey = "client-1" });

        Assert.Equal("ws_2", workspace.Id);
        Assert.Null(workspace.Keys);
    }

    [Fact]
    public async Task AccountConnectLinkCreateGetAndRevoke()
    {
        var (client, handler) = MakeAccount(new FakeHandler(LinkJson, HttpStatusCode.Created));
        var link = await client.ConnectLink.CreateAsync("ws_1", new ConnectLinkParams { Language = "ru" }, new RequestOptions { IdempotencyKey = "k1" });

        Assert.Equal(HttpMethod.Post, handler.Last!.Method);
        Assert.Equal("/v1/account/workspaces/ws_1/connect_link", handler.Last.Path);
        Assert.Equal("{\"language\":\"ru\"}", handler.Last.Text);
        Assert.Equal("k1", handler.Last.Headers["Idempotency-Key"]);
        Assert.Equal("https://airboxhq.dev/connect/abc", link.Url);

        await client.ConnectLink.GetAsync("ws_1");
        Assert.Equal(HttpMethod.Get, handler.Last.Method);
        Assert.Equal("/v1/account/workspaces/ws_1/connect_link", handler.Last.Path);

        var (revoking, revokeHandler) = MakeAccount(new FakeHandler("", HttpStatusCode.NoContent));
        await revoking.ConnectLink.RevokeAsync("ws_1");

        Assert.Equal(HttpMethod.Delete, revokeHandler.Last!.Method);
        Assert.Equal("/v1/account/workspaces/ws_1/connect_link", revokeHandler.Last.Path);
    }

    [Fact]
    public async Task AnAccountKeyRequiredErrorCarriesItsCode()
    {
        var (client, _) = MakeAccount(new FakeHandler("{\"error\":{\"code\":\"account_key_required\",\"message\":\"Use an account key.\",\"request_id\":\"req_a\"}}", HttpStatusCode.Forbidden));
        var error = await Assert.ThrowsAsync<AirboxException>(() => client.GetAsync());

        Assert.Equal("account_key_required", error.Code);
        Assert.Equal(403, error.Status);
        Assert.Equal("req_a", error.RequestId);
    }

    [Fact]
    public void TheAccountClientRefusesWorkspaceKeysAndAMissingKey()
    {
        foreach (var key in new[] { "abx_live_x", "abx_test_x" })
        {
            var error = Assert.Throws<ArgumentException>(() => new AirboxAccountClient(key));
            Assert.Contains("Use AirboxClient for a workspace key", error.Message);
        }

        var missing = Assert.Throws<ArgumentException>(() => new AirboxAccountClient(""));
        Assert.Contains("An account key is required.", missing.Message);
    }
}

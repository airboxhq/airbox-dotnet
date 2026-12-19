namespace Airbox;

/// <summary>
/// The Airbox API with an account key (<c>abx_acct_</c>): read the account, list and create its workspaces and make their connect links.
/// Use <see cref="AirboxClient"/> for a workspace key.
/// </summary>
public sealed class AirboxAccountClient : IDisposable
{
    /// <summary>The SDK's version, sent in the user agent.</summary>
    public const string Version = AirboxClient.Version;

    private readonly AirboxClient _client;

    /// <summary>Workspaces: list the account's workspaces, read one and make one.</summary>
    public AccountWorkspaces Workspaces { get; }

    /// <summary>Connect link: the connect link of one of the account's workspaces.</summary>
    public AccountConnectLink ConnectLink { get; }

    /// <param name="apiKey">An account key, <c>abx_acct_</c>.</param>
    /// <param name="baseUrl">Another API address, such as a staging one. <c>AIRBOX_BASE_URL</c> in the environment points the client elsewhere.</param>
    /// <param name="httpClient">Your own <see cref="HttpClient"/>, for example from <c>IHttpClientFactory</c>.</param>
    public AirboxAccountClient(string? apiKey, string? baseUrl = null, HttpClient? httpClient = null)
    {
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new ArgumentException("An account key is required.", nameof(apiKey));
        }

        if (apiKey.StartsWith("abx_live_", StringComparison.Ordinal) || apiKey.StartsWith("abx_test_", StringComparison.Ordinal))
        {
            throw new ArgumentException("This is a workspace key (abx_live_ or abx_test_). Use AirboxClient for a workspace key, and AirboxAccountClient for an account key.", nameof(apiKey));
        }

        _client = new AirboxClient(apiKey, baseUrl, httpClient, true);
        Workspaces = new AccountWorkspaces(_client);
        ConnectLink = new AccountConnectLink(_client);
    }

    /// <summary>The account: its id, name, workspace count and webhook.</summary>
    public Task<Account> GetAsync(CancellationToken cancellationToken = default) =>
        _client.SendAsync<Account>(HttpMethod.Get, "/account", null, null, cancellationToken);

    /// <summary>Disposes the inner <see cref="HttpClient"/> when the client made it.</summary>
    public void Dispose() => _client.Dispose();
}

/// <summary>The account's workspaces.</summary>
public sealed class AccountWorkspaces
{
    private readonly AirboxClient _client;

    internal AccountWorkspaces(AirboxClient client) => _client = client;

    /// <summary>Every workspace of the account.</summary>
    public Task<IReadOnlyList<WorkspaceState>> ListAsync(CancellationToken cancellationToken = default) =>
        _client.ListAsync<WorkspaceState>("/account/workspaces", cancellationToken);

    /// <summary>A workspace with its channels.</summary>
    public Task<WorkspaceDetail> GetAsync(string id, CancellationToken cancellationToken = default) =>
        _client.SendAsync<WorkspaceDetail>(HttpMethod.Get, "/account/workspaces/" + Uri.EscapeDataString(id), null, null, cancellationToken);

    /// <summary>Makes a workspace. The answer's <c>Keys</c> hold its live and test keys, once: they are null in an idempotent replay of the same call, so save them from the first answer. The same idempotency key never makes two workspaces.</summary>
    public Task<CreatedWorkspace> CreateAsync(string name, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync<CreatedWorkspace>(HttpMethod.Post, "/account/workspaces", new CreateWorkspaceBody { Name = name }, options?.IdempotencyKey, cancellationToken);

    private sealed class CreateWorkspaceBody
    {
        public string? Name { get; set; }
    }
}

/// <summary>The connect link of one of the account's workspaces. The params and the answer are the ones of <see cref="ConnectLinkResource"/>.</summary>
public sealed class AccountConnectLink
{
    private readonly AirboxClient _client;

    internal AccountConnectLink(AirboxClient client) => _client = client;

    /// <summary>Makes the workspace's link and replaces the open one. The same idempotency key with the same body within 24 hours returns the first link.</summary>
    public Task<ConnectLink> CreateAsync(string workspaceId, ConnectLinkParams? link = null, RequestOptions? options = null, CancellationToken cancellationToken = default) =>
        _client.SendAsync<ConnectLink>(HttpMethod.Post, Path(workspaceId), link ?? new ConnectLinkParams(), options?.IdempotencyKey, cancellationToken);

    /// <summary>The workspace's open link.</summary>
    public Task<ConnectLink> GetAsync(string workspaceId, CancellationToken cancellationToken = default) =>
        _client.SendAsync<ConnectLink>(HttpMethod.Get, Path(workspaceId), null, null, cancellationToken);

    /// <summary>Closes the workspace's open link. The API answers with nothing.</summary>
    public Task RevokeAsync(string workspaceId, CancellationToken cancellationToken = default) =>
        _client.SendAsync(HttpMethod.Delete, Path(workspaceId), null, null, cancellationToken);

    private static string Path(string workspaceId) => "/account/workspaces/" + Uri.EscapeDataString(workspaceId) + "/connect_link";
}

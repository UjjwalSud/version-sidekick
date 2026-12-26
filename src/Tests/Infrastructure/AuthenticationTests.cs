using System.Net;
using System.Net.Sockets;
using System.Text;
using VersionSidekick.Infrastructure.Branches;
using VersionSidekick.Infrastructure.Changes;
using VersionSidekick.Infrastructure.Common;
using VersionSidekick.Infrastructure.History;
using VersionSidekick.Infrastructure.Repositories;
using VersionSidekick.Infrastructure.Sync;
using static VersionSidekick.Tests.Common.TempRepositories;

namespace VersionSidekick.Tests.Infrastructure;

/// <summary>Fetches from a local web server that requires a password, standing in for a private HTTPS remote.</summary>
public sealed class AuthenticationTests : IDisposable
{
    private readonly TempRepositories _temp = new();
    private readonly BranchService _branches = new(new GitRunner());
    private readonly SyncService _sync = new(new GitRunner());
    private readonly HttpListener _server = new();

    public void Dispose()
    {
        _server.Close();
        _temp.Dispose();
    }

    [Fact]
    public async Task Existing_credential_helper_is_used()
    {
        var local = await SetUpAsync();
        await UseCredentialsAsync(local, "secret");
        await _sync.FetchAsync(local);
        Assert.Contains(await _branches.GetBranchesAsync(local), b => b.Name == "web/main");
    }

    [Fact]
    public async Task Rejected_credentials_are_reported()
    {
        var local = await SetUpAsync();
        await UseCredentialsAsync(local, "wrong");
        await AssertAuthenticationErrorAsync(local);
    }

    [Fact]
    public async Task Missing_credentials_are_reported_without_hanging() =>
        await AssertAuthenticationErrorAsync(await SetUpAsync());

    [Fact]
    public async Task Unreachable_server_is_a_network_error()
    {
        var local = await SetUpAsync();
        _server.Close();
        var error = await Assert.ThrowsAsync<GitException>(() => _sync.FetchAsync(local));
        Assert.Equal(GitErrorKind.Network, error.Kind);
    }

    private async Task AssertAuthenticationErrorAsync(string repository)
    {
        var error = await Assert.ThrowsAsync<GitException>(() => _sync.FetchAsync(repository).WaitAsync(TimeSpan.FromSeconds(20)));
        Assert.Equal(GitErrorKind.Authentication, error.Kind);
    }

    private static Task UseCredentialsAsync(string repository, string password) =>
        GitAsync(repository, "config", "credential.helper", $"!f() {{ echo username=user; echo password={password}; }}; f");

    private async Task<string> SetUpAsync()
    {
        var (remote, _, _) = await _temp.CreateWithRemoteAsync();
        await GitAsync(remote, "update-server-info");

        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        var url = $"http://localhost:{port}/";
        _server.Prefixes.Add(url);
        _server.Start();
        _ = ServeAsync(remote);

        var client = await _temp.CreateAsync("client");
        await GitAsync(client, "remote", "add", "web", url + "repo.git");
        return client;
    }

    private async Task ServeAsync(string remote)
    {
        var expected = "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("user:secret"));
        while (_server.IsListening)
        {
            HttpListenerContext context;
            try { context = await _server.GetContextAsync(); }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException) { return; }

            using var response = context.Response;
            var file = Path.Combine(remote, context.Request.Url!.AbsolutePath["/repo.git/".Length..]);
            if (context.Request.Headers["Authorization"] != expected)
            {
                response.StatusCode = 401;
                response.AddHeader("WWW-Authenticate", "Basic realm=\"test\"");
            }
            else if (File.Exists(file)) response.OutputStream.Write(File.ReadAllBytes(file));
            else response.StatusCode = 404;
        }
    }
}

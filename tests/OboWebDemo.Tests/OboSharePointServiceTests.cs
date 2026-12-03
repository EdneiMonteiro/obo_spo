// Copyright (c) 2026 Ednei Monteiro. Licensed under the MIT License.

using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;
using OboWebDemo.Services;
using Xunit;

namespace OboWebDemo.Tests;

public sealed class OboSharePointServiceTests
{
    [Fact]
    public async Task GetDocumentsAsync_ResolvesSiteLibraryAndFolder_AndSortsByLastModifiedDesc()
    {
        var routes = new Dictionary<string, (HttpStatusCode Status, string Body)>
        {
            ["sites/contoso.sharepoint.com:/sites/eng/Documentos%20Compartilhados/Relatorios%202026?$select=id,displayName,name,webUrl"] =
                (HttpStatusCode.NotFound, "{}"),
            ["sites/contoso.sharepoint.com:/sites/eng/Documentos%20Compartilhados?$select=id,displayName,name,webUrl"] =
                (HttpStatusCode.NotFound, "{}"),
            ["sites/contoso.sharepoint.com:/sites/eng?$select=id,displayName,name,webUrl"] =
                (HttpStatusCode.OK, """{"id":"site-1","displayName":"Engenharia","name":"eng"}"""),
            ["sites/site-1/drives?$select=id,name,webUrl,driveType"] =
                (HttpStatusCode.OK, """{"value":[{"id":"drv-1","name":"Documentos Compartilhados","driveType":"documentLibrary"}]}"""),
            ["drives/drv-1/root:/Relatorios%202026:/children?$top=10&$select=id,name,webUrl,lastModifiedDateTime,size,file,folder"] =
                (HttpStatusCode.OK, """
                {
                  "value": [
                    {"id":"1","name":"antigo.pdf","lastModifiedDateTime":"2026-01-10T10:00:00Z","size":120},
                    {"id":"2","name":"recente.pdf","lastModifiedDateTime":"2026-06-20T15:30:00Z","size":240}
                  ]
                }
                """)
        };

        var service = CreateService(
            "https://contoso.sharepoint.com/sites/eng/Documentos%20Compartilhados/Relatorios%202026",
            routes);

        var result = await service.GetDocumentsAsync();

        Assert.Equal("Engenharia", result.SiteName);
        Assert.Equal("Documentos Compartilhados", result.LibraryName);
        Assert.Equal("Relatorios 2026", result.FolderPath);
        Assert.Equal<string?>(["recente.pdf", "antigo.pdf"], result.Items.Select(i => i.Name).ToArray());
        Assert.Contains(result.Steps, s => s.Description.Contains("OBO token acquired", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GetDocumentsAsync_UsesDefaultDrive_WhenUrlPointsToSiteRoot()
    {
        var routes = new Dictionary<string, (HttpStatusCode Status, string Body)>
        {
            ["sites/contoso.sharepoint.com:/sites/eng?$select=id,displayName,name,webUrl"] =
                (HttpStatusCode.OK, """{"id":"site-1","displayName":"Engenharia"}"""),
            ["sites/site-1/drive?$select=id,name,webUrl,driveType"] =
                (HttpStatusCode.OK, """{"id":"drv-default","name":"Documents","driveType":"documentLibrary"}"""),
            ["drives/drv-default/root/children?$top=5&$select=id,name,webUrl,lastModifiedDateTime,size,file,folder"] =
                (HttpStatusCode.OK, """{"value":[{"id":"1","name":"readme.docx","lastModifiedDateTime":"2026-05-01T12:00:00Z"}]}""")
        };

        var service = CreateService("https://contoso.sharepoint.com/sites/eng/", routes, top: 5);

        var result = await service.GetDocumentsAsync();

        Assert.Equal("Documents", result.LibraryName);
        Assert.Null(result.FolderPath);
        Assert.Single(result.Items);
        Assert.Equal("readme.docx", result.Items[0].Name);
    }

    [Fact]
    public async Task GetDocumentsAsync_Throws_WhenDocumentLibraryNotFound()
    {
        var routes = new Dictionary<string, (HttpStatusCode Status, string Body)>
        {
            ["sites/contoso.sharepoint.com:/sites/eng/Inexistente?$select=id,displayName,name,webUrl"] =
                (HttpStatusCode.NotFound, "{}"),
            ["sites/contoso.sharepoint.com:/sites/eng?$select=id,displayName,name,webUrl"] =
                (HttpStatusCode.OK, """{"id":"site-1","displayName":"Engenharia"}"""),
            ["sites/site-1/drives?$select=id,name,webUrl,driveType"] =
                (HttpStatusCode.OK, """{"value":[{"id":"drv-1","name":"Documents"}]}""")
        };

        var service = CreateService("https://contoso.sharepoint.com/sites/eng/Inexistente", routes);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetDocumentsAsync());
        Assert.Contains("Inexistente", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Documents", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetDocumentsAsync_Throws_WhenGraphReturnsForbidden()
    {
        var routes = new Dictionary<string, (HttpStatusCode Status, string Body)>
        {
            ["sites/contoso.sharepoint.com:/sites/eng?$select=id,displayName,name,webUrl"] =
                (HttpStatusCode.OK, """{"id":"site-1","displayName":"Engenharia"}"""),
            ["sites/site-1/drive?$select=id,name,webUrl,driveType"] =
                (HttpStatusCode.OK, """{"id":"drv-default","name":"Documents"}"""),
            ["drives/drv-default/root/children?$top=10&$select=id,name,webUrl,lastModifiedDateTime,size,file,folder"] =
                (HttpStatusCode.Forbidden, """{"error":{"code":"accessDenied"}}""")
        };

        var service = CreateService("https://contoso.sharepoint.com/sites/eng", routes);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetDocumentsAsync());
        Assert.Contains("403", ex.Message, StringComparison.Ordinal);
    }

    private static OboSharePointService CreateService(
        string sharePointUrl,
        Dictionary<string, (HttpStatusCode Status, string Body)> routes,
        int top = 10)
    {
        var options = Options.Create(new OboSharePointOptions
        {
            SharePointUrl = sharePointUrl,
            GraphScopes = ["Sites.Read.All", "Files.Read.All"],
            Top = top
        });

        var factory = new StubHttpClientFactory(routes);
        return new OboSharePointService(new StubTokenAcquisition(), factory, options);
    }

    private sealed class StubHttpClientFactory(Dictionary<string, (HttpStatusCode Status, string Body)> routes) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new StubHandler(routes))
        {
            BaseAddress = new Uri("https://graph.microsoft.com/v1.0/")
        };
    }

    private sealed class StubHandler(Dictionary<string, (HttpStatusCode Status, string Body)> routes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("fake-obo-token", request.Headers.Authorization?.Parameter);

            var relative = request.RequestUri!.AbsoluteUri.Replace("https://graph.microsoft.com/v1.0/", "", StringComparison.Ordinal);
            if (!routes.TryGetValue(relative, out var match))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
                {
                    Content = new StringContent($"Unmocked route: {relative}", Encoding.UTF8, "application/json")
                });
            }

            return Task.FromResult(new HttpResponseMessage(match.Status)
            {
                Content = new StringContent(match.Body, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class StubTokenAcquisition : ITokenAcquisition
    {
        public Task<string> GetAccessTokenForUserAsync(
            IEnumerable<string> scopes, string? authenticationScheme = null, string? tenantId = null,
            string? userFlow = null, ClaimsPrincipal? user = null, TokenAcquisitionOptions? tokenAcquisitionOptions = null)
            => Task.FromResult("fake-obo-token");

        public Task<AuthenticationResult> GetAuthenticationResultForUserAsync(
            IEnumerable<string> scopes, string? authenticationScheme = null, string? tenantId = null,
            string? userFlow = null, ClaimsPrincipal? user = null, TokenAcquisitionOptions? tokenAcquisitionOptions = null)
            => throw new NotImplementedException();

        public Task<string> GetAccessTokenForAppAsync(
            string scope, string? authenticationScheme = null, string? tenant = null,
            TokenAcquisitionOptions? tokenAcquisitionOptions = null)
            => throw new NotImplementedException();

        public Task<AuthenticationResult> GetAuthenticationResultForAppAsync(
            string scope, string? authenticationScheme = null, string? tenant = null,
            TokenAcquisitionOptions? tokenAcquisitionOptions = null)
            => throw new NotImplementedException();

        public void ReplyForbiddenWithWwwAuthenticateHeader(
            IEnumerable<string> scopes, MsalUiRequiredException msalServiceException,
            string? authenticationScheme = null, HttpResponse? httpResponse = null)
            => throw new NotImplementedException();

        public Task ReplyForbiddenWithWwwAuthenticateHeaderAsync(
            IEnumerable<string> scopes, MsalUiRequiredException msalServiceException,
            HttpResponse? httpResponse = null)
            => throw new NotImplementedException();

        public string GetEffectiveAuthenticationScheme(string? authenticationScheme) => authenticationScheme ?? "Bearer";
    }
}

namespace Rascio.Api.IntegrationTests;

public class OpenApiTests(RascioApiFactory factory) : IClassFixture<RascioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task OpenApi_document_lists_all_endpoints()
    {
        var json = await _client.GetStringAsync("/openapi/v1.json");

        Assert.Contains("/api/v1/score", json);
        Assert.Contains("/api/v1/score/week", json);
        Assert.Contains("/api/v1/events", json);
    }

    [Fact]
    public async Task Scalar_reference_page_is_served()
    {
        var response = await _client.GetAsync("/scalar/v1");

        response.EnsureSuccessStatusCode();
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }
}

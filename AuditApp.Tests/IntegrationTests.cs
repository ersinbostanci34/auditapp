using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AuditApp.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace AuditApp.Tests
{
    public class IntegrationTests : IClassFixture<WebApplicationFactory<AuditApp.Api.Program>>
    {
        private readonly WebApplicationFactory<AuditApp.Api.Program> _factory;

        public IntegrationTests(WebApplicationFactory<AuditApp.Api.Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Register_Login_GetQuestions_Works()
        {
            var client = _factory.CreateClient();

            var email = $"testuser+{Guid.NewGuid()}@example.com";
            var register = new RegisterRequest { Email = email, Password = "Test123!", Role = "Auditor" };
            var regResp = await client.PostAsJsonAsync("/api/auth/register", register);
            if (!regResp.IsSuccessStatusCode)
            {
                var txt = await regResp.Content.ReadAsStringAsync();
                Assert.True(false, $"Register failed: {(int)regResp.StatusCode} - {txt}");
            }

            var login = new LoginRequest { Email = email, Password = "Test123!" };
            var loginResp = await client.PostAsJsonAsync("/api/auth/login", login);
            if (!loginResp.IsSuccessStatusCode)
            {
                var txt = await loginResp.Content.ReadAsStringAsync();
                Assert.True(false, $"Login failed: {(int)loginResp.StatusCode} - {txt}");
            }

            var loginContent = await loginResp.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(loginContent);
            var root = doc.RootElement;
            string? token = null;
            if (root.TryGetProperty("Token", out var tokProp))
                token = tokProp.GetString();
            else if (root.TryGetProperty("token", out var tokProp2))
                token = tokProp2.GetString();
            else
                Assert.True(false, $"Login response missing Token property: {loginContent}");

            Assert.False(string.IsNullOrEmpty(token));

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var qResp = await client.GetAsync("/api/questions");
            qResp.EnsureSuccessStatusCode();

            var qs = await qResp.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(qs.ValueKind == JsonValueKind.Array);
        }
    }
}

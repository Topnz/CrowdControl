using System.Net;
using System.Text;
using CrowdControl.Dashboard.Adapters;
using CrowdControl.Dashboard.Core.Contracts;
using CrowdControl.Dashboard.Core.Ports;

namespace CrowdControl.Dashboard.Tests;

/// <summary>
/// Signing in (<c>POST /auth/login</c>, ID-19) and changing the password
/// (<c>POST /auth/change-password</c>, ID-30) through the Api, and the fake used with ?feed=fake.
/// </summary>
public class AuthApiTests
{
    private static readonly ApiAddress Api = ApiAddress.From("http://localhost:5262", new Uri("http://localhost:5111/"));

    private static readonly LoginRequestDto Request = new() { Username = "organizer", Password = "secret-password" };

    [Fact]
    public async Task Http_200_PostsToAuthLoginAndReturnsTheToken()
    {
        StubHandler stub = new(HttpStatusCode.OK,
            """{"token":"abc","expiresAt":"2026-12-09T14:00:00Z","mustChangePassword":true}""");

        LoginResponseDto? response = await new HttpAuthApi(Api, new HttpClient(stub)).SignInAsync(Request);

        Assert.Equal(HttpMethod.Post, stub.Request!.Method);
        Assert.Equal("http://localhost:5262/auth/login", stub.Request.RequestUri!.ToString());
        Assert.Contains("\"username\":\"organizer\"", stub.RequestBody);
        Assert.Equal("abc", response!.Token);
        Assert.Equal(new DateTime(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc), response.ExpiresAt.ToUniversalTime());
        Assert.True(response.MustChangePassword);
    }

    [Fact]
    public async Task Http_401_ReturnsNull()
    {
        StubHandler stub = new(HttpStatusCode.Unauthorized,
            """{"title":"Wrong username or password","status":401}""", "application/problem+json");

        Assert.Null(await new HttpAuthApi(Api, new HttpClient(stub)).SignInAsync(Request));
    }

    // Anything else is not a wrong password; Sign In says the Api could not be reached
    [Fact]
    public async Task Http_500_Throws()
    {
        StubHandler stub = new(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => new HttpAuthApi(Api, new HttpClient(stub)).SignInAsync(Request));
    }

    [Fact]
    public async Task Fake_Organizer_SignsInWithAnyPassword()
    {
        LoginResponseDto? response = await new FakeAuthApi().SignInAsync(new LoginRequestDto { Username = "organizer", Password = "x" });

        Assert.NotNull(response);
        Assert.False(string.IsNullOrEmpty(response.Token));
        Assert.True(response.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Fake_OtherUsername_IsRejected()
    {
        Assert.Null(await new FakeAuthApi().SignInAsync(new LoginRequestDto { Username = "someone", Password = "x" }));
    }

    // ID-30: POST /auth/change-password

    private static readonly ChangePasswordRequestDto ChangeRequest = new() { CurrentPassword = "secret-password", NewPassword = "a-new-password" };

    [Fact]
    public async Task ChangePassword_Http_200_PostsToChangePasswordAndReturnsTheNewToken()
    {
        StubHandler stub = new(HttpStatusCode.OK,
            """{"token":"new","expiresAt":"2026-12-09T14:00:00Z","mustChangePassword":false}""");

        LoginResponseDto? response = await new HttpAuthApi(Api, new HttpClient(stub)).ChangePasswordAsync(ChangeRequest);

        Assert.Equal(HttpMethod.Post, stub.Request!.Method);
        Assert.Equal("http://localhost:5262/auth/change-password", stub.Request.RequestUri!.ToString());
        Assert.Contains("\"currentPassword\":\"secret-password\"", stub.RequestBody);
        Assert.Contains("\"newPassword\":\"a-new-password\"", stub.RequestBody);
        Assert.Equal("new", response!.Token);
        Assert.False(response.MustChangePassword);
    }

    // A wrong current password is a 400, not a 401, so the organizer is not signed out
    [Fact]
    public async Task ChangePassword_Http_400WrongCurrentPassword_ThrowsKeyedCurrentPassword()
    {
        StubHandler stub = new(HttpStatusCode.BadRequest,
            """{"status":400,"errors":{"currentPassword":["The current password is wrong"]}}""", "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => new HttpAuthApi(Api, new HttpClient(stub)).ChangePasswordAsync(ChangeRequest));

        Assert.Equal(["The current password is wrong"], exception.For("currentPassword"));
    }

    // [MinLength] in the Api keys it "NewPassword"; the dashboard reads it as "newPassword"
    [Fact]
    public async Task ChangePassword_Http_400NewPasswordInPascalCase_IsKeyedNewPassword()
    {
        StubHandler stub = new(HttpStatusCode.BadRequest,
            """{"status":400,"errors":{"NewPassword":["The password must be at least 10 characters"]}}""", "application/problem+json");

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(
            () => new HttpAuthApi(Api, new HttpClient(stub)).ChangePasswordAsync(ChangeRequest));

        Assert.Single(exception.For("newPassword"));
    }

    [Fact]
    public async Task ChangePassword_Http_401_ReturnsNull()
    {
        StubHandler stub = new(HttpStatusCode.Unauthorized, "", "application/problem+json");

        Assert.Null(await new HttpAuthApi(Api, new HttpClient(stub)).ChangePasswordAsync(ChangeRequest));
    }

    [Fact]
    public async Task ChangePassword_Http_500_Throws()
    {
        StubHandler stub = new(HttpStatusCode.InternalServerError, "");

        await Assert.ThrowsAsync<HttpRequestException>(() => new HttpAuthApi(Api, new HttpClient(stub)).ChangePasswordAsync(ChangeRequest));
    }

    [Fact]
    public async Task ChangePassword_Fake_ThenOnlyTheNewPasswordSignsIn()
    {
        FakeAuthApi fake = new();

        LoginResponseDto? response = await fake.ChangePasswordAsync(ChangeRequest);

        Assert.NotNull(response);
        Assert.False(response.MustChangePassword);
        Assert.Null(await fake.SignInAsync(new LoginRequestDto { Username = "organizer", Password = "secret-password" }));
        Assert.NotNull(await fake.SignInAsync(new LoginRequestDto { Username = "organizer", Password = "a-new-password" }));
    }

    // ID-31: a new account must change the password it was given, so the reminder shows with fake data too
    [Fact]
    public async Task Fake_SignIn_BeforeAChange_MustChangePassword_AndAfterItNot()
    {
        FakeAuthApi fake = new();

        LoginResponseDto? first = await fake.SignInAsync(new LoginRequestDto { Username = "organizer", Password = "secret-password" });
        await fake.ChangePasswordAsync(ChangeRequest);
        LoginResponseDto? afterChange = await fake.SignInAsync(new LoginRequestDto { Username = "organizer", Password = "a-new-password" });

        Assert.NotNull(first);
        Assert.True(first.MustChangePassword);
        Assert.NotNull(afterChange);
        Assert.False(afterChange.MustChangePassword);
    }

    [Fact]
    public async Task ChangePassword_Fake_WrongCurrentPasswordAfterAChange_ThrowsKeyedCurrentPassword()
    {
        FakeAuthApi fake = new();
        await fake.ChangePasswordAsync(ChangeRequest);

        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(() => fake.ChangePasswordAsync(
            new ChangePasswordRequestDto { CurrentPassword = "secret-password", NewPassword = "another-password" }));

        Assert.Single(exception.For("currentPassword"));
    }

    [Fact]
    public async Task ChangePassword_Fake_TooShortNewPassword_ThrowsKeyedNewPassword()
    {
        ApiValidationException exception = await Assert.ThrowsAsync<ApiValidationException>(() => new FakeAuthApi().ChangePasswordAsync(
            new ChangePasswordRequestDto { CurrentPassword = "secret-password", NewPassword = "123456789" }));

        Assert.Single(exception.For("newPassword"));
    }

    private sealed class StubHandler(HttpStatusCode status, string body, string mediaType = "application/json") : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string RequestBody { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            if (request.Content != null)
            {
                RequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) };
        }
    }
}

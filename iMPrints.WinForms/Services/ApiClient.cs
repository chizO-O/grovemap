using System;
using System.Collections.Generic;
using System.Configuration;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using iMPrints.Domain.Dtos;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace iMPrints.WinForms.Services
{
    public class ApiException : Exception
    {
        public HttpStatusCode? StatusCode { get; private set; }

        public ApiException(string message, HttpStatusCode? statusCode = null) : base(message)
        {
            StatusCode = statusCode;
        }
    }

    /// <summary>All communication with iMPrints.Api goes through here.</summary>
    public static class ApiClient
    {
        private static readonly HttpClient Http;

        static ApiClient()
        {
            string baseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl)) baseUrl = "http://localhost:5080/";
            Http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(30) };
        }

        public static void SetToken(string token)
        {
            Http.DefaultRequestHeaders.Authorization =
                string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
        }

        public static Task<LoginResponse> LoginAsync(string username, string password)
        {
            return PostAsync<LoginResponse>("api/auth/login", new LoginRequest { Username = username, Password = password });
        }

        public static async Task<T> GetAsync<T>(string url)
        {
            string text = await ExecuteAsync(() => SendAsync(HttpMethod.Get, url));
            return JsonConvert.DeserializeObject<T>(text);
        }

        public static async Task<T> PostAsync<T>(string url, object body)
        {
            string text = await ExecuteAsync(() => SendAsync(HttpMethod.Post, url, body));
            return JsonConvert.DeserializeObject<T>(text);
        }

        public static async Task PutAsync(string url, object body)
        {
            await ExecuteAsync(() => SendAsync(HttpMethod.Put, url, body));
        }

        /// <summary>PUT that returns the updated record (the print-order API returns the saved order).</summary>
        public static async Task<T> PutAsync<T>(string url, object body)
        {
            string text = await ExecuteAsync(() => SendAsync(HttpMethod.Put, url, body));
            return JsonConvert.DeserializeObject<T>(text);
        }

        public static async Task DeleteAsync(string url)
        {
            await ExecuteAsync(() => SendAsync(HttpMethod.Delete, url));
        }

        // ------------------------------------------------ Reporting & Analytics

        public static Task<DashboardDataDto> GetDashboardAsync(DateTime? from = null, DateTime? to = null)
        {
            var q = new List<string>();
            if (from.HasValue) q.Add("from=" + from.Value.ToString("yyyy-MM-dd"));
            if (to.HasValue) q.Add("to=" + to.Value.ToString("yyyy-MM-dd"));
            var url = "api/dashboard" + (q.Count > 0 ? "?" + string.Join("&", q) : "");
            return GetAsync<DashboardDataDto>(url);
        }

        public static Task<DashboardDrilldownDto> GetDrilldownAsync(string code, string kind, string key,
            DateTime? from, DateTime? to, int? branchId = null)
        {
            var q = new List<string> { "code=" + Uri.EscapeDataString(code), "kind=" + Uri.EscapeDataString(kind) };
            if (!string.IsNullOrWhiteSpace(key)) q.Add("key=" + Uri.EscapeDataString(key));
            if (from.HasValue) q.Add("from=" + from.Value.ToString("yyyy-MM-dd"));
            if (to.HasValue) q.Add("to=" + to.Value.ToString("yyyy-MM-dd"));
            if (branchId.HasValue) q.Add("branchId=" + branchId.Value);
            return GetAsync<DashboardDrilldownDto>((kind == "R" ? "api/dashboard/reports/" + Uri.EscapeDataString(code) + "?" : "api/dashboard/drilldown?") + string.Join("&", q));
        }

        // ------------------------------------------------ Retention actions

        public static Task<List<RetentionActionDto>> GetRetentionActionsAsync() =>
            GetAsync<List<RetentionActionDto>>("api/retention-actions");

        public static Task<RetentionActionDto> CreateRetentionActionAsync(RetentionActionDto dto) =>
            PostAsync<RetentionActionDto>("api/retention-actions", dto);

        /// <summary>changeReason is required by the API when the problem / solution / reason is edited; status moves may pass a note.</summary>
        public static Task<RetentionActionDto> UpdateRetentionActionAsync(int id, RetentionActionDto dto, string changeReason = null) =>
            PutAsync<RetentionActionDto>("api/retention-actions/" + id + ReasonQuery(changeReason), dto);

        public static Task<RetentionActionDto> SendRetentionActionAsync(int id, string reason = null) =>
            PostAsync<RetentionActionDto>("api/retention-actions/" + id + "/send", new { reason });

        public static async Task DeleteRetentionActionAsync(int id, string reason) =>
            await DeleteAsync("api/retention-actions/" + id + "?reason=" + Uri.EscapeDataString(reason));

        // ------------------------------------------------ Promotions

        public static Task<List<PromotionDto>> GetPromotionsAsync() =>
            GetAsync<List<PromotionDto>>("api/promotions");

        public static Task<PromotionDto> CreatePromotionAsync(PromotionDto dto) =>
            PostAsync<PromotionDto>("api/promotions", dto);

        public static Task<PromotionDto> UpdatePromotionAsync(int id, PromotionDto dto, string changeReason) =>
            PutAsync<PromotionDto>("api/promotions/" + id + "?changeReason=" + Uri.EscapeDataString(changeReason ?? string.Empty), dto);

        public static async Task DeletePromotionAsync(int id, string reason) =>
            await DeleteAsync("api/promotions/" + id + "?reason=" + Uri.EscapeDataString(reason ?? string.Empty));

        private static string ReasonQuery(string reason) =>
            string.IsNullOrWhiteSpace(reason) ? string.Empty : "?changeReason=" + Uri.EscapeDataString(reason);

        // ------------------------------------------------ Users

        public static Task<List<UserManagementDto>> GetUsersAsync() => GetAsync<List<UserManagementDto>>("api/users");

        public static Task<UserManagementDto> CreateUserAsync(UserCreateDto dto) =>
            PostAsync<UserManagementDto>("api/users", dto);

        public static async Task UpdateUserAsync(int id, UserUpdateDto dto) =>
            await PutAsync("api/users/" + id, dto);

        public static async Task DeactivateUserAsync(int id) => await DeleteAsync("api/users/" + id);

        // ------------------------------------------------ Subscriptions

        public static Task<List<SubscriptionDto>> GetSubscriptionsAsync() =>
            GetAsync<List<SubscriptionDto>>("api/subscriptions");

        public static async Task UpdateSubscriptionAsync(int id, SubscriptionUpdateDto dto) =>
            await PutAsync("api/subscriptions/" + id, dto);

        public static async Task ActivateSubscriptionAsync(int id) =>
            await PostAsync<object>("api/subscriptions/" + id + "/activate", new { });

        private static async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object body = null)
        {
            using (var request = new HttpRequestMessage(method, url))
            {
                if (body != null) request.Content = ToJson(body);
                var branch = Session.WorkspaceBranchId;
                if (branch.HasValue && !url.StartsWith("api/branches", StringComparison.OrdinalIgnoreCase) &&
                    !url.StartsWith("api/users", StringComparison.OrdinalIgnoreCase) &&
                    !url.StartsWith("api/policies", StringComparison.OrdinalIgnoreCase) &&
                    !url.StartsWith("api/auth", StringComparison.OrdinalIgnoreCase) &&
                    !url.StartsWith("api/sync", StringComparison.OrdinalIgnoreCase))
                    request.Headers.Add("X-Branch-Id", branch.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                return await Http.SendAsync(request);
            }
        }

        private static StringContent ToJson(object body)
        {
            return new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
        }

        private static async Task<string> ExecuteAsync(Func<Task<HttpResponseMessage>> send)
        {
            HttpResponseMessage response;
            try
            {
                response = await send();
            }
            catch (HttpRequestException)
            {
                throw new ApiException("Cannot reach the iMPrints API. Make sure iMPrints.Api is running. If a save was in progress, check the record after reconnecting.");
            }
            catch (TaskCanceledException)
            {
                throw new ApiException("The API took too long to respond. If you were saving, check the record before retrying.");
            }

            using (response)
            {
                string text = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                    throw new ApiException(BuildMessage(response.StatusCode, text), response.StatusCode);
                return text;
            }
        }

        private static string BuildMessage(HttpStatusCode status, string body)
        {
            try
            {
                JObject json = JObject.Parse(body);
                if (json["message"] != null)
                {
                    string message = json["message"].ToString();
                    if (json["traceId"] != null) message += "\nReference: " + json["traceId"].ToString();
                    return message;
                }
                if (json["errors"] != null)
                {
                    foreach (JProperty p in ((JObject)json["errors"]).Properties())
                        return p.Value.First.ToString();
                }
                if (json["title"] != null) return json["title"].ToString();
            }
            catch { /* body was not JSON */ }

            if (status == HttpStatusCode.Unauthorized) return "Your session has expired. Please log in again.";
            if (status == HttpStatusCode.Forbidden) return "Your role does not have access to this action.";
            return "The server returned an error (" + (int)status + ").";
        }
    }
}

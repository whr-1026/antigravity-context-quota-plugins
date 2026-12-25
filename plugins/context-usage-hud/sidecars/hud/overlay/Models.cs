using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

namespace ContextUsageHud
{
    [DataContract]
    public class HudConfigDto
    {
        [DataMember(Name = "windowMode")] public string WindowMode { get; set; }
        [DataMember(Name = "theme")] public string Theme { get; set; }
        [DataMember(Name = "offsetX")] public int OffsetX { get; set; }
        [DataMember(Name = "contextLimitMode")] public string ContextLimitMode { get; set; }
        [DataMember(Name = "budget5hTokens")] public long Budget5hTokens { get; set; }
        [DataMember(Name = "budget7dTokens")] public long Budget7dTokens { get; set; }
        [DataMember(Name = "pinnedConversationId")] public string PinnedConversationId { get; set; }
        [DataMember(Name = "pinnedForWindowTitle")] public string PinnedForWindowTitle { get; set; }
        [DataMember(Name = "hidden")] public bool Hidden { get; set; }
    }

    [DataContract]
    public class ActiveConversationDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "title")] public string Title { get; set; }
        [DataMember(Name = "workspaceName")] public string WorkspaceName { get; set; }
        [DataMember(Name = "matchSource")] public string MatchSource { get; set; }
        [DataMember(Name = "isPinned")] public bool IsPinned { get; set; }
        [DataMember(Name = "modelRaw")] public string ModelRaw { get; set; }
        [DataMember(Name = "modelLabel")] public string ModelLabel { get; set; }
        [DataMember(Name = "modelShort")] public string ModelShort { get; set; }
        [DataMember(Name = "modelColor")] public string ModelColor { get; set; }
        [DataMember(Name = "contextTokens")] public long ContextTokens { get; set; }
        [DataMember(Name = "contextLimit")] public long ContextLimit { get; set; }
        [DataMember(Name = "contextPercent")] public double ContextPercent { get; set; }
        [DataMember(Name = "contextPercentText")] public string ContextPercentText { get; set; }
        [DataMember(Name = "contextFormatted")] public string ContextFormatted { get; set; }
        [DataMember(Name = "limitFormatted")] public string LimitFormatted { get; set; }
        [DataMember(Name = "contextLimitMode")] public string ContextLimitMode { get; set; }
        [DataMember(Name = "lastInputTokens")] public long LastInputTokens { get; set; }
        [DataMember(Name = "lastCacheReadTokens")] public long LastCacheReadTokens { get; set; }
        [DataMember(Name = "lastCacheCreationTokens")] public long LastCacheCreationTokens { get; set; }
        [DataMember(Name = "lastOutputTokens")] public long LastOutputTokens { get; set; }
        [DataMember(Name = "cacheHitRate")] public int CacheHitRate { get; set; }
        [DataMember(Name = "turnCacheHitText")] public string TurnCacheHitText { get; set; }
        [DataMember(Name = "sessionCacheHitRate")] public int SessionCacheHitRate { get; set; }
        [DataMember(Name = "sessionCacheHitText")] public string SessionCacheHitText { get; set; }
        [DataMember(Name = "cacheWarmRemainingSec")] public int CacheWarmRemainingSec { get; set; }
        [DataMember(Name = "lastPlannerTsMs")] public long LastPlannerTsMs { get; set; }
        [DataMember(Name = "compactionLineTokens")] public long CompactionLineTokens { get; set; }
        [DataMember(Name = "compactionLineFormatted")] public string CompactionLineFormatted { get; set; }
        [DataMember(Name = "distanceToCompactionTokens")] public long DistanceToCompactionTokens { get; set; }
        [DataMember(Name = "distanceToCompactionFormatted")] public string DistanceToCompactionFormatted { get; set; }
        [DataMember(Name = "requestCount")] public int RequestCount { get; set; }
        [DataMember(Name = "checkpointCount")] public int CheckpointCount { get; set; }
    }

    [DataContract]
    public class ModelUsageDto
    {
        [DataMember(Name = "family")] public string Family { get; set; }
        [DataMember(Name = "label")] public string Label { get; set; }
        [DataMember(Name = "color")] public string Color { get; set; }
        [DataMember(Name = "inputTokens")] public long InputTokens { get; set; }
        [DataMember(Name = "cacheReadTokens")] public long CacheReadTokens { get; set; }
        [DataMember(Name = "outputTokens")] public long OutputTokens { get; set; }
        [DataMember(Name = "totalTokens")] public long TotalTokens { get; set; }
        [DataMember(Name = "requests")] public int Requests { get; set; }
        [DataMember(Name = "sharePercent")] public int SharePercent { get; set; }
        [DataMember(Name = "totalFormatted")] public string TotalFormatted { get; set; }
        [DataMember(Name = "activeFormatted")] public string ActiveFormatted { get; set; }
    }

    [DataContract]
    public class WindowUsageDto
    {
        [DataMember(Name = "inputTokens")] public long InputTokens { get; set; }
        [DataMember(Name = "cacheReadTokens")] public long CacheReadTokens { get; set; }
        [DataMember(Name = "outputTokens")] public long OutputTokens { get; set; }
        [DataMember(Name = "totalTokens")] public long TotalTokens { get; set; }
        [DataMember(Name = "activeTokens")] public long ActiveTokens { get; set; }
        [DataMember(Name = "totalFormatted")] public string TotalFormatted { get; set; }
        [DataMember(Name = "activeFormatted")] public string ActiveFormatted { get; set; }
        [DataMember(Name = "budgetTokens")] public long BudgetTokens { get; set; }
        [DataMember(Name = "budgetFormatted")] public string BudgetFormatted { get; set; }
        [DataMember(Name = "budgetPercent")] public double BudgetPercent { get; set; }
        [DataMember(Name = "cacheHitRate")] public int CacheHitRate { get; set; }
        [DataMember(Name = "requests")] public int Requests { get; set; }
        [DataMember(Name = "models")] public List<ModelUsageDto> Models { get; set; }
    }

    [DataContract]
    public class UsageWindowsDto
    {
        [DataMember(Name = "5h")] public WindowUsageDto FiveHour { get; set; }
        [DataMember(Name = "7d")] public WindowUsageDto SevenDay { get; set; }
    }

    [DataContract]
    public class OfficialBucketDto
    {
        [DataMember(Name = "remainingPercent")] public double RemainingPercent { get; set; }
        [DataMember(Name = "usedPercent")] public double UsedPercent { get; set; }
        [DataMember(Name = "resetTime")] public string ResetTime { get; set; }
        [DataMember(Name = "resetText")] public string ResetText { get; set; }
    }

    [DataContract]
    public class OfficialGroupDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "shortName")] public string ShortName { get; set; }
        [DataMember(Name = "isThirdParty")] public bool IsThirdParty { get; set; }
        [DataMember(Name = "fiveHour")] public OfficialBucketDto FiveHour { get; set; }
        [DataMember(Name = "sevenDay")] public OfficialBucketDto SevenDay { get; set; }
    }

    [DataContract]
    public class OfficialWindowsDto
    {
        [DataMember(Name = "5h")] public OfficialBucketDto FiveHour { get; set; }
        [DataMember(Name = "7d")] public OfficialBucketDto SevenDay { get; set; }
    }

    [DataContract]
    public class OfficialQuotaDto
    {
        [DataMember(Name = "available")] public bool Available { get; set; }
        [DataMember(Name = "status")] public string Status { get; set; }
        [DataMember(Name = "planName")] public string PlanName { get; set; }
        [DataMember(Name = "activeGroupName")] public string ActiveGroupName { get; set; }
        [DataMember(Name = "windows")] public OfficialWindowsDto Windows { get; set; }
        [DataMember(Name = "groups")] public List<OfficialGroupDto> Groups { get; set; }
        [DataMember(Name = "message")] public string Message { get; set; }
    }

    [DataContract]
    public class RecentConversationDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "title")] public string Title { get; set; }
        [DataMember(Name = "workspaceName")] public string WorkspaceName { get; set; }
        [DataMember(Name = "modelShort")] public string ModelShort { get; set; }
        [DataMember(Name = "contextPercent")] public double ContextPercent { get; set; }
        [DataMember(Name = "contextPercentText")] public string ContextPercentText { get; set; }
        [DataMember(Name = "contextFormatted")] public string ContextFormatted { get; set; }
        [DataMember(Name = "limitFormatted")] public string LimitFormatted { get; set; }
        [DataMember(Name = "isActive")] public bool IsActive { get; set; }
    }

    [DataContract]
    public class SnapshotDto
    {
        [DataMember(Name = "timestamp")] public long Timestamp { get; set; }
        [DataMember(Name = "config")] public HudConfigDto Config { get; set; }
        [DataMember(Name = "activeConversation")] public ActiveConversationDto ActiveConversation { get; set; }
        [DataMember(Name = "usage")] public UsageWindowsDto Usage { get; set; }
        [DataMember(Name = "officialQuota")] public OfficialQuotaDto OfficialQuota { get; set; }
        [DataMember(Name = "recentConversations")] public List<RecentConversationDto> RecentConversations { get; set; }
    }

    public class ApiClient
    {
        private readonly string _baseUrl;
        private readonly string _token;
        private readonly HttpClient _http;
        private readonly DataContractJsonSerializer _snapSerializer;

        public ApiClient(int port, string token)
        {
            _baseUrl = "http://127.0.0.1:" + port.ToString();
            _token = token ?? "";
            _http = new HttpClient();
            _http.Timeout = TimeSpan.FromSeconds(4);
            _http.DefaultRequestHeaders.Add("x-hud-token", _token);
            _snapSerializer = new DataContractJsonSerializer(typeof(SnapshotDto));
        }

        public async Task<SnapshotDto> GetSnapshotAsync(string windowTitle)
        {
            try
            {
                string url = _baseUrl + "/api/snapshot?windowTitle=" + Uri.EscapeDataString(windowTitle ?? "");
                using (HttpResponseMessage resp = await _http.GetAsync(url).ConfigureAwait(false))
                {
                    if (!resp.IsSuccessStatusCode) return null;
                    using (Stream stream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    {
                        return _snapSerializer.ReadObject(stream) as SnapshotDto;
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public async Task<SnapshotDto> RefreshAsync(string windowTitle)
        {
            try
            {
                string url = _baseUrl + "/api/refresh?windowTitle=" + Uri.EscapeDataString(windowTitle ?? "");
                using (StringContent body = new StringContent("{}", Encoding.UTF8, "application/json"))
                using (HttpResponseMessage resp = await _http.PostAsync(url, body).ConfigureAwait(false))
                {
                    if (!resp.IsSuccessStatusCode) return null;
                    using (Stream stream = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    {
                        return _snapSerializer.ReadObject(stream) as SnapshotDto;
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public async Task PostSettingsJsonAsync(string json)
        {
            try
            {
                string url = _baseUrl + "/api/settings";
                using (StringContent body = new StringContent(json, Encoding.UTF8, "application/json"))
                using (HttpResponseMessage resp = await _http.PostAsync(url, body).ConfigureAwait(false))
                {
                }
            }
            catch
            {
            }
        }

        public static string EscapeJson(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else sb.Append(c);
            }
            return sb.ToString();
        }
    }
}

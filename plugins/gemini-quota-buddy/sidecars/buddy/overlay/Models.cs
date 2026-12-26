using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;

namespace GeminiQuotaBuddy
{
    [DataContract]
    public class BuddyConfigDto
    {
        [DataMember(Name = "theme")] public string Theme { get; set; }
        [DataMember(Name = "poolMode")] public string PoolMode { get; set; }
        [DataMember(Name = "scale")] public string Scale { get; set; }
        [DataMember(Name = "particleMode")] public string ParticleMode { get; set; }
        [DataMember(Name = "accessory")] public string Accessory { get; set; }
        [DataMember(Name = "nightSleepMode")] public string NightSleepMode { get; set; }
        [DataMember(Name = "aiActivityFx")] public bool AiActivityFx { get; set; }
        [DataMember(Name = "offsetX")] public int OffsetX { get; set; }
        [DataMember(Name = "offsetY")] public int OffsetY { get; set; }
        [DataMember(Name = "hidden")] public bool Hidden { get; set; }
        [DataMember(Name = "showBubble")] public bool ShowBubble { get; set; }
    }

    [DataContract]
    public class QuotaBucketDto
    {
        [DataMember(Name = "remainingPercent")] public double RemainingPercent { get; set; }
        [DataMember(Name = "usedPercent")] public double UsedPercent { get; set; }
        [DataMember(Name = "resetTime")] public string ResetTime { get; set; }
        [DataMember(Name = "resetShort")] public string ResetShort { get; set; }
        [DataMember(Name = "resetText")] public string ResetText { get; set; }
    }

    [DataContract]
    public class QuotaGroupDto
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "shortName")] public string ShortName { get; set; }
        [DataMember(Name = "description")] public string Description { get; set; }
        [DataMember(Name = "isThirdParty")] public bool IsThirdParty { get; set; }
        [DataMember(Name = "fiveHour")] public QuotaBucketDto FiveHour { get; set; }
        [DataMember(Name = "sevenDay")] public QuotaBucketDto SevenDay { get; set; }
    }

    [DataContract]
    public class QuotaStateDto
    {
        [DataMember(Name = "available")] public bool Available { get; set; }
        [DataMember(Name = "status")] public string Status { get; set; }
        [DataMember(Name = "activeGroupId")] public string ActiveGroupId { get; set; }
        [DataMember(Name = "activeGroupName")] public string ActiveGroupName { get; set; }
        [DataMember(Name = "fiveHour")] public QuotaBucketDto FiveHour { get; set; }
        [DataMember(Name = "sevenDay")] public QuotaBucketDto SevenDay { get; set; }
        [DataMember(Name = "groups")] public List<QuotaGroupDto> Groups { get; set; }
        [DataMember(Name = "message")] public string Message { get; set; }
    }

    [DataContract]
    public class ModelUsageDto
    {
        [DataMember(Name = "family")] public string Family { get; set; }
        [DataMember(Name = "label")] public string Label { get; set; }
        [DataMember(Name = "color")] public string Color { get; set; }
        [DataMember(Name = "requests")] public int Requests { get; set; }
        [DataMember(Name = "sharePercent")] public int SharePercent { get; set; }
        [DataMember(Name = "totalFormatted")] public string TotalFormatted { get; set; }
        [DataMember(Name = "activeFormatted")] public string ActiveFormatted { get; set; }
    }

    [DataContract]
    public class WindowUsageDto
    {
        [DataMember(Name = "totalFormatted")] public string TotalFormatted { get; set; }
        [DataMember(Name = "activeFormatted")] public string ActiveFormatted { get; set; }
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
    public class ActivityDto
    {
        [DataMember(Name = "state")] public string State { get; set; }
        [DataMember(Name = "lastPlannerMs")] public long LastPlannerMs { get; set; }
        [DataMember(Name = "lastUserInputMs")] public long LastUserInputMs { get; set; }
        [DataMember(Name = "plannerCount")] public int PlannerCount { get; set; }
    }

    [DataContract]
    public class BuddySnapshotDto
    {
        [DataMember(Name = "timestamp")] public long Timestamp { get; set; }
        [DataMember(Name = "config")] public BuddyConfigDto Config { get; set; }
        [DataMember(Name = "quota")] public QuotaStateDto Quota { get; set; }
        [DataMember(Name = "activity")] public ActivityDto Activity { get; set; }
        [DataMember(Name = "usage")] public UsageWindowsDto Usage { get; set; }
    }

    public class BuddyApiClient
    {
        private readonly string _baseUrl;
        private readonly HttpClient _http;
        private readonly DataContractJsonSerializer _serializer;

        public BuddyApiClient(int port, string token)
        {
            _baseUrl = "http://127.0.0.1:" + port.ToString();
            _http = new HttpClient();
            _http.Timeout = TimeSpan.FromSeconds(4);
            _http.DefaultRequestHeaders.Add("x-buddy-token", token ?? "");
            _serializer = new DataContractJsonSerializer(typeof(BuddySnapshotDto));
        }

        public async Task<BuddySnapshotDto> GetSnapshotAsync()
        {
            try
            {
                using (HttpResponseMessage resp = await _http.GetAsync(_baseUrl + "/api/snapshot").ConfigureAwait(false))
                {
                    if (!resp.IsSuccessStatusCode) return null;
                    using (Stream s = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    {
                        return _serializer.ReadObject(s) as BuddySnapshotDto;
                    }
                }
            }
            catch { return null; }
        }

        public async Task<BuddySnapshotDto> RefreshAsync()
        {
            try
            {
                using (StringContent body = new StringContent("{}", Encoding.UTF8, "application/json"))
                using (HttpResponseMessage resp = await _http.PostAsync(_baseUrl + "/api/refresh", body).ConfigureAwait(false))
                {
                    if (!resp.IsSuccessStatusCode) return null;
                    using (Stream s = await resp.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    {
                        return _serializer.ReadObject(s) as BuddySnapshotDto;
                    }
                }
            }
            catch { return null; }
        }

        public async Task PostSettingsJsonAsync(string json)
        {
            try
            {
                using (StringContent body = new StringContent(json, Encoding.UTF8, "application/json"))
                using (HttpResponseMessage resp = await _http.PostAsync(_baseUrl + "/api/settings", body).ConfigureAwait(false))
                {
                }
            }
            catch { }
        }
    }
}

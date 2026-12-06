using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace TotalWarModLauncher.Core.Workshop
{
    /// <summary>What Steam tells us about a Workshop item: title, description, picture, tags and so on.</summary>
    public sealed class WorkshopItem
    {
        public string Id { get; set; }
        public string Title { get; set; }

        /// <summary>Raw description, still in Steam BBCode. Run it through <see cref="BbCode.ToPlainText"/> to show it.</summary>
        public string Description { get; set; }

        public string PreviewUrl { get; set; }
        public string CreatorId { get; set; }
        public List<string> Tags { get; set; }
        public long FileSize { get; set; }
        public long Subscriptions { get; set; }

        /// <summary>Unix seconds, straight from Steam.</summary>
        public long TimeCreated { get; set; }
        public long TimeUpdated { get; set; }

        /// <summary>When we last fetched it (Unix seconds). Used to decide when to refresh.</summary>
        public long FetchedAt { get; set; }

        /// <summary>False when Steam won't give it to us (removed, made private, hidden).</summary>
        public bool Available { get; set; }

        public WorkshopItem()
        {
            Tags = new List<string>();
        }

        [ScriptIgnore]
        public string PageUrl
        {
            get { return WorkshopClient.PageUrl(Id); }
        }

        [ScriptIgnore]
        public DateTime UpdatedUtc
        {
            get { return WorkshopClient.FromUnix(TimeUpdated); }
        }

        [ScriptIgnore]
        public DateTime CreatedUtc
        {
            get { return WorkshopClient.FromUnix(TimeCreated); }
        }
    }

    /// <summary>
    /// Talks to the public Steam Web API (ISteamRemoteStorage/GetPublishedFileDetails). Same data the official
    /// launcher shows, and the nice part is it needs no API key and no login.
    /// </summary>
    public static class WorkshopClient
    {
        public const string DetailsUrl = "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
        private const int BatchSize = 100;

        public static string PageUrl(string id)
        {
            return "https://steamcommunity.com/sharedfiles/filedetails/?id=" + id;
        }

        /// <summary>steam:// link, so the page opens inside the Steam client.</summary>
        public static string SteamClientUrl(string id)
        {
            return "steam://url/CommunityFilePage/" + id;
        }

        public static DateTime FromUnix(long seconds)
        {
            return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(seconds);
        }

        public static long UnixNow()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        /// <summary>Fetch details for these ids. Network errors are thrown, the caller decides what to show.</summary>
        public static List<WorkshopItem> FetchDetails(IEnumerable<string> ids)
        {
            EnableModernTls();
            List<string> all = ids.Where(id => !string.IsNullOrEmpty(id) && id.All(char.IsDigit)).Distinct().ToList();
            var result = new List<WorkshopItem>();

            for (int start = 0; start < all.Count; start += BatchSize)
            {
                List<string> batch = all.Skip(start).Take(BatchSize).ToList();
                var form = new NameValueCollection();
                form["itemcount"] = batch.Count.ToString(CultureInfo.InvariantCulture);
                for (int i = 0; i < batch.Count; i++)
                {
                    form["publishedfileids[" + i + "]"] = batch[i];
                }

                byte[] response;
                using (var client = new WebClient())
                {
                    client.Headers[HttpRequestHeader.UserAgent] = "TotalWarModLauncher";
                    response = client.UploadValues(DetailsUrl, "POST", form);
                }

                result.AddRange(ParseDetails(Encoding.UTF8.GetString(response)));
            }

            return result;
        }

        /// <summary>Turns the GetPublishedFileDetails JSON into items. Public so the tests can feed it a canned answer.</summary>
        public static List<WorkshopItem> ParseDetails(string json)
        {
            var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
            var response = root != null ? Get(root, "response") as Dictionary<string, object> : null;
            var details = response != null ? Get(response, "publishedfiledetails") as IEnumerable : null;

            var items = new List<WorkshopItem>();
            if (details == null)
            {
                return items;
            }

            long now = UnixNow();
            foreach (object entry in details)
            {
                var item = entry as Dictionary<string, object>;
                if (item == null)
                {
                    continue;
                }

                var parsed = new WorkshopItem
                {
                    Id = Text(item, "publishedfileid"),
                    Available = Number(item, "result") == 1,
                    Title = Text(item, "title"),
                    Description = Text(item, "description"),
                    PreviewUrl = Text(item, "preview_url"),
                    CreatorId = Text(item, "creator"),
                    FileSize = Number(item, "file_size"),
                    Subscriptions = Number(item, "subscriptions"),
                    TimeCreated = Number(item, "time_created"),
                    TimeUpdated = Number(item, "time_updated"),
                    FetchedAt = now,
                };

                var tags = Get(item, "tags") as IEnumerable;
                if (tags != null)
                {
                    foreach (object tag in tags)
                    {
                        var tagObject = tag as Dictionary<string, object>;
                        string name = tagObject != null ? Text(tagObject, "tag") : null;
                        if (!string.IsNullOrEmpty(name))
                        {
                            parsed.Tags.Add(name);
                        }
                    }
                }

                if (!string.IsNullOrEmpty(parsed.Id))
                {
                    items.Add(parsed);
                }
            }

            return items;
        }

        /// <summary>Download to a .tmp first, so a dropped connection doesn't leave half a picture behind.</summary>
        public static void DownloadFile(string url, string path)
        {
            EnableModernTls();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.UserAgent] = "TotalWarModLauncher";
                client.DownloadFile(url, temp);
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            File.Move(temp, path);
        }

        private static void EnableModernTls()
        {
            // Older .NET Framework setups still default to TLS 1.0, which Steam refuses.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        private static object Get(Dictionary<string, object> values, string key)
        {
            object value;
            return values.TryGetValue(key, out value) ? value : null;
        }

        private static string Text(Dictionary<string, object> values, string key)
        {
            object value = Get(values, key);
            return value == null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static long Number(Dictionary<string, object> values, string key)
        {
            // Steam is inconsistent: some numbers come as strings ("file_size": "12345").
            long number;
            return long.TryParse(Text(values, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out number) ? number : 0;
        }
    }

    /// <summary>
    /// Local copy of the Workshop details in %APPDATA%\TotalWarModLauncher\workshop, so names show up instantly and also
    /// offline. Pictures live in the "previews" subfolder.
    /// </summary>
    public sealed class WorkshopCache
    {
        /// <summary>After this long we ask Steam again.</summary>
        public static readonly TimeSpan MaxAge = TimeSpan.FromHours(12);

        private readonly JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private readonly Dictionary<string, WorkshopItem> items = new Dictionary<string, WorkshopItem>(StringComparer.Ordinal);
        private readonly object sync = new object();

        public string RootPath { get; private set; }
        public string DetailsPath { get { return Path.Combine(RootPath, "details.json"); } }
        public string PreviewsPath { get { return Path.Combine(RootPath, "previews"); } }

        public WorkshopCache(string rootPath)
        {
            RootPath = rootPath;
        }

        public void Load()
        {
            lock (sync)
            {
                items.Clear();
                try
                {
                    if (File.Exists(DetailsPath))
                    {
                        List<WorkshopItem> saved = serializer.Deserialize<List<WorkshopItem>>(File.ReadAllText(DetailsPath, Encoding.UTF8));
                        foreach (WorkshopItem item in saved ?? new List<WorkshopItem>())
                        {
                            if (!string.IsNullOrEmpty(item.Id))
                            {
                                items[item.Id] = item;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Corrupted cache? Whatever, we'll just download it again.
                    items.Clear();
                }
            }
        }

        public void Save()
        {
            string json;
            lock (sync)
            {
                json = serializer.Serialize(items.Values.OrderBy(item => item.Id, StringComparer.Ordinal).ToList());
            }

            Directory.CreateDirectory(RootPath);
            string temp = DetailsPath + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            if (File.Exists(DetailsPath))
            {
                File.Delete(DetailsPath);
            }

            File.Move(temp, DetailsPath);
        }

        public WorkshopItem Find(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            lock (sync)
            {
                WorkshopItem item;
                return items.TryGetValue(id, out item) ? item : null;
            }
        }

        public void Store(IEnumerable<WorkshopItem> fetched)
        {
            lock (sync)
            {
                foreach (WorkshopItem item in fetched)
                {
                    WorkshopItem old;

                    // Mod went private or got pulled: better to keep showing the old name than nothing.
                    if (!item.Available && items.TryGetValue(item.Id, out old) && old.Available)
                    {
                        old.FetchedAt = item.FetchedAt;
                        continue;
                    }

                    items[item.Id] = item;
                }
            }
        }

        /// <summary>Ids we know nothing about or that are older than <see cref="MaxAge"/>. With force, all of them.</summary>
        public List<string> ToRefresh(IEnumerable<string> ids, bool force)
        {
            long limit = WorkshopClient.UnixNow() - (long)MaxAge.TotalSeconds;
            lock (sync)
            {
                return ids.Where(id => !string.IsNullOrEmpty(id)).Distinct()
                    .Where(id =>
                    {
                        WorkshopItem item;
                        return force || !items.TryGetValue(id, out item) || item.FetchedAt < limit;
                    })
                    .ToList();
            }
        }

        /// <summary>Where the picture of an item goes (might not be downloaded yet).</summary>
        public string PreviewPath(string id)
        {
            return Path.Combine(PreviewsPath, id + ".jpg");
        }

        /// <summary>
        /// Gets the picture if we don't have it or the mod was updated since. True when a new one was saved.
        /// </summary>
        public bool UpdatePreview(WorkshopItem item)
        {
            if (item == null || !item.Available || string.IsNullOrEmpty(item.PreviewUrl))
            {
                return false;
            }

            string path = PreviewPath(item.Id);
            if (File.Exists(path) && File.GetLastWriteTimeUtc(path) >= item.UpdatedUtc)
            {
                return false;
            }

            WorkshopClient.DownloadFile(item.PreviewUrl, path);
            return true;
        }
    }

    /// <summary>Strips Steam BBCode ([b], [url=...], [list], [h1]...) down to readable text.</summary>
    public static class BbCode
    {
        private static readonly Regex UrlWithText = new Regex(@"\[url=([^\]]+)\](.*?)\[/url\]", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex Headings = new Regex(@"\[/?h[1-3]\]", RegexOptions.IgnoreCase);
        private static readonly Regex ListItem = new Regex(@"\[\*\]\s*", RegexOptions.IgnoreCase);
        private static readonly Regex Images = new Regex(@"\[img\].*?\[/img\]", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex Tags = new Regex(@"\[/?[a-z0-9]+(=[^\]]*)?\]", RegexOptions.IgnoreCase);
        private static readonly Regex Blank = new Regex(@"\n{3,}");

        public static string ToPlainText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string result = text.Replace("\r\n", "\n").Replace('\r', '\n');
            result = Images.Replace(result, string.Empty);
            result = UrlWithText.Replace(result, match =>
            {
                string url = match.Groups[1].Value.Trim('"', '\'', ' ');
                string label = match.Groups[2].Value.Trim();
                return label.Length == 0 || label == url ? url : label + " (" + url + ")";
            });
            result = Headings.Replace(result, "\n");
            result = ListItem.Replace(result, "\n• ");
            result = Tags.Replace(result, string.Empty);
            result = WebUtilityDecode(result);
            result = Blank.Replace(result, "\n\n");
            return result.Trim();
        }

        private static string WebUtilityDecode(string text)
        {
            return WebUtility.HtmlDecode(text);
        }
    }
}

using System.Collections;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace OutOfPocket
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "chiharul.OutOfPocket";
        public const string Name = "OutOfPocket";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<int> Wildness;
        internal static ConfigEntry<float> Interval;
        internal static ConfigEntry<float> TypingSpeed;
        internal static ConfigEntry<int> MaxWords;
        internal static ConfigEntry<bool> KeepItClean;
        internal static ConfigEntry<string> ApiUrl;
        internal static ConfigEntry<string> Model;

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind("General", "Enabled", true,
                "Turn the random messages on or off.");
            Wildness = Config.Bind("General", "Wildness", 6,
                new ConfigDescription("How unhinged the messages are. 1 = slightly odd, 10 = reality is melting.",
                    new AcceptableValueRange<int>(1, 10)));
            Interval = Config.Bind("General", "Interval (seconds)", 60f,
                new ConfigDescription("Seconds between each message.",
                    new AcceptableValueRange<float>(10f, 600f), "REPOConfigStep=5"));
            TypingSpeed = Config.Bind("General", "Typing Speed", 0.5f,
                new ConfigDescription("Typing speed of the message. The game's own scripted lines use 0.25 to 0.5.",
                    new AcceptableValueRange<float>(0.1f, 2f), "REPOConfigStep=0.05"));
            MaxWords = Config.Bind("General", "Max Words", 20,
                new ConfigDescription("Longest a message can be.",
                    new AcceptableValueRange<int>(5, 40)));
            KeepItClean = Config.Bind("General", "Keep It Clean", true,
                "Ask the model to keep messages free of swearing and adult content.");
            ApiUrl = Config.Bind("LM Studio", "API URL", "http://127.0.0.1:1234/v1/chat/completions",
                "LM Studio's chat completions endpoint. Edit this in Gale's config editor.");
            Model = Config.Bind("LM Studio", "Model", "",
                "Model id to use. Leave empty for whatever model LM Studio has loaded. Edit this in Gale's config editor.");

            // R.E.P.O. can destroy the BepInEx manager object, so the timer lives on its own object.
            var go = new GameObject("OutOfPocket.Runner");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            go.AddComponent<Runner>();

            Log.LogInfo($"{Name} {Version} loaded.");
        }
    }

    internal class Runner : MonoBehaviour
    {
        private static readonly string[] Seeds =
        {
            "pigeons", "tax law", "your left sock", "medieval peasants", "microwaves", "the moon",
            "raccoons", "flat-pack furniture", "ancient Rome", "cheese", "dentists", "the ocean floor",
            "printers", "geese", "spreadsheets", "haunted vending machines", "frogs", "elevators",
            "grandmas", "the concept of Tuesday", "traffic cones", "soup", "lighthouses", "crabs",
            "the truck", "the shop", "extraction points", "loot that is definitely cursed", "the duck",
        };

        // Index = wildness - 1.
        private static readonly string[] Vibes =
        {
            "a slightly odd remark, like a coworker who had one coffee too many",
            "a quirky observation that is a little off",
            "a strange non sequitur, like a sentence overheard on a bus",
            "a weird confession nobody asked for",
            "a completely out-of-pocket statement delivered with total confidence",
            "an unhinged hot take that makes everyone stop and stare",
            "a chaotic, deranged declaration that sounds like a threat but is about something harmless",
            "a feral, nonsensical proclamation from a robot whose circuits are frying",
            "a cosmic-horror shower thought mixing the mundane with the incomprehensible",
            "pure glitching madness, as if reality itself is buffering, but still one readable sentence",
        };

        private float _timer;
        private bool _isBusy;
        private string _lastError;

        private void Start() => _timer = Plugin.Interval.Value;

        private void Update()
        {
            if (!Plugin.Enabled.Value || _isBusy) return;

            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = Plugin.Interval.Value;

            if (!CanSpeak()) return;
            StartCoroutine(Blurt());
        }

        private static bool CanSpeak()
        {
            if (ChatManager.instance == null || PlayerAvatar.instance == null) return false;
            return SemiFunc.RunIsLevel() || SemiFunc.RunIsShop() || SemiFunc.RunIsLobby();
        }

        private IEnumerator Blurt()
        {
            _isBusy = true;
            try
            {
                int wild = Mathf.Clamp(Plugin.Wildness.Value, 1, 10);
                string system =
                    "You are a small robot in a co-op horror game who blurts out ONE random sentence, unprompted, as a running gag. " +
                    $"Style: {Vibes[wild - 1]}. " +
                    $"No preamble, no quotes, no hashtags, no emojis, no explanation. Under {Plugin.MaxWords.Value} words." +
                    (Plugin.KeepItClean.Value ? " Keep it clean: no swearing, nothing sexual." : "");
                string user = $"Say something random. Loosely inspired by: {Seeds[Random.Range(0, Seeds.Length)]}.";

                var body = new JObject
                {
                    ["messages"] = new JArray
                    {
                        new JObject { ["role"] = "system", ["content"] = system },
                        new JObject { ["role"] = "user", ["content"] = user },
                    },
                    ["temperature"] = 0.6 + wild * 0.1,
                    ["max_tokens"] = 120,
                    ["stream"] = false,
                };
                if (!string.IsNullOrWhiteSpace(Plugin.Model.Value)) body["model"] = Plugin.Model.Value.Trim();

                using (var req = new UnityWebRequest(Plugin.ApiUrl.Value, "POST"))
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Formatting.None)));
                    req.downloadHandler = new DownloadHandlerBuffer();
                    req.SetRequestHeader("Content-Type", "application/json");
                    req.timeout = 60;

                    yield return req.SendWebRequest();

                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        string err = $"Couldn't reach LM Studio at {Plugin.ApiUrl.Value}: {req.error}";
                        if (err != _lastError) Plugin.Log.LogWarning(err);
                        _lastError = err;
                        yield break;
                    }
                    _lastError = null;

                    string text = Clean(JObject.Parse(req.downloadHandler.text)
                        .SelectToken("choices[0].message.content")?.ToString());
                    if (string.IsNullOrEmpty(text) || !CanSpeak()) yield break;

                    Plugin.Log.LogInfo($"Blurting: {text}");
                    Say(text);
                }
            }
            finally
            {
                _isBusy = false;
            }
        }

        private static string Clean(string text)
        {
            if (text == null) return null;
            // Drop reasoning blocks some local models emit.
            int end = text.LastIndexOf("</think>");
            if (end >= 0) text = text.Substring(end + "</think>".Length);
            text = text.Replace('\n', ' ').Trim().Trim('"', '\'', '“', '”').Trim();
            // The chat box has a length limit.
            if (text.Length > 120) text = text.Substring(0, 120);
            return text;
        }

        private static void Say(string text)
        {
            // The same "possessed" chat the love potion uses: your robot types it out and says it aloud for everyone.
            ChatManager.instance.PossessChat(
                ChatManager.PossessChatID.LovePotion,
                text,
                Plugin.TypingSpeed.Value,
                new Color(1f, 0.35f, 0.85f));
        }
    }
}

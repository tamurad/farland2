using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Farland.Presentation
{
    // The player's data lives only in the database (see CLAUDE.md). This session signs
    // in, reads the whole state with load(), and sends one command per action through
    // a queue. Each command keeps its operation ID and revision across retries, so the
    // server answers a repeat with the first result instead of applying it twice.
    // The device stores only the sign-in tokens.
    public sealed class CloudSession : MonoBehaviour
    {
        [Serializable]
        sealed class Config
        {
            public string projectUrl,
                publishableKey;
        }

        [Serializable]
        sealed class AuthReply
        {
            public string access_token,
                refresh_token;
            public int expires_in;
        }

        [Serializable]
        sealed class Revision
        {
            public long revision;
        }

        [Serializable]
        sealed class ApiError
        {
            public string message;
        }

        sealed class Command
        {
            public string Function,
                Fields,
                Operation;
            public long? Rev;
            public Action<string> Done;
        }

        const string AccessKey = "Farland.Auth.Access",
            RefreshKey = "Farland.Auth.Refresh";
        const int Attempts = 4;

        static CloudSession instance;

        // Off in batch tests, which play against an in-memory inventory instead.
        public static CloudSession Active => instance;

        public static CloudSession Start()
        {
            if (instance)
                return instance;
            var host = new GameObject("CloudSession");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<CloudSession>();
            return instance;
        }

#if UNITY_EDITOR
        // The batch-only adapter replays JSON from a transaction that was rolled back.
        // It cannot authenticate, persist tokens or send anything over the network.
        Func<string, string, string> replay;

        public static CloudSession BeginReplay(
            CloudState initial,
            Func<string, string, string> transport
        )
        {
            if (!Application.isBatchMode || instance || transport == null)
                throw new InvalidOperationException("Replay requires an isolated test");
            var s = Start();
            s.replay = transport;
            s.State = initial;
            s.CurrentRevision = initial.revision;
            return s;
        }

        public void EndReplay()
        {
            if (replay == null)
                throw new InvalidOperationException();
            instance = null;
            Destroy(gameObject);
        }
#endif

        Config config;
        string accessToken,
            refreshToken;
        float expiresAt;
        readonly Queue<Command> queue = new();
        bool sending;

        public CloudState State { get; private set; }
        public long CurrentRevision { get; private set; }

        // The last failure the player should see, or null.
        public string Problem { get; private set; }

        // The server refused the stored sign-in. Its character may still exist, so only the
        // player may replace it, by starting a new game (StartOver).
        public bool SignInLost { get; private set; }

        // Raised after the server refused a command or disagreed with the device's
        // view. The new state replaces everything the device shows.
        public event Action<CloudState> Replaced;

        // Raised whenever the queue is empty and the state was read again. Carries what
        // the server's clock moves, such as stamina.
        public event Action<CloudState> Synced;

        // The device's own view after its last command, compared with load(). null while the
        // device shows no character, or one that is about to be replaced.
        public Func<string> LocalFingerprint;

        public bool Busy => sending || queue.Count > 0;

        void Awake()
        {
            var text = Resources.Load<TextAsset>("CloudConfig");
            config = text ? JsonUtility.FromJson<Config>(text.text) : null;
            if (config == null || string.IsNullOrEmpty(config.projectUrl))
                throw new InvalidOperationException("Resources/CloudConfig.json is missing.");
            config.projectUrl = config.projectUrl.Trim().TrimEnd('/');
            accessToken = PlayerPrefs.GetString(AccessKey, "");
            refreshToken = PlayerPrefs.GetString(RefreshKey, "");
        }

        void OnDestroy()
        {
            if (instance == this)
                instance = null;
        }

        // Sign in (or keep the session) and read the player's state. state is null for
        // an account that has never registered.
        public IEnumerator Open(Action<bool> done)
        {
            Problem = null;
            bool ok = false;
            yield return EnsureSession(r => ok = r);
            if (!ok)
            {
                done(false);
                yield break;
            }
            yield return Load(r => ok = r);
            done(ok);
        }

        public IEnumerator Load(Action<bool> done)
        {
            string body = null,
                error = null;
            yield return Post("rest/v1/rpc/load", "{}", true, (b, e) => (body, error) = (b, e));
            if (error != null)
            {
                Problem = error;
                done(false);
                yield break;
            }
            State =
                string.IsNullOrEmpty(body) || body.Trim() == "null"
                    ? null
                    : JsonUtility.FromJson<CloudState>(body);
            CurrentRevision = State?.revision ?? 0;
            done(true);
        }

        // Read-only pages never advance a revision or submit a player snapshot.
        public IEnumerator Read(string name, Action<string> done)
        {
            if (name is not ("atlas" or "collection" or "market" or "bestiary"))
                throw new ArgumentException("Unknown directory", nameof(name));
            while (Busy)
                yield return null;
            yield return Post(
                "rest/v1/rpc/" + name,
                "{}",
                true,
                (body, error) =>
                {
                    if (error != null)
                        Problem = error;
                    done(error == null ? body : null);
                }
            );
        }

        public IEnumerator Transact(string name, string fields, Action<string> done)
        {
            string reply = null;
            Send(name, fields, body => reply = body);
            while (Busy)
                yield return null;
            done(reply);
        }

        // Queue a command. fields is the JSON body without op_id and rev, e.g.
        // "\"item_id\":\"knife\"". done receives the server's reply, or null if refused.
        public void Send(string function, string fields = "", Action<string> done = null)
        {
            queue.Enqueue(
                new Command
                {
                    Function = function,
                    Fields = fields,
                    Operation = Guid.NewGuid().ToString(),
                    Done = done,
                }
            );
            if (!sending)
                StartCoroutine(Drain());
        }

        // Read the state again without a command. Skipped while commands are in flight,
        // because they end with a read of their own.
        public void Refresh(Action done = null)
        {
            if (!sending)
                StartCoroutine(Reread(done));
        }

        IEnumerator Reread(Action done)
        {
            yield return Drain();
            done?.Invoke();
        }

        IEnumerator Drain()
        {
            sending = true;
            bool refused = false;
            while (queue.Count > 0)
            {
                var command = queue.Peek();
                command.Rev ??= CurrentRevision;
                string json =
                    $"{{\"op_id\":\"{command.Operation}\",\"rev\":{command.Rev.Value.ToString(CultureInfo.InvariantCulture)}"
                    + (string.IsNullOrEmpty(command.Fields) ? "" : "," + command.Fields)
                    + "}";
                string body = null,
                    error = null;
                yield return Post(
                    "rest/v1/rpc/" + command.Function,
                    json,
                    true,
                    (b, e) => (body, error) = (b, e)
                );
                queue.Dequeue();
                if (error != null)
                {
                    Debug.LogWarning($"[Cloud] {command.Function} refused: {error}");
                    command.Done?.Invoke(null);
                    // Later commands were based on the refused one. Drop them and
                    // show the server's state instead.
                    while (queue.Count > 0)
                        queue.Dequeue().Done?.Invoke(null);
                    refused = true;
                    break;
                }
                var reply = JsonUtility.FromJson<Revision>(body);
                if (reply != null && reply.revision > 0)
                    CurrentRevision = reply.revision;
                command.Done?.Invoke(body);
            }
            // Check the device's view against the database once the queue is empty.
            bool ok = false;
            yield return Load(r => ok = r);
            sending = false;
            // More commands arrived meanwhile: the view includes them, so check later.
            if (queue.Count > 0)
            {
                StartCoroutine(Drain());
                yield break;
            }
            if (!ok)
                yield break;
            if (State != null)
                Synced?.Invoke(State);
            string local = LocalFingerprint?.Invoke();
            string remote = State == null ? null : TownInventory.FromCloud(State).Fingerprint();
            if (!refused && local == null)
                yield break;
            if (refused || local != remote)
            {
                if (!refused)
                    Debug.LogWarning(
                        $"[Cloud] Replaced the device's view.\nlocal  {local}\nserver {remote}"
                    );
                Replaced?.Invoke(State);
            }
        }

        // A new game over an existing character starts a new anonymous account. The old
        // record stays on the server, out of the device's reach.
        public IEnumerator StartOver(Action<bool> done)
        {
            accessToken = refreshToken = "";
            expiresAt = 0;
            SignInLost = false;
            PlayerPrefs.DeleteKey(AccessKey);
            PlayerPrefs.DeleteKey(RefreshKey);
            State = null;
            CurrentRevision = 0;
            bool ok = false;
            yield return EnsureSession(r => ok = r);
            done(ok);
        }

        IEnumerator EnsureSession(Action<bool> done)
        {
            if (!string.IsNullOrEmpty(accessToken) && Time.realtimeSinceStartup < expiresAt - 60)
            {
                done(true);
                yield break;
            }
            string body = null,
                error = null;
            if (!string.IsNullOrEmpty(refreshToken))
            {
                yield return Post(
                    "auth/v1/token?grant_type=refresh_token",
                    $"{{\"refresh_token\":{Quote(refreshToken)}}}",
                    false,
                    (b, e) => (body, error) = (b, e)
                );
                if (error == null && Accept(body))
                {
                    done(true);
                    yield break;
                }
                // Never fall through to a new account here: that would silently abandon the
                // player's character. Keep the token, also after a network failure.
                Problem = error ?? "サインインに失敗しました。";
                SignInLost =
                    error != null
                    && (
                        error.StartsWith("HTTP 400", StringComparison.Ordinal)
                        || error.StartsWith("HTTP 401", StringComparison.Ordinal)
                        || error.StartsWith("HTTP 403", StringComparison.Ordinal)
                    );
                done(false);
                yield break;
            }
            // New players sign up anonymously, as in the previous game.
            yield return Post("auth/v1/signup", "{}", false, (b, e) => (body, error) = (b, e));
            if (error != null || !Accept(body))
            {
                Problem = error ?? "サインインに失敗しました。";
                done(false);
                yield break;
            }
            done(true);
        }

        bool Accept(string body)
        {
            var reply = JsonUtility.FromJson<AuthReply>(body);
            if (reply == null || string.IsNullOrEmpty(reply.access_token))
                return false;
            SignInLost = false;
            accessToken = reply.access_token;
            refreshToken = reply.refresh_token ?? "";
            expiresAt = Time.realtimeSinceStartup + Math.Max(60, reply.expires_in);
            PlayerPrefs.SetString(AccessKey, accessToken);
            PlayerPrefs.SetString(RefreshKey, refreshToken);
            PlayerPrefs.Save();
            return true;
        }

        // Account linking is initiated only by the player's explicit send action.
        public IEnumerator LinkEmail(string email, Action<bool> done)
        {
            yield return Post(
                "auth/v1/user",
                "{\"email\":" + Quote(email) + "}",
                true,
                (_, error) => done(error == null),
                "PUT"
            );
        }

        // Retries network failures and server errors with the same body. A refusal
        // (4xx) is final and returns the server's message.
        IEnumerator Post(
            string path,
            string json,
            bool signedIn,
            Action<string, string> done,
            string method = "POST"
        )
        {
#if UNITY_EDITOR
            if (replay != null)
            {
                yield return null;
                string response = replay(path, json);
                done(response, response == null ? "Interrupted test request" : null);
                yield break;
            }
#endif
            string lastError = null;
            for (int attempt = 0; attempt < (method == "PUT" ? 1 : Attempts); attempt++)
            {
                if (signedIn)
                {
                    bool ok = false;
                    yield return EnsureSession(r => ok = r);
                    if (!ok)
                    {
                        done(null, Problem);
                        yield break;
                    }
                }
                using var request = new UnityWebRequest($"{config.projectUrl}/{path}", method)
                {
                    uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                    downloadHandler = new DownloadHandlerBuffer(),
                    timeout = 15,
                };
                request.SetRequestHeader("apikey", config.publishableKey);
                request.SetRequestHeader(
                    "Authorization",
                    "Bearer " + (signedIn ? accessToken : config.publishableKey)
                );
                request.SetRequestHeader("Content-Type", "application/json");
                yield return request.SendWebRequest();
                long status = request.responseCode;
                string text = request.downloadHandler.text;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    done(text, null);
                    yield break;
                }
                if (status == 401 && signedIn)
                {
                    accessToken = "";
                    continue;
                }
                if (status is >= 400 and < 500)
                {
                    var api = string.IsNullOrEmpty(text)
                        ? null
                        : JsonUtility.FromJson<ApiError>(text);
                    done(null, $"HTTP {status} {api?.message ?? text}");
                    yield break;
                }
                lastError = string.IsNullOrEmpty(request.error) ? $"HTTP {status}" : request.error;
                yield return new WaitForSecondsRealtime(0.5f * (1 << attempt));
            }
            done(null, lastError ?? "通信に失敗しました。");
        }

        public static string Quote(string value)
        {
            if (value == null)
                return "null";
            var text = new StringBuilder("\"");
            foreach (char c in value)
                text.Append(
                    c switch
                    {
                        '"' => "\\\"",
                        '\\' => "\\\\",
                        '\n' => "\\n",
                        '\r' => "\\r",
                        '\t' => "\\t",
                        < ' ' => $"\\u{(int)c:x4}",
                        _ => c.ToString(),
                    }
                );
            return text.Append('"').ToString();
        }
    }
}

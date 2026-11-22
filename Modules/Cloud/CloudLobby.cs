using AmongUs.Data;
using InnerNet;
using System;
using System.Collections;
using System.Text;
using System.Text.Json;
using UnityEngine.Networking;

namespace TONE;

internal class CloudLobby
{
    private const int LobbyReportInterval = 30;
    private const int LobbyShareJoinDelaySeconds = 5;
    private static long LobbyShareReadyTimestamp;
    private static int? SharedLobbyGameId;
    private static int LobbyShareSession;
    private static bool LobbyManuallyShared;
    private static bool LobbyShared;
    private static bool LobbyShareFailureNotified;
    private static long LastRepotTimeStamp;
    private static UnityWebRequest LobbyReportRequest;

    private sealed class LobbyReport
    {
        public string RoomCode { get; set; }
        public int GameId { get; set; }
        public string Version { get; set; }
        public int PlayerCount { get; set; }
        public int MaxPlayer { get; set; }
        public string Language { get; set; }
        public string Server { get; set; }
        public string HostName { get; set; }
        public string LobbyStatus { get; set; }
    }

    private static bool CanReportLobby => AmongUsClient.Instance && AmongUsClient.Instance.AmHost && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame
        && AmongUsClient.Instance.GameState is InnerNetClient.GameStates.Joined or InnerNetClient.GameStates.Started or InnerNetClient.GameStates.Ended;

    public static void OnGameJoined()
    {
        ResetLobbySharing();
        LobbyShareReadyTimestamp = Utils.TimeStamp + LobbyShareJoinDelaySeconds;
    }

    public static void ResetLobbySharing()
    {
        LobbyShareSession++;
        LobbyReportRequest?.Abort();
        LobbyReportRequest = null;
        SharedLobbyGameId = null;
        LobbyManuallyShared = false;
        LobbyShared = false;
        LobbyShareFailureNotified = false;
        LastRepotTimeStamp = 0;
    }

    public static void UpdateLobbySharing(long nowTime)
    {
        if (!CanReportLobby)
        {
            if (SharedLobbyGameId.HasValue) ResetLobbySharing();
            return;
        }

        if (!LobbyManuallyShared && !Options.ShareLobby.GetBool())
        {
            if (SharedLobbyGameId.HasValue) ResetLobbySharing();
            return;
        }

        if (LobbyReportRequest == null && nowTime >= LobbyShareReadyTimestamp && nowTime >= LastRepotTimeStamp + LobbyReportInterval)
            ShareLobby();
    }

    public static bool ShareLobby(bool command = false)
    {
        if (!CanReportLobby || (command && !GameStates.IsLobby))
        {
            return false;
        }

        if (AmongUsClient.Instance.GameId == 32)
        {
            return false;
        }

        if (SharedLobbyGameId != AmongUsClient.Instance.GameId)
        {
            ResetLobbySharing();
            SharedLobbyGameId = AmongUsClient.Instance.GameId;
        }

        if (!command && !LobbyManuallyShared)
        {
            if (!Options.ShareLobby.GetBool()) return false;
            // The minimum only gates the first share. Keep an already listed room alive when players leave.
            if (!LobbyShared && (!GameStates.IsLobby || !GameData.Instance || GameData.Instance.PlayerCount < Options.ShareLobbyMinPlayer.GetInt())) return false;
        }

        if (LobbyReportRequest != null || Utils.TimeStamp < LobbyShareReadyTimestamp || Utils.TimeStamp < LastRepotTimeStamp + LobbyReportInterval)
        {
            if (command && PlayerControl.LocalPlayer)
                Utils.SendMessage(Translator.GetString("WaitUpload"), PlayerControl.LocalPlayer.PlayerId);
            return false;
        }

        if (command) LobbyManuallyShared = true;
        LastRepotTimeStamp = Utils.TimeStamp;
        UnityWebRequest request = null;
        try
        {
            // Read on every report so EOS credential refreshes are picked up automatically.
            var token = EOSManager.Instance?.UserIDToken;
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            var gameOptions = GameOptionsManager.Instance?.CurrentGameOptions;
            var region = ServerManager.Instance?.CurrentRegion;
            if (!GameData.Instance || gameOptions == null || region == null || !TranslationController.Instance)
            {
                return false;
            }

            var body = new LobbyReport
            {
                // Derive the code from GameId, never from the text hidden by streamer mode.
                RoomCode = GameCode.IntToGameName(AmongUsClient.Instance.GameId),
                GameId = AmongUsClient.Instance.GameId,
                Version = $"{Main.ModName} {Main.PluginDisplayVersion}",
                PlayerCount = PlayerControl.AllPlayerControls.Count,
                MaxPlayer = gameOptions.MaxPlayers,
                Language = TranslationController.Instance.Languages[Translator.GetUserTrueLang()].Name,
                Server = Utils.GetRegionName().RemoveHtmlTags(),
                HostName = DataManager.Player.Customization.Name,
                LobbyStatus = GameStates.IsLobby ? "房间中" : "进行中"
            };

            request = new UnityWebRequest("https://tone2.top/rooms", "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body))),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = 10,
                redirectLimit = 0
            };
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            LobbyReportRequest = request;
            var operation = request.SendWebRequest();
            Main.Instance.StartCoroutine(WaitForLobbyReport(request, operation, LobbyShareSession, command));
            return true;
        }
        catch (Exception e)
        {
            LobbyReportRequest = null;
            request?.Dispose();
            Logger.Warn($"Lobby report could not be sent ({e.GetType().Name}).", "ShareLobby");
            return false;
        }
    }

    private static IEnumerator WaitForLobbyReport(UnityWebRequest request, UnityWebRequestAsyncOperation operation, int session, bool command)
    {
        try
        {
            yield return operation;
            if (session != LobbyShareSession || !CanReportLobby || SharedLobbyGameId != AmongUsClient.Instance.GameId) yield break;

            if (request.result != UnityWebRequest.Result.Success || !LobbyReportSucceeded(request.downloadHandler.text))
            {
                // Do not log credentials or the response body.
                Logger.Warn($"Lobby report failed (HTTP {request.responseCode}, {request.result}).", "ShareLobby");
                if (!string.IsNullOrEmpty(request.error))
                {
                    NotifyLobbyShareFailure(request.error, command);
                }
                yield break;
            }

            if (!LobbyShared && PlayerControl.LocalPlayer)
                Utils.SendMessage(Translator.GetString("Message.LobbyShared"), PlayerControl.LocalPlayer.PlayerId);
            LobbyShared = true;
            LobbyShareFailureNotified = false;
        }
        finally
        {
            request.Dispose();
            if (ReferenceEquals(LobbyReportRequest, request)) LobbyReportRequest = null;
        }
    }

    private static bool LobbyReportSucceeded(string response)
    {
        if (string.IsNullOrWhiteSpace(response)) return false;
        try
        {
            using var json = JsonDocument.Parse(response);
            return json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty("success", out var success)
                && success.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void NotifyLobbyShareFailure(string reason, bool command)
    {
        if ((command || !LobbyShareFailureNotified) && PlayerControl.LocalPlayer)
            Utils.SendMessage(string.Format(Translator.GetString("Message.LobbyShareFailed"), reason), PlayerControl.LocalPlayer.PlayerId);
        LobbyShareFailureNotified = true;
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    private static class LobbySharingUpdatePatch
    {
        public static void Postfix(PlayerControl __instance)
        {
            if (__instance.AmOwner) UpdateLobbySharing(Utils.TimeStamp);
        }
    }
}

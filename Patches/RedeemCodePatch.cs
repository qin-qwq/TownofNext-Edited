using System;
using System.Collections;
using System.Text;
using AmongUs.Data;
using Assets.InnerNet;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace TONE.Patches;

[HarmonyPatch(typeof(RedeemCode), nameof(RedeemCode.TryRedeemCode))]
internal static class TryRedeemCodePatch
{
    public static bool Prefix(RedeemCode __instance)
    {
        var text = __instance.redeemCodeField.outputText.text;

        if (string.IsNullOrEmpty(text) || text.Length < 14 || __instance.loading)
            return false;

        if (text == "AmongUsTONE666")
        {
            Main.Instance.StartCoroutine(CoRedeemCodeSpecial(__instance));
            return false;
        }
        
        if (text.StartsWith("TONE"))
        {
            Main.Instance.StartCoroutine(CoRedeemCodeTONE(__instance, text));
            return false;
        }

        return true;
    }

    public static IEnumerator CoRedeemCodeSpecial(RedeemCode __instance)
    {
        __instance.loading = true;
        __instance.redeemCodeButton.SetButtonEnableState(false);
        __instance.StartIcon();

        yield return new WaitForSecondsRealtime(1f);

        __instance.loading = false;
        __instance.StopIcon();

        var rd = IRandom.Instance;
        int c = rd.Next(1, 6);
        var id = "";
        switch (c)
        {
            case 1:
                id = HatManager.Instance.allHats[rd.Next(1, HatManager.Instance.allHats.Length)].ProdId;
                break;
            case 2:
                id = HatManager.Instance.allSkins[rd.Next(1, HatManager.Instance.allSkins.Length)].ProdId;
                break;
            case 3: 
                id = HatManager.Instance.allVisors[rd.Next(1, HatManager.Instance.allVisors.Length)].ProdId;
                break;
            case 4:
                id = HatManager.Instance.allPets[rd.Next(1, HatManager.Instance.allPets.Length)].ProdId;
                break;
            case 5:
                id = HatManager.Instance.allNamePlates[rd.Next(1, HatManager.Instance.allNamePlates.Length)].ProdId;
                break;
        }

        var cosmetic = Utils.GetCosmetic(id);
        if (cosmetic)
        {
            __instance.cosmeticPopup.gameObject.SetActive(true);
            __instance.cosmeticPopup.SetRedeemablePopup(cosmetic, true);
            __instance.redeemCodeField.ResetField();
            __instance.UpdateRedeemButton();
        }
    }

    public static IEnumerator CoRedeemCodeTONE(RedeemCode __instance, string code)
    {
        __instance.loading = true;
        __instance.redeemCodeButton.SetButtonEnableState(false);
        __instance.StartIcon();
        string redeemCode = "https://api.tone2.top/redeem-code";
        string s = JsonConvert.SerializeObject(RedeemCode.RedeemCostRequest.RedeemCodeCosmetic(code));
        UnityWebRequest request = UnityWebRequest.PostWwwForm(redeemCode, s);
        request.SetRequestHeader("Content-Type", "application/vnd.api+json");
        request.SetRequestHeader("Accept", "application/vnd.api+json");
        request.timeout = 60;
        if (string.IsNullOrEmpty(DestroyableSingleton<EOSManager>.Instance.UserIDToken))
        {
            Logger.Error("Cannot make friend list request, UserIDToken does not exist", "Redeem Code");
        }
        else
        {
            request.SetRequestHeader("Authorization", "Bearer " + DestroyableSingleton<EOSManager>.Instance.UserIDToken);
            UploadHandlerRaw uploadHandlerRaw = new(Encoding.ASCII.GetBytes(s))
            {
                contentType = "application/vnd.api+json"
            };
            request.uploadHandler = uploadHandlerRaw;
            yield return request.SendWebRequest();
            Logger.Info($"POST Redeem code info {request.responseCode}", "Redeem Code");
            string str1 = string.Empty;
            if (!HttpUtils.IsSuccess(request.responseCode))
            {
                __instance.loading = false;
                __instance.StopIcon();
                if (request.error == "Request timeout")
                    DestroyableSingleton<DisconnectPopup>.Instance.ShowCustom(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.ErrorClientTimeoutConsole));
                else if (request.downloadHandler != null)
                {
                    str1 = request.downloadHandler.text;
                    Response<RedeemCode.RedeemCodeResponse> response = JsonConvert.DeserializeObject<Response<RedeemCode.RedeemCodeResponse>>(str1);
                    if (response?.Errors != null && response != null && response.Errors.Length != 0)
                    {
                        switch (response.Errors[0].Detail)
                        {
                            case 1300:
                                DestroyableSingleton<DisconnectPopup>.Instance.ShowCustom(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.CodeErrorLabel));
                                break;
                            case 3200:
                            case 3201:
                                DestroyableSingleton<DisconnectPopup>.Instance.ShowCustom(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.CodeAlreadyRedeemedLabel));
                                break;
                            default:
                                DestroyableSingleton<DisconnectPopup>.Instance.ShowCustom(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.NetworkError));
                                break;
                        }
                    }
                    else
                        DestroyableSingleton<DisconnectPopup>.Instance.ShowCustom(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.NetworkError));
                }
                else
                    DestroyableSingleton<DisconnectPopup>.Instance.ShowCustom(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.ErrorClientTimeoutConsole));
                __instance.UpdateRedeemButton();
                Logger.Info($"POST ERROR {request.responseCode}", "Redeem Code");
                Logger.Info("POST Body " + str1, "Redeem Code");
            }
            else
            {
                __instance.loading = false;
                __instance.StopIcon();
                if (request.downloadHandler != null)
                {
                    str1 = request.downloadHandler.text;
                    Response<RedeemCode.RedeemCodeResponse> response = JsonConvert.DeserializeObject<Response<RedeemCode.RedeemCodeResponse>>(str1);
                    if (response != null)
                    {
                        string itemId = response.Data.Attributes.ItemId;
                        int startIndex = itemId.LastIndexOf("/", StringComparison.Ordinal) + 1;
                        string str2 = itemId.Substring(startIndex, itemId.Length - startIndex);
                        DataManager.Player.Purchases.SetPurchased(str2);
                        CosmeticData cosmetic = __instance.GetCosmetic(str2);
                        if (cosmetic)
                        {
                            __instance.cosmeticPopup.gameObject.SetActive(true);
                            __instance.cosmeticPopup.SetRedeemablePopup(cosmetic, true);
                            __instance.redeemCodeField.ResetField();
                            __instance.UpdateRedeemButton();

                            yield return dbConnect.GetRoleTable();
                        }
                        else
                            Logger.Error("Couldn't find cosmetic " + str2, "Redeem Code");
                    }
                    else
                    {
                        Logger.Error("Redemption info was empty ", "Redeem Code");
                        DestroyableSingleton<DisconnectPopup>.Instance.ShowCustom(DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.NetworkError));
                    }
                }
                Logger.Info($"Redeem Code Success {request.responseCode}", "Redeem Code");
                Logger.Info("Redeem Code Body " + str1, "Redeem Code");
            }
        }
    }
}
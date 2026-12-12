using System;
using HarmonyLib;
using UnityEngine;

namespace PhoneDTMF;

[HarmonyPatch(typeof(StorePhoneClient), "GetCallDialog")]
internal static class PatchPhoneCallDialog
{
	internal static void Postfix(StorePhoneClient __instance, ref Dialogue __result)
	{
		try
		{
			if (DtmfApi.TryCreate(__instance, out var dialogue))
			{
				__result = dialogue;
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[phone_dtmf] GetCallDialog: " + ex.Message);
		}
	}
}

[HarmonyPatch(typeof(PhoneUIManager), "PressNumber")]
internal static class PatchPhonePressNumber
{
	internal static bool Prefix(int number)
	{
		try
		{
			if (!DtmfApi.HasActive)
			{
				return true;
			}
			if (DtmfApi.IsSpecialKey(number))
			{
				DtmfApi.HandleSpecialKey(number);
				return false;
			}
			if (number < 0)
			{
				return true;
			}
			if (number <= 9)
			{
				DtmfApi.Press(number);
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[phone_dtmf] PressNumber: " + ex.Message);
			return true;
		}
	}
}

[HarmonyPatch(typeof(PhoneUIManager), "OnPhoneDialogEnd")]
internal static class PatchPhoneEnd
{
	internal static void Prefix()
	{
		try
		{
			DtmfApi.Deactivate();
		}
		catch
		{
		}
	}
}

[HarmonyPatch(typeof(PhoneUIManager), "CloseUI")]
internal static class PatchPhoneClose
{
	internal static void Prefix()
	{
		try
		{
			DtmfApi.Deactivate();
		}
		catch
		{
		}
	}
}

public class ModEntry : IMod
{
	public void Init(ModManifest manifest)
	{
		try
		{
			GameObject pump = new GameObject("phone_dtmf_pump");
			UnityEngine.Object.DontDestroyOnLoad(pump);
			pump.AddComponent<DtmfPump>();
			Debug.Log("[phone_dtmf] loaded v" + ((manifest != null) ? manifest.ModVersion : "?"));
		}
		catch (Exception ex)
		{
			Debug.LogError("[phone_dtmf] init failed: " + ex);
		}
	}

	public void OnEnable()
	{
	}

	public void OnDisable()
	{
	}
}

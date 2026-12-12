using UnityEngine;

namespace PhoneDTMF;

internal sealed class DtmfPump : MonoBehaviour
{
	private void Update()
	{
		DtmfApi.Tick(Time.unscaledDeltaTime);
		try
		{
			if (!DtmfApi.HasActive || PhoneUIManager.Instance == null || PhoneUIManager.Instance.phonePanel == null || !PhoneUIManager.Instance.phonePanel.activeSelf)
			{
				return;
			}
			if (Input.GetKeyDown(KeyCode.KeypadMultiply))
			{
				DtmfApi.Backspace();
			}
			else if (Input.GetKeyDown(KeyCode.Hash))
			{
				DtmfApi.Confirm();
			}
		}
		catch
		{
		}
	}
}

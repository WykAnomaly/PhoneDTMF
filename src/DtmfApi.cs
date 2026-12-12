using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhoneDTMF;

/// <summary>可选：直接继承 Dialogue，把按键交给 OnCode。</summary>
public class DtmfDialogue : Dialogue
{
	public Action<string> OnCode;

	public DtmfDialogue()
	{
	}

	public DtmfDialogue(string speaker, string text, Action<string> onCode) : this()
	{
		SetText(speaker, text);
		OnCode = onCode;
	}

	public void HandleCode(string code)
	{
		OnCode?.Invoke(code);
	}
}

/// <summary>
/// 电话 DTMF 扩展点：注册“联系方式过滤 + 初始 Dialogue + 收到代码的回调”。
/// DTMF 只负责把玩家按下的数字原样交给回调；接续对话、改数值、挂断都由回调决定。
/// </summary>
public static class DtmfApi
{
	public sealed class Registration
	{
		public string Owner;
		public Func<StorePhoneClient, bool> Filter;
		public Func<StorePhoneClient, Dialogue> CreateDialogue;
		public Action<StorePhoneClient, string> OnCode;
	}

	private static readonly List<Registration> Registrations = new List<Registration>();

	private static Registration _active;

	private static StorePhoneClient _contact;

	private static readonly System.Text.StringBuilder Buffer = new System.Text.StringBuilder();

	private static float _remaining;

	private static int _backspaceKey = 10;

	private static int _confirmKey = 11;

	private static bool _keymapScanned;

	private static readonly HashSet<int> AttachedSpecialButtons = new HashSet<int>();

	private static float _lastSpecialTime = -1f;

	private static int _lastSpecialKey;

	public static StorePhoneClient CurrentContact => _contact;

	public static IReadOnlyList<Registration> Registered => Registrations;

	/// <summary>注册。onCode 收到原始代码字符串（如 "1"、"12"）；可自行拼接/记录。</summary>
	public static bool Register(string owner, Func<StorePhoneClient, bool> filter, Func<StorePhoneClient, Dialogue> createDialogue, Action<StorePhoneClient, string> onCode)
	{
		if (string.IsNullOrEmpty(owner) || createDialogue == null || onCode == null)
		{
			Debug.LogWarning("[phone_dtmf] Register rejected: owner/create/onCode required");
			return false;
		}
		if (Registrations.Exists(r => r.Owner == owner))
		{
			Debug.LogWarning("[phone_dtmf] duplicate owner: " + owner);
			return false;
		}
		Registrations.Add(new Registration
		{
			Owner = owner,
			Filter = filter,
			CreateDialogue = createDialogue,
			OnCode = onCode
		});
		Debug.Log("[phone_dtmf] register " + owner);
		return true;
	}

	public static void ClearOwner(string owner)
	{
		Registrations.RemoveAll(r => r.Owner == owner);
	}

	internal static bool TryCreate(StorePhoneClient contact, out Dialogue dialogue)
	{
		dialogue = null;
		_active = null;
		_contact = contact;
		Buffer.Length = 0;
		_remaining = 0f;
		_keymapScanned = false;
		foreach (Registration registration in Registrations)
		{
			if (registration.Filter == null || (contact != null && registration.Filter(contact)))
			{
				_active = registration;
				dialogue = registration.CreateDialogue(contact);
				if (dialogue != null)
				{
					return true;
				}
				_active = null;
				return false;
			}
		}
		return false;
	}

	internal static bool HasActive => _active != null;

	internal static void Deactivate()
	{
		_active = null;
		_contact = null;
		Buffer.Length = 0;
		_remaining = 0f;
	}

	internal static void Backspace()
	{
		if (_active == null || Buffer.Length == 0)
		{
			return;
		}
		Buffer.Length--;
		_remaining = 3f;
		Show(Buffer.Length > 0 ? ("输入：" + Buffer) : "输入：");
	}

	internal static void SpecialBackspace()
	{
		if (!HasActive)
		{
			return;
		}
		EnsureKeymap();
		if (Time.unscaledTime - _lastSpecialTime < 0.15f && _lastSpecialKey == _backspaceKey)
		{
			return;
		}
		_lastSpecialTime = Time.unscaledTime;
		_lastSpecialKey = _backspaceKey;
		Backspace();
	}

	internal static void SpecialConfirm()
	{
		if (!HasActive)
		{
			return;
		}
		EnsureKeymap();
		if (Time.unscaledTime - _lastSpecialTime < 0.15f && _lastSpecialKey == _confirmKey)
		{
			return;
		}
		_lastSpecialTime = Time.unscaledTime;
		_lastSpecialKey = _confirmKey;
		Confirm();
	}

	internal static void Confirm()
	{
		if (_active == null || Buffer.Length == 0)
		{
			return;
		}
		string code = Buffer.ToString();
		Buffer.Length = 0;
		_remaining = 0f;
		Handle(code);
	}

	internal static bool IsSpecialKey(int number)
	{
		EnsureKeymap();
		return number == _backspaceKey || number == _confirmKey;
	}

	internal static void HandleSpecialKey(int number)
	{
		EnsureKeymap();
		if (number == _backspaceKey)
		{
			SpecialBackspace();
		}
		else if (number == _confirmKey)
		{
			SpecialConfirm();
		}
	}

	private static void EnsureKeymap()
	{
		if (_keymapScanned)
		{
			return;
		}
		_keymapScanned = true;
		try
		{
			PhoneUIManager ui = PhoneUIManager.Instance;
			if (ui == null || ui.phonePanel == null)
			{
				return;
			}
			foreach (PhoneButton button in ui.phonePanel.GetComponentsInChildren<PhoneButton>(true))
			{
				if (button == null)
				{
					continue;
				}
				string label = LabelOf(button.gameObject);
				if (label == "*")
				{
					_backspaceKey = button.number;
				}
				else if (label == "#")
				{
					_confirmKey = button.number;
				}
			}
			foreach (UnityEngine.UI.Button button2 in ui.phonePanel.GetComponentsInChildren<UnityEngine.UI.Button>(true))
			{
				if (button2 == null)
				{
					continue;
				}
				string label2 = LabelOf(button2.gameObject);
				string name = (button2.gameObject != null) ? button2.gameObject.name.ToLowerInvariant() : "";
				bool isStar = (label2 == "*") || name.Contains("star") || name.Contains("asterisk") || name.Contains("multiply");
				bool isHash = (label2 == "#") || name.Contains("hash") || name.Contains("pound") || name.Contains("sharp");
				if (!isStar && !isHash)
				{
					continue;
				}
				int id = button2.GetInstanceID();
				if (!AttachedSpecialButtons.Add(id))
				{
					continue;
				}
				if (isStar)
				{
					button2.onClick.AddListener(delegate { SpecialBackspace(); });
				}
				else
				{
					button2.onClick.AddListener(delegate { SpecialConfirm(); });
				}
			}
			Debug.Log("[phone_dtmf] keys *=" + _backspaceKey + " #=" + _confirmKey + " attached=" + AttachedSpecialButtons.Count);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[phone_dtmf] keymap: " + ex.Message);
		}
	}

	private static string LabelOf(GameObject go)
	{
		try
		{
			if (go == null)
			{
				return "";
			}
			TMPro.TMP_Text tmp = go.GetComponentInChildren<TMPro.TMP_Text>(true);
			if (tmp != null)
			{
				return (tmp.text ?? "").Trim();
			}
			UnityEngine.UI.Text text = go.GetComponentInChildren<UnityEngine.UI.Text>(true);
			if (text != null)
			{
				return (text.text ?? "").Trim();
			}
		}
		catch
		{
		}
		return "";
	}

	internal static void Press(int digit)
	{
		if (_active == null || digit < 0 || digit > 9)
		{
			return;
		}
		Buffer.Append(digit);
		_remaining = 3f;
		Show("输入：" + Buffer);
	}

	internal static void Tick(float deltaTime)
	{
		if (_active == null || Buffer.Length == 0)
		{
			return;
		}
		_remaining -= deltaTime;
		if (_remaining <= 0f)
		{
			string code = Buffer.ToString();
			Buffer.Length = 0;
			_remaining = 0f;
			Handle(code);
		}
	}

	private static void Show(string text)
	{
		try
		{
			if (PhoneUIManager.Instance != null && PhoneUIManager.Instance.statusDisplay != null)
			{
				PhoneUIManager.Instance.statusDisplay.text = text;
			}
		}
		catch
		{
		}
	}

	internal static void Handle(string code)
	{
		if (_active == null)
		{
			return;
		}
		Dialogue current = DialoguePhoneUIManager.Instance?.currentDialog;
		if (current is DtmfDialogue dtmf)
		{
			dtmf.HandleCode(code);
			return;
		}
		try
		{
			_active.OnCode(_contact, code);
		}
		catch (Exception ex)
		{
			Debug.LogError("[phone_dtmf] handler " + _active.Owner + " failed for " + code + ": " + ex);
		}
	}
}

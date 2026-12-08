using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Content.InGame.UI.Misc
{
	/// <summary>
	/// 游戏内「隐私政策 / 服务条款」弹窗。
	/// 抖音小游戏跑在 WebGL 里，Application.OpenURL 没有浏览器窗口可跳，
	/// 所以在游戏内自带一个可滚动文本弹窗，全平台表现一致。
	/// </summary>
	public class LegalPopup : MonoBehaviour
	{
		private const string ContactMail = "support@devgame.me";
		private const string UpdateDate = "2026年12月3日";

		private static readonly string PrivacyText = @"《循光踏过险滩》非常重视您的个人信息保护。本政策说明我们如何收集、使用、存储和保护您的信息。

一、我们收集的信息
1. 设备信息：设备型号、操作系统版本、唯一设备标识符、屏幕分辨率、网络类型等，用于机型适配与保障运行稳定。
2. 游戏数据：游戏进度、关卡记录、道具与货币数量、音效音乐震动等设置项。这些数据默认仅保存在您的设备本地。
3. 广告相关信息：为向您展示广告，广告 SDK 可能收集设备标识符（如 OAID / IDFA）、IP 归属地、广告展示与点击记录。

二、我们如何使用信息
用于提供并维护游戏服务、保存游戏进度、适配设备性能、统计崩溃与异常、展示与结算广告、防范作弊以及保障账号与交易安全。

三、第三方服务
本游戏接入抖音开放平台能力与广告 SDK，用于登录、分享、广告投放与数据统计。第三方 SDK 会依据其自身的隐私政策处理相关信息，您可在对应平台查阅详情。

四、信息的共享与披露
我们不会向任何第三方出售您的个人信息。除以下情形外不会共享：获得您的明示同意；依据法律法规或监管机关的要求；为保护用户或公众的人身、财产安全所必需。

五、信息的存储与保护
本地游戏数据存储于您的设备，卸载游戏即被清除。我们采用合理的技术与管理措施保护信息安全，但互联网环境无法保证绝对安全。

六、未成年人保护
若您是未满 14 周岁的儿童，请在监护人的同意与陪同下使用本游戏。监护人如发现儿童未经同意提供了个人信息，可联系我们删除。

七、您的权利
您可在游戏设置中随时关闭音效、音乐与震动；可在抖音客户端「设置 - 隐私 - 广告与个性化推荐」中管理个性化广告；也可卸载游戏以清除本地数据。

八、政策的更新
我们可能适时更新本政策，更新后的内容将在游戏内公布，涉及重大变更时会以显著方式提示您。

九、联系我们
如对本政策有任何疑问、意见或投诉，请联系：" + ContactMail + @"

更新日期：" + UpdateDate;

		private static readonly string TermsText = @"欢迎使用《循光踏过险滩》（以下简称「本游戏」）。请您在使用前仔细阅读本条款，开始游戏即视为您已阅读并同意本条款的全部内容。

一、服务内容
本游戏向您提供休闲闯关游戏体验，包括关卡挑战、道具收集、进度记录等功能。我们可能不时增加、调整或停止部分功能。

二、使用规范
您承诺不利用本游戏从事违法违规活动，不通过外挂、脚本、修改客户端等方式获取不当利益，不干扰游戏正常运行，不倒卖游戏内道具或账号。

三、虚拟道具与付费
游戏内货币、道具、皮肤等虚拟物品仅限在本游戏内使用，不具有现实货币价值，不可兑换、转让或退款，法律另有规定的除外。如发生付费，价格与内容以支付页面展示为准。

四、知识产权
本游戏的程序、美术、音乐、文字及相关素材的知识产权归开发者或相应权利人所有，未经许可不得复制、传播、修改或用于商业用途。

五、免责声明
因网络状况、设备故障、系统维护、不可抗力或第三方服务中断导致的服务暂停或数据异常，我们将尽力恢复，但不承担由此产生的间接损失。请您妥善保管设备与账号信息。

六、服务变更与终止
我们有权根据运营需要变更或终止全部或部分服务。若您违反本条款，我们可限制或终止您使用本游戏。

七、未成年人
未成年人应在监护人的指导下使用本游戏，监护人应合理安排未成年人的游戏时间并引导理性消费。

八、条款更新
我们可能修订本条款，修订后的内容在游戏内公布后生效。若您继续使用本游戏，即视为接受修订后的条款。

九、法律适用与争议解决
本条款的订立、执行与解释适用中华人民共和国法律。因本条款产生的争议，双方应友好协商；协商不成的，可向开发者所在地有管辖权的人民法院提起诉讼。

十、联系我们
如对本条款有任何疑问，请联系：" + ContactMail + @"

更新日期：" + UpdateDate;

		private static LegalPopup _instance;

		private TMP_FontAsset _font;
		private TextMeshProUGUI _body;
		private ScrollRect _scroll;
		private RectTransform _content;
		private Image _privacyTabBg;
		private Image _termsTabBg;
		private TextMeshProUGUI _privacyTabLabel;
		private TextMeshProUGUI _termsTabLabel;

		private static readonly Color PanelColor = new Color(0.075f, 0.145f, 0.165f, 0.985f);
		private static readonly Color PanelEdge = new Color(0.32f, 0.70f, 0.73f, 0.9f);
		private static readonly Color TitleColor = new Color(0.96f, 0.94f, 0.85f, 1f);
		private static readonly Color BodyColor = new Color(0.84f, 0.90f, 0.89f, 1f);
		private static readonly Color AccentColor = new Color(0.28f, 0.66f, 0.69f, 1f);
		private static readonly Color TabOn = new Color(0.28f, 0.66f, 0.69f, 1f);
		private static readonly Color TabOff = new Color(0.145f, 0.245f, 0.275f, 1f);

		/// <summary>打开弹窗。context 用于继承 Canvas 缩放与查找中文字体。</summary>
		public static void Show(Transform context, TMP_FontAsset fontHint = null)
		{
			if (_instance != null)
				return;

			var font = ResolveFont(fontHint, context);

			var go = new GameObject("LegalPopup");
			var canvas = go.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 32000;
			canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 |
			                                  AdditionalCanvasShaderChannels.TexCoord2 |
			                                  AdditionalCanvasShaderChannels.Normal |
			                                  AdditionalCanvasShaderChannels.Tangent;

			var scaler = go.AddComponent<CanvasScaler>();
			CopyScale(scaler, context);
			go.AddComponent<GraphicRaycaster>();

			EnsureEventSystem();

			var popup = go.AddComponent<LegalPopup>();
			popup._font = font;
			popup.Build();
			_instance = popup;
		}

		/// <summary>供老代码 Bootstrapper.ShowPrivacy() 转发使用。</summary>
		public static void Show()
		{
			Show(null);
		}

		private void Build()
		{
			var root = (RectTransform)transform;

			var dim = CreateImage("Dim", root, new Color(0f, 0f, 0f, 0.8f));
			Stretch(dim.rectTransform);
			var dimButton = dim.gameObject.AddComponent<Button>();
			dimButton.transition = Selectable.Transition.None;
			dimButton.onClick.AddListener(Close);

			// 描边用两层 Image 实现：外层青玉色当边，内层面板内缩几像素。
			// 不用 UnityEngine.UI.Outline，因为项目 ThirdParty/QuickOutline 有同名的全局 Outline 类，容易撞名。
			var border = CreateImage("PanelBorder", root, PanelEdge);
			border.rectTransform.anchorMin = new Vector2(0.045f, 0.075f);
			border.rectTransform.anchorMax = new Vector2(0.955f, 0.925f);
			border.rectTransform.offsetMin = Vector2.zero;
			border.rectTransform.offsetMax = Vector2.zero;

			var panel = CreateImage("Panel", border.transform, PanelColor);
			Stretch(panel.rectTransform);
			panel.rectTransform.offsetMin = new Vector2(3f, 3f);
			panel.rectTransform.offsetMax = new Vector2(-3f, -3f);

			var title = CreateText("Title", panel.transform, 46f, TitleColor, TextAlignmentOptions.Center);
			title.text = "隐私政策与服务条款";
			var titleRect = title.rectTransform;
			titleRect.anchorMin = new Vector2(0f, 1f);
			titleRect.anchorMax = new Vector2(1f, 1f);
			titleRect.pivot = new Vector2(0.5f, 1f);
			titleRect.sizeDelta = new Vector2(-88f, 84f);
			titleRect.anchoredPosition = new Vector2(0f, -40f);

			var tabRow = CreateRect("Tabs", panel.transform);
			tabRow.anchorMin = new Vector2(0f, 1f);
			tabRow.anchorMax = new Vector2(1f, 1f);
			tabRow.pivot = new Vector2(0.5f, 1f);
			tabRow.sizeDelta = new Vector2(-88f, 84f);
			tabRow.anchoredPosition = new Vector2(0f, -136f);
			var layout = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
			layout.spacing = 16f;
			layout.childControlWidth = true;
			layout.childControlHeight = true;
			layout.childForceExpandWidth = true;
			layout.childForceExpandHeight = true;

			var privacyTab = CreateButton("TabPrivacy", tabRow, TabOn, out _privacyTabBg, out _privacyTabLabel, "隐私政策", 32f);
			privacyTab.onClick.AddListener(() => SetTab(0));
			var termsTab = CreateButton("TabTerms", tabRow, TabOff, out _termsTabBg, out _termsTabLabel, "服务条款", 32f);
			termsTab.onClick.AddListener(() => SetTab(1));

			var viewport = CreateRect("Viewport", panel.transform);
			viewport.anchorMin = Vector2.zero;
			viewport.anchorMax = Vector2.one;
			viewport.offsetMin = new Vector2(44f, 168f);
			viewport.offsetMax = new Vector2(-44f, -252f);
			viewport.gameObject.AddComponent<RectMask2D>();

			// ScrollRect 需要射线命中一个 Graphic 才能接收拖拽，正文本身不挡射线，这里补一层透明的
			var viewportHit = CreateImage("ViewportHit", viewport, new Color(1f, 1f, 1f, 0f));
			Stretch(viewportHit.rectTransform);

			_scroll = viewport.gameObject.AddComponent<ScrollRect>();
			_scroll.horizontal = false;
			_scroll.vertical = true;
			_scroll.movementType = ScrollRect.MovementType.Elastic;
			_scroll.elasticity = 0.1f;
			_scroll.scrollSensitivity = 40f;
			_scroll.inertia = true;
			_scroll.decelerationRate = 0.12f;

			_content = CreateRect("Content", viewport);
			_content.anchorMin = new Vector2(0f, 1f);
			_content.anchorMax = new Vector2(1f, 1f);
			_content.pivot = new Vector2(0.5f, 1f);
			_content.anchoredPosition = Vector2.zero;
			_content.sizeDelta = new Vector2(0f, 200f);

			_body = _content.gameObject.AddComponent<TextMeshProUGUI>();
			_body.font = _font;
			_body.fontSize = 29f;
			_body.color = BodyColor;
			_body.alignment = TextAlignmentOptions.TopLeft;
			_body.enableWordWrapping = true;
			_body.richText = true;
			_body.raycastTarget = false;
			_body.lineSpacing = 8f;
			_body.margin = new Vector4(4f, 0f, 4f, 8f);

			var fitter = _content.gameObject.AddComponent<ContentSizeFitter>();
			fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

			_scroll.viewport = viewport;
			_scroll.content = _content;

			var close = CreateButton("Close", panel.transform, AccentColor, out _, out _, "我已知晓", 36f);
			var closeRect = (RectTransform)close.transform;
			closeRect.anchorMin = new Vector2(0.5f, 0f);
			closeRect.anchorMax = new Vector2(0.5f, 0f);
			closeRect.pivot = new Vector2(0.5f, 0f);
			closeRect.sizeDelta = new Vector2(420f, 92f);
			closeRect.anchoredPosition = new Vector2(0f, 44f);
			close.onClick.AddListener(Close);

			SetTab(0);
		}

		private void SetTab(int index)
		{
			if (_body == null)
				return;

			_body.text = index == 0 ? PrivacyText : TermsText;

			_privacyTabBg.color = index == 0 ? TabOn : TabOff;
			_termsTabBg.color = index == 1 ? TabOn : TabOff;
			_privacyTabLabel.color = index == 0 ? Color.white : new Color(0.72f, 0.82f, 0.82f, 1f);
			_termsTabLabel.color = index == 1 ? Color.white : new Color(0.72f, 0.82f, 0.82f, 1f);

			Canvas.ForceUpdateCanvases();
			LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
			Canvas.ForceUpdateCanvases();
			_scroll.verticalNormalizedPosition = 1f;
		}

		private void Close()
		{
			_instance = null;
			Destroy(gameObject);
		}

		private void OnDestroy()
		{
			if (_instance == this)
				_instance = null;
		}

		// ---------------- 构建工具 ----------------

		private static RectTransform CreateRect(string name, Transform parent)
		{
			var go = new GameObject(name, typeof(RectTransform));
			var rect = (RectTransform)go.transform;
			rect.SetParent(parent, false);
			return rect;
		}

		private static void Stretch(RectTransform rect)
		{
			rect.anchorMin = Vector2.zero;
			rect.anchorMax = Vector2.one;
			rect.offsetMin = Vector2.zero;
			rect.offsetMax = Vector2.zero;
		}

		private static Image CreateImage(string name, Transform parent, Color color)
		{
			var rect = CreateRect(name, parent);
			var image = rect.gameObject.AddComponent<Image>();
			image.color = color;
			return image;
		}

		private TextMeshProUGUI CreateText(string name, Transform parent, float size, Color color,
			TextAlignmentOptions alignment)
		{
			var rect = CreateRect(name, parent);
			var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
			text.font = _font;
			text.fontSize = size;
			text.color = color;
			text.alignment = alignment;
			text.enableWordWrapping = true;
			text.richText = true;
			text.raycastTarget = false;
			return text;
		}

		private Button CreateButton(string name, Transform parent, Color background, out Image image,
			out TextMeshProUGUI label, string caption, float fontSize)
		{
			image = CreateImage(name, parent, background);

			var button = image.gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			var colors = button.colors;
			colors.normalColor = Color.white;
			colors.highlightedColor = new Color(1f, 1f, 1f, 0.88f);
			colors.pressedColor = new Color(0.78f, 0.85f, 0.85f, 1f);
			colors.selectedColor = Color.white;
			colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
			colors.fadeDuration = 0.08f;
			button.colors = colors;

			label = CreateText(name + "Label", image.transform, fontSize, Color.white, TextAlignmentOptions.Center);
			label.text = caption;
			Stretch(label.rectTransform);

			return button;
		}

		private static TMP_FontAsset ResolveFont(TMP_FontAsset hint, Transform context)
		{
			if (hint != null)
				return hint;

			if (context != null)
			{
				var texts = context.GetComponentsInChildren<TMP_Text>(true);
				for (var i = 0; i < texts.Length; i++)
				{
					if (texts[i] != null && texts[i].font != null)
						return texts[i].font;
				}
			}

			TMP_FontAsset first = null;
			var loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
			for (var i = 0; i < loaded.Length; i++)
			{
				var font = loaded[i];
				if (font == null)
					continue;
				if (first == null)
					first = font;
				if (font.name.IndexOf("DroidSansFallback", StringComparison.OrdinalIgnoreCase) >= 0)
					return font;
			}

			if (first != null)
				return first;

			return TMP_Settings.defaultFontAsset;
		}

		private static void CopyScale(CanvasScaler target, Transform context)
		{
			CanvasScaler source = null;
			if (context != null)
			{
				var canvas = context.GetComponentInParent<Canvas>();
				if (canvas != null)
					source = canvas.rootCanvas.GetComponent<CanvasScaler>();
			}

			if (source != null)
			{
				target.uiScaleMode = source.uiScaleMode;
				target.referenceResolution = source.referenceResolution;
				target.screenMatchMode = source.screenMatchMode;
				target.matchWidthOrHeight = source.matchWidthOrHeight;
				target.referencePixelsPerUnit = source.referencePixelsPerUnit;
				target.scaleFactor = source.scaleFactor;
				return;
			}

			target.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			target.referenceResolution = new Vector2(1080f, 2160f);
			target.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
			target.matchWidthOrHeight = 1f;
		}

		private static void EnsureEventSystem()
		{
			if (EventSystem.current != null)
				return;

			var go = new GameObject("EventSystem");
			go.AddComponent<EventSystem>();
			go.AddComponent<StandaloneInputModule>();
		}
	}
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon.Services
{
    /// <summary>
    /// 模拟广告服务：编辑器内可完整调试激励/插屏/Banner 流程，不联网、不依赖广告账号。
    /// 激励广告用真实时间倒计时，看完才回调 true；去广告开启时不发奖且不展示。
    /// </summary>
    public class MockAdService : MonoBehaviour, IAdService
    {
        [SerializeField]
        [Tooltip("模拟激励广告时长（秒，按真实时间计）")]
        private float mockRewardSeconds = 3f;

        private bool adsRemoved;
        private Action<bool> pendingRewardedCallback;
        private Coroutine rewardedRoutine;

        /// <summary>由 GameManager 根据存档的 removeAds 开关同步。</summary>
        public bool AdsRemoved
        {
            get => adsRemoved;
            set => adsRemoved = value;
        }

        /// <summary>模拟广告始终可看，除非玩家已开启去广告。</summary>
        public bool IsRewardedReady => !adsRemoved;

        public void ShowRewarded(Action<bool> onCompleted)
        {
            if (adsRemoved || onCompleted == null || pendingRewardedCallback != null)
            {
                onCompleted?.Invoke(false);
                return;
            }

            pendingRewardedCallback = onCompleted;
            rewardedRoutine = StartCoroutine(RewardedRoutine());
        }

        private IEnumerator RewardedRoutine()
        {
            Debug.Log("[MockAd] 模拟广告开始，倒计时后发放奖励。");
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, mockRewardSeconds));
            Debug.Log("[MockAd] 模拟广告看完，发放奖励。");
            FinishRewarded(true, "看完");
        }

        // 结束当前模拟广告并回调；success=false 时调用方不会发奖
        private void FinishRewarded(bool success, string reason)
        {
            if (pendingRewardedCallback == null) return;
            if (rewardedRoutine != null)
            {
                StopCoroutine(rewardedRoutine);
                rewardedRoutine = null;
            }
            Action<bool> callback = pendingRewardedCallback;
            pendingRewardedCallback = null;
            Debug.Log("[MockAd] 模拟广告结束：" + reason + "，发奖=" + success);
            callback(success);
        }

        /// <summary>调试：立即走“看完”分支（正常 3 秒倒计时也会走这里）。</summary>
        public void DebugFinishNow() => FinishRewarded(true, "立即看完");

        /// <summary>调试：走“播放失败”分支，不发奖。</summary>
        public void DebugFail() => FinishRewarded(false, "播放失败");

        /// <summary>调试：走“用户跳过”分支，不发奖。</summary>
        public void DebugSkip() => FinishRewarded(false, "用户跳过");

        /// <summary>模拟激励广告是否正在展示中（供测试面板同步调试按钮的显示）。</summary>
        public bool IsRewardedShowing => pendingRewardedCallback != null;

        // ==================== 可见化模拟：插屏覆盖层 + Banner 横条 ====================
        // 用运行时动态构建的 UI（而非 Prefab），接真实 SDK 时只需替换 MockAdService 实现，不影响其它面板。

        private Canvas bannerCanvas;          // sortingOrder 100：在普通面板之上、插屏之下
        private Canvas interstitialCanvas;    // sortingOrder 300：盖住所有 UI，模拟真实插屏全屏形态
        private GameObject bannerRoot;
        private GameObject interstitialRoot;

        private void OnDestroy()
        {
            if (bannerCanvas != null) Destroy(bannerCanvas.gameObject);
            if (interstitialCanvas != null) Destroy(interstitialCanvas.gameObject);
        }

        public void ShowInterstitial()
        {
            if (adsRemoved) return;
            EnsureInterstitialCanvas();
            interstitialRoot.SetActive(true);
            Debug.Log("[MockAd] 显示模拟插屏广告（点击“关闭”结束）。");
        }

        public void ShowBanner(bool show)
        {
            if (adsRemoved) show = false;
            if (!show)
            {
                if (bannerRoot != null) bannerRoot.SetActive(false);
                Debug.Log("[MockAd] 隐藏模拟 Banner。");
                return;
            }

            EnsureBannerCanvas();
            bannerRoot.SetActive(true);
            Debug.Log("[MockAd] 显示模拟 Banner。");
        }

        // 插屏：全屏深色遮罩（拦截点击）+ 居中说明 + 关闭按钮；由 AdTestPanel 或每 3 局的频控触发
        private void EnsureInterstitialCanvas()
        {
            if (interstitialCanvas != null) return;

            GameObject canvasObj = new GameObject("MockAdInterstitialCanvas");
            interstitialCanvas = canvasObj.AddComponent<Canvas>();
            interstitialCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            interstitialCanvas.sortingOrder = 300;
            var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            UnityEngine.Object.DontDestroyOnLoad(canvasObj);

            interstitialRoot = new GameObject("InterstitialRoot", typeof(RectTransform), typeof(Image));
            interstitialRoot.transform.SetParent(interstitialCanvas.transform, false);
            var rootRt = (RectTransform)interstitialRoot.transform;
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            Image dim = interstitialRoot.GetComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.85f);
            dim.raycastTarget = true; // 拦截一切点击，模拟真实插屏的全屏占用

            RectTransform box = CreateUiBox(interstitialRoot.transform, "Box", new Vector2(800f, 560f),
                new Color(0.13f, 0.11f, 0.17f, 0.99f));
            CreateUiText(box, "Title", "模拟插屏广告", 56, new Vector2(0f, 180f), new Vector2(680f, 90f));
            CreateUiText(box, "Desc", "真实接入 Unity Ads 后此处展示正式插屏；\n每 " +
                "3 局结算时按频控弹出。", 28, new Vector2(0f, 20f), new Vector2(700f, 140f));

            Button closeButton = CreateUiButton(box, "CloseButton", "关闭广告", new Vector2(320f, 84f), new Vector2(0f, -160f));
            closeButton.onClick.AddListener(() => interstitialRoot.SetActive(false));
        }

        // Banner：屏幕底部横条（1080×160 深紫底 + 说明文字）
        private void EnsureBannerCanvas()
        {
            if (bannerCanvas != null) return;

            GameObject canvasObj = new GameObject("MockAdBannerCanvas");
            bannerCanvas = canvasObj.AddComponent<Canvas>();
            bannerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            bannerCanvas.sortingOrder = 100;
            var scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0f;
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            UnityEngine.Object.DontDestroyOnLoad(canvasObj);

            bannerRoot = new GameObject("BannerRoot", typeof(RectTransform), typeof(Image));
            bannerRoot.transform.SetParent(bannerCanvas.transform, false);
            var rt = (RectTransform)bannerRoot.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(1080f, 160f);
            rt.anchoredPosition = Vector2.zero;
            Image bg = bannerRoot.GetComponent<Image>();
            bg.color = new Color(0.13f, 0.11f, 0.17f, 0.97f);
            bg.raycastTarget = false;

            CreateUiText(bannerRoot.transform, "Label", "模拟 Banner 广告位", 30, Vector2.zero, new Vector2(1000f, 60f));
            bannerRoot.SetActive(false);
        }

        // 以下三个小工具只服务动态构建的模拟广告 UI（与编辑器 Prefab 工具互不影响）
        private static RectTransform CreateUiBox(Transform parent, string name, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rt = (RectTransform)obj.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            Image image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return rt;
        }

        private static Text CreateUiText(Transform parent, string name, string content, int fontSize, Vector2 position, Vector2 size)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rt = (RectTransform)obj.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            Text text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1f, 0.98f, 0.92f, 1f);
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateUiButton(Transform parent, string name, string label, Vector2 size, Vector2 position)
        {
            RectTransform box = CreateUiBox(parent, name, size, new Color(0.24f, 0.19f, 0.31f, 0.98f));
            Button button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box.GetComponent<Image>();
            CreateUiText(box, "Text", label, 32, Vector2.zero, size);
            var rt = box;
            rt.anchoredPosition = position;
            return button;
        }
    }
}

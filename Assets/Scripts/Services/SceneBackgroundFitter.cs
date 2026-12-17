using UnityEngine;

namespace Watermelon.Services
{
    /// <summary>
    /// 把世界空间的背景三件套（背景图、底部地面、死亡线横条）按相机可视范围实时拉伸铺满。
    ///
    /// 背景：相机固定正交半高（orthographicSize = 6.5，即可视高度恒为 13 世界单位），
    /// 可视宽度 = 13 × 屏幕宽高比，随设备变化；而三件套原始尺寸都是 7.2 宽 / 12.8 高，
    /// 在部分宽高比下（例如 16:9 视口宽 7.31 > 7.2）四周会露出相机清屏色。
    /// 本组件在宽高比或正交尺寸变化时重新拉伸，保证任何分辨率下都铺满、无黑边。
    ///
    /// 拉伸对画面无副作用：背景/地面贴图是纯色横带，死亡线是单色横条，横向放大不产生变形感。
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class SceneBackgroundFitter : MonoBehaviour
    {
        [Tooltip("主背景图（原始 7.2×12.8，拉伸到盖满整个相机可视范围）")]
        [SerializeField] private SpriteRenderer background;

        [Tooltip("底部地面横条（宽度跟随可视宽度，垂直方向贴住屏幕底边）")]
        [SerializeField] private SpriteRenderer bottomGround;

        [Tooltip("死亡线横条（宽度跟随可视宽度，y 位置保持不变）")]
        [SerializeField] private SpriteRenderer deathLineBar;

        // 上次拟合时相机的宽高比与正交半高；仅在这两个值变化时才重新计算，避免每帧浪费
        private float _lastAspect = -1f;
        private float _lastOrthoSize = -1f;

        private void Update()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                // 编辑器非运行态 Camera.main 可能为空，退而求其次找场景里任意相机
                cam = Object.FindObjectOfType<Camera>();
                if (cam == null) return;
            }

            if (!Mathf.Approximately(cam.aspect, _lastAspect)
                || !Mathf.Approximately(cam.orthographicSize, _lastOrthoSize))
            {
                Fit(cam);
            }
        }

        /// <summary>按相机当前可视范围拟合三件套；也可由外部（编辑器工具）显式调用。</summary>
        public void Fit(Camera cam)
        {
            if (cam == null) return;
            _lastAspect = cam.aspect;
            _lastOrthoSize = cam.orthographicSize;

            float halfH = cam.orthographicSize;          // 相机中心到上/下边缘的距离
            float halfW = halfH * cam.aspect;            // 相机中心到左/右边缘的距离
            float viewWidth = halfW * 2f;
            float viewHeight = halfH * 2f;

            if (background != null)
            {
                // 背景横向、纵向都拉到与可视范围一致（中心保持在对称位置）
                FitWidth(background, viewWidth);
                FitHeight(background, viewHeight);
                background.transform.position = new Vector3(0f, 0f, background.transform.position.z);
            }

            if (bottomGround != null)
            {
                // 地面横向铺满，纵向保持原始高度，整体贴住屏幕底边
                FitWidth(bottomGround, viewWidth);
                if (bottomGround.sprite != null)
                {
                    float height = bottomGround.sprite.bounds.size.y * bottomGround.transform.localScale.y;
                    bottomGround.transform.position = new Vector3(
                        bottomGround.transform.position.x,
                        -halfH + height * 0.5f,
                        bottomGround.transform.position.z);
                }
            }

            if (deathLineBar != null)
            {
                // 死亡线横条只拉宽，y 位置保持场景原值（与 DeathLine 触发器对齐）
                FitWidth(deathLineBar, viewWidth);
            }
        }

        /// <summary>按目标宽度调整 SpriteRenderer 的横向缩放（sprite.bounds 是未缩放的原始尺寸）。</summary>
        private static void FitWidth(SpriteRenderer sr, float targetWidth)
        {
            if (sr == null || sr.sprite == null) return;
            float baseWidth = sr.sprite.bounds.size.x;
            if (baseWidth < 0.0001f) return;
            Vector3 scale = sr.transform.localScale;
            scale.x = targetWidth / baseWidth;
            sr.transform.localScale = scale;
        }

        /// <summary>按目标高度调整 SpriteRenderer 的纵向缩放。</summary>
        private static void FitHeight(SpriteRenderer sr, float targetHeight)
        {
            if (sr == null || sr.sprite == null) return;
            float baseHeight = sr.sprite.bounds.size.y;
            if (baseHeight < 0.0001f) return;
            Vector3 scale = sr.transform.localScale;
            scale.y = targetHeight / baseHeight;
            sr.transform.localScale = scale;
        }
    }
}

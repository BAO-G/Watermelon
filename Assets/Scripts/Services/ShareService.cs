using System;
using UnityEngine;

namespace Watermelon.Services
{
    /// <summary>
    /// 分享/评分服务：包名与商店链接尚未确定，使用系统可打开的安全回退，不写死任何外部链接。
    /// 分享把文案复制到剪贴板并尝试系统邮件；无应用 ID 时评分按钮安全失败。
    /// </summary>
    public static class ShareService
    {
        private const string ShareSubject = "合成大西瓜";

        /// <summary>包名/商店链接是否已确定（未确定时评分按钮隐藏）。</summary>
        public static bool CanRate => !string.IsNullOrEmpty(Application.identifier);

        public static bool ShareScore(int score)
        {
            string body = "我在《合成大西瓜》拿到了 " + score + " 分，来试试吧！";
            GUIUtility.systemCopyBuffer = body;
            Application.OpenURL("mailto:?subject=" + Uri.EscapeDataString(ShareSubject) +
                                "&body=" + Uri.EscapeDataString(body));
            return true;
        }

        /// <summary>评分跳转；包名未配置时返回 false，调用方据此隐藏按钮。</summary>
        public static bool OpenRate()
        {
            if (!CanRate) return false;
            Application.OpenURL("market://details?id=" + Application.identifier);
            return true;
        }
    }
}

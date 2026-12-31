using System;

namespace Cmp30HxAllInOne
{
    internal static class SafetyWarnings
    {
        public const string SmDamageWarning =
            "警告：开核会改变 GPU 的 TPC/SM 配置，增加功耗、发热和供电/电流应力，可能导致显卡不稳定、花屏、黑屏、驱动异常，甚至显卡硬件损毁；也可能影响保修和使用条款。";

        public const string DisplayCleaningWarning =
            "警告：显示输出解锁前，必须关机并清洁显示器与 30HX 显卡的 DP/DVI 接口，以及线缆两端的插头。" +
            "接口中的灰尘、金属碎屑、弯针、氧化碎屑或其他导电异物可能造成引脚短路，进而烧毁显卡或显示器。" +
            "请使用干燥压缩空气或无绒布清洁，切勿用金属工具伸入接口；若接口有弯针、破损或无法清除的异物，请勿启用显示输出解锁。";

        public static string BuildSmConfirmation(SmCheckResult check)
        {
            string summary = check == null ? "检测失败：未能取得核心屏蔽信息。" : check.Summary;
            return "开核前核心屏蔽检测\n\n" +
                   summary + "\n\n" +
                   SmDamageWarning + "\n\n" +
                   "请确保显卡供电与散热正常。是否仍要启用开核并继续？";
        }

        public static string BuildDisplayConfirmation()
        {
            return BuildDisplayConfirmation(false);
        }

        public static string BuildDisplayConfirmation(bool usbMode)
        {
            return "显示输出解锁前 — 接口清洁警告\n\n" +
                   DisplayCleaningWarning + "\n\n" +
                   (usbMode
                       ? "显示输出解锁会在从本 U 盘启动时生效。制作完成后请先完全关机、拔掉电源，清洁并检查显示器与 30HX 显卡的 DP/DVI 接口及线缆两端，确认无导电异物后再开机并从 U 盘启动。\n\n"
                       : "显示输出解锁会在下次启动时生效。安装完成后请先完全关机、拔掉电源，清洁并检查接口，确认无异物后再开机。\n\n") +
                   (usbMode
                       ? "注意：纯 U 盘模式不会写入 Windows 的显示 VBIOS/profile，因此进入 Windows 后 30HX 显示输出不会生效；需要显示输出请使用“安装到本机系统”。\n\n"
                       : "") +
                   "是否已阅读并继续？";
        }
    }
}

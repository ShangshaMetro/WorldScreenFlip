// =============================================================================
//  WorldScreenFlip.cs   ——  翻页世界时钟屏幕保护程序 (Windows .scr)
//  编译目标: .NET Framework 4.x / C# 5 语法, 仅引用 System / System.Drawing /
//           System.Windows.Forms, 无需第三方库, 无需 NuGet 包。
//  命令行约定:
//      /s              全屏屏保
//      /c              配置对话框
//      /p <HWND>       设置面板里的小预览窗 (也兼容 /p:<HWND>)
//      /S /C /P 大写亦可
//  配置: %APPDATA%\WorldScreenFlip\settings.ini (程序自带默认值, 首次运行自动写)
//
//  v2 变更:
//    - 产品名 WorldScreenFlip, 设置内含版权信息
//    - 城市名中英文联想下拉 / 内置 90+ 城市中文名与时区
//    - 按当前本地时间先后自动排序
//    - 城市名: 英语 / 第二语言 / 双语同时 / 隔秒翻牌轮播
//    - 每页城市数 + 翻页秒数, 自动分页轮播
//    - 脏矩形渲染 + 高速插值, 帧率 15/30/60 可选
//    - 非牌面区域固定纯黑
// =============================================================================

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace WorldScreenFlip
{
    // -------------------------------------------------------------------------
    // 城市项: Name=英文大写名, CnName=中文名(库只用中英), Zone=Windows 时区 ID 或 UTC 偏移
    // SecondName=第二语言名(由中文名按第二语言转换, 或用户自填任意文字; 不进内置城市库)
    // -------------------------------------------------------------------------
    public class City
    {
        public string Name;
        public string CnName;
        public string Zone;
        public string SecondName;

        public City() { Name = ""; CnName = ""; Zone = "0"; SecondName = ""; }
        public City(string name, string zone) { Name = name; CnName = ""; Zone = zone; SecondName = ""; }
        public City(string name, string zone, string cn) { Name = name; CnName = cn; Zone = zone; SecondName = ""; }
        public City(string name, string zone, string cn, string second)
        { Name = name; CnName = cn; Zone = zone; SecondName = second; }

        // 当前应显示的第二语言名(外语): 优先用户自填; 未填时按第二语言从库内中文名转换。
        // English UI 隐藏全部中文设置, 因此未填外语名时不回退中文名, 只显示英语。
        public string Second()
        {
            if (!string.IsNullOrEmpty(SecondName)) return SecondName;
            if (L10n.HideChinese) return "";
            if (Config.SecondLang == 1) return CityPreset.ToTraditional(CnName);
            return CnName;   // 0简体 / 2自定义 且未填 -> 回退库内中文名
        }

        public override string ToString()
        {
            string sec = Second();
            string s = string.IsNullOrEmpty(sec) ? "" : (sec + " ");
            return s + Name.ToUpperInvariant() + "   [" + Zone + "]";
        }
    }

    // -------------------------------------------------------------------------
    // 内置城市库: 下拉联想用, 同时提供中文名与推荐时区
    // -------------------------------------------------------------------------
    // -------------------------------------------------------------------------
    // 多语言: 简体中文 / 繁體中文 / English (仅设置对话框; 屏保画面文案保持用户自定义)
    // 以简体原文为键, 缺失条目自动回退简体, 因此新增控件不会因漏译而空白。
    // -------------------------------------------------------------------------
    public static class L10n
    {
        public static int Lang = 0;     // 0简体 1繁體 2English
        public static readonly string[] LangNames = { "简体中文", "繁體中文", "English" };

        static readonly Dictionary<string, string> MapTW = new Dictionary<string, string>()
        {
            {"WorldScreenFlip · 屏保设置", "WorldScreenFlip · 螢幕保護設定"},
            {"城市与时区", "城市與時區"},
            {"时间与内容", "時間與內容"},
            {"外观与主题", "外觀與主題"},
            {"行为与性能", "行為與性能"},
            {"测试全屏", "測試全屏"},
            {"打开配置目录", "打開設定目錄"},
            {"恢复默认", "恢復預設"},
            {"清洗名称", "清洗名稱"},
            {"取消", "取消"},
            {"保存", "保存"},
            {"中文相关设置", "中文相關設定"},
            {"城市列表  (名称 | Windows 时区 ID 或 UTC 偏移小时数, 如 +8 / -5 / +5.5)", "城市列表  (名稱 | Windows 時區 ID 或 UTC 偏移小時數, 如 +8 / -5 / +5.5)"},
            {"添加", "添加"},
            {"修改", "修改"},
            {"删除", "刪除"},
            {"上移", "上移"},
            {"下移", "下移"},
            {"按时间排序", "按時間排序"},
            {"默认表", "預設表"},
            {"城市库只用中英, 第二语言名由中文名转换或自行填写", "城市庫只用中英, 第二語言名由中文名轉換或自行填寫"},
            {"本项目基于MIT许可开源。", "本專案基於MIT許可開源。"},
            {"错字符检查间隔 (秒)", "錯字元檢查間隔 (秒)"},
            {"每 N 秒自检全部格子: 发现不该显示的字符或与当前时间/相位不符的字符, 立即只重绘出错的格子; 0 = 关闭", "每 N 秒自檢全部格子: 發現不該顯示的字元或與目前時間/相位不符的字元, 立即只重繪出錯的格子; 0 = 關閉"},
            {"\r\n本项目基于MIT许可开源。", "\r\n本專案基於MIT許可開源。"},
            {"第二语言", "第二語言"},
            {"第二语言 (简体中文)", "第二語言 (簡體中文)"},
            {"第二语言 (繁體中文)", "第二語言 (繁體中文)"},
            {"第二语言 (自定义)", "第二語言 (自定義)"},
            {"自定义语言标签", "自定義語言標籤"},
            {"英文名 (可联想/手输)", "英文名 (可聯想/手輸)"},
            {"中文名 (库内中文名)", "中文名 (庫內中文名)"},
            {"第二语言名 (可填任意文字)", "第二語言名 (可填任意文字)"},
            {"时区 / UTC 偏移", "時區 / UTC 偏移"},
            {"城市名显示", "城市名顯示"},
            {"第一语言 英语 (BEIJING)", "第一語言 英語 (BEIJING)"},
            {"第二语言 (北京)", "第二語言 (北京)"},
            {"双语同时 (北京 BEIJING)", "雙語同時 (北京 BEIJING)"},
            {"第一/第二语言翻页轮播 (先第二→第一)", "第一/第二語言翻頁輪播 (先第二→第一)"},
            {"语言轮播间隔 (秒)", "語言輪播間隔 (秒)"},
            {"显示方式", "顯示方式"},
            {"全部城市同时显示(可分页)", "全部城市同時顯示(可分頁)"},
            {"单城市轮播", "單城市輪播"},
            {"单城轮播间隔 (秒)", "單城輪播間隔 (秒)"},
            {"每页城市数 (0=全部)", "每頁城市數 (0=全部)"},
            {"分页翻页间隔 (秒)", "分頁翻頁間隔 (秒)"},
            {"关不掉", "關不掉"},
            {"纯英文 + 纯中文", "純英文 + 純中文"},
            {"本地时间", "本地時間"},
            {"时间", "時間"},
            {"小时制", "小時制"},
            {"24 小时 (17:57)", "24 小時 (17:57)"},
            {"12 小时 (05:57 PM)", "12 小時 (05:57 PM)"},
            {"秒显示", "秒顯示"},
            {"关闭", "關閉"},
            {"翻页秒位 (:SS)", "翻頁秒位 (:SS)"},
            {"模拟秒针表盘", "模擬秒針錶盤"},
            {"两者都要", "兩者都要"},
            {"秒针扫秒 (否则为跳秒)", "秒針掃秒 (否則為跳秒)"},
            {"秒针表盘位置", "秒針錶盤位置"},
            {"右下", "右下"},
            {"右上", "右上"},
            {"左下", "左下"},
            {"左上", "左上"},
            {"单次翻页时长 (ms)", "單次翻頁時長 (ms)"},
            {"附加内容", "附加內容"},
            {"星期", "星期"},
            {"不显示", "不顯示"},
            {"中文 (周四)", "中文 (周四)"},
            {"英文 (THU)", "英文 (THU)"},
            {"显示日期 (顶部右侧)", "顯示日期 (頂部右側)"},
            {"日期格式", "日期格式"},
            {"显示顶部标题", "顯示頂部標題"},
            {"标题文字", "標題文字"},
            {"显示底部文字", "顯示底部文字"},
            {"底部文字", "底部文字"},
            {"经典黑", "經典黑"},
            {"暖白", "暖白"},
            {"深蓝", "深藍"},
            {"墨绿", "墨綠"},
            {"灰度", "灰度"},
            {"主题预设 (选择后立即作用于下方色块, 仍可单独微调)", "主題預設 (選擇後立即作用於下方色塊, 仍可單獨微調)"},
            {"主题", "主題"},
            {"自定义", "自定義"},
            {"字体 (数字 / 西文 / 中文三类分开, 下拉为本机已安装的全部字体)", "字型 (數字 / 西文 / 中文三類分開, 下拉式為本機已安裝的全部字型)"},
            {"数字字体 (0-9/时钟)", "數字字型 (0-9/時鐘)"},
            {"西文字体 (细体更佳)", "西文字型 (細體更佳)"},
            {"中文字体", "中文字型"},
            {"字形超采样倍率", "字形超採樣倍率"},
            {"1x (最低开销)", "1x (最低開銷)"},
            {"2x (均衡, 推荐)", "2x (均衡, 推薦)"},
            {"3x (最精细, 内存×9)", "3x (最精細, 內存×9)"},
            {"文本渲染等级", "文本渲染等級"},
            {"单色 (最快)", "單色 (最快)"},
            {"抗锯齿 (推荐)", "抗鋸齒 (推薦)"},
            {"ClearType (最精细)", "ClearType (最精細)"},
            {"格子几何", "格子幾何"},
            {"字号 (px, 基准)", "字號 (px, 基準)"},
            {"格宽 (px, 基准)", "格寬 (px, 基準)"},
            {"格高 (px, 基准)", "格高 (px, 基準)"},
            {"列间距 (px, 基准)", "列間距 (px, 基準)"},
            {"行间距 (px, 基准)", "行間距 (px, 基準)"},
            {"开关", "開關"},
            {"显示细网格线", "顯示細網格線"},
            {"显示翻页中缝", "顯示翻頁中縫"},
            {"圆角牌面", "圓角牌面"},
            {"翻页明暗阴影", "翻頁明暗陰影"},
            {"翻页动画 (仅影响城市名那一列, 时钟/星期列始终同时翻页)", "翻頁動畫 (僅影響城市名那一列, 時鐘/星期列始終同時翻頁)"},
            {"城市列翻页方式", "城市列翻頁方式"},
            {"同时翻 (整列一起)", "同時翻 (整列一起)"},
            {"从上到下依次翻 (小间隔)", "從上到下依次翻 (小間隔)"},
            {"逐行间隔 (ms)", "逐行間隔 (ms)"},
            {"依次翻时, 第 N 行城市名比第 1 行晚 N×间隔 启动; 时间列、秒位、星期列不受影响。\n语言轮播/分页切换时, 城市列也会按此方式翻牌(语言相位切换那一帧除外)。", "依次翻時, 第 N 行城市名比第 1 行晚 N×間隔 啟動; 時間列、秒位、星期列不受影響。\n語言輪播/分頁切換時, 城市列也會按此方式翻牌(語言相位切換那一幀除外)。"},
            {"颜色 (页面无翻牌部分固定纯黑 #000000, 其余点击色块取色)", "顏色 (頁面無翻牌部分固定純黑 #000000, 其餘點擊色塊取色)"},
            {"牌面", "牌面"},
            {"文字", "文字"},
            {"网格线", "網格線"},
            {"中缝", "中縫"},
            {"秒针强调色", "秒針強調色"},
            {"语言", "語言"},
            {"界面语言", "界面語言"},
            {"选择 English 时隐藏中文名与中文字体设置, 候选栏不再显示城市中文名", "選擇 English 時隱藏中文名與中文字型設定, 候選欄不再顯示城市中文名"},
            {"显示与退出", "顯示與退出"},
            {"在所有显示器上显示 (否则仅主屏)", "在所有顯示器上顯示 (否則僅主屏)"},
            {"按任意键退出屏保", "按任意鍵退出螢幕保護"},
            {"点击鼠标退出屏保", "點擊滑鼠退出螢幕保護"},
            {"鼠标移动退出阈值 (px)", "滑鼠移動退出閾值 (px)"},
            {"性能", "性能"},
            {"渲染帧率", "渲染幀率"},
            {"60 帧 (流畅)", "60 幀 (流暢)"},
            {"30 帧 (均衡)", "30 幀 (均衡)"},
            {"15 帧 (低性能电脑)", "15 幀 (低性能電腦)"},
            {"启动即预热全部字形(翻页帧只做位图合成); 脏矩形渲染每帧只重绘翻牌格与秒针区;\n静态缓存按行增量提交, 逐行错峰翻页也不会错乱; 帧率/超采样/文本渲染等级均可调以适配低性能电脑。", "啟動即預熱全部字形(翻頁幀只做位圖合成); 髒矩形渲染每幀只重繪翻牌格與秒針區;\n靜態緩存按行增量提交, 逐行錯峰翻頁也不會錯亂; 幀率/超採樣/文本渲染等級均可調以適配低性能電腦。"},
            {"配置文件", "設定文件"},
            {"关于与说明", "關於與說明"},
            {" · 翻页世界时钟屏保\r\n", " · 翻頁世界時鐘螢幕保護\r\n"},
            {"\r\n更新说明：", "\r\n更新說明："},
            {"\r\n\r\n闲置触发时间、恢复时是否需要密码，由 Windows「屏幕保护程序设置」控制。\r\n预览窗 (/p) 由系统设置面板自动调用。修改后点「测试全屏」可立即查看效果。", "\r\n\r\n閒置觸發時間、恢復時是否需要密碼，由 Windows「屏幕保護程序設定」控制。\r\n預覽窗 (/p) 由系統設定面板自動調用。修改後點「測試全屏」可立即查看效果。"},
            {"城市名已是规范的「英语 + 中文」。", "城市名已是規範的「英語 + 中文」。"},
            {"已清洗 ", "已清洗 "},
            {" 个城市的名称，点「保存」写入配置。", " 個城市的名稱，點「保存」寫入設定。"},
            {"无法启动测试: ", "無法啟動測試: "},
            {"恢复所有设置(含城市列表)为默认?", "恢復所有設定(含城市列表)為預設?"},
            {"确认", "確認"},
            {"已恢复默认, 请重新打开设置查看。", "已恢復預設, 請重新打開設定查看。"},
            {"英文名 / 中文名分开填写; 输入任一种即出现联想列表「中文 ENGLISH」, 选中自动带出时区与中文名", "英文名 / 中文名分開填寫; 輸入任一種即出現聯想列表「中文 ENGLISH」, 選中自動帶出時區與中文名"},
            {"简体中文", "簡體中文"},
            {"繁體中文", "繁體中文"},
            {"English", "English"},
            {"隐藏中文设置", "隱藏中文設定"},
            {"版权", "版權"},
            {"更新说明", "更新說明"},
            {"页签", "頁籤"},
        };

        static readonly Dictionary<string, string> MapEN = new Dictionary<string, string>()
        {
            {"WorldScreenFlip · 屏保设置", "WorldScreenFlip · Settings"},
            {"城市与时区", "Cities & Time Zones"},
            {"时间与内容", "Time & Content"},
            {"外观与主题", "Appearance"},
            {"行为与性能", "Behavior & Performance"},
            {"测试全屏", "Test Fullscreen"},
            {"打开配置目录", "Open Config Folder"},
            {"恢复默认", "Reset Defaults"},
            {"清洗名称", "Clean Names"},
            {"取消", "Cancel"},
            {"保存", "Save"},
            {"本地时间", "Local Time"},
            {"城市列表  (名称 | Windows 时区 ID 或 UTC 偏移小时数, 如 +8 / -5 / +5.5)", "City list  (Name | Windows time zone ID or UTC offset, e.g. +8 / -5 / +5.5)"},
            {"添加", "Add"},
            {"修改", "Update"},
            {"删除", "Delete"},
            {"上移", "Up"},
            {"下移", "Down"},
            {"按时间排序", "Sort by Time"},
            {"默认表", "Default List"},
            {"英文名 / 中文名分开填写; 输入任一种即出现联想列表「中文 ENGLISH」, 选中自动带出时区与中文名", "English and secondary names are separate; type either to see suggestions 「SECONDARY ENGLISH」"},
            {"英文名 (可联想/手输)", "English name (suggest / type)"},
            {"中文名 (库内中文名)", "Chinese name (database)"},
            {"时区 / UTC 偏移", "Time zone / UTC offset"},
            {"城市名显示", "City name display"},
            {"第一语言 英语 (BEIJING)", "First (English, BEIJING)"},
            {"第二语言 (北京)", "Second (Bei)"},
            {"双语同时 (北京 BEIJING)", "Both languages (Bei BEIJING)"},
            {"第一/第二语言翻页轮播 (先第二→第一)", "Alternate flip (second → English)"},
            {"语言轮播间隔 (秒)", "Alternate interval (sec)"},
            {"显示方式", "Display mode"},
            {"全部城市同时显示(可分页)", "All cities (paged)"},
            {"单城市轮播", "Single city rotation"},
            {"单城轮播间隔 (秒)", "Rotation interval (sec)"},
            {"每页城市数 (0=全部)", "Cities per page (0=all)"},
            {"分页翻页间隔 (秒)", "Page interval (sec)"},
            {"时间", "Time"},
            {"小时制", "Hour format"},
            {"24 小时 (17:57)", "24-hour (17:57)"},
            {"12 小时 (05:57 PM)", "12-hour (05:57 PM)"},
            {"秒显示", "Seconds"},
            {"关闭", "Off"},
            {"翻页秒位 (:SS)", "Flip seconds (:SS)"},
            {"模拟秒针表盘", "Analog second dial"},
            {"两者都要", "Both"},
            {"秒针扫秒 (否则为跳秒)", "Sweep second hand"},
            {"秒针表盘位置", "Dial position"},
            {"右下", "Bottom right"},
            {"右上", "Top right"},
            {"左下", "Bottom left"},
            {"左上", "Top left"},
            {"单次翻页时长 (ms)", "Flip duration (ms)"},
            {"附加内容", "Extra content"},
            {"星期", "Weekday"},
            {"不显示", "Hide"},
            {"中文 (周四)", "Secondary (Thu)"},
            {"英文 (THU)", "English (THU)"},
            {"显示日期 (顶部右侧)", "Show date (top right)"},
            {"日期格式", "Date format"},
            {"显示顶部标题", "Show top title"},
            {"标题文字", "Title text"},
            {"显示底部文字", "Show footer"},
            {"底部文字", "Footer text"},
            {"经典黑", "Classic Black"},
            {"暖白", "Warm White"},
            {"深蓝", "Deep Blue"},
            {"墨绿", "Ink Green"},
            {"灰度", "Grayscale"},
            {"主题预设 (选择后立即作用于下方色块, 仍可单独微调)", "Theme presets (applies to color swatches; fine-tune below)"},
            {"主题", "Theme"},
            {"自定义", "Custom"},
            {"字体 (数字 / 西文 / 中文三类分开, 下拉为本机已安装的全部字体)", "Fonts (digits / Latin / CJK separately, all installed fonts listed)"},
            {"数字字体 (0-9/时钟)", "Digit font (0-9 / clock)"},
            {"西文字体 (细体更佳)", "Latin font (light weights look best)"},
            {"中文字体", "CJK font"},
            {"字形超采样倍率", "Glyph supersampling"},
            {"1x (最低开销)", "1x (lowest cost)"},
            {"2x (均衡, 推荐)", "2x (balanced, recommended)"},
            {"3x (最精细, 内存×9)", "3x (finest, memory x9)"},
            {"文本渲染等级", "Text rendering quality"},
            {"单色 (最快)", "Single-bit (fastest)"},
            {"抗锯齿 (推荐)", "Anti-alias (recommended)"},
            {"ClearType (最精细)", "ClearType (finest)"},
            {"格子几何", "Cell geometry"},
            {"字号 (px, 基准)", "Font size (px, base)"},
            {"格宽 (px, 基准)", "Cell width (px, base)"},
            {"格高 (px, 基准)", "Cell height (px, base)"},
            {"列间距 (px, 基准)", "Column gap (px, base)"},
            {"行间距 (px, 基准)", "Row gap (px, base)"},
            {"开关", "Switches"},
            {"显示细网格线", "Show thin grid"},
            {"显示翻页中缝", "Show flip seam"},
            {"圆角牌面", "Rounded cells"},
            {"翻页明暗阴影", "Flip shading"},
            {"翻页动画 (仅影响城市名那一列, 时钟/星期列始终同时翻页)", "Flip animation (city column only; clock and weekday columns always flip together)"},
            {"城市列翻页方式", "City column flip style"},
            {"同时翻 (整列一起)", "Simultaneous (all rows)"},
            {"从上到下依次翻 (小间隔)", "Top-to-bottom (small gap)"},
            {"逐行间隔 (ms)", "Row delay (ms)"},
            {"依次翻时, 第 N 行城市名比第 1 行晚 N×间隔 启动; 时间列、秒位、星期列不受影响。\n语言轮播/分页切换时, 城市列也会按此方式翻牌(语言相位切换那一帧除外)。", "With stagger, row N starts N x delay later; time/seconds/weekday columns are unaffected.\nAlternating and page changes use the same style (except the language-switch frame)."},
            {"颜色 (页面无翻牌部分固定纯黑 #000000, 其余点击色块取色)", "Colors (background outside the board is fixed #000000; click swatches to pick)"},
            {"牌面", "Cell"},
            {"文字", "Text"},
            {"网格线", "Grid"},
            {"中缝", "Seam"},
            {"秒针强调色", "Second-hand accent"},
            {"显示与退出", "Display & Exit"},
            {"在所有显示器上显示 (否则仅主屏)", "Show on all monitors (else primary only)"},
            {"按任意键退出屏保", "Exit on any key"},
            {"点击鼠标退出屏保", "Exit on mouse click"},
            {"鼠标移动退出阈值 (px)", "Mouse-move exit threshold (px)"},
            {"性能", "Performance"},
            {"渲染帧率", "Frame rate"},
            {"60 帧 (流畅)", "60 fps (smooth)"},
            {"30 帧 (均衡)", "30 fps (balanced)"},
            {"15 帧 (低性能电脑)", "15 fps (low-end PCs)"},
            {"启动即预热全部字形(翻页帧只做位图合成); 脏矩形渲染每帧只重绘翻牌格与秒针区;\n静态缓存按行增量提交, 逐行错峰翻页也不会错乱; 帧率/超采样/文本渲染等级均可调以适配低性能电脑。", "All glyphs are prewarmed at startup (flip frames only compose bitmaps); dirty-rectangle rendering;\nincremental per-row cache commit makes staggered flips glitch-free; fps / supersampling / text quality are all adjustable."},
            {"配置文件", "Config file"},
            {"关于与说明", "About"},
            {" · 翻页世界时钟屏保\r\n", " · Flip World Clock Saver\r\n"},
            {"\r\n更新说明：", "\r\nRelease notes: "},
            {"\r\n\r\n闲置触发时间、恢复时是否需要密码，由 Windows「屏幕保护程序设置」控制。\r\n预览窗 (/p) 由系统设置面板自动调用。修改后点「测试全屏」可立即查看效果。", "\r\n\r\nIdle delay and password-on-resume are controlled by Windows Screen Saver Settings.\r\nThe /p preview is invoked by the settings panel. Click \"Test Fullscreen\" to see changes immediately."},
            {"城市名已是规范的「英语 + 中文」。", "City names are already normalized."},
            {"已清洗 ", "Cleaned "},
            {" 个城市的名称，点「保存」写入配置。", " city name(s); click \"Save\" to write the config."},
            {"无法启动测试: ", "Cannot start test: "},
            {"恢复所有设置(含城市列表)为默认?", "Reset all settings (including city list) to defaults?"},
            {"确认", "Confirm"},
            {"已恢复默认, 请重新打开设置查看。", "Defaults restored; reopen settings to review."},
            {"关不掉", ""},
            {"纯英文 + 纯中文", ""},
            {"中文相关设置", "Chinese-related options"},
            {"界面语言", "UI Language"},
            {"简体中文", "简体中文"},
            {"繁體中文", "繁體中文"},
            {"English", "English"},
            {"第二语言", "Secondary language"},
            {"第二语言名 (可填任意文字)", "Secondary name (any text)"},
            {"第二语言 (简体中文)", "Secondary (Simplified Chinese)"},
            {"第二语言 (繁體中文)", "Secondary (Traditional Chinese)"},
            {"第二语言 (自定义)", "Secondary (Custom)"},
            {"自定义语言标签", "Custom language label"},
            {"隐藏中文设置", "Chinese-related options are hidden in English UI"},
            {"版权", "Copyright"},
            {"更新说明", "Release notes"},
            {"页签", "Tab"},
            {"语言", "Language"},
            {"城市库只用中英, 第二语言名由中文名转换或自行填写", "The city database stores English + Chinese only; the secondary name is converted or typed by you"},
            {"本项目基于MIT许可开源。", "This project is open source under the MIT License."},
            {"错字符检查间隔 (秒)", "Bad-character check interval (sec)"},
            {"每 N 秒自检全部格子: 发现不该显示的字符或与当前时间/相位不符的字符, 立即只重绘出错的格子; 0 = 关闭", "Every N seconds all cells are verified: forbidden or out-of-phase characters are repainted immediately, only the affected cells; 0 = off"},
            {"\r\n本项目基于MIT许可开源。", "\r\nThis project is open source under the MIT License."},
            {"选择 English 时隐藏中文名与中文字体设置, 候选栏不再显示城市中文名", "Choosing English hides Chinese name and CJK font options; suggestions no longer show Chinese names"},
        };

        public static string T(string s)
        {
            if (s == null) return "";
            if (Lang == 1) { string v; return MapTW.TryGetValue(s, out v) && v.Length > 0 ? v : s; }
            if (Lang == 2) { string v; return MapEN.TryGetValue(s, out v) && v.Length > 0 ? v : s; }
            return s;
        }
        public static string[] T(string[] a)
        {
            if (a == null) return new string[0];
            string[] r = new string[a.Length];
            for (int i = 0; i < a.Length; i++) r[i] = T(a[i]);
            return r;
        }
        // English 模式隐藏全部中文相关设置
        public static bool HideChinese { get { return Lang == 2; } }
    }

    public class CityPreset
    {
        public string En;
        public string Cn;
        public string Zone;

        public CityPreset(string en, string cn, string zone) { En = en; Cn = cn; Zone = zone; }

        // 联想列表里的第二语言名: 库只用中英; 用户在 ini 里给同名城市填过第二语言名则优先用,
        // 繁中由中文名转换, 其余回退中文名。因此也可输入中文以外的文字来搜索候选。
        public string Second()
        {
            for (int i = 0; i < Config.Cities.Count; i++)
            {
                City c = Config.Cities[i];
                if (string.Equals(c.Name, En, StringComparison.OrdinalIgnoreCase) &&
                    !string.IsNullOrEmpty(c.SecondName)) return c.SecondName;
            }
            if (L10n.HideChinese) return "";         // English 模式不显示城市中文名
            if (Config.SecondLang == 1) return ToTraditional(Cn);
            return Cn;
        }

        // 候选栏预览「第二语言名 ENGLISH」; English UI 下若无外语名则只显示 ENGLISH
        public override string ToString()
        {
            string s = Second();
            return string.IsNullOrEmpty(s) ? En : (s + " " + En);
        }

        public static readonly List<CityPreset> All = new List<CityPreset>();

        // 城市中文名 -> 繁體中文名: 逐字映射(带地名保护) + 词组特例; 城市库本身仍只存中英
        static readonly string HanS = "万东临丽义乌乐乔乡买云亚伦兰关兴兹内冈凉凯则华协卢卫历厦双吕吴图圣头奥娄宁宝宾尔岗岛岭峡广庄庆库开张彦怀托扬抚无旧时晋来枣横毕汉沧泸泽济温满滨潍灵烟热玛盐盘矶约纳纽绍绥维绵罗节芜芦苏荆莱营萨许诺调贝贡贵费贺贾资赣辅边辽达迁迈运远连郑郸钦铁铜银锡锦镇长门阳陆陇随顶顺顿饶马驻鲁鸡鸭鹤鹰黄齐龙";
        static readonly string HanT = "萬東臨麗義烏樂喬鄉買雲亞倫蘭關興茲內岡涼凱則華協盧衛歷廈雙呂吳圖聖頭奧婁寧寶賓爾崗島嶺峽廣莊慶庫開張彥懷託揚撫無舊時晉來棗橫畢漢滄瀘澤濟溫滿濱濰靈煙熱瑪鹽盤磯約納紐紹綏維綿羅節蕪蘆蘇荊萊營薩許諾調貝貢貴費賀賈資贛輔邊遼達遷邁運遠連鄭鄲欽鐵銅銀錫錦鎮長門陽陸隴隨頂順頓饒馬駐魯雞鴨鶴鷹黃齊龍";
        static readonly Dictionary<string, string> HanSpecial = new Dictionary<string, string>()
        {
            {"台北", "臺北"},
        };
        public static string ToTraditional(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            string sp;
            if (HanSpecial.TryGetValue(s, out sp)) return sp;
            StringBuilder b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                int k = HanS.IndexOf(s[i]);
                b.Append(k >= 0 ? HanT[k] : s[i]);
            }
            return b.ToString();
        }

        static CityPreset()
        {
            // 中国全境法定单一时区: 中国标准时间 = UTC+8 (中国政府网 / Microsoft 默认时区文档)
            string C = "China Standard Time";
            // 国外城市的 Windows 时区 ID 与精确 UTC 偏移依据 Microsoft Learn 默认时区、
            // .NET Timezone Reference Index(Windows↔IANA 映射) 与半小时/45分钟偏移清单核对
            string[][] d = {
                new[]{"BEIJING","北京",C},
                new[]{"TIANJIN","天津",C},
                new[]{"SHANGHAI","上海",C},
                new[]{"CHONGQING","重庆",C},
                new[]{"HONG KONG","香港",C},
                new[]{"MACAU","澳门",C},
                new[]{"TAIPEI","台北",C},
                new[]{"SHIJIAZHUANG","石家庄",C},
                new[]{"TANGSHAN","唐山",C},
                new[]{"QINHUANGDAO","秦皇岛",C},
                new[]{"HANDAN","邯郸",C},
                new[]{"XINGTAI","邢台",C},
                new[]{"BAODING","保定",C},
                new[]{"ZHANGJIAKOU","张家口",C},
                new[]{"CHENGDE","承德",C},
                new[]{"CANGZHOU","沧州",C},
                new[]{"LANGFANG","廊坊",C},
                new[]{"HENGSHUI","衡水",C},
                new[]{"TAIYUAN","太原",C},
                new[]{"DATONG","大同",C},
                new[]{"YANGQUAN","阳泉",C},
                new[]{"CHANGZHI","长治",C},
                new[]{"JINCHENG","晋城",C},
                new[]{"SHUOZHOU","朔州",C},
                new[]{"JINZHONG","晋中",C},
                new[]{"YUNCHENG","运城",C},
                new[]{"XINZHOU","忻州",C},
                new[]{"LINFEN","临汾",C},
                new[]{"LULIANG","吕梁",C},
                new[]{"HOHHOT","呼和浩特",C},
                new[]{"BAOTOU","包头",C},
                new[]{"WUHAI","乌海",C},
                new[]{"CHIFENG","赤峰",C},
                new[]{"TONGLIAO","通辽",C},
                new[]{"ORDOS","鄂尔多斯",C},
                new[]{"HULUNBUIR","呼伦贝尔",C},
                new[]{"BAYAN NUR","巴彦淖尔",C},
                new[]{"ULANQAB","乌兰察布",C},
                new[]{"SHENYANG","沈阳",C},
                new[]{"DALIAN","大连",C},
                new[]{"ANSHAN","鞍山",C},
                new[]{"FUSHUN","抚顺",C},
                new[]{"BENXI","本溪",C},
                new[]{"DANDONG","丹东",C},
                new[]{"JINZHOU","锦州",C},
                new[]{"YINGKOU","营口",C},
                new[]{"FUXIN","阜新",C},
                new[]{"LIAOYANG","辽阳",C},
                new[]{"PANJIN","盘锦",C},
                new[]{"TIELING","铁岭",C},
                new[]{"CHAOYANG","朝阳",C},
                new[]{"HULUDAO","葫芦岛",C},
                new[]{"CHANGCHUN","长春",C},
                new[]{"JILIN","吉林",C},
                new[]{"SIPING","四平",C},
                new[]{"LIAOYUAN","辽源",C},
                new[]{"TONGHUA","通化",C},
                new[]{"BAISHAN","白山",C},
                new[]{"SONGYUAN","松原",C},
                new[]{"BAICHENG","白城",C},
                new[]{"YANJI","延吉",C},
                new[]{"HARBIN","哈尔滨",C},
                new[]{"QIQIHAR","齐齐哈尔",C},
                new[]{"JIXI","鸡西",C},
                new[]{"HEGANG","鹤岗",C},
                new[]{"SHUANGYASHAN","双鸭山",C},
                new[]{"DAQING","大庆",C},
                new[]{"YICHUN HLJ","伊春",C},
                new[]{"JIAMUSI","佳木斯",C},
                new[]{"QITAIHE","七台河",C},
                new[]{"MUDANJIANG","牡丹江",C},
                new[]{"HEIHE","黑河",C},
                new[]{"SUIHUA","绥化",C},
                new[]{"NANJING","南京",C},
                new[]{"WUXI","无锡",C},
                new[]{"XUZHOU","徐州",C},
                new[]{"CHANGZHOU","常州",C},
                new[]{"SUZHOU","苏州",C},
                new[]{"NANTONG","南通",C},
                new[]{"LIANYUNGANG","连云港",C},
                new[]{"HUAIAN","淮安",C},
                new[]{"YANCHENG","盐城",C},
                new[]{"YANGZHOU","扬州",C},
                new[]{"ZHENJIANG","镇江",C},
                new[]{"TAIZHOU","泰州",C},
                new[]{"SUQIAN","宿迁",C},
                new[]{"HANGZHOU","杭州",C},
                new[]{"NINGBO","宁波",C},
                new[]{"WENZHOU","温州",C},
                new[]{"JIAXING","嘉兴",C},
                new[]{"HUZHOU","湖州",C},
                new[]{"SHAOXING","绍兴",C},
                new[]{"JINHUA","金华",C},
                new[]{"QUZHOU","衢州",C},
                new[]{"ZHOUSHAN","舟山",C},
                new[]{"TAIZHOU ZJ","台州",C},
                new[]{"LISHUI","丽水",C},
                new[]{"HEFEI","合肥",C},
                new[]{"WUHU","芜湖",C},
                new[]{"BENGBU","蚌埠",C},
                new[]{"HUAINAN","淮南",C},
                new[]{"MAANSHAN","马鞍山",C},
                new[]{"HUAIBEI","淮北",C},
                new[]{"TONGLING","铜陵",C},
                new[]{"ANQING","安庆",C},
                new[]{"HUANGSHAN","黄山",C},
                new[]{"CHUZHOU","滁州",C},
                new[]{"FUYANG","阜阳",C},
                new[]{"SUZHOU AH","宿州",C},
                new[]{"LUAN","六安",C},
                new[]{"BOZHOU","亳州",C},
                new[]{"CHIZHOU","池州",C},
                new[]{"XUANCHENG","宣城",C},
                new[]{"FUZHOU","福州",C},
                new[]{"XIAMEN","厦门",C},
                new[]{"PUTIAN","莆田",C},
                new[]{"SANMING","三明",C},
                new[]{"QUANZHOU","泉州",C},
                new[]{"ZHANGZHOU","漳州",C},
                new[]{"NANPING","南平",C},
                new[]{"LONGYAN","龙岩",C},
                new[]{"NINGDE","宁德",C},
                new[]{"NANCHANG","南昌",C},
                new[]{"JINGDEZHEN","景德镇",C},
                new[]{"PINGXIANG","萍乡",C},
                new[]{"JIUJIANG","九江",C},
                new[]{"XINYU","新余",C},
                new[]{"YINGTAN","鹰潭",C},
                new[]{"GANZHOU","赣州",C},
                new[]{"JIAN","吉安",C},
                new[]{"YICHUN","宜春",C},
                new[]{"FUZHOU JX","抚州",C},
                new[]{"SHANGRAO","上饶",C},
                new[]{"JINAN","济南",C},
                new[]{"QINGDAO","青岛",C},
                new[]{"ZIBO","淄博",C},
                new[]{"ZAOZHUANG","枣庄",C},
                new[]{"DONGYING","东营",C},
                new[]{"YANTAI","烟台",C},
                new[]{"WEIFANG","潍坊",C},
                new[]{"JINING","济宁",C},
                new[]{"TAIAN","泰安",C},
                new[]{"WEIHAI","威海",C},
                new[]{"RIZHAO","日照",C},
                new[]{"LINYI","临沂",C},
                new[]{"DEZHOU","德州",C},
                new[]{"LIAOCHENG","聊城",C},
                new[]{"BINZHOU","滨州",C},
                new[]{"HEZE","菏泽",C},
                new[]{"ZHENGZHOU","郑州",C},
                new[]{"KAIFENG","开封",C},
                new[]{"LUOYANG","洛阳",C},
                new[]{"PINGDINGSHAN","平顶山",C},
                new[]{"ANYANG","安阳",C},
                new[]{"HEBI","鹤壁",C},
                new[]{"XINXIANG","新乡",C},
                new[]{"JIAOZUO","焦作",C},
                new[]{"PUYANG","濮阳",C},
                new[]{"XUCHANG","许昌",C},
                new[]{"LUOHE","漯河",C},
                new[]{"SANMENXIA","三门峡",C},
                new[]{"NANYANG","南阳",C},
                new[]{"SHANGQIU","商丘",C},
                new[]{"XINYANG","信阳",C},
                new[]{"ZHOUKOU","周口",C},
                new[]{"ZHUMADIAN","驻马店",C},
                new[]{"JIYUAN","济源",C},
                new[]{"WUHAN","武汉",C},
                new[]{"HUANGSHI","黄石",C},
                new[]{"SHIYAN","十堰",C},
                new[]{"YICHANG","宜昌",C},
                new[]{"XIANGYANG","襄阳",C},
                new[]{"EZHOU","鄂州",C},
                new[]{"JINGMEN","荆门",C},
                new[]{"XIAOGAN","孝感",C},
                new[]{"JINGZHOU","荆州",C},
                new[]{"HUANGGANG","黄冈",C},
                new[]{"XIANNING","咸宁",C},
                new[]{"SUIZHOU","随州",C},
                new[]{"CHANGSHA","长沙",C},
                new[]{"ZHUZHOU","株洲",C},
                new[]{"XIANGTAN","湘潭",C},
                new[]{"HENGYANG","衡阳",C},
                new[]{"SHAOYANG","邵阳",C},
                new[]{"YUEYANG","岳阳",C},
                new[]{"CHANGDE","常德",C},
                new[]{"ZHANGJIAJIE","张家界",C},
                new[]{"YIYANG","益阳",C},
                new[]{"CHENZHOU","郴州",C},
                new[]{"YONGZHOU","永州",C},
                new[]{"HUAIHUA","怀化",C},
                new[]{"LOUDI","娄底",C},
                new[]{"GUANGZHOU","广州",C},
                new[]{"SHAOGUAN","韶关",C},
                new[]{"SHENZHEN","深圳",C},
                new[]{"ZHUHAI","珠海",C},
                new[]{"SHANTOU","汕头",C},
                new[]{"FOSHAN","佛山",C},
                new[]{"JIANGMEN","江门",C},
                new[]{"ZHANJIANG","湛江",C},
                new[]{"MAOMING","茂名",C},
                new[]{"ZHAOQING","肇庆",C},
                new[]{"HUIZHOU","惠州",C},
                new[]{"MEIZHOU","梅州",C},
                new[]{"SHANWEI","汕尾",C},
                new[]{"HEYUAN","河源",C},
                new[]{"YANGJIANG","阳江",C},
                new[]{"QINGYUAN","清远",C},
                new[]{"DONGGUAN","东莞",C},
                new[]{"ZHONGSHAN","中山",C},
                new[]{"CHAOZHOU","潮州",C},
                new[]{"JIEYANG","揭阳",C},
                new[]{"YUNFU","云浮",C},
                new[]{"NANNING","南宁",C},
                new[]{"LIUZHOU","柳州",C},
                new[]{"GUILIN","桂林",C},
                new[]{"WUZHOU","梧州",C},
                new[]{"BEIHAI","北海",C},
                new[]{"FANGCHENGGANG","防城港",C},
                new[]{"QINZHOU","钦州",C},
                new[]{"GUIGANG","贵港",C},
                new[]{"YULIN","玉林",C},
                new[]{"BAISE","百色",C},
                new[]{"HEZHOU","贺州",C},
                new[]{"HECHI","河池",C},
                new[]{"LAIBIN","来宾",C},
                new[]{"CHONGZUO","崇左",C},
                new[]{"HAIKOU","海口",C},
                new[]{"SANYA","三亚",C},
                new[]{"SANSHA","三沙",C},
                new[]{"DANZHOU","儋州",C},
                new[]{"CHENGDU","成都",C},
                new[]{"ZIGONG","自贡",C},
                new[]{"PANZHIHUA","攀枝花",C},
                new[]{"LUZHOU","泸州",C},
                new[]{"DEYANG","德阳",C},
                new[]{"MIANYANG","绵阳",C},
                new[]{"GUANGYUAN","广元",C},
                new[]{"SUINING","遂宁",C},
                new[]{"NEIJIANG","内江",C},
                new[]{"LESHAN","乐山",C},
                new[]{"NANCHONG","南充",C},
                new[]{"MEISHAN","眉山",C},
                new[]{"YIBIN","宜宾",C},
                new[]{"GUANGAN","广安",C},
                new[]{"DAZHOU","达州",C},
                new[]{"YAAN","雅安",C},
                new[]{"BAZHONG","巴中",C},
                new[]{"ZIYANG","资阳",C},
                new[]{"GUIYANG","贵阳",C},
                new[]{"LIUPANSHUI","六盘水",C},
                new[]{"ZUNYI","遵义",C},
                new[]{"ANSHUN","安顺",C},
                new[]{"BIJIE","毕节",C},
                new[]{"TONGREN","铜仁",C},
                new[]{"KUNMING","昆明",C},
                new[]{"QUJING","曲靖",C},
                new[]{"YUXI","玉溪",C},
                new[]{"BAOSHAN","保山",C},
                new[]{"ZHAOTONG","昭通",C},
                new[]{"LIJIANG","丽江",C},
                new[]{"PUER","普洱",C},
                new[]{"LINCANG","临沧",C},
                new[]{"LHASA","拉萨",C},
                new[]{"SHIGATSE","日喀则",C},
                new[]{"CHAMDO","昌都",C},
                new[]{"NYINGCHI","林芝",C},
                new[]{"SHANNAN","山南",C},
                new[]{"NAQU","那曲",C},
                new[]{"XIAN","西安",C},
                new[]{"TONGCHUAN","铜川",C},
                new[]{"BAOJI","宝鸡",C},
                new[]{"XIANYANG","咸阳",C},
                new[]{"WEINAN","渭南",C},
                new[]{"YANAN","延安",C},
                new[]{"HANZHONG","汉中",C},
                new[]{"YULIN SN","榆林",C},
                new[]{"ANKANG","安康",C},
                new[]{"SHANGLUO","商洛",C},
                new[]{"LANZHOU","兰州",C},
                new[]{"JIAYUGUAN","嘉峪关",C},
                new[]{"JINCHANG","金昌",C},
                new[]{"BAIYIN","白银",C},
                new[]{"TIANSHUI","天水",C},
                new[]{"WUWEI","武威",C},
                new[]{"ZHANGYE","张掖",C},
                new[]{"PINGLIANG","平凉",C},
                new[]{"JIUQUAN","酒泉",C},
                new[]{"QINGYANG","庆阳",C},
                new[]{"DINGXI","定西",C},
                new[]{"LONGNAN","陇南",C},
                new[]{"XINING","西宁",C},
                new[]{"HAIDONG","海东",C},
                new[]{"YINCHUAN","银川",C},
                new[]{"SHIZUISHAN","石嘴山",C},
                new[]{"WUZHONG","吴忠",C},
                new[]{"GUYUAN","固原",C},
                new[]{"ZHONGWEI","中卫",C},
                new[]{"URUMQI","乌鲁木齐",C},
                new[]{"KARAMAY","克拉玛依",C},
                new[]{"TURPAN","吐鲁番",C},
                new[]{"HAMI","哈密",C},
                new[]{"TOKYO","东京","Tokyo Standard Time"},
                new[]{"OSAKA","大阪","Tokyo Standard Time"},
                new[]{"KYOTO","京都","Tokyo Standard Time"},
                new[]{"SAPPORO","札幌","Tokyo Standard Time"},
                new[]{"YOKOHAMA","横滨","Tokyo Standard Time"},
                new[]{"NAGOYA","名古屋","Tokyo Standard Time"},
                new[]{"FUKUOKA","福冈","Tokyo Standard Time"},
                new[]{"SEOUL","首尔","Korea Standard Time"},
                new[]{"BUSAN","釜山","Korea Standard Time"},
                new[]{"PYONGYANG","平壤","+9"},
                new[]{"SINGAPORE","新加坡","Singapore Standard Time"},
                new[]{"KUALA LUMPUR","吉隆坡","Singapore Standard Time"},
                new[]{"BANGKOK","曼谷","SE Asia Standard Time"},
                new[]{"HANOI","河内","SE Asia Standard Time"},
                new[]{"HO CHI MINH CITY","胡志明市","SE Asia Standard Time"},
                new[]{"JAKARTA","雅加达","SE Asia Standard Time"},
                new[]{"PHNOM PENH","金边","SE Asia Standard Time"},
                new[]{"VIENTIANE","万象","SE Asia Standard Time"},
                new[]{"YANGON","仰光","Myanmar Standard Time"},
                new[]{"MANILA","马尼拉","China Standard Time"},
                new[]{"DILI","帝力","+9"},
                new[]{"ULAANBAATAR","乌兰巴托","+8"},
                new[]{"NEW DELHI","新德里","India Standard Time"},
                new[]{"MUMBAI","孟买","India Standard Time"},
                new[]{"BANGALORE","班加罗尔","India Standard Time"},
                new[]{"CHENNAI","金奈","India Standard Time"},
                new[]{"KOLKATA","加尔各答","India Standard Time"},
                new[]{"HYDERABAD","海得拉巴","India Standard Time"},
                new[]{"KATHMANDU","加德满都","Nepal Standard Time"},
                new[]{"COLOMBO","科伦坡","Sri Lanka Standard Time"},
                new[]{"DHAKA","达卡","Bangladesh Standard Time"},
                new[]{"KARACHI","卡拉奇","Pakistan Standard Time"},
                new[]{"LAHORE","拉合尔","Pakistan Standard Time"},
                new[]{"ISLAMABAD","伊斯兰堡","Pakistan Standard Time"},
                new[]{"KABUL","喀布尔","Afghanistan Standard Time"},
                new[]{"TEHRAN","德黑兰","Iran Standard Time"},
                new[]{"DUBAI","迪拜","Arabian Standard Time"},
                new[]{"ABU DHABI","阿布扎比","Arabian Standard Time"},
                new[]{"RIYADH","利雅得","Arab Standard Time"},
                new[]{"KUWAIT CITY","科威特城","Arab Standard Time"},
                new[]{"DOHA","多哈","Arab Standard Time"},
                new[]{"MUSCAT","马斯喀特","+4"},
                new[]{"BAGHDAD","巴格达","Arabic Standard Time"},
                new[]{"JERUSALEM","耶路撒冷","Israel Standard Time"},
                new[]{"AMMAN","安曼","Jordan Standard Time"},
                new[]{"BEIRUT","贝鲁特","Middle East Standard Time"},
                new[]{"DAMASCUS","大马士革","+3"},
                new[]{"ISTANBUL","伊斯坦布尔","Turkey Standard Time"},
                new[]{"ANKARA","安卡拉","Turkey Standard Time"},
                new[]{"BAKU","巴库","Azerbaijan Standard Time"},
                new[]{"YEREVAN","埃里温","Caucasus Standard Time"},
                new[]{"TASHKENT","塔什干","West Asia Standard Time"},
                new[]{"ALMATY","阿拉木图","+6"},
                new[]{"ASTANA","阿斯塔纳","+6"},
                new[]{"BISHKEK","比什凯克","+6"},
                new[]{"MALE","马累","+5"},
                new[]{"LONDON","伦敦","GMT Standard Time"},
                new[]{"DUBLIN","都柏林","GMT Standard Time"},
                new[]{"LISBON","里斯本","GMT Standard Time"},
                new[]{"REYKJAVIK","雷克雅未克","UTC"},
                new[]{"PARIS","巴黎","Romance Standard Time"},
                new[]{"MADRID","马德里","W. Europe Standard Time"},
                new[]{"BARCELONA","巴塞罗那","W. Europe Standard Time"},
                new[]{"BERLIN","柏林","W. Europe Standard Time"},
                new[]{"MUNICH","慕尼黑","W. Europe Standard Time"},
                new[]{"FRANKFURT","法兰克福","W. Europe Standard Time"},
                new[]{"HAMBURG","汉堡","W. Europe Standard Time"},
                new[]{"ROME","罗马","W. Europe Standard Time"},
                new[]{"MILAN","米兰","W. Europe Standard Time"},
                new[]{"VENICE","威尼斯","W. Europe Standard Time"},
                new[]{"FLORENCE","佛罗伦萨","W. Europe Standard Time"},
                new[]{"AMSTERDAM","阿姆斯特丹","W. Europe Standard Time"},
                new[]{"BRUSSELS","布鲁塞尔","W. Europe Standard Time"},
                new[]{"ZURICH","苏黎世","W. Europe Standard Time"},
                new[]{"GENEVA","日内瓦","W. Europe Standard Time"},
                new[]{"VIENNA","维也纳","W. Europe Standard Time"},
                new[]{"PRAGUE","布拉格","W. Europe Standard Time"},
                new[]{"WARSAW","华沙","W. Europe Standard Time"},
                new[]{"BUDAPEST","布达佩斯","W. Europe Standard Time"},
                new[]{"STOCKHOLM","斯德哥尔摩","W. Europe Standard Time"},
                new[]{"OSLO","奥斯陆","W. Europe Standard Time"},
                new[]{"COPENHAGEN","哥本哈根","W. Europe Standard Time"},
                new[]{"HELSINKI","赫尔辛基","FLE Standard Time"},
                new[]{"ATHENS","雅典","GTB Standard Time"},
                new[]{"BUCHAREST","布加勒斯特","GTB Standard Time"},
                new[]{"SOFIA","索非亚","FLE Standard Time"},
                new[]{"BELGRADE","贝尔格莱德","Central Europe Standard Time"},
                new[]{"ZAGREB","萨格勒布","Central Europe Standard Time"},
                new[]{"MOSCOW","莫斯科","Russian Standard Time"},
                new[]{"SAINT PETERSBURG","圣彼得堡","Russian Standard Time"},
                new[]{"KIEV","基辅","FLE Standard Time"},
                new[]{"MINSK","明斯克","+3"},
                new[]{"VILNIUS","维尔纽斯","FLE Standard Time"},
                new[]{"RIGA","里加","FLE Standard Time"},
                new[]{"TALLINN","塔林","FLE Standard Time"},
                new[]{"CAIRO","开罗","Egypt Standard Time"},
                new[]{"ALEXANDRIA","亚历山大","Egypt Standard Time"},
                new[]{"CAPE TOWN","开普敦","South Africa Standard Time"},
                new[]{"JOHANNESBURG","约翰内斯堡","South Africa Standard Time"},
                new[]{"DURBAN","德班","South Africa Standard Time"},
                new[]{"PRETORIA","比勒陀利亚","South Africa Standard Time"},
                new[]{"LAGOS","拉各斯","W. Central Africa Standard Time"},
                new[]{"ABUJA","阿布贾","W. Central Africa Standard Time"},
                new[]{"NAIROBI","内罗毕","E. Africa Standard Time"},
                new[]{"ADDIS ABABA","亚的斯亚贝巴","E. Africa Standard Time"},
                new[]{"DAR ES SALAAM","达累斯萨拉姆","E. Africa Standard Time"},
                new[]{"CASABLANCA","卡萨布兰卡","Morocco Standard Time"},
                new[]{"TUNIS","突尼斯","+1"},
                new[]{"KINSHASA","金沙萨","+1"},
                new[]{"ACCRA","阿克拉","UTC"},
                new[]{"DAKAR","达喀尔","UTC"},
                new[]{"NEW YORK","纽约","Eastern Standard Time"},
                new[]{"WASHINGTON","华盛顿","Eastern Standard Time"},
                new[]{"BOSTON","波士顿","Eastern Standard Time"},
                new[]{"PHILADELPHIA","费城","Eastern Standard Time"},
                new[]{"ATLANTA","亚特兰大","Eastern Standard Time"},
                new[]{"MIAMI","迈阿密","Eastern Standard Time"},
                new[]{"DETROIT","底特律","Eastern Standard Time"},
                new[]{"TORONTO","多伦多","Eastern Standard Time"},
                new[]{"MONTREAL","蒙特利尔","Eastern Standard Time"},
                new[]{"OTTAWA","渥太华","Eastern Standard Time"},
                new[]{"QUEBEC","魁北克","Eastern Standard Time"},
                new[]{"HALIFAX","哈利法克斯","Atlantic Standard Time"},
                new[]{"CHICAGO","芝加哥","Central Standard Time"},
                new[]{"HOUSTON","休斯顿","Central Standard Time"},
                new[]{"DALLAS","达拉斯","Central Standard Time"},
                new[]{"NEW ORLEANS","新奥尔良","Central Standard Time"},
                new[]{"MINNEAPOLIS","明尼阿波利斯","Central Standard Time"},
                new[]{"WINNIPEG","温尼伯","Central Standard Time"},
                new[]{"DENVER","丹佛","Mountain Standard Time"},
                new[]{"PHOENIX","菲尼克斯","US Mountain Standard Time"},
                new[]{"SALT LAKE CITY","盐湖城","Mountain Standard Time"},
                new[]{"CALGARY","卡尔加里","Mountain Standard Time"},
                new[]{"EDMONTON","埃德蒙顿","Mountain Standard Time"},
                new[]{"LOS ANGELES","洛杉矶","Pacific Standard Time"},
                new[]{"SAN FRANCISCO","旧金山","Pacific Standard Time"},
                new[]{"SEATTLE","西雅图","Pacific Standard Time"},
                new[]{"SAN DIEGO","圣迭戈","Pacific Standard Time"},
                new[]{"LAS VEGAS","拉斯维加斯","Pacific Standard Time"},
                new[]{"PORTLAND","波特兰","Pacific Standard Time"},
                new[]{"VANCOUVER","温哥华","Pacific Standard Time"},
                new[]{"SACRAMENTO","萨克拉门托","Pacific Standard Time"},
                new[]{"ANCHORAGE","安克雷奇","Alaskan Standard Time"},
                new[]{"HONOLULU","檀香山","Hawaiian Standard Time"},
                new[]{"MEXICO CITY","墨西哥城","-6"},
                new[]{"GUADALAJARA","瓜达拉哈拉","-6"},
                new[]{"MONTERREY","蒙特雷","-6"},
                new[]{"CANCUN","坎昆","-5"},
                new[]{"HAVANA","哈瓦那","Eastern Standard Time"},
                new[]{"PANAMA CITY","巴拿马城","SA Pacific Standard Time"},
                new[]{"GUATEMALA CITY","危地马拉城","Central America Standard Time"},
                new[]{"SAN JOSE CR","圣何塞","Central America Standard Time"},
                new[]{"ST JOHNS","圣约翰斯","Newfoundland Standard Time"},
                new[]{"BOGOTA","波哥大","SA Pacific Standard Time"},
                new[]{"LIMA","利马","SA Pacific Standard Time"},
                new[]{"QUITO","基多","SA Pacific Standard Time"},
                new[]{"RIO BRANCO","里约布兰科","SA Pacific Standard Time"},
                new[]{"CARACAS","加拉加斯","Venezuela Standard Time"},
                new[]{"LA PAZ","拉巴斯","SA Western Standard Time"},
                new[]{"GEORGETOWN","乔治敦","SA Western Standard Time"},
                new[]{"MANAUS","马瑙斯","SA Western Standard Time"},
                new[]{"SAN JUAN PR","圣胡安","SA Western Standard Time"},
                new[]{"SANTIAGO","圣地亚哥","Pacific SA Standard Time"},
                new[]{"SAO PAULO","圣保罗","E. South America Standard Time"},
                new[]{"RIO DE JANEIRO","里约热内卢","E. South America Standard Time"},
                new[]{"BRASILIA","巴西利亚","E. South America Standard Time"},
                new[]{"BUENOS AIRES","布宜诺斯艾利斯","SA Eastern Standard Time"},
                new[]{"MONTEVIDEO","蒙得维的亚","SA Eastern Standard Time"},
                new[]{"CAYENNE","卡宴","SA Eastern Standard Time"},
                new[]{"SYDNEY","悉尼","AUS Eastern Standard Time"},
                new[]{"MELBOURNE","墨尔本","AUS Eastern Standard Time"},
                new[]{"BRISBANE","布里斯班","E. Australia Standard Time"},
                new[]{"CANBERRA","堪培拉","AUS Eastern Standard Time"},
                new[]{"HOBART","霍巴特","Tasmania Standard Time"},
                new[]{"ADELAIDE","阿德莱德","Cen. Australia Standard Time"},
                new[]{"DARWIN","达尔文","AUS Central Standard Time"},
                new[]{"PERTH","珀斯","W. Australia Standard Time"},
                new[]{"AUCKLAND","奥克兰","New Zealand Standard Time"},
                new[]{"WELLINGTON","惠灵顿","New Zealand Standard Time"},
                new[]{"CHRISTCHURCH","基督城","New Zealand Standard Time"},
                new[]{"SUVA","苏瓦","Fiji Standard Time"},
                new[]{"PORT MORESBY","莫尔兹比港","West Pacific Standard Time"},
                new[]{"GUAM","关岛","West Pacific Standard Time"},
                new[]{"APIA","阿皮亚","Samoa Standard Time"},
                new[]{"PAGO PAGO","帕果帕果","-11"},
                new[]{"TAHITI","塔希提","-10"},
                new[]{"HONIARA","霍尼亚拉","+11"},
                new[]{"NOUMEA","努美阿","+11"},
                new[]{"UTC","协调世界时","UTC"}
            };
            for (int i = 0; i < d.Length; i++) All.Add(new CityPreset(d[i][0], d[i][1], d[i][2]));
        }

        public static string LookupCn(string englishName)
        {
            if (string.IsNullOrEmpty(englishName)) return "";
            string u = englishName.Trim().ToUpperInvariant();
            for (int i = 0; i < All.Count; i++)
                if (All[i].En == u) return All[i].Cn;
            return "";
        }

        public static string LookupEnByCn(string chineseName)
        {
            if (string.IsNullOrEmpty(chineseName)) return "";
            string u = chineseName.Trim();
            for (int i = 0; i < All.Count; i++)
                if (All[i].Cn == u) return All[i].En;
            return "";
        }

        public static string LookupZone(string englishName)
        {
            if (string.IsNullOrEmpty(englishName)) return "";
            string u = englishName.Trim().ToUpperInvariant();
            for (int i = 0; i < All.Count; i++)
                if (All[i].En == u) return All[i].Zone;
            return "";
        }
    }

    // -------------------------------------------------------------------------
    // 配置: 纯 key=value ini, 避免任何序列化依赖
    // -------------------------------------------------------------------------
    public static class Config
    {
        // 把可能混杂的城市名严格拆成"纯英文 + 纯中文", 并用内置城市库互相补全。
        // 历史版本曾把联想列表的显示串 "中文 ENGLISH" 误存进英文名段,
        // 导致纯英文相位出现汉字、中文相位该行空白; 这里从数据层一次性清洗干净。
        public static string OnlyLatin(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder b = new StringBuilder();
            bool lastSpace = true;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                          (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '\'';
                if (ok) { b.Append(char.ToUpperInvariant(c)); lastSpace = false; }
                else if (!lastSpace) { b.Append(' '); lastSpace = true; }
            }
            return b.ToString().Trim();
        }

        public static string OnlyCjk(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
                if (s[i] > 0x2e80) b.Append(s[i]);   // 排除所有 ASCII 字母
            return b.ToString().Trim();
        }

        public static bool HasCjk(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++) if (s[i] > 0x2e80) return true;
            return false;
        }

        public static bool CityWasSanitized = false;

        public static City SanitizeCity(string en, string zone, string cn, string second)
        {
            string rawEn = en ?? "";
            string rawCn = cn ?? "";
            string rawSecond = second ?? "";
            string latin = OnlyLatin(rawEn);
            string cjk = OnlyCjk(rawCn);

            if (HasCjk(rawEn) && cjk.Length == 0) cjk = OnlyCjk(rawEn);       // 英文名段里的中文搬过去
            string latinInCn = OnlyLatin(rawCn);
            if (latin.Length == 0 && latinInCn.Length > 0) latin = latinInCn;  // 中文名段里的英文补过来

            if (latin.Length == 0 && cjk.Length > 0) latin = CityPreset.LookupEnByCn(cjk);
            if (cjk.Length == 0 && latin.Length > 0) cjk = CityPreset.LookupCn(latin);

            if (latin != rawEn || cjk != rawCn) CityWasSanitized = true;
            // 第二语言名允许任意文字(含西文/假名等), 只去掉会破坏 ini 分隔符与换行的字符
            string sec = rawSecond.Replace("|", " ").Replace("\r", " ").Replace("\n", " ").Trim();
            return new City(latin, zone ?? "UTC", cjk, sec);
        }

        public static string AppDir;
        public static string IniPath;
        public static string LegacyIniPath;

        // 城市与内容
        public static List<City> Cities = new List<City>();
        public static bool Hour24 = true;
        public static int SecondMode = 3;        // 0关 1翻页秒位 2模拟秒针 3两者
        public static bool SweepSecond = false;
        public static int DialPos = 0;           // 0右下 1右上 2左下 3左上
        public static int FlipMs = 420;
        public static int DisplayMode = 0;       // 0全部/分页 1单城轮播
        public static int RotateSeconds = 12;
        public static int PageSize = 0;          // 0 = 全部城市不分页
        public static int PageSeconds = 12;      // 分页翻页间隔
        public static int CityNameMode = 0;      // 0第一语言(英语) 1第二语言 2双语同时 3第一/第二语言翻页轮播
        public static int CityNameSwapSeconds = 5;
        public static bool ShowWeek = true;
        public static int WeekLang = 0;
        public static bool ShowDate = true;
        public static string DateFormat = "yyyy . MM . dd";
        public static bool ShowTitle = true;
        public static string TitleText = "WORLD  CLOCK";
        public static bool ShowFooter = true;
        public static string FooterText = "FLIP  CLOCK   ·   SCREEN  SAVER";

        // 外观
        // 三类字体: 数字 / 西文 / 中文, 各自独立
        public static string DigitFontName = "Segoe UI Light";
        public static string FontName = "Segoe UI Light";
        public static string CjkFontName = "Microsoft YaHei Light";
        public static float FontSize = 58f;
        // 渲染精细度: 字形位图超采样倍率 1/2/3; 文本渲染等级 0单色 1抗锯齿 2ClearType
        public static int GlyphScale = 2;
        public static int TextQuality = 1;
        public static float CellW = 46f;
        public static float CellH = 78f;
        public static float Gap = 3f;
        public static float RowGap = 6f;
        public static bool ShowGrid = true;
        public static bool ShowSeam = true;
        public static bool Rounded = false;
        public static bool FlipShadow = true;
        // 页面(无翻牌部分)背景固定纯黑, 不参与主题与取色
        public static Color BgColor = Color.Black;
        public static Color BoardColor = Color.FromArgb(20, 21, 22);
        public static Color TextColor = Color.FromArgb(226, 228, 230);
        public static Color GridColor = Color.FromArgb(34, 36, 38);
        public static Color SeamColor = Color.FromArgb(8, 9, 10);
        public static Color AccentColor = Color.FromArgb(120, 220, 200);

        // 行为与性能
        public static bool MultiMonitor = true;
        public static int ExitSensitivity = 12;
        public static bool ExitOnKey = true;
        public static bool ExitOnClick = true;
        public static int Fps = 60;              // 15 / 30 / 60
        public static int VerifyIntervalSeconds = 5;  // 错字符自检间隔(秒), 0=关闭
        public static int CityFlipMode = 0;      // 0同时翻 1从上到下依次翻(仅城市列)
        public static int CityFlipStaggerMs = 45;

        public const int CitySlots = 16;
        public const int TimeSlots = 11;
        public const int WeekSlots = 3;
        public const int TotalSlots = CitySlots + 1 + TimeSlots + 1 + WeekSlots;

        public const string Copyright = "WorldScreenFlip v6.3 by 11004477";
        public const string Version = "v6.3";
        public const string ReleaseNotes = "修复了一些已知问题；增加了一些未知问题。";

        // 多语言 / 第二语言
        public static int UiLanguage = 0;        // 0简体中文 1繁體中文 2English
        public static int SecondLang = 0;        // 0简体中文 1繁體中文 2自定义
        public static string SecondLangLabel = "";

        static Config()
        {
            AppDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WorldScreenFlip");
            IniPath = Path.Combine(AppDir, "settings.ini");
            // 改名后的平滑迁移: 新目录尚无配置时沿用旧目录的 ini (保存仍写新目录)
            LegacyIniPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "FlipClock", "settings.ini");
        }

        public static List<City> DefaultCities()
        {
            List<City> l = new List<City>();
            l.Add(new City("LOS ANGELES", "Pacific Standard Time", "洛杉矶"));
            l.Add(new City("NEW YORK", "Eastern Standard Time", "纽约"));
            l.Add(new City("LONDON", "GMT Standard Time", "伦敦"));
            l.Add(new City("BERLIN", "W. Europe Standard Time", "柏林"));
            l.Add(new City("PARIS", "Romance Standard Time", "巴黎"));
            l.Add(new City("STOCKHOLM", "W. Europe Standard Time", "斯德哥尔摩"));
            l.Add(new City("MOSCOW", "Russian Standard Time", "莫斯科"));
            l.Add(new City("DUBAI", "Arabian Standard Time", "迪拜"));
            l.Add(new City("SHANGHAI", "China Standard Time", "上海"));
            l.Add(new City("SINGAPORE", "Singapore Standard Time", "新加坡"));
            l.Add(new City("TOKYO", "Tokyo Standard Time", "东京"));
            l.Add(new City("PYONGYANG", "+9", "平壤"));
            l.Add(new City("SEOUL", "Korea Standard Time", "首尔"));
            return l;
        }

        public static void SetDefaults()
        {
            Hour24 = true; SecondMode = 3; SweepSecond = false; DialPos = 0;
            FlipMs = 420; DisplayMode = 0; RotateSeconds = 12;
            PageSize = 0; PageSeconds = 12; CityNameMode = 0; CityNameSwapSeconds = 5;
            ShowWeek = true; WeekLang = 0; ShowDate = true; DateFormat = "yyyy . MM . dd";
            ShowTitle = true; TitleText = "WORLD  CLOCK";
            ShowFooter = true; FooterText = "FLIP  CLOCK   ·   SCREEN  SAVER";
            FontName = "Segoe UI Light"; DigitFontName = "Segoe UI Light"; CjkFontName = "Microsoft YaHei Light"; FontSize = 58f;
            GlyphScale = 2; TextQuality = 1;
            CellW = 46f; CellH = 78f; Gap = 3f; RowGap = 6f;
            ShowGrid = true; ShowSeam = true; Rounded = false; FlipShadow = true;
            BgColor = Color.Black;
            BoardColor = Color.FromArgb(20, 21, 22);
            TextColor = Color.FromArgb(226, 228, 230);
            GridColor = Color.FromArgb(34, 36, 38);
            SeamColor = Color.FromArgb(8, 9, 10);
            AccentColor = Color.FromArgb(120, 220, 200);
            MultiMonitor = true; ExitSensitivity = 12; ExitOnKey = true; ExitOnClick = true;
            Fps = 60; CityFlipMode = 0; CityFlipStaggerMs = 45;
            VerifyIntervalSeconds = 5;
            UiLanguage = 0; SecondLang = 0; SecondLangLabel = "";
            Cities = DefaultCities();
        }

        public static string DumpText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# WorldScreenFlip 配置文件 (UTF-8)");
            P(sb, "Hour24", Hour24); P(sb, "SecondMode", SecondMode);
            P(sb, "SweepSecond", SweepSecond); P(sb, "DialPos", DialPos);
            P(sb, "FlipMs", FlipMs); P(sb, "DisplayMode", DisplayMode);
            P(sb, "RotateSeconds", RotateSeconds);
            P(sb, "PageSize", PageSize); P(sb, "PageSeconds", PageSeconds);
            P(sb, "CityNameMode", CityNameMode); P(sb, "CityNameSwapSeconds", CityNameSwapSeconds);
            P(sb, "ShowWeek", ShowWeek); P(sb, "WeekLang", WeekLang);
            P(sb, "ShowDate", ShowDate); P(sb, "DateFormat", DateFormat);
            P(sb, "ShowTitle", ShowTitle); P(sb, "TitleText", TitleText);
            P(sb, "ShowFooter", ShowFooter); P(sb, "FooterText", FooterText);
            P(sb, "FontName", FontName); P(sb, "DigitFontName", DigitFontName);
            P(sb, "CjkFontName", CjkFontName); P(sb, "FontSize", FontSize);
            P(sb, "GlyphScale", GlyphScale); P(sb, "TextQuality", TextQuality);
            P(sb, "CellW", CellW); P(sb, "CellH", CellH);
            P(sb, "Gap", Gap); P(sb, "RowGap", RowGap);
            P(sb, "ShowGrid", ShowGrid); P(sb, "ShowSeam", ShowSeam);
            P(sb, "Rounded", Rounded); P(sb, "FlipShadow", FlipShadow);
            P(sb, "BgColor", BgColor); P(sb, "BoardColor", BoardColor);
            P(sb, "TextColor", TextColor); P(sb, "GridColor", GridColor);
            P(sb, "SeamColor", SeamColor); P(sb, "AccentColor", AccentColor);
            P(sb, "MultiMonitor", MultiMonitor); P(sb, "ExitSensitivity", ExitSensitivity);
            P(sb, "ExitOnKey", ExitOnKey); P(sb, "ExitOnClick", ExitOnClick);
            P(sb, "Fps", Fps); P(sb, "VerifyIntervalSeconds", VerifyIntervalSeconds);
            P(sb, "CityFlipMode", CityFlipMode); P(sb, "CityFlipStaggerMs", CityFlipStaggerMs);
            P(sb, "UiLanguage", UiLanguage); P(sb, "SecondLang", SecondLang);
            P(sb, "SecondLangLabel", SecondLangLabel);
            for (int i = 0; i < Cities.Count; i++)
                P(sb, "CITY" + i, Cities[i].Name + "|" + Cities[i].Zone + "|" + Cities[i].CnName +
                  "|" + (Cities[i].SecondName ?? ""));
            return sb.ToString();
        }

        static void P(StringBuilder sb, string k, bool v) { sb.Append(k).Append('=').Append(v ? "1" : "0").AppendLine(); }
        static void P(StringBuilder sb, string k, int v) { sb.Append(k).Append('=').Append(v.ToString(CultureInfo.InvariantCulture)).AppendLine(); }
        static void P(StringBuilder sb, string k, float v) { sb.Append(k).Append('=').Append(v.ToString("0.###", CultureInfo.InvariantCulture)).AppendLine(); }
        static void P(StringBuilder sb, string k, string v) { sb.Append(k).Append('=').Append((v ?? "").Replace("\r", " ").Replace("\n", " ")).AppendLine(); }
        static void P(StringBuilder sb, string k, Color v) { sb.Append(k).Append('=').Append(ColorToHex(v)).AppendLine(); }

        public static string ColorToHex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        public static Color HexToColor(string s, Color fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return fallback;
                string h = s.Trim().TrimStart('#');
                if (h.Length != 6) return fallback;
                int r = int.Parse(h.Substring(0, 2), NumberStyles.HexNumber);
                int g = int.Parse(h.Substring(2, 2), NumberStyles.HexNumber);
                int b = int.Parse(h.Substring(4, 2), NumberStyles.HexNumber);
                return Color.FromArgb(r, g, b);
            }
            catch { return fallback; }
        }

        // 只有 CITY + 纯数字 才是城市项; 不能让 "CityNameMode" 这类键被误吞
        static bool IsCityKey(string k)
        {
            if (k.Length < 5 || !k.StartsWith("CITY", StringComparison.OrdinalIgnoreCase)) return false;
            for (int i = 4; i < k.Length; i++) if (!char.IsDigit(k[i])) return false;
            return true;
        }

        public static void Load()
        {
            SetDefaults();
            string text = null;
            try { if (File.Exists(IniPath)) text = File.ReadAllText(IniPath, Encoding.UTF8); }
            catch { }
            if (text == null)
            {
                try { if (File.Exists(LegacyIniPath)) text = File.ReadAllText(LegacyIniPath, Encoding.UTF8); }
                catch { }
            }
            if (text == null) return;
            LoadText(text);
            // 检测到历史脏数据被清洗, 立刻写回干净 ini, 避免下次重复处理
            if (CityWasSanitized) Save();
        }

        public static void LoadText(string text)
        {
            SetDefaults();
            CityWasSanitized = false;   // 必须在解析循环(会调用 SanitizeCity)之前复位
            List<City> cs = new List<City>();
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = text.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i];
                if (ln.Length == 0 || ln.TrimStart().StartsWith("#")) continue;
                int p = ln.IndexOf('=');
                if (p <= 0) continue;
                string k = ln.Substring(0, p).Trim();
                string v = ln.Substring(p + 1).Trim();
                if (IsCityKey(k))
                {
                    string[] seg = v.Split('|');
                    if (seg.Length >= 2)
                        cs.Add(SanitizeCity(seg[0].Trim(), seg[1].Trim(),
                                            seg.Length >= 3 ? seg[2].Trim() : "",
                                            seg.Length >= 4 ? seg[3].Trim() : ""));
                }
                else d[k] = v;
            }
            if (cs.Count > 0) Cities = cs;

            Hour24 = B(d, "Hour24", Hour24); SecondMode = I(d, "SecondMode", SecondMode);
            SweepSecond = B(d, "SweepSecond", SweepSecond); DialPos = I(d, "DialPos", DialPos);
            FlipMs = I(d, "FlipMs", FlipMs); DisplayMode = I(d, "DisplayMode", DisplayMode);
            RotateSeconds = I(d, "RotateSeconds", RotateSeconds);
            PageSize = I(d, "PageSize", PageSize); PageSeconds = I(d, "PageSeconds", PageSeconds);
            CityNameMode = I(d, "CityNameMode", CityNameMode);
            CityNameSwapSeconds = I(d, "CityNameSwapSeconds", CityNameSwapSeconds);
            ShowWeek = B(d, "ShowWeek", ShowWeek); WeekLang = I(d, "WeekLang", WeekLang);
            ShowDate = B(d, "ShowDate", ShowDate); DateFormat = S(d, "DateFormat", DateFormat);
            ShowTitle = B(d, "ShowTitle", ShowTitle); TitleText = S(d, "TitleText", TitleText);
            ShowFooter = B(d, "ShowFooter", ShowFooter); FooterText = S(d, "FooterText", FooterText);
            FontName = S(d, "FontName", FontName); DigitFontName = S(d, "DigitFontName", DigitFontName);
            CjkFontName = S(d, "CjkFontName", CjkFontName); FontSize = F(d, "FontSize", FontSize);
            GlyphScale = I(d, "GlyphScale", GlyphScale); TextQuality = I(d, "TextQuality", TextQuality);
            CellW = F(d, "CellW", CellW); CellH = F(d, "CellH", CellH);
            Gap = F(d, "Gap", Gap); RowGap = F(d, "RowGap", RowGap);
            ShowGrid = B(d, "ShowGrid", ShowGrid); ShowSeam = B(d, "ShowSeam", ShowSeam);
            Rounded = B(d, "Rounded", Rounded); FlipShadow = B(d, "FlipShadow", FlipShadow);
            BgColor = C(d, "BgColor", BgColor); BoardColor = C(d, "BoardColor", BoardColor);
            TextColor = C(d, "TextColor", TextColor); GridColor = C(d, "GridColor", GridColor);
            SeamColor = C(d, "SeamColor", SeamColor); AccentColor = C(d, "AccentColor", AccentColor);
            MultiMonitor = B(d, "MultiMonitor", MultiMonitor);
            ExitSensitivity = I(d, "ExitSensitivity", ExitSensitivity);
            ExitOnKey = B(d, "ExitOnKey", ExitOnKey); ExitOnClick = B(d, "ExitOnClick", ExitOnClick);
            Fps = I(d, "Fps", Fps);
            VerifyIntervalSeconds = I(d, "VerifyIntervalSeconds", VerifyIntervalSeconds);
            CityFlipMode = I(d, "CityFlipMode", CityFlipMode);
            CityFlipStaggerMs = I(d, "CityFlipStaggerMs", CityFlipStaggerMs);
            UiLanguage = I(d, "UiLanguage", UiLanguage);
            SecondLang = I(d, "SecondLang", SecondLang);
            SecondLangLabel = S(d, "SecondLangLabel", SecondLangLabel);

            // 夹紧, 防止手改 ini 造成崩溃
            if (FlipMs < 60) FlipMs = 60; if (FlipMs > 2000) FlipMs = 2000;
            if (RotateSeconds < 2) RotateSeconds = 2; if (RotateSeconds > 3600) RotateSeconds = 3600;
            if (PageSeconds < 2) PageSeconds = 2; if (PageSeconds > 3600) PageSeconds = 3600;
            if (CityNameSwapSeconds < 2) CityNameSwapSeconds = 2; if (CityNameSwapSeconds > 3600) CityNameSwapSeconds = 3600;
            if (PageSize < 0) PageSize = 0; if (PageSize > 64) PageSize = 64;
            if (SecondMode < 0 || SecondMode > 3) SecondMode = 3;
            if (DialPos < 0 || DialPos > 3) DialPos = 0;
            if (WeekLang < 0 || WeekLang > 1) WeekLang = 0;
            if (DisplayMode < 0 || DisplayMode > 1) DisplayMode = 0;
            if (CityNameMode < 0 || CityNameMode > 3) CityNameMode = 0;
            if (FontSize < 8f) FontSize = 8f; if (FontSize > 200f) FontSize = 200f;
            if (CellW < 10f) CellW = 10f; if (CellH < 16f) CellH = 16f;
            if (Gap < 0f) Gap = 0f; if (RowGap < 0f) RowGap = 0f;
            if (ExitSensitivity < 0) ExitSensitivity = 0; if (ExitSensitivity > 500) ExitSensitivity = 500;
            if (Fps != 15 && Fps != 30 && Fps != 60) Fps = 60;
            if (VerifyIntervalSeconds < 0 || VerifyIntervalSeconds > 3600) VerifyIntervalSeconds = 5;
            if (CityFlipMode < 0 || CityFlipMode > 1) CityFlipMode = 0;
            if (CityFlipStaggerMs < 0) CityFlipStaggerMs = 0; if (CityFlipStaggerMs > 300) CityFlipStaggerMs = 300;
            if (GlyphScale < 1) GlyphScale = 1; if (GlyphScale > 3) GlyphScale = 3;
            if (TextQuality < 0 || TextQuality > 2) TextQuality = 1;
            if (UiLanguage < 0 || UiLanguage > 2) UiLanguage = 0;
            if (SecondLang < 0 || SecondLang > 2) SecondLang = 0;
            if (SecondLangLabel.Length > 40) SecondLangLabel = SecondLangLabel.Substring(0, 40);
            L10n.Lang = UiLanguage;
            // 页面背景固定纯黑
            BgColor = Color.Black;
            // 二次兜底: 清洗后的英文名现在能命中内置库, 中文名必然补全
            // (第二语言相位留空 = 该城市中文名与外语名确实都未知, 绝不回退显示英文)
            for (int i = 0; i < Cities.Count; i++)
            {
                if (string.IsNullOrEmpty(Cities[i].CnName))
                {
                    string found = CityPreset.LookupCn(Cities[i].Name);
                    if (found.Length > 0) { Cities[i].CnName = found; CityWasSanitized = true; }
                }
            }
        }

        static string S(Dictionary<string, string> d, string k, string dv) { return d.ContainsKey(k) ? d[k] : dv; }
        static bool B(Dictionary<string, string> d, string k, bool dv) { return d.ContainsKey(k) ? d[k] == "1" : dv; }
        static int I(Dictionary<string, string> d, string k, int dv)
        { int v; return d.ContainsKey(k) && int.TryParse(d[k], NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : dv; }
        static float F(Dictionary<string, string> d, string k, float dv)
        { float v; return d.ContainsKey(k) && float.TryParse(d[k], NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : dv; }
        static Color C(Dictionary<string, string> d, string k, Color dv) { return d.ContainsKey(k) ? HexToColor(d[k], dv) : dv; }

        public static void Save()
        {
            try
            {
                if (!Directory.Exists(AppDir)) Directory.CreateDirectory(AppDir);
                File.WriteAllText(IniPath, DumpText(), new UTF8Encoding(false));
            }
            catch { }
        }

        public static int TimerInterval()
        {
            if (Fps == 15) return 66;
            if (Fps == 30) return 33;
            return 16;
        }
    }

    // -------------------------------------------------------------------------
    // 入口
    // -------------------------------------------------------------------------
    public static class Program
    {
        static readonly Stopwatch Sw = Stopwatch.StartNew();
        public static long NowMs() { return Sw.ElapsedMilliseconds; }

        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Config.Load();

            string mode = "/c";
            if (args.Length > 0 && args[0].Length > 0) mode = args[0].ToLowerInvariant();
            IntPtr parent = IntPtr.Zero;

            if (mode.StartsWith("/p"))
            {
                string hs = null;
                if (mode.Length > 3 && (mode[2] == ':' || mode[2] == ' ')) hs = mode.Substring(3).Trim();
                if (args.Length > 1) hs = args[1];
                long h;
                if (hs != null && long.TryParse(hs, out h) && h != 0) parent = new IntPtr(h);
                if (parent != IntPtr.Zero)
                {
                    Application.Run(new SaverForm(true, parent, Rectangle.Empty));
                    return;
                }
                mode = "/c";
            }

            if (mode.StartsWith("/c") || mode == "" || mode == "/configure" || mode == "-c")
            {
                Application.Run(new SettingsForm());
                return;
            }

            List<Form> forms = new List<Form>();
            Screen[] screens = Config.MultiMonitor ? Screen.AllScreens : new Screen[] { Screen.PrimaryScreen };
            for (int i = 0; i < screens.Length; i++)
                forms.Add(new SaverForm(false, IntPtr.Zero, screens[i].Bounds));
            Application.Run(new MultiContext(forms.ToArray()));
        }

        public static void RequestExit()
        {
            List<Form> l = new List<Form>();
            foreach (Form f in Application.OpenForms) l.Add(f);
            for (int i = 0; i < l.Count; i++) l[i].Close();
        }
    }

    public class MultiContext : ApplicationContext
    {
        int count;
        public MultiContext(Form[] forms)
        {
            count = forms.Length;
            for (int i = 0; i < forms.Length; i++)
            {
                forms[i].FormClosed += OnFormClosed;
                forms[i].Show();
            }
        }
        void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            count--;
            if (count <= 0) ExitThread();
        }
    }

    // -------------------------------------------------------------------------
    // Win32: 把预览窗体挂进"屏幕保护程序设置"对话框的小窗
    // -------------------------------------------------------------------------
    public static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] public static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h, int x, int y, int w, int hgt, bool repaint);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int index, int style);

        public const int GWL_STYLE = -16;
        public const int WS_CHILD = 0x40000000;
        public const int WS_POPUP = unchecked((int)0x80000000);

        public static void AttachPreview(Form f, IntPtr parent)
        {
            SetParent(f.Handle, parent);
            int st = GetWindowLong(f.Handle, GWL_STYLE);
            st &= ~WS_POPUP;
            st |= WS_CHILD;
            SetWindowLong(f.Handle, GWL_STYLE, st);
            RECT r;
            if (GetClientRect(parent, out r))
                MoveWindow(f.Handle, 0, 0, Math.Max(1, r.Right - r.Left), Math.Max(1, r.Bottom - r.Top), true);
        }
    }

    // -------------------------------------------------------------------------
    // 单个翻页格子的动画状态
    // -------------------------------------------------------------------------
    public class Cell
    {
        public char Old = ' ';
        public char New = ' ';
        public long Start = 0;
        public bool Animating = false;
    }

    // -------------------------------------------------------------------------
    // 板面: 固定列数的字符矩阵 + 缓存静态画面
    // -------------------------------------------------------------------------
    public class Board
    {
        public Cell[][] Rows = new Cell[0][];
        public Bitmap Cache = null;
        public bool CacheDirty = true;
        public int Cols = Config.TotalSlots;

        public void Resize(int rows)
        {
            Cell[][] nr = new Cell[rows][];
            for (int r = 0; r < rows; r++)
            {
                nr[r] = new Cell[Cols];
                for (int c = 0; c < Cols; c++)
                {
                    if (r < Rows.Length && c < Rows[r].Length) nr[r][c] = Rows[r][c];
                    else nr[r][c] = new Cell();
                }
            }
            Rows = nr;
            CacheDirty = true;
        }

        // cityStaggerMs: 城市列(前 CitySlots 列)逐行延迟, 时钟/星期列恒为 0(同时翻)
        public void Update(string[] lines, long now, int cityStaggerMs)
        {
            if (lines.Length != Rows.Length) Resize(lines.Length);
            for (int r = 0; r < lines.Length; r++)
            {
                string s = lines[r];
                if (s.Length < Cols) s = s.PadRight(Cols, ' ');
                if (s.Length > Cols) s = s.Substring(0, Cols);
                for (int c = 0; c < Cols; c++)
                {
                    Cell cell = Rows[r][c];
                    char target = s[c];
                    if (cell.New != target)
                    {
                        // 若该格仍在动画(含错峰等待期), 画面仍显示 Old, 不能再把 Old 改成 New,
                        // 否则连续两次 Update 会让动画从错误的字符起步, 造成错乱
                        if (!cell.Animating) cell.Old = cell.New;
                        cell.New = target;
                        cell.Start = now + (c < Config.CitySlots ? (long)r * cityStaggerMs : 0L);
                        cell.Animating = true;
                        // 缓存保留"动画前的旧字符"作为恢复源, 不因动画启动而标脏
                    }
                }
            }
        }

        // 收集仍在动画中的格子; 结束的格子放进 finished, 由渲染器立即提交到静态缓存。
        // 这样任何时刻缓存里都是"非动画格子的正确内容", 错峰结束的每一行都能被正确恢复,
        // 不会出现"部分行还停在旧字符"的显示错乱。
        public List<Point> CollectAnimating(long now, int flipMs, out List<Point> finished)
        {
            List<Point> live = new List<Point>();
            finished = new List<Point>();
            for (int r = 0; r < Rows.Length; r++)
                for (int c = 0; c < Cols; c++)
                {
                    Cell cell = Rows[r][c];
                    if (cell.Animating)
                    {
                        if (now - cell.Start >= flipMs) { cell.Animating = false; finished.Add(new Point(c, r)); }
                        else live.Add(new Point(c, r));
                    }
                }
            return live;
        }

        public bool HasAnyAnimating()
        {
            for (int r = 0; r < Rows.Length; r++)
                for (int c = 0; c < Cols; c++)
                    if (Rows[r][c].Animating) return true;
            return false;
        }
    }

    // -------------------------------------------------------------------------
    // 渲染器: 几何布局 + 字符牌位图缓存 + 翻页动画 + 秒针
    // -------------------------------------------------------------------------
    public class Renderer
    {
        public int W, H;
        public float Scale = 1f;
        public float Cw, Ch, StepX, StepY;
        public float X0, Y0;
        public float TitleH = 0f, FooterH = 0f;
        public int Rows = 1;

        Dictionary<char, Bitmap> glyphs = new Dictionary<char, Bitmap>();
        Font fontDigit = null;
        Font fontLatin = null;
        Font fontCjk = null;
        Font fontSmall = null;
        bool fontsOk = false;

        public void Dispose()
        {
            foreach (KeyValuePair<char, Bitmap> kv in glyphs) kv.Value.Dispose();
            glyphs.Clear();
            if (fontDigit != null) fontDigit.Dispose();
            if (fontLatin != null) fontLatin.Dispose();
            if (fontCjk != null) fontCjk.Dispose();
            if (fontSmall != null) fontSmall.Dispose();
            fontDigit = fontLatin = fontCjk = fontSmall = null;
            fontsOk = false;
        }

        static bool FamilyExists(string name)
        {
            try
            {
                FontFamily[] fs = FontFamily.Families;
                for (int i = 0; i < fs.Length; i++)
                    if (string.Equals(fs[i].Name, name, StringComparison.OrdinalIgnoreCase)) return true;
            }
            catch { }
            return false;
        }

        // 系统已安装字体全集(设置页下拉用), 按名称排序
        public static string[] InstalledFontNames()
        {
            try
            {
                List<string> l = new List<string>();
                FontFamily[] fs = FontFamily.Families;
                for (int i = 0; i < fs.Length; i++) l.Add(fs[i].Name);
                l.Sort(StringComparer.OrdinalIgnoreCase);
                return l.ToArray();
            }
            catch { return new string[] { "Segoe UI Light", "Microsoft YaHei Light", "Arial" }; }
        }

        static string PickFont(string wanted, string fallback1, string fallback2)
        {
            if (FamilyExists(wanted)) return wanted;
            if (FamilyExists(fallback1)) return fallback1;
            return fallback2;
        }

        void EnsureFonts()
        {
            if (fontsOk) return;
            float sz = Math.Max(6f, Config.FontSize * Scale);
            string digit = PickFont(Config.DigitFontName, "Segoe UI Light", "Arial");
            string latin = PickFont(Config.FontName, "Segoe UI Light", "Arial");
            string cjk = PickFont(Config.CjkFontName, "Microsoft YaHei Light", latin);
            fontDigit = new Font(digit, sz, FontStyle.Regular, GraphicsUnit.Pixel);
            fontLatin = new Font(latin, sz, FontStyle.Regular, GraphicsUnit.Pixel);
            fontCjk = new Font(cjk, sz * 0.86f, FontStyle.Regular, GraphicsUnit.Pixel);
            fontSmall = new Font(latin, Math.Max(9f, 15f * Scale), FontStyle.Regular, GraphicsUnit.Pixel);
            fontsOk = true;
        }

        static System.Drawing.Text.TextRenderingHint TextHint()
        {
            if (Config.TextQuality == 0) return System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit;
            if (Config.TextQuality == 2) return System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            return System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        }

        public void Layout(int w, int h, int rows)
        {
            W = w; H = h; Rows = Math.Max(1, rows);
            TitleH = (Config.ShowTitle || Config.ShowDate) ? Math.Max(20f, 46f * Math.Min(1f, h / 900f)) : 0f;
            FooterH = Config.ShowFooter ? Math.Max(16f, 34f * Math.Min(1f, h / 900f)) : 0f;
            float margin = Math.Max(6f, 26f * Math.Min(1f, w / 1600f));
            float availW = Math.Max(50f, w - margin * 2f);
            float availH = Math.Max(50f, h - TitleH - FooterH - margin * 2f);
            float baseW = Config.TotalSlots * (Config.CellW + Config.Gap);
            float baseH = Rows * (Config.CellH + Config.RowGap);
            Scale = Math.Min(availW / baseW, availH / baseH);
            if (Scale < 0.05f) Scale = 0.05f;
            if (Scale > 2.2f) Scale = 2.2f;

            Cw = Math.Max(2f, Config.CellW * Scale);
            Ch = Math.Max(4f, Config.CellH * Scale);
            StepX = Cw + Config.Gap * Scale;
            StepY = Ch + Config.RowGap * Scale;
            float boardW = Config.TotalSlots * StepX - Config.Gap * Scale;
            float boardH = Rows * StepY - Config.RowGap * Scale;
            X0 = (w - boardW) / 2f;
            Y0 = TitleH + margin + (availH - boardH) / 2f;
            if (Y0 < TitleH) Y0 = TitleH;

            foreach (KeyValuePair<char, Bitmap> kv in glyphs) kv.Value.Dispose();
            glyphs.Clear();
            if (fontDigit != null) fontDigit.Dispose();
            if (fontLatin != null) fontLatin.Dispose();
            if (fontCjk != null) fontCjk.Dispose();
            if (fontSmall != null) fontSmall.Dispose();
            fontsOk = false;
            EnsureFonts();
        }

        // 启动即预热: 把本次屏保可能用到的所有字符位图一次性生成好,
        // 翻页过程中只做位图合成, 绝不在动画帧里现场 DrawString
        public void Warmup()
        {
            EnsureFonts();
            HashSet<char> set = new HashSet<char>();
            for (char c = '0'; c <= '9'; c++) set.Add(c);
            for (char c = 'A'; c <= 'Z'; c++) set.Add(c);
            for (char c = 'a'; c <= 'z'; c++) set.Add(c);
            set.Add(' '); set.Add(':'); set.Add('.'); set.Add('-'); set.Add('/'); set.Add('|'); set.Add('+');
            string[] zh = { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };
            for (int i = 0; i < zh.Length; i++) for (int j = 0; j < zh[i].Length; j++) set.Add(zh[i][j]);
            for (int i = 0; i < Config.Cities.Count; i++)
            {
                City c = Config.Cities[i];
                string en = c.Name ?? ""; string cn = c.CnName ?? ""; string sec = c.Second();
                for (int j = 0; j < en.Length; j++) set.Add(char.ToUpperInvariant(en[j]));
                for (int j = 0; j < cn.Length; j++) set.Add(cn[j]);
                for (int j = 0; j < sec.Length; j++) set.Add(sec[j]);
            }
            foreach (char c in set) Glyph(c);
        }

        // ---- 脏矩形几何 ----
        public Rectangle CellRect(int r, int c)
        {
            return new Rectangle((int)Math.Floor(X0 + c * StepX),
                                 (int)Math.Floor(Y0 + r * StepY),
                                 (int)Math.Ceiling(Cw) + 1,
                                 (int)Math.Ceiling(Ch) + 1);
        }
        public Rectangle BoardRect()
        {
            return new Rectangle((int)Math.Floor(X0) - 2, (int)Math.Floor(Y0) - 2,
                                 (int)Math.Ceiling(Config.TotalSlots * StepX) + 4,
                                 (int)Math.Ceiling(Rows * StepY) + 4);
        }
        public void GetDial(out float cx, out float cy, out float r)
        {
            r = Math.Max(14f, Math.Min(W, H) * 0.052f);
            float m = Math.Max(6f, 22f * Scale);
            switch (Config.DialPos)
            {
                case 1: cx = W - r - m; cy = r + m; break;
                case 2: cx = r + m; cy = H - r - m; break;
                case 3: cx = r + m; cy = r + m; break;
                default: cx = W - r - m; cy = H - r - m; break;
            }
        }
        public Rectangle DialRect()
        {
            float cx, cy, r; GetDial(out cx, out cy, out r);
            int pad = (int)Math.Ceiling(r) + 3;
            return new Rectangle((int)Math.Floor(cx - r - 3), (int)Math.Floor(cy - r - 3), pad * 2, pad * 2);
        }

        Bitmap Glyph(char c)
        {
            if (glyphs.ContainsKey(c)) return glyphs[c];
            EnsureFonts();
            int iw = Math.Max(2, (int)Math.Round(Cw));
            int ih = Math.Max(4, (int)Math.Round(Ch));
            int S = Config.GlyphScale;                 // 超采样倍率 1/2/3
            Bitmap b = new Bitmap(iw * S, ih * S);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.Clear(Color.Black);
                if (S > 1) g.ScaleTransform(S, S);     // 逻辑坐标仍按 iw x ih, 实际像素更精细
                g.TextRenderingHint = TextHint();
                Rectangle rect = new Rectangle(0, 0, iw, ih);
                if (Config.Rounded)
                {
                    using (GraphicsPath gp = RoundPath(rect, Math.Max(1f, 4f * Scale)))
                    using (SolidBrush br = new SolidBrush(Config.BoardColor)) g.FillPath(br, gp);
                }
                else
                {
                    using (SolidBrush br = new SolidBrush(Config.BoardColor)) g.FillRectangle(br, rect);
                }
                if (Config.ShowGrid)
                {
                    using (Pen p = new Pen(Config.GridColor, 1f)) g.DrawRectangle(p, 0, 0, iw - 1, ih - 1);
                }
                if (c != ' ')
                {
                    // 三类字体: CJK 用中文字体, 数字用数字字体, 其余西文用西文字体
                    Font f = (c > 0x2e80) ? fontCjk : ((c >= '0' && c <= '9') ? fontDigit : fontLatin);
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        using (SolidBrush tb = new SolidBrush(Config.TextColor))
                            g.DrawString(c.ToString(), f, tb, new RectangleF(0, 0, iw, ih), sf);
                    }
                }
                if (Config.ShowSeam)
                {
                    using (SolidBrush sb = new SolidBrush(Config.SeamColor))
                        g.FillRectangle(sb, 0, ih / 2 - 1, iw, 2);
                }
            }
            glyphs[c] = b;
            return b;
        }

        static GraphicsPath RoundPath(Rectangle r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2f;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        void SetFast(Graphics g)
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.SmoothingMode = SmoothingMode.Default;
        }

        // 画某一半牌: upper=true 上半, f = 0..1 的可见高度比例
        void DrawHalf(Graphics g, float x, float y, char c, bool upper, float f)
        {
            if (f <= 0.001f) return;
            Bitmap b = Glyph(c);
            int S = Config.GlyphScale;
            int half = b.Height / 2;                       // 超采样像素
            Rectangle src = upper ? new Rectangle(0, 0, b.Width, half) : new Rectangle(0, half, b.Width, b.Height - half);
            float halfLogical = half / (float)S;
            float hh = halfLogical * f;
            float dy = upper ? (y + halfLogical - hh) : (y + halfLogical);
            RectangleF dst = new RectangleF(x, dy, b.Width / (float)S, hh);
            InterpolationMode old = g.InterpolationMode;
            if (S > 1) g.InterpolationMode = InterpolationMode.HighQualityBicubic;  // 超采样降采样才用高质量插值
            g.DrawImage(b, dst, src, GraphicsUnit.Pixel);
            g.InterpolationMode = old;
        }

        void Shade(Graphics g, float x, float y, bool upper, float f, float strength)
        {
            if (!Config.FlipShadow || strength <= 0f) return;
            int a = (int)(110 * strength);
            if (a <= 0) return;
            float hh = (Ch / 2f) * f;
            float dy = upper ? (y + Ch / 2f - hh) : (y + Ch / 2f);
            using (SolidBrush br = new SolidBrush(Color.FromArgb(a, 0, 0, 0)))
                g.FillRectangle(br, x, dy, Cw, hh);
        }

        void DrawCell(Graphics g, float x, float y, Cell cell, long now, int flipMs)
        {
            if (!cell.Animating) { DrawHalf(g, x, y, cell.New, true, 1f); DrawHalf(g, x, y, cell.New, false, 1f); return; }
            float t = (now - cell.Start) / (float)flipMs;
            if (t >= 1f) { cell.Animating = false; DrawHalf(g, x, y, cell.New, true, 1f); DrawHalf(g, x, y, cell.New, false, 1f); return; }
            if (t < 0f) t = 0f;
            if (t < 0.5f)
            {
                float f = (float)Math.Cos(t * 2.0 * Math.PI * 0.5);
                DrawHalf(g, x, y, cell.Old, false, 1f);
                DrawHalf(g, x, y, cell.Old, true, f);
                Shade(g, x, y, true, f, t * 2f);
            }
            else
            {
                float f = (float)Math.Sin((t - 0.5f) * 2.0 * Math.PI * 0.5);
                DrawHalf(g, x, y, cell.New, true, 1f);
                DrawHalf(g, x, y, cell.Old, false, 1f);
                DrawHalf(g, x, y, cell.New, false, f);
                Shade(g, x, y, false, f, (1f - t) * 2f);
            }
        }

        public void DrawBackground(Graphics g)
        {
            // 页面(没有翻牌的部分)固定纯黑
            g.Clear(Color.Black);
            if (Config.ShowGrid && StepX > 3f)
            {
                using (Pen p = new Pen(Config.GridColor, 1f))
                {
                    for (int c = 0; c <= Config.TotalSlots; c++)
                    {
                        float x = X0 + c * StepX - Config.Gap * Scale / 2f;
                        g.DrawLine(p, x, Y0 - 2f, x, Y0 + Rows * StepY);
                    }
                    for (int r = 0; r <= Rows; r++)
                    {
                        float y = Y0 + r * StepY - Config.RowGap * Scale / 2f;
                        g.DrawLine(p, X0 - 2f, y, X0 + Config.TotalSlots * StepX, y);
                    }
                }
            }
        }

        public void RebuildCache(Board board, long now)
        {
            if (board.Cache == null || board.Cache.Width != W || board.Cache.Height != H)
            {
                if (board.Cache != null) board.Cache.Dispose();
                board.Cache = new Bitmap(Math.Max(1, W), Math.Max(1, H));
            }
            using (Graphics g = Graphics.FromImage(board.Cache))
            {
                SetFast(g);
                g.CompositingMode = CompositingMode.SourceCopy;
                DrawBackground(g);
                g.CompositingMode = CompositingMode.SourceOver;
                for (int r = 0; r < board.Rows.Length; r++)
                    for (int c = 0; c < board.Cols; c++)
                    {
                        Cell cell = board.Rows[r][c];
                        float x = X0 + c * StepX, yy = Y0 + r * StepY;
                        if (cell.Animating)
                        {
                            // 缓存的语义是"动画前的静态画面": 动画中的格子在缓存里保持旧字符,
                            // 否则错峰翻页时缓存会混入中间态, 恢复时产生残影
                            DrawHalf(g, x, yy, cell.Old, true, 1f);
                            DrawHalf(g, x, yy, cell.Old, false, 1f);
                        }
                        else DrawCell(g, x, yy, cell, now, Config.FlipMs);
                    }
                DrawLabels(g);
            }
            board.CacheDirty = false;
        }

        // 增量提交: 把刚结束动画的格子立即画进静态缓存。
        // 逐行错峰时各行在不同帧结束, 靠这个保证"已结束的行"永远能从缓存恢复出新字符,
        // 修复"有间隔时翻页显示错乱"的核心。
        public void CommitCells(Board board, List<Point> finished, long now)
        {
            if (finished.Count == 0) return;
            if (board.Cache == null || board.Cache.Width != W || board.Cache.Height != H) return;
            using (Graphics g = Graphics.FromImage(board.Cache))
            {
                SetFast(g);
                for (int i = 0; i < finished.Count; i++)
                {
                    Point p = finished[i];
                    if (p.Y < 0 || p.Y >= board.Rows.Length || p.X < 0 || p.X >= board.Cols) continue;
                    DrawCell(g, X0 + p.X * StepX, Y0 + p.Y * StepY,
                             board.Rows[p.Y][p.X], now, Config.FlipMs);
                }
            }
        }

        // 自检修复: 只把出错的格子先清成纯黑, 再按当前格子状态重画, 消除残影与错字符
        public void RepairCells(Board board, List<Point> cells)
        {
            if (cells.Count == 0) return;
            if (board.Cache == null || board.Cache.Width != W || board.Cache.Height != H) return;
            using (Graphics g = Graphics.FromImage(board.Cache))
            using (SolidBrush black = new SolidBrush(Color.Black))
            {
                SetFast(g);
                for (int i = 0; i < cells.Count; i++)
                {
                    Point p = cells[i];
                    if (p.Y < 0 || p.Y >= board.Rows.Length || p.X < 0 || p.X >= board.Cols) continue;
                    Cell cell = board.Rows[p.Y][p.X];
                    float x = X0 + p.X * StepX, yy = Y0 + p.Y * StepY;
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.FillRectangle(black, x - 1f, yy - 1f,
                                    (float)Math.Ceiling(Cw) + 2f, (float)Math.Ceiling(Ch) + 2f);
                    g.CompositingMode = CompositingMode.SourceOver;
                    char ch = cell.Animating ? cell.Old : cell.New;
                    DrawHalf(g, x, yy, ch, true, 1f);
                    DrawHalf(g, x, yy, ch, false, 1f);
                }
            }
        }

        // 只重绘 clip 区域: 缓存恢复 + 动画格 + 秒针
        public void RenderRegion(Graphics g, Board board, long now, Rectangle clip)
        {
            Rectangle lim = Rectangle.Intersect(clip, new Rectangle(0, 0, Math.Max(1, W), Math.Max(1, H)));
            if (lim.Width <= 0 || lim.Height <= 0) return;
            SetFast(g);
            if (board.Cache != null)
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(board.Cache, lim, lim, GraphicsUnit.Pixel);
            }
            g.CompositingMode = CompositingMode.SourceOver;
            for (int r = 0; r < board.Rows.Length; r++)
                for (int c = 0; c < board.Cols; c++)
                {
                    Cell cell = board.Rows[r][c];
                    if (!cell.Animating) continue;
                    Rectangle cr = CellRect(r, c);
                    if (!cr.IntersectsWith(lim)) continue;
                    DrawCell(g, X0 + c * StepX, Y0 + r * StepY, cell, now, Config.FlipMs);
                }
            if ((Config.SecondMode & 2) != 0 && lim.IntersectsWith(DialRect()))
                DrawDial(g, DateTime.UtcNow);
        }

        void DrawLabels(Graphics g)
        {
            EnsureFonts();
            if (fontSmall == null) return;
            using (SolidBrush br = new SolidBrush(Color.FromArgb(150, Config.TextColor)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                if (Config.ShowTitle)
                    g.DrawString(Config.TitleText, fontSmall, br, new RectangleF(0, 0, W, TitleH), sf);
                if (Config.ShowDate)
                {
                    string ds;
                    try { ds = DateTime.Now.ToString(Config.DateFormat); }
                    catch { ds = DateTime.Now.ToString("yyyy . MM . dd"); }
                    using (StringFormat sr = new StringFormat())
                    {
                        sr.Alignment = StringAlignment.Far;
                        sr.LineAlignment = StringAlignment.Center;
                        g.DrawString(ds, fontSmall, br, new RectangleF(W * 0.6f, 0, W * 0.38f, TitleH), sr);
                    }
                }
                if (Config.ShowFooter)
                {
                    float fh = Math.Max(16f, FooterH);
                    g.DrawString(Config.FooterText, fontSmall, br, new RectangleF(0, H - fh, W, fh), sf);
                }
            }
        }

        void DrawDial(Graphics g, DateTime utc)
        {
            float cx, cy, r; GetDial(out cx, out cy, out r);
            float sec = utc.Second + (Config.SweepSecond ? utc.Millisecond / 1000f : 0f);
            double ang = sec / 60.0 * Math.PI * 2.0 - Math.PI / 2.0;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush back = new SolidBrush(Color.FromArgb(45, Color.Black)))
                g.FillEllipse(back, cx - r, cy - r, r * 2f, r * 2f);
            using (Pen ring = new Pen(Color.FromArgb(90, Config.AccentColor), Math.Max(1f, 1f * Scale)))
                g.DrawEllipse(ring, cx - r, cy - r, r * 2f, r * 2f);
            for (int i = 0; i < 12; i++)
            {
                double a = i / 12.0 * Math.PI * 2.0 - Math.PI / 2.0;
                float ix = cx + (float)Math.Cos(a) * r * 0.82f;
                float iy = cy + (float)Math.Sin(a) * r * 0.82f;
                float len = (i % 3 == 0) ? r * 0.12f : r * 0.06f;
                using (Pen tp = new Pen(Color.FromArgb(i % 3 == 0 ? 170 : 80, Config.TextColor), Math.Max(1f, 1f * Scale)))
                    g.DrawLine(tp, ix, iy, ix - (float)Math.Cos(a) * len, iy - (float)Math.Sin(a) * len);
            }
            float hx = cx + (float)Math.Cos(ang) * r * 0.72f;
            float hy = cy + (float)Math.Sin(ang) * r * 0.72f;
            using (Pen hp = new Pen(Config.AccentColor, Math.Max(1.2f, 2f * Scale)))
                g.DrawLine(hp, cx, cy, hx, hy);
            using (SolidBrush dot = new SolidBrush(Config.AccentColor))
                g.FillEllipse(dot, cx - r * 0.05f, cy - r * 0.05f, r * 0.1f, r * 0.1f);
            g.SmoothingMode = SmoothingMode.Default;
        }
    }

    // -------------------------------------------------------------------------
    // 屏保窗体 (全屏 / 预览共用) —— 脏矩形渲染, 低性能机器友好
    // -------------------------------------------------------------------------
    public class SaverForm : Form
    {
        readonly bool preview;
        readonly IntPtr parent;
        readonly Rectangle bounds;
        readonly Board board = new Board();
        readonly Renderer renderer = new Renderer();
        readonly Timer timer;
        Point startMouse;
        bool mouseReady = false;
        long lastSecTick = -1;
        long lastNamePhase = -1;
        long lastPagePhase = -1;
        long lastRotatePhase = -1;
        long nameAnchorSec = 0;      // 轮播相位锚点: 保证启动后先播中文
        long lastVerifyPhase = -1;
        string lastDate = "";
        List<Point> lastAnim = new List<Point>();

        public SaverForm(bool isPreview, IntPtr parentHandle, Rectangle screenBounds)
        {
            preview = isPreview;
            parent = parentHandle;
            bounds = screenBounds;

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            Text = "WorldScreenFlip";

            if (preview)
            {
                Native.AttachPreview(this, parent);
            }
            else
            {
                Bounds = bounds;
                TopMost = true;
                Cursor.Hide();
                KeyPreview = true;
                KeyDown += OnKey;
                MouseDown += OnMouseDown;
                MouseMove += OnMouseMove;
            }

            timer = new Timer();
            timer.Interval = Config.TimerInterval();
            timer.Tick += OnTick;
            timer.Start();

            Load += OnLoad;
            FormClosed += (s, e) => { timer.Stop(); timer.Dispose(); renderer.Dispose(); if (board.Cache != null) board.Cache.Dispose(); };
            Resize += (s, e) => { renderer.Layout(ClientSize.Width, ClientSize.Height, Math.Max(1, board.Rows.Length)); renderer.Warmup(); board.CacheDirty = true; };
        }

        void OnLoad(object sender, EventArgs e)
        {
            if (!preview) { Bounds = bounds; Cursor.Hide(); }
            try { startMouse = Cursor.Position; mouseReady = true; }
            catch { mouseReady = false; }
            DateTime utc0 = DateTime.UtcNow;
            nameAnchorSec = utc0.Ticks / TimeSpan.TicksPerSecond;
            lastDate = utc0.ToLocalTime().ToString("yyyyMMdd");
            renderer.Layout(ClientSize.Width, ClientSize.Height, ExpectedRows());
            renderer.Warmup();   // 启动即预热全部字形, 翻页帧只做位图合成
            board.CacheDirty = true;
            RefreshTargets(Program.NowMs(), DateTime.UtcNow, 0);
        }

        void OnKey(object sender, KeyEventArgs e) { if (!preview && Config.ExitOnKey) Program.RequestExit(); }
        void OnMouseDown(object sender, MouseEventArgs e) { if (!preview && Config.ExitOnClick) Program.RequestExit(); }
        void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (preview || !mouseReady) return;
            Point p = Cursor.Position;
            if (Math.Abs(p.X - startMouse.X) > Config.ExitSensitivity || Math.Abs(p.Y - startMouse.Y) > Config.ExitSensitivity)
                Program.RequestExit();
        }

        static DateTime CityTime(City c, DateTime utc)
        {
            double off;
            if (double.TryParse(c.Zone, NumberStyles.Float, CultureInfo.InvariantCulture, out off))
                return utc.AddHours(off);
            if (c.Zone == "UTC") return utc;
            if (c.Zone == "本地时间" || c.Zone == "Local") return utc.ToLocalTime();
            try
            {
                TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(c.Zone);
                return TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
            }
            catch { return utc.ToLocalTime(); }
        }

        static string Pad(string s, int n)
        {
            if (s == null) s = "";
            if (s.Length > n) return s.Substring(0, n);
            return s.PadRight(n, ' ');
        }

        static string WeekText(DateTime local)
        {
            if (!Config.ShowWeek) return "";
            if (Config.WeekLang == 1)
            {
                string[] en = { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" };
                return en[(int)local.DayOfWeek];
            }
            string[] zh = { "周日", "周一", "周二", "周三", "周四", "周五", "周六" };
            return zh[(int)local.DayOfWeek];
        }

        static string TimeText(DateTime local)
        {
            bool flipSec = (Config.SecondMode & 1) != 0;
            if (Config.Hour24)
            {
                string s = local.Hour.ToString("00") + ":" + local.Minute.ToString("00");
                if (flipSec) s += ":" + local.Second.ToString("00");
                return s;
            }
            int h = local.Hour % 12; if (h == 0) h = 12;
            string t = h.ToString("00") + ":" + local.Minute.ToString("00");
            if (flipSec) t += ":" + local.Second.ToString("00");
            t += (local.Hour < 12 ? " AM" : " PM");
            return t;
        }

        // 城市名显示: 0第一语言(英语) 1第二语言 2双语同时 3第一/第二语言翻页轮流(全板统一, 先第二后第一)
        // 渲染层再做一次硬过滤: 即使 ini 被手改脏, 英语相位也绝不出汉字, 第二语言相位也绝不出英文字母
        static string CityNameText(City c, bool showSecondary)
        {
            string en = Config.OnlyLatin(c.Name);
            string cn = c.Second();
            // 第二语言为简体/繁體中文时做硬过滤, 保证该相位不出现 ASCII 字母;
            // 「自定义」允许任意文字(可含西文/假名), 不做过滤
            if (Config.SecondLang != 2) cn = Config.OnlyCjk(cn);
            switch (Config.CityNameMode)
            {
                case 1: return cn;                                  // 纯第二语言
                case 2: return cn.Length == 0 ? en : (cn + " " + en);
                case 3: return showSecondary ? cn : en;
                default: return en;
            }
        }

        int ExpectedRows()
        {
            int n = Config.Cities.Count;
            if (n <= 0) return 1;
            if (Config.DisplayMode == 1) return 1;
            int ps = Config.PageSize;
            if (ps > 0 && ps < n) return ps;
            return n;
        }

        int PageCount()
        {
            int n = Config.Cities.Count;
            if (n <= 0) return 1;
            if (Config.DisplayMode == 1) return n;
            int ps = Config.PageSize;
            if (ps <= 0 || ps >= n) return 1;
            return (n + ps - 1) / ps;
        }

        // 按当前时刻/相位算出"每一行应当显示的字符", 翻页驱动与定时自检共用同一份期望,
        // 保证自检判据与实际画面来源完全一致
        string[] BuildExpectedLines(DateTime utc, out bool showSecond)
        {
            long secTick = utc.Ticks / TimeSpan.TicksPerSecond;
            long namePhase = (secTick - nameAnchorSec) / Math.Max(1, Config.CityNameSwapSeconds);
            long pagePhase = secTick / Math.Max(1, Config.PageSeconds);
            long rotatePhase = secTick / Math.Max(1, Config.RotateSeconds);
            // 全板统一相位: 偶数段播第二语言, 奇数段播英语, 启动后第一段必定是第二语言
            if (namePhase < 0) namePhase = 0;
            showSecond = (namePhase % 2 == 0);
            int pc = PageCount();
            int pageIndex = pc <= 1 ? 0 : (int)(pagePhase % pc);
            int rotateIndex = Config.Cities.Count == 0 ? 0 : (int)(rotatePhase % Config.Cities.Count);

            List<string> lines = new List<string>();
            int n = Config.Cities.Count;
            if (n == 0)
            {
                lines.Add(Pad("NO CITY", Config.CitySlots) + " " + Pad(TimeText(utc.ToLocalTime()), Config.TimeSlots) + " " + Pad("", Config.WeekSlots));
            }
            else if (Config.DisplayMode == 1)
            {
                AddCityLine(lines, Config.Cities[rotateIndex], utc, showSecond);
            }
            else if (Config.PageSize > 0 && Config.PageSize < n)
            {
                int ps = Config.PageSize;
                for (int k = 0; k < ps; k++)
                {
                    int idx = (pageIndex * ps + k) % n;
                    AddCityLine(lines, Config.Cities[idx], utc, showSecond);
                }
            }
            else
            {
                for (int i = 0; i < n; i++) AddCityLine(lines, Config.Cities[i], utc, showSecond);
            }
            return lines.ToArray();
        }

        void RefreshTargets(long now, DateTime utc, int cityStaggerMs)
        {
            bool showSecond;
            string[] lines = BuildExpectedLines(utc, out showSecond);
            if (board.Rows.Length != lines.Length)
            {
                board.Resize(lines.Length);
                renderer.Layout(ClientSize.Width, ClientSize.Height, lines.Length);
                board.CacheDirty = true;
            }
            board.Update(lines, now, cityStaggerMs);
        }

        // 不该显示的错字符: 控制字符 / 代理项 / 私用区 / 替换符 / 缺字方框 / 全角空格
        static bool IllegalChar(char ch)
        {
            if (ch == ' ') return false;
            if (ch < 0x20 || ch == 0x7f) return true;
            if (ch >= 0xd800 && ch <= 0xdfff) return true;
            if (ch >= 0xe000 && ch <= 0xf8ff) return true;
            if (ch == '\ufffd' || ch == '\u25a1' || ch == '\u25af' || ch == '\u3000') return true;
            return false;
        }

        // 城市列当前相位不允许的脚本: 英语相位出现汉字, 第二语言相位出现拉丁字母
        static bool WrongScript(char ch, int col, bool showSecond)
        {
            if (ch == ' ' || col >= Config.CitySlots || IllegalChar(ch)) return false;
            int mode = Config.CityNameMode;
            if (mode == 0 || (mode == 3 && !showSecond)) return ch > 0x2e80;
            if ((mode == 1 || (mode == 3 && showSecond)) && Config.SecondLang != 2)
                return (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z');
            return false;   // 双语同时 / 自定义第二语言允许任意文字
        }

        static char LegalChar(char ch, int col, bool showSecond)
        {
            return (IllegalChar(ch) || WrongScript(ch, col, showSecond)) ? ' ' : ch;
        }

        // 定时自检: 逐格比对"当前应显示字符"与格子状态, 找出错字符/显示错误字符的位置并就地校正
        List<Point> VerifyCells(DateTime utc, out bool structureBad)
        {
            bool showSecond;
            string[] want = BuildExpectedLines(utc, out showSecond);
            structureBad = (want.Length != board.Rows.Length || board.Cols != Config.TotalSlots ||
                            board.Cache == null || board.Cache.Width != renderer.W || board.Cache.Height != renderer.H);
            List<Point> bad = new List<Point>();
            if (structureBad) return bad;
            for (int r = 0; r < board.Rows.Length; r++)
                for (int c = 0; c < board.Cols; c++)
                {
                    char w = c < want[r].Length ? want[r][c] : ' ';
                    char safe = LegalChar(w, c, showSecond);
                    Cell cell = board.Rows[r][c];
                    bool mismatch = (safe != w) || cell.New != safe;
                    bool illegal = IllegalChar(cell.New) || IllegalChar(cell.Old) ||
                                   WrongScript(cell.New, c, showSecond);
                    if (!mismatch && !illegal) continue;
                    if (IllegalChar(cell.Old)) cell.Old = ' ';
                    cell.New = safe;
                    if (!cell.Animating) cell.Old = safe;   // 动画格保留 Old 作为翻页起始
                    bad.Add(new Point(c, r));
                }
            return bad;
        }

        void AddCityLine(List<string> lines, City c, DateTime utc, bool showChinese)
        {
            DateTime local = CityTime(c, utc);
            lines.Add(Pad(CityNameText(c, showChinese), Config.CitySlots) + " " +
                      Pad(TimeText(local), Config.TimeSlots) + " " +
                      Pad(WeekText(local), Config.WeekSlots));
        }

        static List<Rectangle> MergeRects(List<Rectangle> rs)
        {
            List<Rectangle> o = new List<Rectangle>();
            for (int i = 0; i < rs.Count; i++)
            {
                Rectangle a = rs[i];
                bool merged = false;
                for (int j = 0; j < o.Count; j++)
                {
                    Rectangle b = o[j];
                    if (a.Y == b.Y && a.Height == b.Height && a.X <= b.Right + 2 && a.Right + 2 >= b.X)
                    {
                        int x = Math.Min(a.X, b.X), right = Math.Max(a.Right, b.Right);
                        o[j] = new Rectangle(x, b.Y, right - x, b.Height);
                        merged = true; break;
                    }
                }
                if (!merged) o.Add(a);
            }
            return o;
        }

        void OnTick(object sender, EventArgs e)
        {
            long now = Program.NowMs();
            DateTime utc = DateTime.UtcNow;
            long secTick = utc.Ticks / TimeSpan.TicksPerSecond;
            long namePhase = (secTick - nameAnchorSec) / Math.Max(1, Config.CityNameSwapSeconds);
            if (namePhase < 0) namePhase = 0;
            long pagePhase = secTick / Math.Max(1, Config.PageSeconds);
            long rotatePhase = secTick / Math.Max(1, Config.RotateSeconds);

            bool langChanged = namePhase != lastNamePhase;
            bool phaseChanged = secTick != lastSecTick || langChanged ||
                                pagePhase != lastPagePhase || rotatePhase != lastRotatePhase;
            lastSecTick = secTick; lastNamePhase = namePhase;
            lastPagePhase = pagePhase; lastRotatePhase = rotatePhase;
            // 日期跨天时重建一次缓存, 让顶部日期/标题文字刷新
            string today = utc.ToLocalTime().ToString("yyyyMMdd");
            if (today != lastDate) { lastDate = today; board.CacheDirty = true; }
            // 语言相位切换必须全板同时翻: 若逐行错峰, 会出现"一部分行中文、一部分行英文"的混排
            int stagger = langChanged ? 0 : (Config.CityFlipMode == 1 ? Config.CityFlipStaggerMs : 0);
            if (phaseChanged) RefreshTargets(now, utc, stagger);

            List<Point> finished;
            List<Point> anim = board.CollectAnimating(now, Config.FlipMs, out finished);
            if (finished.Count > 0) renderer.CommitCells(board, finished, now);
            List<Rectangle> dirty = new List<Rectangle>();
            for (int i = 0; i < anim.Count; i++) dirty.Add(renderer.CellRect(anim[i].Y, anim[i].X));
            for (int i = 0; i < finished.Count; i++) dirty.Add(renderer.CellRect(finished[i].Y, finished[i].X));
            for (int i = 0; i < lastAnim.Count; i++) dirty.Add(renderer.CellRect(lastAnim[i].Y, lastAnim[i].X));
            lastAnim = anim;

            // 定时自检: 每隔 N 秒(0=关闭)比对全部格子, 及时把错字符/显示错误的格子刷掉。
            // 用 UTC 绝对秒作相位, 多屏同步且不随帧率漂移; 只在无动画时检查, 不误判翻页中间态。
            if (Config.VerifyIntervalSeconds > 0 && anim.Count == 0 && board.Cache != null)
            {
                long verifyPhase = secTick / Config.VerifyIntervalSeconds;
                if (verifyPhase != lastVerifyPhase)
                {
                    lastVerifyPhase = verifyPhase;
                    bool structureBad;
                    List<Point> bad = VerifyCells(utc, out structureBad);
                    if (structureBad)
                    {
                        RefreshTargets(now, utc, 0);
                        board.CacheDirty = true;
                        dirty.Add(ClientRectangle);
                    }
                    else if (bad.Count > 0)
                    {
                        renderer.RepairCells(board, bad);
                        for (int i = 0; i < bad.Count; i++)
                            dirty.Add(renderer.CellRect(bad[i].Y, bad[i].X));
                    }
                }
            }

            if ((Config.SecondMode & 2) != 0 && (Config.SweepSecond || phaseChanged))
                dirty.Add(renderer.DialRect());

            if (board.CacheDirty && anim.Count == 0)
            {
                renderer.RebuildCache(board, now);
                dirty.Add(ClientRectangle);
            }
            if (dirty.Count == 0) return;

            List<Rectangle> merged = MergeRects(dirty);
            for (int i = 0; i < merged.Count; i++) Invalidate(merged[i]);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width < 2 || ClientSize.Height < 2) return;
            long now = Program.NowMs();
            Rectangle clip = e.ClipRectangle;
            if (renderer.W != ClientSize.Width || renderer.H != ClientSize.Height)
            {
                renderer.Layout(ClientSize.Width, ClientSize.Height, Math.Max(1, board.Rows.Length));
                board.CacheDirty = true;
                clip = ClientRectangle;
            }
            if (board.Cache == null || (board.CacheDirty && !board.HasAnyAnimating()))
                renderer.RebuildCache(board, now);
            renderer.RenderRegion(e.Graphics, board, now, clip);
        }

        protected override void OnPaintBackground(PaintEventArgs e) { /* 双缓冲, 不擦背景 */ }
    }

    // -------------------------------------------------------------------------
    // 颜色选择按钮
    // -------------------------------------------------------------------------
    public class ColorButton : Button
    {
        Color value = Color.Black;
        public Color Value
        {
            get { return value; }
            set { this.value = value; Invalidate(); }
        }
        public ColorButton()
        {
            Text = "";   // 绝不让基类 Button 的标准绘制把标签文字画进色块
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Click += OnClickColor;
        }
        void OnClickColor(object sender, EventArgs e)
        {
            using (ColorDialog d = new ColorDialog())
            {
                d.Color = value;
                d.FullOpen = true;
                if (d.ShowDialog() == DialogResult.OK) { value = d.Color; Invalidate(); }
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            // UserPaint + 双缓冲会把父面板已绘制的内容复制进背景, 若不整块擦掉,
            // 相邻 Label 的文字就会以"残影"形式出现在色块边缘(颜色区显示错乱的根因)
            Color back = (Parent != null) ? Parent.BackColor : SystemColors.Control;
            e.Graphics.Clear(back);
            Rectangle r = new Rectangle(6, 6, Math.Max(1, Width - 12), Math.Max(1, Height - 12));
            using (SolidBrush b = new SolidBrush(value)) e.Graphics.FillRectangle(b, r);
            using (Pen p = new Pen(Color.Gray)) e.Graphics.DrawRectangle(p, r);
            // 用 TextRenderer 画十六进制值, 按背景亮度自动选黑/白字, 不依赖 GDI+ 文本裁剪
            int lum = (value.R * 299 + value.G * 587 + value.B * 114) / 1000;
            Color tc = lum > 130 ? Color.Black : Color.White;
            TextRenderer.DrawText(e.Graphics, Config.ColorToHex(value), Font, r, tc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // -------------------------------------------------------------------------
    // 配置对话框: 四个页签, 覆盖城市 / 时间 / 外观 / 行为
    // -------------------------------------------------------------------------
    public class SettingsForm : Form
    {
        readonly string snapshot;
        Panel host;
        int y;
        bool suppressName = false;
        Panel cityHost;
        int suggestShiftStart = 0;
        const int SuggestHeight = 118;

        // 页1 城市
        ListBox lbCities, lbSuggest;
        Panel pnlSuggest;
        TextBox tbCityName, tbCnName, tbSecondName, tbSecondLabel;
        Button btnCityDrop;
        ComboBox cmbZones, cmbDisplay, cmbCityNameMode, cmbSecondLang;
        NumericUpDown numRotate, numPageSize, numPageSeconds, numNameSwap;
        // 页2 时间
        ComboBox cmbHour, cmbSecond, cmbWeek, cmbDialPos;
        CheckBox chkSweep, chkDate, chkTitle, chkFooter;
        TextBox tbDateFormat, tbTitle, tbFooter;
        NumericUpDown numFlip;
        // 页3 外观
        ComboBox cmbTheme, cmbFont, cmbCjkFont, cmbDigitFont, cmbGlyphScale, cmbTextQuality, cmbCityFlip;
        NumericUpDown numFont, numCellW, numCellH, numGap, numRowGap, numStagger;
        CheckBox chkGrid, chkSeam, chkRounded, chkShadow;
        ColorButton cbBoard, cbText, cbGrid, cbSeam, cbAccent;
        // 页4 行为
        CheckBox chkMulti, chkKey, chkClick;
        NumericUpDown numSens, numVerify;
        ComboBox cmbFps, cmbUiLang;
        bool uiReady = false;

        public SettingsForm()
        {
            snapshot = Config.DumpText();
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            ClientSize = new Size(700, 574);
            BackColor = SystemColors.Control;
            BuildAll();
        }

        // 切换界面语言时就地重建整个对话框, 不需要重启进程
        void RebuildAll()
        {
            uiReady = false;
            Apply();
            L10n.Lang = Config.UiLanguage;
            Control[] old = new Control[Controls.Count];
            for (int i = 0; i < Controls.Count; i++) old[i] = Controls[i];
            for (int i = 0; i < old.Length; i++) old[i].Dispose();
            Controls.Clear();
            BuildAll();
        }

        void OnLangChanged(object s, EventArgs e) { if (uiReady) RebuildAll(); }

        void BuildAll()
        {
            Text = L10n.T("WorldScreenFlip · 屏保设置");

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            Controls.Add(tabs);

            TabPage p1 = NewPage(tabs, "城市与时区"); BuildCities(p1);
            TabPage p2 = NewPage(tabs, "时间与内容"); BuildTime(p2);
            TabPage p3 = NewPage(tabs, "外观与主题"); BuildLook(p3);
            TabPage p4 = NewPage(tabs, "行为与性能"); BuildBehavior(p4);
            tabs.SelectedIndexChanged += delegate(object s, EventArgs e)
            { if (pnlSuggest != null) SetSuggestVisible(false); };

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 62;
            Controls.Add(bottom);

            Button btnTest = MakeBtn(bottom, "测试全屏", 12, TestSaver);
            Button btnDir = MakeBtn(bottom, "打开配置目录", 112, OpenDir);
            Button btnReset = MakeBtn(bottom, "恢复默认", 232, DoReset);
            Button btnClean = MakeBtn(bottom, "清洗名称", 352, OnCleanNames);
            Button btnCancel = MakeBtn(bottom, "取消", 492, delegate(object s, EventArgs e) { Config.LoadText(snapshot); Close(); });
            Button btnOk = MakeBtn(bottom, "保存", 592, delegate(object s, EventArgs e) { Apply(); Config.Save(); Close(); });
            btnOk.Font = new Font(btnOk.Font, FontStyle.Bold);
            AcceptButton = btnOk; CancelButton = btnCancel;

            Label cr = new Label();
            cr.Text = Config.Copyright;
            cr.Left = 12; cr.Top = 40; cr.Width = 672; cr.Height = 18;
            cr.Font = new Font("Segoe UI", 8f);
            cr.ForeColor = Color.FromArgb(110, 110, 110);
            cr.TextAlign = ContentAlignment.MiddleCenter;
            bottom.Controls.Add(cr);

            // 联动禁用: 选了某个模式, 与之无关的设置栏自动变灰不可改
            cmbUiLang.SelectedIndexChanged += OnLangChanged;
            cmbDisplay.SelectedIndexChanged += OnUiStateChanged;
            cmbCityNameMode.SelectedIndexChanged += OnUiStateChanged;
            cmbSecond.SelectedIndexChanged += OnUiStateChanged;
            cmbCityFlip.SelectedIndexChanged += OnUiStateChanged;
            chkDate.CheckedChanged += OnUiStateChanged;
            chkTitle.CheckedChanged += OnUiStateChanged;
            chkFooter.CheckedChanged += OnUiStateChanged;
            uiReady = true;
            ApplyEnableStates();
            UpdateZoneLock();
        }

        void OnUiStateChanged(object s, EventArgs e) { if (uiReady) ApplyEnableStates(); }

        static void SetEnabled(Control c, bool en)
        {
            c.Enabled = en;
            Label l = c.Tag as Label;
            if (l != null) l.Enabled = en;
        }
        static void SetVisible(Control c, bool v)
        {
            c.Visible = v;
            Label l = c.Tag as Label;
            if (l != null) l.Visible = v;
        }

        // English 模式要隐藏的 中文相关设置（输入城市时不显示城市中文名）
        Control[] ChineseControls()
        {
            return new Control[] { tbCnName, cmbCjkFont };
        }

        // 第二语言切换后让候选栏与城市列表按新语言重绘
        void OnSecondLangChanged(object s, EventArgs e)
        {
            if (!uiReady) return;
            Apply();
            lbCities.Invalidate(); lbSuggest.Invalidate();
            RefreshSuggestions(tbCityName.Text.Trim());
            ApplyEnableStates();
        }

        // 内置城市库的时区只读: 选中库内城市时禁用时区框, 自定义城市仍可填
        void UpdateZoneLock()
        {
            int i = (lbCities == null) ? -1 : lbCities.SelectedIndex;
            bool locked = false;
            if (i >= 0 && i < Config.Cities.Count)
            {
                City c = Config.Cities[i];
                string z = CityPreset.LookupZone(Config.OnlyLatin(c.Name));
                locked = z.Length > 0 && string.Equals(z, c.Zone, StringComparison.OrdinalIgnoreCase);
            }
            if (cmbZones != null) SetEnabled(cmbZones, !locked);
        }

        void ApplyEnableStates()
        {
            if (!uiReady) return;
            int disp = cmbDisplay.SelectedIndex;
            SetEnabled(numRotate, disp == 1);              // 单城轮播间隔
            SetEnabled(numPageSize, disp == 0);            // 每页城市数
            SetEnabled(numPageSeconds, disp == 0);         // 分页翻页间隔
            SetEnabled(numNameSwap, cmbCityNameMode.SelectedIndex == 3);  // 语言轮播间隔
            bool hasDial = (cmbSecond.SelectedIndex & 2) != 0;            // 2 / 3
            SetEnabled(cmbDialPos, hasDial);
            SetEnabled(chkSweep, hasDial);
            SetEnabled(numStagger, cmbCityFlip.SelectedIndex == 1);       // 逐行间隔
            SetEnabled(tbDateFormat, chkDate.Checked);
            SetEnabled(tbTitle, chkTitle.Checked);
            SetEnabled(tbFooter, chkFooter.Checked);
            SetEnabled(tbSecondLabel, cmbSecondLang.SelectedIndex == 2);
            bool hc = L10n.HideChinese;
            Control[] cc = ChineseControls();
            for (int i = 0; i < cc.Length; i++) SetVisible(cc[i], !hc);
        }

        static Button MakeBtn(Panel p, string text, int x, EventHandler h)
        {
            Button b = new Button();
            b.Text = L10n.T(text); b.Left = x; b.Top = 9; b.Width = 92; b.Height = 28;
            b.Click += h; p.Controls.Add(b); return b;
        }

        TabPage NewPage(TabControl t, string name)
        {
            TabPage p = new TabPage(L10n.T(name));
            t.TabPages.Add(p);
            return p;
        }

        Panel BeginPage(TabPage p)
        {
            Panel h = new Panel();
            h.Dock = DockStyle.Fill; h.AutoScroll = true; h.Padding = new Padding(10);
            p.Controls.Add(h);
            host = h; y = 12;
            return h;
        }

        void Row(string label, Control c, int ctrlW)
        {
            Label l = new Label();
            l.Text = L10n.T(label); l.Left = 14; l.Top = y + 4; l.Width = 175; l.Height = 22;
            l.AutoSize = false; l.TextAlign = ContentAlignment.MiddleLeft;
            host.Controls.Add(l);
            c.Left = 196; c.Top = y; c.Width = ctrlW;
            host.Controls.Add(c);
            y += 30;
            if (c.Tag == null) c.Tag = l;   // 联动禁用时一并让标签变灰
        }
        void Sep(string title)
        {
            Label l = new Label();
            l.Text = L10n.T(title); l.Left = 10; l.Top = y; l.Width = 640; l.Height = 22;
            l.AutoSize = false; l.TextAlign = ContentAlignment.MiddleLeft;
            l.Font = new Font(l.Font, FontStyle.Bold);
            l.ForeColor = Color.FromArgb(40, 80, 120);
            host.Controls.Add(l);
            y += 26;
        }
        CheckBox Chk(string label, bool v)
        {
            CheckBox c = new CheckBox(); c.Text = L10n.T(label); c.Checked = v;
            Row("", c, 300); return c;
        }
        NumericUpDown Num(string label, float v, float min, float max, int dec)
        {
            NumericUpDown n = new NumericUpDown();
            n.Minimum = (decimal)min; n.Maximum = (decimal)max; n.DecimalPlaces = dec;
            n.Value = (decimal)Math.Max(min, Math.Min(max, v));
            Row(label, n, 120); return n;
        }
        ComboBox Cmb(string label, string[] items, int idx)
        {
            ComboBox c = new ComboBox(); c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Items.AddRange(L10n.T(items));
            c.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, idx));
            Row(label, c, 260); return c;
        }
        TextBox Txt(string label, string v)
        {
            TextBox t = new TextBox(); t.Text = v; Row(label, t, 340); return t;
        }
        ColorButton Clr(string label, Color c)
        {
            ColorButton b = new ColorButton(); b.Value = c; Row(label, b, 150); return b;
        }

        // 可输入 + 自动补全的全机字体下拉
        static ComboBox FontCombo(string[] names, string current)
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDown;
            c.MaxDropDownItems = 16;
            c.Items.AddRange(names);
            c.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            c.AutoCompleteSource = AutoCompleteSource.ListItems;
            c.Text = current;
            return c;
        }

        static readonly string[] ZoneList = {
            "Pacific Standard Time", "Eastern Standard Time", "GMT Standard Time",
            "W. Europe Standard Time", "Romance Standard Time", "Russian Standard Time",
            "Arabian Standard Time", "China Standard Time", "Singapore Standard Time",
            "Tokyo Standard Time", "Korea Standard Time", "India Standard Time",
            "AUS Eastern Standard Time", "UTC", "Local", "+5.5", "+9", "-5", "+8"
        };

        void BuildCities(TabPage p)
        {
            cityHost = BeginPage(p);
            Sep("城市列表  (名称 | Windows 时区 ID 或 UTC 偏移小时数, 如 +8 / -5 / +5.5)");
            lbCities = new ListBox();
            lbCities.Left = 14; lbCities.Top = y; lbCities.Width = 420; lbCities.Height = 212;
            lbCities.SelectedIndexChanged += OnCitySel;
            host.Controls.Add(lbCities);
            int yy = y;
            Button bAdd = Btn(yy, "添加", OnCityAdd);
            Button bUpd = Btn(yy + 30, "修改", OnCityUpd);
            Button bDel = Btn(yy + 60, "删除", OnCityDel);
            Button bUp = Btn(yy + 90, "上移", OnCityUp);
            Button bDn = Btn(yy + 120, "下移", OnCityDn);
            Button bSort = Btn(yy + 150, "按时间排序", OnCitySort);
            Button bDef = Btn(yy + 182, "默认表", OnCityDef);
            bSort.Font = new Font(bSort.Font, FontStyle.Bold);
            y += 224;

            Sep("城市库只用中英, 第二语言名由中文名转换或自行填写");
            cmbSecondLang = Cmb("第二语言", new string[] {
                "第二语言 (简体中文)", "第二语言 (繁體中文)", "第二语言 (自定义)" }, Config.SecondLang);
            cmbSecondLang.SelectedIndexChanged += OnSecondLangChanged;
            tbSecondLabel = Txt("自定义语言标签", Config.SecondLangLabel);
            tbCityName = new TextBox();
            tbCityName.TextChanged += OnCityNameText;
            tbCityName.KeyDown += OnCityNameKey;
            Row("英文名 (可联想/手输)", tbCityName, 310);
            btnCityDrop = new Button();
            btnCityDrop.Text = "▼"; btnCityDrop.Left = 512; btnCityDrop.Top = y - 30;
            btnCityDrop.Width = 24; btnCityDrop.Height = 23;
            btnCityDrop.Click += OnCityDropClick;
            host.Controls.Add(btnCityDrop);
            // 联想列表做成内联面板(不悬浮、不重叠、随 AutoScroll 一起滚动):
            // 显示时把下方控件整体下移, 隐藏时上移, 所以不会盖住任何设置项, 也不会位置错位
            pnlSuggest = new Panel();
            pnlSuggest.Left = 196; pnlSuggest.Top = y; pnlSuggest.Width = 340;
            pnlSuggest.Height = 0; pnlSuggest.Visible = false;
            pnlSuggest.BorderStyle = BorderStyle.FixedSingle;
            host.Controls.Add(pnlSuggest);
            lbSuggest = new ListBox();
            lbSuggest.Dock = DockStyle.Fill;
            lbSuggest.Click += OnSuggestClick;
            lbSuggest.KeyDown += OnSuggestKey;
            pnlSuggest.Controls.Add(lbSuggest);
            suggestShiftStart = cityHost.Controls.Count;
            tbCnName = new TextBox();
            Row("中文名 (库内中文名)", tbCnName, 260);
            tbSecondName = new TextBox();
            Row("第二语言名 (可填任意文字)", tbSecondName, 260);
            cmbZones = new ComboBox(); cmbZones.Items.AddRange(ZoneList); cmbZones.DropDownStyle = ComboBoxStyle.DropDown;
            Row("时区 / UTC 偏移", cmbZones, 260);

            cmbCityNameMode = Cmb("城市名显示", new string[] {
                "第一语言 英语 (BEIJING)", "第二语言 (北京)", "双语同时 (北京 BEIJING)", "第一/第二语言翻页轮播 (先第二→第一)" }, Config.CityNameMode);
            numNameSwap = Num("语言轮播间隔 (秒)", Config.CityNameSwapSeconds, 2, 3600, 0);

            cmbDisplay = Cmb("显示方式", new string[] { "全部城市同时显示(可分页)", "单城市轮播" }, Config.DisplayMode);
            numRotate = Num("单城轮播间隔 (秒)", Config.RotateSeconds, 2, 3600, 0);
            numPageSize = Num("每页城市数 (0=全部)", Config.PageSize, 0, 64, 0);
            numPageSeconds = Num("分页翻页间隔 (秒)", Config.PageSeconds, 2, 3600, 0);
            FillCities();
        }

        Button Btn(int top, string text, EventHandler h)
        {
            Button b = new Button();
            b.Text = L10n.T(text); b.Left = 446; b.Top = top; b.Width = 90; b.Height = 26;
            b.Click += h; host.Controls.Add(b); return b;
        }

        void FillCities()
        {
            lbCities.Items.Clear();
            for (int i = 0; i < Config.Cities.Count; i++) lbCities.Items.Add(Config.Cities[i]);
            if (lbCities.Items.Count > 0) lbCities.SelectedIndex = 0;
        }
        void OnCitySel(object s, EventArgs e)
        {
            int i = lbCities.SelectedIndex;
            if (i < 0 || i >= Config.Cities.Count) return;
            suppressName = true;
            tbCityName.Text = Config.Cities[i].Name;
            tbCnName.Text = Config.Cities[i].CnName;
            tbSecondName.Text = Config.Cities[i].SecondName;
            cmbZones.Text = Config.Cities[i].Zone;
            suppressName = false;
            SetSuggestVisible(false);
            if (uiReady) UpdateZoneLock();
        }

        // 内联联想面板: 展开时把下方控件整体下移, 收起时上移, 绝不覆盖其它设置项
        void SetSuggestVisible(bool v)
        {
            if (pnlSuggest.Visible == v) return;
            int delta = v ? SuggestHeight : -SuggestHeight;
            pnlSuggest.Visible = v;
            pnlSuggest.Height = v ? SuggestHeight : 0;
            for (int i = suggestShiftStart; i < cityHost.Controls.Count; i++)
                cityHost.Controls[i].Top += delta;
            y += delta;
        }

        // 联想列表只操作 ListBox, 绝不回写英文名输入框的 Text / SelectionStart / 焦点,
        // 因此中文输入法组字过程不会被打断(不会吞掉第一个字)
        void OnCityNameText(object s, EventArgs e)
        {
            if (suppressName) return;
            if (tbCnName.Text.Trim().Length == 0)
            {
                string cn = CityPreset.LookupCn(tbCityName.Text.Trim());
                if (cn.Length > 0)
                {
                    suppressName = true;
                    tbCnName.Text = cn;
                    suppressName = false;
                }
            }
            RefreshSuggestions(tbCityName.Text.Trim());
            if (uiReady)
            {
                // 手输新名字时视为自定义城市, 解锁时区; 若命中的是库内城市则保持只读
                string z = CityPreset.LookupZone(Config.OnlyLatin(tbCityName.Text));
                SetEnabled(cmbZones, z.Length == 0);
            }
        }

        void RefreshSuggestions(string q)
        {
            lbSuggest.Items.Clear();
            if (q.Length == 0) { SetSuggestVisible(false); return; }
            string uq = q.ToUpperInvariant();
            int added = 0;
            for (int i = 0; i < CityPreset.All.Count && added < 40; i++)
            {
                CityPreset cp = CityPreset.All[i];
                string sec = cp.Second();
                if (cp.En.IndexOf(uq, StringComparison.Ordinal) >= 0 ||
                    sec.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    cp.ToString().IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    lbSuggest.Items.Add(cp);
                    added++;
                }
            }
            if (added == 0) { SetSuggestVisible(false); return; }
            lbSuggest.SelectedIndex = -1;
            SetSuggestVisible(true);
        }

        void OnCityDropClick(object s, EventArgs e)
        {
            // 真正的 toggle: 已经展开时再点就收起, 不会再出现关不掉的情况
            if (pnlSuggest.Visible) { SetSuggestVisible(false); return; }
            string q = tbCityName.Text.Trim();
            if (q.Length == 0)
            {
                lbSuggest.Items.Clear();
                for (int i = 0; i < CityPreset.All.Count && i < 40; i++) lbSuggest.Items.Add(CityPreset.All[i]);
                lbSuggest.SelectedIndex = -1;
                SetSuggestVisible(true);
            }
            else RefreshSuggestions(q);
        }

        void OnSuggestClick(object s, EventArgs e)
        {
            int i = lbSuggest.SelectedIndex;
            if (i < 0) return;
            CityPreset cp = lbSuggest.Items[i] as CityPreset;
            if (cp == null) return;
            suppressName = true;
            tbCityName.Text = cp.En;
            tbCnName.Text = cp.Cn;
            tbSecondName.Text = "";
            cmbZones.Text = cp.Zone;
            suppressName = false;
            SetSuggestVisible(false);
            if (uiReady) SetEnabled(cmbZones, false);   // 库内城市时区只读
            tbCityName.Focus();
            tbCityName.SelectionStart = tbCityName.Text.Length;
        }

        void OnSuggestKey(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { OnSuggestClick(s, EventArgs.Empty); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Escape) { SetSuggestVisible(false); tbCityName.Focus(); e.SuppressKeyPress = true; }
        }

        void OnCityNameKey(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { SetSuggestVisible(false); e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Down && pnlSuggest.Visible && lbSuggest.Items.Count > 0)
            { lbSuggest.Focus(); lbSuggest.SelectedIndex = 0; e.SuppressKeyPress = true; }
            else if (e.KeyCode == Keys.Enter && pnlSuggest.Visible && lbSuggest.SelectedIndex >= 0)
            { OnSuggestClick(s, EventArgs.Empty); e.SuppressKeyPress = true; }
        }

        // 第二语言名允许任意文字; 留空时由中文名按第二语言自动转换
        string ResolveSecond()
        {
            return tbSecondName.Text.Trim().Replace("|", " ").Replace("\r", " ").Replace("\n", " ");
        }

        // 英文名与中文名严格分开: 中文名框为空时才按英文名查内置库
        string ResolveCn(string enName)
        {
            string cn = tbCnName.Text.Trim().Replace("|", " ");
            if (cn.Length > 0) return cn;
            return CityPreset.LookupCn(enName);
        }

        // 添加/修改时把名称规整成 纯英语 + 纯中文 两段, 从入口杜绝中英拼接串入库
        void NormalizeNames()
        {
            string en = tbCityName.Text.Trim();
            string cn = tbCnName.Text.Trim();
            string latin = Config.OnlyLatin(en);
            string cjk = Config.OnlyCjk(cn);

            if (Config.HasCjk(en) && cjk.Length == 0) cjk = Config.OnlyCjk(en);
            string latinInCn = Config.OnlyLatin(cn);
            if (latin.Length == 0 && latinInCn.Length > 0) latin = latinInCn;
            if (latin.Length == 0 && cjk.Length > 0) latin = CityPreset.LookupEnByCn(cjk);
            if (cjk.Length == 0 && latin.Length > 0) cjk = CityPreset.LookupCn(latin);

            suppressName = true;
            tbCityName.Text = latin;
            tbCnName.Text = cjk;
            suppressName = false;
        }

        void OnCityAdd(object s, EventArgs e)
        {
            NormalizeNames();
            string n = tbCityName.Text.Trim().Replace("|", " ").ToUpperInvariant();
            string z = cmbZones.Text.Trim();
            if (n.Length == 0) return;
            if (z.Length == 0) z = CityPreset.LookupZone(n);
            if (z.Length == 0) z = "UTC";
            Config.Cities.Add(new City(n, z, ResolveCn(n), ResolveSecond()));
            SetSuggestVisible(false);
            FillCities(); lbCities.SelectedIndex = Config.Cities.Count - 1;
        }
        void OnCityUpd(object s, EventArgs e)
        {
            int i = lbCities.SelectedIndex; if (i < 0) return;
            NormalizeNames();
            string n = tbCityName.Text.Trim().Replace("|", " ").ToUpperInvariant();
            if (n.Length == 0) return;
            Config.Cities[i] = new City(n, cmbZones.Text.Trim(), ResolveCn(n), ResolveSecond());
            SetSuggestVisible(false);
            FillCities(); lbCities.SelectedIndex = i;
        }
        void OnCityDel(object s, EventArgs e)
        {
            int i = lbCities.SelectedIndex; if (i < 0) return;
            Config.Cities.RemoveAt(i); FillCities();
        }
        void OnCityUp(object s, EventArgs e) { MoveCity(-1); }
        void OnCityDn(object s, EventArgs e) { MoveCity(1); }
        void MoveCity(int d)
        {
            int i = lbCities.SelectedIndex; int j = i + d;
            if (i < 0 || j < 0 || j >= Config.Cities.Count) return;
            City t = Config.Cities[i]; Config.Cities[i] = Config.Cities[j]; Config.Cities[j] = t;
            FillCities(); lbCities.SelectedIndex = j;
        }
        void OnCityDef(object s, EventArgs e) { Config.Cities = Config.DefaultCities(); FillCities(); }

        // 按当前时刻各城市本地时间先后排序 (UTC 偏移升序, 自动含夏令时), 同偏移按英文名
        static double OffsetOf(City c, DateTime utc)
        {
            double off;
            if (double.TryParse(c.Zone, NumberStyles.Float, CultureInfo.InvariantCulture, out off)) return off;
            if (c.Zone == "UTC") return 0;
            if (c.Zone == "本地时间")
            {
                try { return TimeZoneInfo.Local.GetUtcOffset(utc).TotalHours; }
                catch { return 0; }
            }
            try { return TimeZoneInfo.FindSystemTimeZoneById(c.Zone).GetUtcOffset(utc).TotalHours; }
            catch { return 0; }
        }
        void OnCitySort(object s, EventArgs e)
        {
            DateTime utc = DateTime.UtcNow;
            List<City> l = new List<City>(Config.Cities);
            for (int i = 0; i < l.Count; i++)
                for (int j = i + 1; j < l.Count; j++)
                {
                    double a = OffsetOf(l[i], utc), b = OffsetOf(l[j], utc);
                    if (b < a || (b == a && string.Compare(l[j].Name, l[i].Name, StringComparison.Ordinal) < 0))
                    { City t = l[i]; l[i] = l[j]; l[j] = t; }
                }
            Config.Cities = l; FillCities();
        }

        void BuildTime(TabPage p)
        {
            BeginPage(p);
            Sep("时间");
            cmbHour = Cmb("小时制", new string[] { "24 小时 (17:57)", "12 小时 (05:57 PM)" }, Config.Hour24 ? 0 : 1);
            cmbSecond = Cmb("秒显示", new string[] { "关闭", "翻页秒位 (:SS)", "模拟秒针表盘", "两者都要" }, Config.SecondMode);
            chkSweep = Chk("秒针扫秒 (否则为跳秒)", Config.SweepSecond);
            cmbDialPos = Cmb("秒针表盘位置", new string[] { "右下", "右上", "左下", "左上" }, Config.DialPos);
            numFlip = Num("单次翻页时长 (ms)", Config.FlipMs, 60, 2000, 0);
            Sep("附加内容");
            cmbWeek = Cmb("星期", new string[] { "不显示", "中文 (周四)", "英文 (THU)" }, Config.ShowWeek ? (1 + Config.WeekLang) : 0);
            chkDate = Chk("显示日期 (顶部右侧)", Config.ShowDate);
            tbDateFormat = Txt("日期格式", Config.DateFormat);
            chkTitle = Chk("显示顶部标题", Config.ShowTitle);
            tbTitle = Txt("标题文字", Config.TitleText);
            chkFooter = Chk("显示底部文字", Config.ShowFooter);
            tbFooter = Txt("底部文字", Config.FooterText);
        }

        // 主题不再改变页面背景 (固定纯黑), 只改牌面/文字/网格/中缝/强调色
        static void ApplyTheme(string name)
        {
            if (name == "经典黑") { Config.BoardColor = Color.FromArgb(20, 21, 22); Config.TextColor = Color.FromArgb(226, 228, 230); Config.GridColor = Color.FromArgb(34, 36, 38); Config.SeamColor = Color.FromArgb(8, 9, 10); Config.AccentColor = Color.FromArgb(120, 220, 200); }
            else if (name == "暖白") { Config.BoardColor = Color.FromArgb(250, 248, 242); Config.TextColor = Color.FromArgb(48, 46, 42); Config.GridColor = Color.FromArgb(214, 208, 196); Config.SeamColor = Color.FromArgb(238, 234, 226); Config.AccentColor = Color.FromArgb(190, 90, 50); }
            else if (name == "深蓝") { Config.BoardColor = Color.FromArgb(16, 30, 50); Config.TextColor = Color.FromArgb(210, 228, 245); Config.GridColor = Color.FromArgb(30, 52, 80); Config.SeamColor = Color.FromArgb(8, 16, 30); Config.AccentColor = Color.FromArgb(90, 190, 255); }
            else if (name == "墨绿") { Config.BoardColor = Color.FromArgb(16, 32, 28); Config.TextColor = Color.FromArgb(214, 236, 222); Config.GridColor = Color.FromArgb(30, 56, 46); Config.SeamColor = Color.FromArgb(8, 18, 16); Config.AccentColor = Color.FromArgb(130, 220, 150); }
            else if (name == "灰度") { Config.BoardColor = Color.FromArgb(42, 42, 42); Config.TextColor = Color.FromArgb(235, 235, 235); Config.GridColor = Color.FromArgb(58, 58, 58); Config.SeamColor = Color.FromArgb(24, 24, 24); Config.AccentColor = Color.FromArgb(200, 200, 200); }
        }

        void BuildLook(TabPage p)
        {
            BeginPage(p);
            Sep("主题预设 (选择后立即作用于下方色块, 仍可单独微调)");
            cmbTheme = Cmb("主题", new string[] { "经典黑", "暖白", "深蓝", "墨绿", "灰度", "自定义" }, 0);
            cmbTheme.SelectedIndexChanged += OnTheme;
            Sep("字体 (数字 / 西文 / 中文三类分开, 下拉为本机已安装的全部字体)");
            string[] allFonts = Renderer.InstalledFontNames();
            cmbDigitFont = FontCombo(allFonts, Config.DigitFontName);
            Row("数字字体 (0-9/时钟)", cmbDigitFont, 300);
            cmbFont = FontCombo(allFonts, Config.FontName);
            Row("西文字体 (细体更佳)", cmbFont, 300);
            cmbCjkFont = FontCombo(allFonts, Config.CjkFontName);
            Row("中文字体", cmbCjkFont, 300);
            cmbGlyphScale = Cmb("字形超采样倍率", new string[] {
                "1x (最低开销)", "2x (均衡, 推荐)", "3x (最精细, 内存×9)" }, Config.GlyphScale - 1);
            cmbTextQuality = Cmb("文本渲染等级", new string[] {
                "单色 (最快)", "抗锯齿 (推荐)", "ClearType (最精细)" }, Config.TextQuality);
            Sep("格子几何");
            numFont = Num("字号 (px, 基准)", Config.FontSize, 8, 200, 0);
            numCellW = Num("格宽 (px, 基准)", Config.CellW, 10, 200, 0);
            numCellH = Num("格高 (px, 基准)", Config.CellH, 16, 300, 0);
            numGap = Num("列间距 (px, 基准)", Config.Gap, 0, 40, 0);
            numRowGap = Num("行间距 (px, 基准)", Config.RowGap, 0, 60, 0);
            Sep("开关");
            chkGrid = Chk("显示细网格线", Config.ShowGrid);
            chkSeam = Chk("显示翻页中缝", Config.ShowSeam);
            chkRounded = Chk("圆角牌面", Config.Rounded);
            chkShadow = Chk("翻页明暗阴影", Config.FlipShadow);
            Sep("翻页动画 (仅影响城市名那一列, 时钟/星期列始终同时翻页)");
            cmbCityFlip = Cmb("城市列翻页方式", new string[] {
                "同时翻 (整列一起)", "从上到下依次翻 (小间隔)" }, Config.CityFlipMode);
            numStagger = Num("逐行间隔 (ms)", Config.CityFlipStaggerMs, 0, 300, 0);
            Label flipTip = new Label();
            flipTip.Text = L10n.T("依次翻时, 第 N 行城市名比第 1 行晚 N×间隔 启动; 时间列、秒位、星期列不受影响。\n语言轮播/分页切换时, 城市列也会按此方式翻牌(语言相位切换那一帧除外)。");
            flipTip.Left = 14; flipTip.Top = y + 2; flipTip.Width = 640; flipTip.Height = 36;
            flipTip.ForeColor = Color.FromArgb(80, 80, 80);
            host.Controls.Add(flipTip); y += 42;
            Sep("颜色 (页面无翻牌部分固定纯黑 #000000, 其余点击色块取色)");
            cbBoard = Clr("牌面", Config.BoardColor);
            cbText = Clr("文字", Config.TextColor);
            cbGrid = Clr("网格线", Config.GridColor);
            cbSeam = Clr("中缝", Config.SeamColor);
            cbAccent = Clr("秒针强调色", Config.AccentColor);
        }

        void OnTheme(object s, EventArgs e)
        {
            int idx = cmbTheme.SelectedIndex;
            if (idx < 0 || idx >= 5) return;                  // 5 = 自定义
            string[] keys = { "经典黑", "暖白", "深蓝", "墨绿", "灰度" };
            ApplyTheme(keys[idx]);
            cbBoard.Value = Config.BoardColor;
            cbText.Value = Config.TextColor; cbGrid.Value = Config.GridColor;
            cbSeam.Value = Config.SeamColor; cbAccent.Value = Config.AccentColor;
        }

        void BuildBehavior(TabPage p)
        {
            BeginPage(p);
            Sep("语言");
            cmbUiLang = Cmb("界面语言", L10n.LangNames, Config.UiLanguage);
            Label langTip = new Label();
            langTip.Text = L10n.T("选择 English 时隐藏中文名与中文字体设置, 候选栏不再显示城市中文名");
            langTip.Left = 14; langTip.Top = y + 2; langTip.Width = 640; langTip.Height = 22;
            langTip.ForeColor = Color.FromArgb(80, 80, 80);
            host.Controls.Add(langTip); y += 28;
            Sep("显示与退出");
            chkMulti = Chk("在所有显示器上显示 (否则仅主屏)", Config.MultiMonitor);
            chkKey = Chk("按任意键退出屏保", Config.ExitOnKey);
            chkClick = Chk("点击鼠标退出屏保", Config.ExitOnClick);
            numSens = Num("鼠标移动退出阈值 (px)", Config.ExitSensitivity, 0, 500, 0);
            Sep("性能");
            cmbFps = Cmb("渲染帧率", new string[] { "60 帧 (流畅)", "30 帧 (均衡)", "15 帧 (低性能电脑)" },
                         Config.Fps == 15 ? 2 : (Config.Fps == 30 ? 1 : 0));
            Label perf = new Label();
            perf.Text = L10n.T("启动即预热全部字形(翻页帧只做位图合成); 脏矩形渲染每帧只重绘翻牌格与秒针区;\n静态缓存按行增量提交, 逐行错峰翻页也不会错乱; 帧率/超采样/文本渲染等级均可调以适配低性能电脑。");
            perf.Left = 14; perf.Top = y + 2; perf.Width = 640; perf.Height = 44;
            perf.ForeColor = Color.FromArgb(80, 80, 80);
            host.Controls.Add(perf); y += 50;
            numVerify = Num("错字符检查间隔 (秒)", Config.VerifyIntervalSeconds, 0, 3600, 0);
            Label verifyTip = new Label();
            verifyTip.Text = L10n.T("每 N 秒自检全部格子: 发现不该显示的字符或与当前时间/相位不符的字符, 立即只重绘出错的格子; 0 = 关闭");
            verifyTip.Left = 14; verifyTip.Top = y + 2; verifyTip.Width = 640; verifyTip.Height = 30;
            verifyTip.ForeColor = Color.FromArgb(80, 80, 80);
            host.Controls.Add(verifyTip); y += 34;
            Sep("配置文件");
            Label l = new Label();
            l.Text = Config.IniPath;
            l.Left = 14; l.Top = y + 4; l.Width = 640; l.Height = 40;
            l.ForeColor = Color.FromArgb(90, 90, 90);
            host.Controls.Add(l); y += 46;
            Sep("关于与说明");
            Label about = new Label();
            about.Text = "WorldScreenFlip " + Config.Version + L10n.T(" · 翻页世界时钟屏保\r\n") + Config.Copyright +
                         L10n.T("\r\n本项目基于MIT许可开源。") +
                         L10n.T("\r\n更新说明：") + Config.ReleaseNotes +
                         L10n.T("\r\n\r\n闲置触发时间、恢复时是否需要密码，由 Windows「屏幕保护程序设置」控制。\r\n预览窗 (/p) 由系统设置面板自动调用。修改后点「测试全屏」可立即查看效果。");
            about.Left = 14; about.Top = y; about.Width = 640; about.Height = 124;
            host.Controls.Add(about);
        }

        void Apply()
        {
            Config.Hour24 = cmbHour.SelectedIndex == 0;
            Config.SecondMode = cmbSecond.SelectedIndex;
            Config.SweepSecond = chkSweep.Checked;
            Config.DialPos = cmbDialPos.SelectedIndex;
            Config.FlipMs = (int)numFlip.Value;
            Config.DisplayMode = cmbDisplay.SelectedIndex;
            Config.RotateSeconds = (int)numRotate.Value;
            Config.PageSize = (int)numPageSize.Value;
            Config.PageSeconds = (int)numPageSeconds.Value;
            Config.CityNameMode = cmbCityNameMode.SelectedIndex;
            Config.CityNameSwapSeconds = (int)numNameSwap.Value;
            Config.ShowWeek = cmbWeek.SelectedIndex > 0;
            Config.WeekLang = cmbWeek.SelectedIndex == 2 ? 1 : 0;
            Config.ShowDate = chkDate.Checked; Config.DateFormat = tbDateFormat.Text;
            Config.ShowTitle = chkTitle.Checked; Config.TitleText = tbTitle.Text;
            Config.ShowFooter = chkFooter.Checked; Config.FooterText = tbFooter.Text;
            Config.FontName = cmbFont.Text;
            Config.DigitFontName = cmbDigitFont.Text;
            Config.CjkFontName = cmbCjkFont.Text;
            Config.FontSize = (float)numFont.Value;
            Config.GlyphScale = cmbGlyphScale.SelectedIndex + 1;
            Config.TextQuality = cmbTextQuality.SelectedIndex;
            Config.CellW = (float)numCellW.Value; Config.CellH = (float)numCellH.Value;
            Config.Gap = (float)numGap.Value; Config.RowGap = (float)numRowGap.Value;
            Config.ShowGrid = chkGrid.Checked; Config.ShowSeam = chkSeam.Checked;
            Config.Rounded = chkRounded.Checked; Config.FlipShadow = chkShadow.Checked;
            Config.BgColor = Color.Black;
            Config.BoardColor = cbBoard.Value;
            Config.TextColor = cbText.Value; Config.GridColor = cbGrid.Value;
            Config.SeamColor = cbSeam.Value; Config.AccentColor = cbAccent.Value;
            Config.MultiMonitor = chkMulti.Checked;
            Config.ExitOnKey = chkKey.Checked; Config.ExitOnClick = chkClick.Checked;
            Config.ExitSensitivity = (int)numSens.Value;
            Config.VerifyIntervalSeconds = (int)numVerify.Value;
            int[] fps = { 60, 30, 15 };
            Config.Fps = fps[Math.Max(0, Math.Min(2, cmbFps.SelectedIndex))];
            Config.CityFlipMode = cmbCityFlip.SelectedIndex;
            Config.CityFlipStaggerMs = (int)numStagger.Value;
            Config.UiLanguage = cmbUiLang.SelectedIndex;
            Config.SecondLang = cmbSecondLang.SelectedIndex;
            Config.SecondLangLabel = tbSecondLabel.Text;
        }

        // 立即把列表里所有城市名规整为 纯英语 + 纯中文 两段, 用于修历史 ini 残留的拼接串
        void OnCleanNames(object s, EventArgs e)
        {
            int fixedCount = 0;
            for (int i = 0; i < Config.Cities.Count; i++)
            {
                City c = Config.Cities[i];
                City n = Config.SanitizeCity(c.Name, c.Zone, c.CnName, c.SecondName);
                if (n.Name != c.Name || n.CnName != c.CnName)
                {
                    Config.Cities[i] = n;
                    fixedCount++;
                }
            }
            FillCities();
            MessageBox.Show(fixedCount == 0
                ? L10n.T("城市名已是规范的「英语 + 中文」。")
                : L10n.T("已清洗 ") + fixedCount + L10n.T(" 个城市的名称，点「保存」写入配置。"),
                L10n.T("清洗名称"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        void TestSaver(object s, EventArgs e)
        {
            Apply(); Config.Save();
            try { Process.Start(Application.ExecutablePath, "/s"); }
            catch (Exception ex) { MessageBox.Show(L10n.T("无法启动测试: ") + ex.Message); }
        }
        void OpenDir(object s, EventArgs e)
        {
            try { if (!Directory.Exists(Config.AppDir)) Directory.CreateDirectory(Config.AppDir); Process.Start("explorer.exe", Config.AppDir); }
            catch { }
        }
        void DoReset(object s, EventArgs e)
        {
            if (MessageBox.Show(L10n.T("恢复所有设置(含城市列表)为默认?"), L10n.T("确认"), MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            Config.LoadText(""); Config.Save(); Close();
            MessageBox.Show(L10n.T("已恢复默认, 请重新打开设置查看。"));
        }
    }
}

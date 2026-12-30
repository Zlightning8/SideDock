using System.Collections.Generic;
using System.Windows;

namespace SideDock;

internal static class UiText
{
    internal const string DefaultLanguage = "zh-CN";
    internal static readonly Dictionary<string, string> Languages = new() {
        [DefaultLanguage] = "简体中文", ["zh-TW"] = "繁體中文", ["en-US"] = "English", ["ja-JP"] = "日本語"
    };
    internal static string NormalizeLanguage(string? code) =>
        code != null && Languages.ContainsKey(code) ? code : DefaultLanguage;

    internal static string CurrentLanguage { get; private set; } = DefaultLanguage;
    static ResourceDictionary? resources;

    internal static void ApplyLanguage(string code)
    {
        CurrentLanguage = NormalizeLanguage(code);
        var next = new ResourceDictionary();
        foreach (var key in Catalog.Keys) next["Ui." + key] = Tr(key);
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        dictionaries.Add(next);
        if (resources != null) dictionaries.Remove(resources);
        resources = next;
    }

    internal static string Tr(string key) => Catalog[key].For(CurrentLanguage);
    internal static string Tr(string key, params object?[] args) => string.Format(Tr(key), args);

    internal sealed record Translation(string Simplified, string Traditional, string English, string Japanese)
    {
        internal string For(string language) => language switch {
            "zh-TW" => Traditional, "en-US" => English, "ja-JP" => Japanese, _ => Simplified
        };
    }

    internal static readonly Dictionary<string, Translation> Catalog = new() {
        ["App"] = new("侧边快捷栏", "側邊快捷列", "SideDock", "SideDock"),
        ["Settings"] = new("快捷栏设置", "快捷列設定", "SideDock settings", "SideDock の設定"),
        ["Appearance"] = new("快捷栏外观", "快捷列外觀", "Dock appearance", "ドックの外観"),
        ["RevealHint"] = new("鼠标移到所选屏幕边缘即可唤出快捷栏。", "將滑鼠移到所選螢幕邊緣即可顯示快捷列。", "Move to the selected screen edge to show the dock.", "選んだ画面の端にカーソルを移動するとドックが表示されます。"),
        ["Preview"] = new("实时预览", "即時預覽", "Live preview", "プレビュー"),
        ["Language"] = new("界面语言 / Language", "介面語言 / Language", "Language", "表示言語 / Language"),
        ["ResetAppearance"] = new("恢复默认外观", "還原預設外觀", "Reset appearance", "外観をリセット"),
        ["Cancel"] = new("取消", "取消", "Cancel", "キャンセル"),
        ["Save"] = new("保存", "儲存", "Save", "保存"),
        ["Position"] = new("停靠位置", "停駐位置", "Dock position", "表示位置"),
        ["Top"] = new("上方", "上方", "Top", "上"),
        ["Bottom"] = new("下方", "下方", "Bottom", "下"),
        ["Left"] = new("左侧", "左側", "Left", "左"),
        ["Right"] = new("右侧", "右側", "Right", "右"),
        ["PanelSize"] = new("容器尺寸", "容器大小", "Dock size", "ドックのサイズ"),
        ["Auto"] = new("自动调整", "自動調整", "Automatic", "自動調整"),
        ["Manual"] = new("手动调整", "手動調整", "Manual", "手動調整"),
        ["Width"] = new("宽度", "寬度", "Width", "幅"),
        ["Height"] = new("高度", "高度", "Height", "高さ"),
        ["PanelWidth"] = new("容器宽度", "容器寬度", "Dock width", "ドックの幅"),
        ["PanelHeight"] = new("容器高度", "容器高度", "Dock height", "ドックの高さ"),
        ["AutoHint"] = new("宽高随图标数量和可用空间自动调整。", "寬高會依圖示數量與可用空間自動調整。", "Size adapts to the icons and available space.", "アイコンの数と空き領域に応じて自動調整します。"),
        ["ManualHint"] = new("横竖切换时自动对调宽高。", "切換橫向與直向時自動對調寬高。", "Width and height swap when the dock rotates.", "縦横を切り替えると幅と高さが入れ替わります。"),
        ["LimitedSize"] = new("受图标或屏幕大小限制，实际为 {0:0} × {1:0} px。", "受圖示或螢幕大小限制，實際為 {0:0} × {1:0} px。", "Adjusted to {0:0} × {1:0} px to fit the icons and screen.", "画面とアイコンに合わせて {0:0} × {1:0} px で表示します。"),
        ["InvalidSize"] = new("宽度和高度都需要填写正整数。", "寬度和高度都必須填入正整數。", "Enter positive whole numbers for width and height.", "幅と高さには正の整数を入力してください。"),
        ["IconSize"] = new("图标大小", "圖示大小", "Icon size", "アイコンのサイズ"),
        ["Spacing"] = new("图标间距", "圖示間距", "Icon spacing", "アイコンの間隔"),
        ["Zoom"] = new("悬停放大倍数", "懸停放大倍率", "Hover magnification", "ホバー時の拡大率"),
        ["ZoomPercent"] = new("悬停放大倍数（百分比）", "懸停放大倍率（百分比）", "Hover magnification (percent)", "ホバー時の拡大率（%）"),
        ["Transparency"] = new("背景透明度", "背景透明度", "Background transparency", "背景の透明度"),
        ["Opaque"] = new("不透明", "不透明", "Opaque", "不透明"),
        ["Transparent"] = new("全透明", "全透明", "Transparent", "透明"),
        ["Startup"] = new("开机启动", "開機啟動", "Start with Windows", "Windows と同時に起動"),
        ["StartupHint"] = new("登录 Windows 后自动运行，快捷栏保持隐藏。", "登入 Windows 後自動執行，快捷列保持隱藏。", "Start hidden when you sign in to Windows.", "サインイン時にドックを非表示で起動します。"),
        ["StartupError"] = new("无法读取启动项。", "無法讀取啟動項目。", "Cannot read startup settings. ", "スタートアップ設定を読み取れません。"),
        ["SaveError"] = new("无法保存快捷栏设置", "無法儲存快捷列設定", "Cannot save dock settings", "ドックの設定を保存できません"),
        ["Open"] = new("打开", "開啟", "Open", "開く"),
        ["OpenLocation"] = new("打开所在文件夹", "開啟所在資料夾", "Open file location", "保存場所を開く"),
        ["ChangeIconMenu"] = new("更改图标…", "變更圖示…", "Change icon…", "アイコンを変更…"),
        ["PropertiesMenu"] = new("属性…", "內容…", "Properties…", "プロパティ…"),
        ["Remove"] = new("从快捷栏移除", "從快捷列移除", "Remove from dock", "ドックから削除"),
        ["Show"] = new("显示快捷栏", "顯示快捷列", "Show dock", "ドックを表示"),
        ["AddShortcutMenu"] = new("添加快捷方式…", "新增捷徑…", "Add shortcut…", "ショートカットを追加…"),
        ["AddFolderMenu"] = new("添加文件夹…", "新增資料夾…", "Add folder…", "フォルダーを追加…"),
        ["SettingsMenu"] = new("快捷栏设置…", "快捷列設定…", "Dock settings…", "ドックの設定…"),
        ["Pin"] = new("固定屏幕", "固定螢幕", "Choose display", "ディスプレイを選択"),
        ["FollowPrimary"] = new("跟随主屏幕", "跟隨主螢幕", "Follow primary display", "メイン画面に合わせる"),
        ["Offline"] = new("已选屏幕离线，暂用主屏", "所選螢幕離線，暫用主螢幕", "Display offline. Using primary display.", "選択した画面が未接続のためメイン画面を使用中"),
        ["Display"] = new("屏幕", "螢幕", "Display", "画面"),
        ["Primary"] = new("主屏", "主螢幕", "Primary", "メイン"),
        ["ImportMenu"] = new("导入快捷方式列表…", "匯入捷徑清單…", "Import shortcuts…", "ショートカットをインポート…"),
        ["ExportMenu"] = new("导出快捷方式列表…", "匯出捷徑清單…", "Export shortcuts…", "ショートカットをエクスポート…"),
        ["ConfigFolder"] = new("打开配置文件夹", "開啟設定資料夾", "Open settings folder", "設定フォルダーを開く"),
        ["Exit"] = new("退出快捷栏", "結束快捷列", "Exit SideDock", "SideDock を終了"),
        ["AddFile"] = new("添加快捷方式或文件", "新增捷徑或檔案", "Add shortcuts or files", "ショートカットまたはファイルを追加"),
        ["AddFolder"] = new("添加文件夹到快捷栏", "將資料夾新增至快捷列", "Add folders to dock", "ドックにフォルダーを追加"),
        ["Duplicates"] = new("快捷栏中已存在这些项目。", "快捷列中已有這些項目。", "These items are already in the dock.", "これらの項目は既にドックにあります。"),
        ["FileTypes"] = new("应用与快捷方式", "應用程式與捷徑", "Apps and shortcuts", "アプリとショートカット"),
        ["AllFiles"] = new("所有文件", "所有檔案", "All files", "すべてのファイル"),
        ["FolderPanel"] = new("快捷栏文件夹", "快捷列資料夾", "Dock folder", "ドックのフォルダー"),
        ["Back"] = new("返回上一级", "返回上一層", "Go up one level", "上の階層に戻る"),
        ["Explorer"] = new("在资源管理器中打开", "在檔案總管中開啟", "Open in File Explorer", "エクスプローラーで開く"),
        ["Prev"] = new("上一页", "上一頁", "Previous page", "前のページ"),
        ["Next"] = new("下一页", "下一頁", "Next page", "次のページ"),
        ["FolderPreview"] = new("文件夹预览", "資料夾預覽", "Folder preview", "フォルダーのプレビュー"),
        ["AccessDenied"] = new("没有权限读取此文件夹", "沒有權限讀取此資料夾", "Access to this folder is denied.", "このフォルダーへのアクセス権がありません。"),
        ["Unreadable"] = new("暂时无法读取此文件夹", "暫時無法讀取此資料夾", "Cannot read this folder right now.", "このフォルダーを読み取れません。"),
        ["Reading"] = new("正在读取…", "正在讀取…", "Loading…", "読み込み中…"),
        ["EmptyFolder"] = new("这里还没有应用、快捷方式或子文件夹", "這裡還沒有應用程式、捷徑或子資料夾", "No apps, shortcuts or subfolders", "アプリ、ショートカット、サブフォルダーはありません"),
        ["HideTemporary"] = new("松开临时隐藏", "放開以暫時隱藏", "Release to hide temporarily", "離して一時的に非表示"),
        ["Count"] = new("{0} 个项目", "{0} 個項目", "Items: {0}", "{0} 項目"),
        ["DragEffect"] = new("快捷栏拖动效果", "快捷列拖曳效果", "Dock drag effect", "ドックのドラッグ効果"),
        ["AddDrop"] = new("松开即可添加", "放開即可新增", "Drop to add", "離して追加"),
        ["AddShortcut"] = new("添加快捷方式", "新增捷徑", "Add shortcut", "ショートカット追加"),
        ["KeepFiles"] = new("原文件会保留在原处", "原始檔案會保留在原處", "Originals stay in place", "元のファイルは残ります"),
        ["AddHint"] = new("拖入应用，或点此选择", "拖入應用程式或點此選擇", "Drag here or click to add", "ドラッグまたはクリック"),
        ["RemoveHint"] = new("松开移除快捷方式", "放開以移除捷徑", "Release to remove shortcut", "離してショートカットを削除"),
        ["ScrollHint"] = new("滚轮翻页", "滾輪翻頁", "Scroll for pages", "ホイールで移動"),
        ["ChangeIcon"] = new("更改图标", "變更圖示", "Change icon", "アイコンの変更"),
        ["ChooseImage"] = new("选择图片…", "選擇圖片…", "Choose image…", "画像を選択…"),
        ["Restore"] = new("恢复默认", "還原預設", "Reset", "元に戻す"),
        ["Colors"] = new("彩色文件夹", "彩色資料夾", "Folder colors", "フォルダーの色"),
        ["IconNote"] = new("仅更改快捷栏中的图标。支持 ICO、PNG 和 JPG 图片，请保留原图。", "只變更快捷列中的圖示。支援 ICO、PNG 和 JPG 圖片，請保留原圖。", "Changes only the dock icon. Use ICO, PNG or JPG and keep the original image in place.", "ドックのアイコンだけを変更します。ICO、PNG、JPG に対応しています。元の画像は移動しないでください。"),
        ["DefaultIcon"] = new("默认图标", "預設圖示", "Default icon", "既定のアイコン"),
        ["ChooseIcon"] = new("选择图标图片", "選擇圖示圖片", "Choose an icon image", "アイコン画像を選択"),
        ["ImageType"] = new("图标和图片", "圖示和圖片", "Icons and images", "アイコンと画像"),
        ["ImageError"] = new("无法读取图片或图片完全透明，请重新选择。", "無法讀取圖片或圖片完全透明，請重新選擇。", "This image is unreadable or fully transparent. Choose another image.", "画像が読み取れないか完全に透明です。別の画像を選んでください。"),
        ["Blue"] = new("天蓝", "天藍", "Sky blue", "空色"),
        ["Teal"] = new("青绿", "青綠", "Teal", "青緑"),
        ["Green"] = new("草绿", "草綠", "Grass green", "若草色"),
        ["Amber"] = new("琥珀", "琥珀", "Amber", "琥珀色"),
        ["Coral"] = new("珊瑚红", "珊瑚紅", "Coral", "コーラル"),
        ["Rose"] = new("玫瑰粉", "玫瑰粉", "Rose pink", "ローズピンク"),
        ["Purple"] = new("紫罗兰", "紫羅蘭", "Violet", "すみれ色"),
        ["Properties"] = new("快捷方式属性", "捷徑內容", "Shortcut properties", "ショートカットのプロパティ"),
        ["ShortcutPath"] = new("快捷方式路径", "捷徑路徑", "Shortcut path", "ショートカットのパス"),
        ["ItemPath"] = new("项目路径", "項目路徑", "Item path", "項目のパス"),
        ["TargetPath"] = new("目标路径", "目標路徑", "Target path", "リンク先"),
        ["Close"] = new("关闭", "關閉", "Close", "閉じる"),
        ["Copy"] = new("复制路径", "複製路徑", "Copy path", "パスをコピー"),
        ["Copied"] = new("已复制", "已複製", "Copied", "コピーしました"),
        ["CopyError"] = new("未能复制", "無法複製", "Copy failed", "コピーできません"),
        ["Locate"] = new("在文件资源管理器中显示", "在檔案總管中顯示", "Show in File Explorer", "エクスプローラーで表示"),
        ["LocationError"] = new("无法打开位置", "無法開啟位置", "Cannot open location", "保存場所を開けません"),
        ["Missing"] = new("当前找不到该项目，请检查磁盘连接或路径。", "目前找不到該項目，請檢查磁碟連線或路徑。", "Item not found. Check the drive connection or path.", "項目が見つかりません。ドライブの接続とパスを確認してください。"),
        ["MissingFolder"] = new("找不到所在文件夹，请检查磁盘连接和路径。", "找不到所在資料夾，請檢查磁碟連線和路徑。", "Folder not found. Check the drive connection and path.", "フォルダーが見つかりません。ドライブの接続とパスを確認してください。"),
        ["Export"] = new("导出快捷方式列表", "匯出捷徑清單", "Export shortcuts", "ショートカットのエクスポート"),
        ["Shortcuts"] = new("快捷方式", "捷徑", "Shortcuts", "ショートカット"),
        ["ListType"] = new("SideDock 快捷方式列表", "SideDock 捷徑清單", "SideDock shortcuts", "SideDock ショートカット"),
        ["ExportDone"] = new("已导出 {0} 个项目。文件可能含有启动参数，请妥善保管。", "已匯出 {0} 個項目。檔案可能含有啟動參數，請妥善保管。", "Exported items: {0}. Keep this file safe as it may contain launch arguments.", "{0} 項目をエクスポートしました。起動引数が含まれる場合があるため、安全に保管してください。"),
        ["Import"] = new("导入快捷方式列表", "匯入捷徑清單", "Import shortcuts", "ショートカットのインポート"),
        ["BackupType"] = new("SideDock 列表或配置备份", "SideDock 清單或設定備份", "SideDock list or settings backup", "SideDock リストまたは設定バックアップ"),
        ["RocketType"] = new("RocketDock 配置", "RocketDock 設定", "RocketDock settings", "RocketDock 設定"),
        ["EmptyList"] = new("列表为空，已保留当前快捷方式。", "清單為空，已保留目前的捷徑。", "The list is empty. Your shortcuts are unchanged.", "リストが空です。現在のショートカットを保持しました。"),
        ["SameList"] = new("列表与当前快捷方式相同。", "清單與目前的捷徑相同。", "The list matches your current shortcuts.", "リストは現在のショートカットと同じです。"),
        ["Trust"] = new("只导入可信来源的列表。导入不会启动程序，也不会更改外观和屏幕设置。", "請只匯入可信來源的清單。匯入不會啟動程式，也不會變更外觀和螢幕設定。", "Only import trusted lists. Importing does not launch apps or change appearance or display settings.", "信頼できるリストのみインポートしてください。アプリの起動や外観、画面設定の変更は行いません。"),
        ["Append"] = new("追加", "新增", "Append", "追加"),
        ["Skipped"] = new("追加时跳过", "新增時略過", "Skipped on append", "追加時にスキップ"),
        ["ConfirmReplace"] = new("确认替换", "確認取代", "Confirm replacement", "置き換えを確定"),
        ["ListPreview"] = new("列表预览 · {0} 个项目", "清單預覽 · {0} 個項目", "List preview · Items: {0}", "リストのプレビュー · {0} 項目"),
        ["Merge"] = new("追加 {0} 个新项目，跳过 {1} 个已有项目", "新增 {0} 個項目，略過 {1} 個已有項目", "Append new entries ({0}) and skip duplicates ({1})", "新規 {0} 件を追加し、重複 {1} 件をスキップ"),
        ["Replace"] = new("替换当前 {0} 个项目，自动备份原列表", "取代目前的 {0} 個項目，自動備份原清單", "Replace current entries ({0}) and back up the original list", "現在の {0} 項目を置き換え、元のリストをバックアップ"),
        ["ConfigPath"] = new("配置位置", "設定檔位置", "Settings file", "設定ファイル"),
        ["BackupTip"] = new("如果配置损坏，可在退出后用同目录下的 .bak 副本恢复。", "若設定檔損毀，請退出後用同一目錄下的 .bak 副本還原。", "If the file is damaged, exit SideDock and restore the .bak copy in the same folder.", "設定が破損した場合は、終了後に同じフォルダー内の .bak ファイルから復元できます。"),
        ["BadConfig"] = new("快捷栏配置不完整。", "快捷列設定不完整。", "The dock settings are incomplete.", "ドックの設定が不完全です。"),
        ["ExportCollision"] = new("请另选文件名，避免覆盖正在使用的配置或备份。", "請另選檔名，避免覆寫使用中的設定或備份。", "Choose a different file name to avoid overwriting your settings or backup.", "設定やバックアップを上書きしないよう、別のファイル名を選んでください。"),
        ["Extension"] = new("请使用 .json 扩展名保存快捷方式列表。", "請使用 .json 副檔名儲存捷徑清單。", "Save the shortcut list with the .json extension.", "リストの拡張子を .json にしてください。"),
        ["BadJson"] = new("无法读取快捷方式列表，请检查 JSON 格式（第 {0} 行）。", "無法讀取捷徑清單，請檢查 JSON 格式（第 {0} 行）。", "Cannot read the list. Check the JSON at line {0}.", "リストを読み取れません。JSON の {0} 行目を確認してください。"),
        ["MissingItems"] = new("文件中缺少快捷方式列表（Items）。", "檔案中缺少捷徑清單（Items）。", "The file is missing the shortcut list (Items).", "ファイルにリスト（Items）がありません。"),
        ["BadPath"] = new("第 {0} 个项目缺少有效的绝对路径，未导入任何项目。", "第 {0} 個項目缺少有效的絕對路徑，未匯入任何項目。", "Item {0} needs a valid absolute path. Nothing was imported.", "項目 {0} の絶対パスが無効なため、インポートを中止しました。"),
        ["StartupPath"] = new("无法定位 Windows 启动文件夹或程序路径。", "找不到 Windows 啟動資料夾或程式路徑。", "Cannot find the Windows Startup folder or app path.", "Windows のスタートアップフォルダーまたはアプリのパスが見つかりません。"),
        ["StartupConflict"] = new("启动文件夹中已有其他同名快捷方式，请先检查 SideDock.lnk。", "啟動資料夾已有同名捷徑，請先檢查 SideDock.lnk。", "A different shortcut already exists. Check SideDock.lnk in the Startup folder.", "同名のショートカットがあります。スタートアップフォルダーの SideDock.lnk を確認してください。"),
    };
}

namespace KeyOrchestra.App;

/// <summary>
/// Simple bilingual localization helper.
/// Switching language requires reopening windows in this prototype.
/// </summary>
public static class I18n
{
    public static string Language { get; set; } = "zh";

    public static bool IsChinese => Language == "zh";

    public static string Of(string zh, string en) => IsChinese ? zh : en;

    // Window titles
    public static string AppTitle => Of("键盘指挥家", "KeyOrchestra");
    public static string SettingsTitle => Of("设置", "Settings");
    public static string BindingDialogAddTitle => Of("添加绑定", "Add Binding");
    public static string BindingDialogEditTitle => Of("编辑绑定", "Edit Binding");

    // Main window
    public static string Modes => Of("模式", "Modes");
    public static string NewMode => Of("+ 新建模式", "+ New Mode");
    public static string AddBinding => Of("+ 添加绑定", "+ Add Binding");
    public static string Settings => Of("设置", "Settings");
    public static string BindingCountTemplate => Of("{0} 个绑定", "{0} binding");
    public static string BindingCountPluralTemplate => Of("{0} 个绑定", "{0} bindings");
    public static string NoBindingsHint => Of("当前模式没有绑定，点击右上角添加", "No bindings in this mode. Click + to add one.");
    public static string StatusHint => Of("全局按下组合键触发 · 最小化到托盘", "Press keys globally to trigger · Minimize to tray");

    // Sidebar
    public static string SidebarTitle => Of("工作模式", "Work Modes");
    public static string SidebarHint => Of("切换模式以查看快捷键绑定", "Switch modes to view bindings");
    public static string SidebarTriggerHint => Of("提示：全局按下对应组合键即可触发", "Hint: press the corresponding key combination globally to trigger.");
    public static string Config => Of("配置", "Config");
    public static string Test => Of("测试", "Test");
    public static string Edit => Of("编辑", "Edit");
    public static string Testing => Of("正在测试", "Testing");
    public static string Triggered => Of("已触发", "Triggered");
    public static string Blocked => Of("已阻止", "Blocked");
    public static string ReservedByWindows => Of("{0} 被 Windows 系统快捷键保留", "{0} is reserved by Windows");

    // Binding dialog
    public static string KeyComboHint => Of("按键组合（点击此处后按下按键）", "Key Combination (click here then press keys)");
    public static string KeyComboPlaceholder => Of("按下按键...", "Press keys...");
    public static string ActionName => Of("动作名称", "Action Name");
    public static string Description => Of("描述", "Description");
    public static string ActionType => Of("动作类型", "Action Type");
    public static string ProgramPathHint => Of("程序路径或名称（例如：code, explorer, C:\\app.exe）", "Program path or name (e.g., code, explorer, C:\\app.exe)");
    public static string UrlHint => Of("URL（例如：https://github.com）", "URL (e.g., https://github.com)");
    public static string BrowseProgram => Of("浏览程序...", "Browse for program...");
    public static string Save => Of("保存", "Save");
    public static string Cancel => Of("取消", "Cancel");
    public static string OK => Of("确定", "OK");

    // Settings dialog
    public static string ShowAnimation => Of("触发时显示动画", "Show animation when triggering");
    public static string AutoCollapseSidebar => Of("关闭主窗口时自动收起边栏", "Auto collapse sidebar when closing main window");
    public static string AnimationDuration => Of("动画时长", "Animation Duration");
    public static string Fast => Of("快", "Fast");
    public static string Slow => Of("慢", "Slow");
    public static string HookPriority => Of("钩子优先级", "Hook Priority");
    public static string PriorityHigh => Of("高 - 始终触发 KeyOrchestra 并阻塞其他应用", "High - always trigger KeyOrchestra and block other apps");
    public static string PriorityMedium => Of("中 - 跳过 Windows 系统快捷键，其余触发（推荐）", "Medium - skip Windows system shortcuts, otherwise trigger (recommended)");
    public static string PriorityLow => Of("低 - 不触发 KeyOrchestra，让其他应用处理按键", "Low - never trigger KeyOrchestra, let other apps handle keys");
    public static string PriorityNote => Of("注意：中优先级仅跳过已知的 Windows 系统快捷键，无法检测第三方应用注册的快捷键。", "Note: medium priority only skips known Windows system shortcuts. It cannot detect shortcuts registered by third-party apps.");
    public static string LanguageLabel => Of("界面语言", "Language");
    public static string LanguageZh => Of("中文", "Chinese");
    public static string LanguageEn => Of("英文", "English");

    // Text input dialog
    public static string NewModeTitle => Of("新建模式", "New Mode");
    public static string EnterModeName => Of("输入模式名称：", "Enter mode name:");
    public static string DefaultModeName => Of("我的模式", "My Mode");

    // Tray menu
    public static string ShowSidebar => Of("显示边栏", "Show Sidebar");
    public static string OpenConfig => Of("打开配置", "Open Config");
    public static string Help => Of("帮助", "Help");
    public static string Exit => Of("退出", "Exit");
    public static string HelpText => Of(
        "KeyOrchestra - 键盘指挥家\n\n" +
        "1. 为不同工作流创建模式\n" +
        "2. 为每个模式添加快捷键绑定\n" +
        "3. 全局按下组合键即可触发\n" +
        "4. 右侧边栏可以快速切换模式\n\n" +
        "设置保存在 %APPDATA%\\KeyOrchestra\\settings.json",
        "KeyOrchestra - Keyboard Maestro\n\n" +
        "1. Create modes for different workflows\n" +
        "2. Add key bindings to each mode\n" +
        "3. Press key combinations globally to trigger\n" +
        "4. The right sidebar lets you switch modes quickly\n\n" +
        "Settings are saved to %APPDATA%\\KeyOrchestra\\settings.json");
    public static string HelpTitle => Of("KeyOrchestra 帮助", "KeyOrchestra Help");
    public static string AlreadyRunning => Of("KeyOrchestra 已经在运行。", "KeyOrchestra is already running.");

    // Messages
    public static string BindingValidationError => Of("请输入名称和按键组合。", "Please enter a name and key combination.");
    public static string DeleteModeConfirm => Of("删除模式 '{0}'？", "Delete mode '{0}'?");
    public static string DialogTitle => Of("KeyOrchestra", "KeyOrchestra");
    public static string FailedOpenBindingDialog => Of("打开绑定对话框失败：\n", "Failed to open binding dialog:\n");
}

using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Dalamud.Utility;

namespace DhogNav.PublicShell;

internal sealed class IntroductionWindow : Window
{
    private readonly AethertekUI.Dalamud.MaterialAppearanceTitleBar appearanceTitleBar;
    private readonly AethertekUI.Dalamud.MaterialSupportLog supportLog = new();
    private readonly IDalamudPluginInterface supportPluginInterface;
    private readonly ICommandManager supportCommands;
    private readonly AethertekUI.Dalamud.MaterialWindowMotion motion = new();
    private const string DiscordUrl = "https://discord.gg/ac6gjDvR8R";
    private const string SupportUrl = "https://ko-fi.com/mcvaxius";
    private readonly PublicUi ui;
    private readonly AethertekUI.MaterialWindowOpacity opacity = new();
    private bool openAppearanceSection;
    internal void OpenSettings() { openAppearanceSection = true; IsOpen = true; }
    private readonly ISharedImmediateTexture icon;
    private readonly ModuleLoader loader;
    private readonly Action refresh;

    public IntroductionWindow(IDalamudPluginInterface pluginInterface, ITextureProvider textures, ModuleLoader loader, Action refresh, PublicUi ui, ICommandManager supportCommands)
        : base($"DhogNav v{BuildInfo.Version}###DhogNav.PublicShell.Introduction")
    {
        supportPluginInterface = pluginInterface;
        this.supportCommands = supportCommands;
        this.loader = loader;
        this.refresh = refresh;
        this.ui = ui;
        Size = new Vector2(620, 700);
        SizeCondition = ImGuiCond.FirstUseEver;
        Flags |= ImGuiWindowFlags.HorizontalScrollbar;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(360, 380), MaximumSize = new Vector2(float.MaxValue) };
        icon = textures.GetFromFile(Path.Combine(pluginInterface.AssemblyLocation.DirectoryName!, "icon.png"));
        TitleBarButtons.Add(new()
        {
            Icon = FontAwesomeIcon.Cog, Priority = 0, IconOffset = new(2, 1),
            Click = button => { if (button == ImGuiMouseButton.Left) OpenSettings(); },
            ShowTooltip = () => AethertekUI.MaterialText.SetTooltip(ui.T("Window appearance")),
        });
        TitleBarButtons.Add(new()
        {
            Icon = FontAwesomeIcon.Search, Priority = -10, IconOffset = new(2, 1),
            Click = button => { if (button == ImGuiMouseButton.Left) refresh(); },
            ShowTooltip = () => AethertekUI.MaterialText.SetTooltip(ui.T("Check installed access")
                + (loader.Failed && loader.OutdatedVersion == null ? "\n" + ui.T("Access could not initialize. Check /xllog for [Access] details.") : "")),
        });
        appearanceTitleBar = ui.RegisterTitleBar(this);
    }

    public override void PreDraw()
    {
        appearanceTitleBar.RefreshVisibility();
        if (openAppearanceSection) ImGui.SetNextWindowCollapsed(false, ImGuiCond.Always);
        var style = ImGui.GetStyle();
        var fontSize = ImGui.GetFontSize();
        var count = TitleBarButtons.Count(button => !IsClickthrough || button.AvailableClickthrough);
        if (AllowPinning || AllowClickthrough || AllowBackgroundBlur) count++;
        var collapse = (Flags & (ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.Modal)) == 0
            && style.WindowMenuButtonPosition != ImGuiDir.None;
        var controls = (count + (ShowCloseButton ? 1 : 0) + (collapse ? 1 : 0)) * (fontSize + style.ItemInnerSpacing.X);
        var required = (AethertekUI.MaterialText.Measure($"DhogNav v{BuildInfo.Version}").X
            + controls + style.FramePadding.X * 2 + style.ItemInnerSpacing.X
            + fontSize + style.ItemInnerSpacing.X) / ImGui.GetIO().FontGlobalScale;
        var bounds = SizeConstraints ?? new WindowSizeConstraints();
        bounds.MinimumSize = new(Math.Max(360, required), bounds.MinimumSize.Y);
        SizeConstraints = bounds;
        motion.Prepare(this, reducedMotion: false, roundedCorners: true);
    }
    public override void PostDraw()
    {
        motion.Restore(this);
        UiStyle.PaintTitleImage(this, $"DhogNav v{BuildInfo.Version}", icon);
        appearanceTitleBar.DrawPopups();
        ui.ApplyWindowOpacity(opacity, WindowName);
    }

    public override void Draw()
    {
        AethertekUI.MaterialSkin.Backdrop();
        motion.DrawChrome();
        if (AethertekUI.MaterialTheme.Current.IsLcars)
        {
            using var title = ui.Font(ui.Compact ? UiFontRole.CompactTitle : UiFontRole.Title);
            UiStyle.Header("DhogNav");
        }
        var root = ImGui.GetID("");
        if (!AethertekUI.MaterialTheme.Current.IsLcars)
        {
        var iconMin = ImGui.GetCursorScreenPos();
        var iconSize = new Vector2(ui.Compact ? 36 : 48) * ImGuiHelpers.GlobalScale;
        if (icon.TryGetWrap(out var texture, out _))
            AethertekUI.MaterialCanvas.DrawImage(ImGui.GetWindowDrawList(), texture.Handle, new(texture.Width, texture.Height), iconMin, iconMin + iconSize);
        ImGui.Dummy(iconSize); ImGui.SameLine();
        ImGui.BeginGroup(); PublicIntroduction.Header(ui, BuildInfo.Version); ImGui.EndGroup();
        }
        if (loader.OutdatedVersion is { } installed)
        {
            AethertekUI.MaterialText.TextColored(UiStyle.Warning, ui.T("Private access update required"));
            AethertekUI.MaterialText.TextWrapped($"DhogNav {BuildInfo.Version} requires private access {BuildInfo.Version} or newer. You have {installed} installed.");
            AethertekUI.MaterialText.TextWrapped(ui.T("Get the update from the DhogNav Discord channel and install it with Aethertek Plugin Manager (APM). Then click Check installed access."));
        }
        PublicIntroduction.Card("DhogNav-PublicAbout", root, ui, AethertekUI.MaterialIcon.Globe, "PUBLIC ACCESS HOST", () =>
        {
            PublicIntroduction.Brand(ui);
            ui.Heading("Saved locations and navigation"); ImGui.Separator();
            AethertekUI.MaterialText.TextWrapped(ui.T("This public plugin provides the introduction and privately granted module access."));
        });
        PublicIntroduction.Card("DhogNav-PublicCommunity", root, ui, AethertekUI.MaterialIcon.Group, "JOIN THE COMMUNITY", () =>
        {
            AethertekUI.MaterialText.TextWrapped(ui.T("Visit The Dumpster Fire community for updates, discussion and access from McVaxius. Support does not automatically grant access."));
            var actions = PublicIntroduction.CommunityActions(ui, "Open Discord");
            if (actions.Discord) Util.OpenLink(DiscordUrl);
            if (actions.Support) Util.OpenLink(SupportUrl);
            supportLog.Draw(supportPluginInterface, key => ui.T(key),
                path => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = path, UseShellExecute = true }), ex => Plugin.Log?.Error(ex, "Dalamud log export failed."), supportCommands);
        });
        PublicIntroduction.Card("DhogNav-PublicAccess", root, ui, AethertekUI.MaterialIcon.Download, ui.Compact ? "INSTALLATION (APM)" : "ACCESS", () =>
        {
            AethertekUI.MaterialText.TextWrapped(ui.T("Copy your direct access ZIP link. Include and enable DhogNav in APM, trust the publisher, then choose Check clipboard for updates. Select a row only for duplicate eligible copies."));
            AethertekUI.MaterialText.TextWrapped(ui.T("Keep DhogNav and APM enabled until the update finishes. The public plugin stays installed; restart DhogNav and open /dnav."));
            if (loader.Failed && loader.OutdatedVersion == null) AethertekUI.MaterialText.TextColored(UiStyle.Warning, ui.T("Access could not initialize. Check /xllog for [Access] details."));
            if (UiStyle.NativeButton("Check installed access", ui.T("Check installed access"), Vector2.Zero)) refresh();
        });
        if (openAppearanceSection) { ImGui.SetNextItemOpen(true); openAppearanceSection = false; }
        if (AethertekUI.MaterialText.CollapsingHeader(ui.T("Window appearance") + "###WindowAppearanceSection")) ui.WindowAppearance();
    }
}

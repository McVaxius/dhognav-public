using AethertekUI;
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
        var accessInHeader = false;
        if (!MaterialTheme.Current.IsLcars)
        {
            var iconMin = ImGui.GetCursorScreenPos();
            var right = iconMin.X + ImGui.GetContentRegionAvail().X;
            var iconSize = new Vector2(ui.Compact ? 36 : 48) * ImGuiHelpers.GlobalScale;
            if (icon.TryGetWrap(out var texture, out _))
                MaterialCanvas.DrawImage(ImGui.GetWindowDrawList(), texture.Handle, new(texture.Width, texture.Height), iconMin, iconMin + iconSize);
            ImGui.Dummy(iconSize);
            ImGui.SameLine();
            PublicIntroduction.Header(ui, BuildInfo.Version);
            var width = UiStyle.ButtonWidth(ui.T("Check installed access"), MaterialIcon.Refresh);
            var space = right - ImGui.GetItemRectMax().X - width;
            accessInHeader = !ui.Compact && space >= ImGui.GetStyle().ItemSpacing.X;
            if (accessInHeader)
            {
                ImGui.SameLine(0, space);
                DrawAccessButton();
            }
        }
        if (loader.OutdatedVersion is { } installed)
        {
            AethertekUI.MaterialText.TextColored(UiStyle.Warning, ui.T("Private access update required"));
            AethertekUI.MaterialText.TextWrapped($"DhogNav {BuildInfo.Version} requires private access {BuildInfo.Version} or newer. You have {installed} installed.");
            AethertekUI.MaterialText.TextWrapped(ui.T("Get the update from the DhogNav Discord channel and install it with Aethertek Plugin Manager (APM). Then click Check installed access."));
        }
        else
        {
            MaterialStatus.Badge(ui.T("PUBLIC ACCESS HOST"));
            if (loader.Failed)
                MaterialText.TextWrapped(ui.T("Access could not initialize. Check /xllog for [Access] details."));
        }
        if (!accessInHeader)
            DrawAccessButton();

        var wide = !ui.Compact && ImGui.GetContentRegionAvail().X >= 540 * ImGuiHelpers.GlobalScale;
        if (wide && ImGui.BeginTable("##DhogNavIntroductionColumns", 2,
                ImGuiTableFlags.NoSavedSettings | ImGuiTableFlags.SizingStretchProp))
        {
            try
            {
                ImGui.TableSetupColumn("##Installation", ImGuiTableColumnFlags.WidthStretch, 1.2f);
                ImGui.TableSetupColumn("##Community", ImGuiTableColumnFlags.WidthStretch, 1);
                ImGui.TableNextColumn();
                DrawInstallation(root);
                ImGui.TableNextColumn();
                DrawCommunity(root);
            }
            finally { ImGui.EndTable(); }
        }
        else
        {
            DrawInstallation(root);
            DrawCommunity(root);
        }

        if (!ui.Compact)
            MaterialText.TextWrapped(ui.T("This public plugin provides the introduction and privately granted module access."));
        if (openAppearanceSection) { ImGui.SetNextItemOpen(true); openAppearanceSection = false; }
        if (MaterialText.CollapsingHeader(ui.T("Window appearance") + "###WindowAppearanceSection"))
            ui.WindowAppearance();
    }

    private void DrawAccessButton()
    {
        if (UiStyle.NativeButton("Check installed access", ui.T("Check installed access"), Vector2.Zero,
                primary: true, icon: MaterialIcon.Refresh))
            refresh();
    }

    private void DrawInstallation(uint root)
    {
        PublicIntroduction.Card("DhogNav-PublicAccess", root, ui, MaterialIcon.Download, "INSTALLATION (APM)", () =>
        {
            var steps = ui.T("InstallAccessSteps").Split('\n', StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < Math.Min(3, steps.Length); i++)
                MaterialText.TextWrapped($"{i + 1}. {steps[i]}");
            if (steps.Length > 3)
                MaterialText.TextWrapped(steps[3]);
            MaterialText.TextWrapped(ui.T("Keep DhogNav and APM enabled until the update finishes. The public plugin stays installed; restart DhogNav and open /dnav."));
        });
    }

    private void DrawCommunity(uint root)
    {
        PublicIntroduction.Card("DhogNav-PublicCommunity", root, ui, MaterialIcon.Group, "JOIN THE COMMUNITY", () =>
        {
            MaterialText.TextWrapped(ui.T("Visit The Dumpster Fire community for updates, discussion and access from McVaxius. Support does not automatically grant access."));
            var actions = PublicIntroduction.CommunityActions(ui, "Open Discord");
            if (actions.Discord) Util.OpenLink(DiscordUrl);
            if (actions.Support) Util.OpenLink(SupportUrl);
            supportLog.Draw(supportPluginInterface, key => ui.T(key),
                path => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = path, UseShellExecute = true }),
                ex => Plugin.Log?.Error(ex, "Dalamud log export failed."), supportCommands);
        });
    }
}

using Microsoft.Win32;
using System.Diagnostics;
using System.Reflection;

namespace YunXiaoZhu.Desktop.Setup;

internal sealed class InstallerForm : Form
{
    private new const string ProductName = "云小服桌面客服";
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\YunXiaoZhu.Desktop";
    private readonly TextBox _directoryTextBox;
    private readonly Button _installButton;
    private readonly Button _cancelButton;
    private readonly CheckBox _desktopShortcutCheckBox;
    private readonly CheckBox _launchAfterInstallCheckBox;
    private readonly ProgressBar _progressBar;
    private readonly Label _statusLabel;

    private const string UninstallScript = """
$ErrorActionPreference = "SilentlyContinue"
$installDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
$desktopShortcut = Join-Path ([Environment]::GetFolderPath("DesktopDirectory")) "云小服桌面客服.lnk"
$startMenuDirectory = Join-Path ([Environment]::GetFolderPath("Programs")) "云小服"
$startMenuShortcut = Join-Path $startMenuDirectory "桌面客服.lnk"
$startMenuUninstallShortcut = Join-Path $startMenuDirectory "卸载云小服桌面客服.lnk"
Remove-Item -LiteralPath $desktopShortcut -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $startMenuShortcut -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $startMenuUninstallShortcut -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $startMenuDirectory -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\YunXiaoZhu.Desktop" -Recurse -Force -ErrorAction SilentlyContinue
$cleanupFile = Join-Path $env:TEMP ("yunxiaofu-cleanup-" + [Guid]::NewGuid().ToString("N") + ".cmd")
$quotedDirectory = '"' + $installDirectory.Replace('"', '""') + '"'
@"
@echo off
timeout /t 2 /nobreak >nul
rmdir /s /q $quotedDirectory
del /f /q "%~f0"
"@ | Set-Content -LiteralPath $cleanupFile -Encoding ASCII
Start-Process -FilePath $env:ComSpec -ArgumentList @("/c", '"' + $cleanupFile + '"') -WindowStyle Hidden
""";

    public InstallerForm()
    {
        Text = $"{ProductName}安装程序";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(580, 330);
        Font = new Font("Microsoft YaHei UI", 9F);

        var titleLabel = new Label
        {
            AutoSize = true,
            Font = new Font(Font, FontStyle.Bold),
            Location = new Point(28, 24),
            Text = $"安装 {ProductName}",
        };
        Controls.Add(titleLabel);

        var descriptionLabel = new Label
        {
            AutoSize = false,
            Location = new Point(30, 60),
            Size = new Size(520, 44),
            Text = "这是 Windows x64 自包含版本，不需要另外安装 .NET 运行时。\n建议保留默认目录，以便后续更新和卸载。",
        };
        Controls.Add(descriptionLabel);

        var directoryLabel = new Label
        {
            AutoSize = true,
            Location = new Point(31, 126),
            Text = "安装目录：",
        };
        Controls.Add(directoryLabel);

        _directoryTextBox = new TextBox
        {
            Location = new Point(104, 122),
            Size = new Size(354, 28),
            Text = GetDefaultInstallDirectory(),
        };
        Controls.Add(_directoryTextBox);

        var browseButton = new Button
        {
            Location = new Point(468, 121),
            Size = new Size(78, 30),
            Text = "浏览...",
        };
        browseButton.Click += BrowseButton_Click;
        Controls.Add(browseButton);

        _desktopShortcutCheckBox = new CheckBox
        {
            AutoSize = true,
            Checked = true,
            Location = new Point(33, 174),
            Text = "创建桌面快捷方式",
        };
        Controls.Add(_desktopShortcutCheckBox);

        _launchAfterInstallCheckBox = new CheckBox
        {
            AutoSize = true,
            Checked = true,
            Location = new Point(205, 174),
            Text = "安装完成后启动",
        };
        Controls.Add(_launchAfterInstallCheckBox);

        _progressBar = new ProgressBar
        {
            Location = new Point(31, 216),
            Size = new Size(515, 18),
            Style = ProgressBarStyle.Marquee,
            Visible = false,
        };
        Controls.Add(_progressBar);

        _statusLabel = new Label
        {
            AutoSize = false,
            Location = new Point(31, 244),
            Size = new Size(515, 24),
            Text = "准备安装。",
        };
        Controls.Add(_statusLabel);

        _installButton = new Button
        {
            Location = new Point(359, 284),
            Size = new Size(88, 30),
            Text = "安装",
        };
        _installButton.Click += InstallButton_Click;
        Controls.Add(_installButton);

        _cancelButton = new Button
        {
            DialogResult = DialogResult.Cancel,
            Location = new Point(459, 284),
            Size = new Size(88, 30),
            Text = "取消",
        };
        Controls.Add(_cancelButton);

        AcceptButton = _installButton;
        CancelButton = _cancelButton;
    }

    private static string GetDefaultInstallDirectory()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YunXiaoFu",
            "DesktopSupport");
    }

    private void BrowseButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "选择云小服桌面客服的安装目录",
            SelectedPath = _directoryTextBox.Text,
            ShowNewFolderButton = true,
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _directoryTextBox.Text = dialog.SelectedPath;
        }
    }

    private void InstallButton_Click(object? sender, EventArgs e)
    {
        var installDirectory = _directoryTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(installDirectory))
        {
            MessageBox.Show(this, "请选择安装目录。", ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            installDirectory = Path.GetFullPath(installDirectory);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"安装目录无效：{ex.Message}", ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SetInstallingState(true, "正在复制程序文件，请稍候...");

        try
        {
            InstallFiles(installDirectory);
            CreateShortcuts(installDirectory);
            RegisterUninstall(installDirectory);

            _statusLabel.Text = "安装完成。";
            var launch = _launchAfterInstallCheckBox.Checked;
            MessageBox.Show(this, "云小服桌面客服已安装完成。", ProductName, MessageBoxButtons.OK, MessageBoxIcon.Information);

            if (launch)
            {
                LaunchClient(installDirectory);
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _statusLabel.Text = "安装失败。";
            MessageBox.Show(this, $"安装失败：{ex.Message}", ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            SetInstallingState(false, "准备安装。");
        }
    }

    private void InstallFiles(string installDirectory)
    {
        Directory.CreateDirectory(installDirectory);
        ExtractResource("Payload.YunXiaoZhu.Desktop.exe", Path.Combine(installDirectory, "YunXiaoZhu.Desktop.exe"));
        ExtractResource("Payload.Start-DesktopSupport.cmd", Path.Combine(installDirectory, "Start-DesktopSupport.cmd"));
        File.WriteAllText(
            Path.Combine(installDirectory, "uninstall.ps1"),
            UninstallScript,
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        File.WriteAllText(
            Path.Combine(installDirectory, "Uninstall.cmd"),
            "@echo off\r\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"%~dp0uninstall.ps1\"\r\n",
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        File.WriteAllText(
            Path.Combine(installDirectory, "README.txt"),
            "云小服桌面客服（服务器连接版）\r\n\r\n双击 Start-DesktopSupport.cmd 启动。\r\n管理端入口：http://1.14.139.54:8081/\r\n共享后端：http://1.14.139.54:8081\r\nAgent：http://1.14.139.54:8081/agent-api\r\n如果无法连接，请检查服务器服务状态，并确认 Nginx 已配置 /agent-api/ 反向代理。客户端电脑只需要访问服务器 8081 端口。\r\n如果服务器启用了 AGENT_SERVICE_TOKEN，请在启动脚本中填入相同令牌。\r\n",
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static void ExtractResource(string resourceName, string destination)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var source = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"安装包缺少资源：{resourceName}");
        using var target = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
        source.CopyTo(target);
    }

    private void CreateShortcuts(string installDirectory)
    {
        var scriptPath = Path.Combine(installDirectory, "Start-DesktopSupport.cmd");
        var uninstallPath = Path.Combine(installDirectory, "Uninstall.cmd");
        var desktopShortcut = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "云小服桌面客服.lnk");
        var startMenuDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "云小服");
        var startMenuShortcut = Path.Combine(startMenuDirectory, "桌面客服.lnk");

        if (_desktopShortcutCheckBox.Checked)
        {
            CreateShortcut(desktopShortcut, scriptPath, installDirectory, Path.Combine(installDirectory, "YunXiaoZhu.Desktop.exe"));
        }

        Directory.CreateDirectory(startMenuDirectory);
        CreateShortcut(startMenuShortcut, scriptPath, installDirectory, Path.Combine(installDirectory, "YunXiaoZhu.Desktop.exe"));

        var uninstallShortcut = Path.Combine(startMenuDirectory, "卸载云小服桌面客服.lnk");
        CreateShortcut(uninstallShortcut, uninstallPath, installDirectory, uninstallPath);
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workingDirectory, string iconPath)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("系统缺少创建快捷方式所需的组件。");
        dynamic shell = Activator.CreateInstance(shellType)
            ?? throw new InvalidOperationException("无法创建快捷方式组件。");
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.WorkingDirectory = workingDirectory;
        shortcut.IconLocation = $"{iconPath},0";
        shortcut.Description = ProductName;
        shortcut.Save();
    }

    private static void RegisterUninstall(string installDirectory)
    {
        var uninstaller = Path.Combine(installDirectory, "Uninstall.cmd");
        using var key = Registry.CurrentUser.CreateSubKey(UninstallKey);
        key?.SetValue("DisplayName", ProductName);
        key?.SetValue("DisplayVersion", "1.0.0");
        key?.SetValue("Publisher", "云小服");
        key?.SetValue("InstallLocation", installDirectory);
        key?.SetValue("DisplayIcon", Path.Combine(installDirectory, "YunXiaoZhu.Desktop.exe"));
        key?.SetValue("UninstallString", $"cmd.exe /c \"\"{uninstaller}\"\"");
        key?.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key?.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private static void LaunchClient(string installDirectory)
    {
        var scriptPath = Path.Combine(installDirectory, "Start-DesktopSupport.cmd");
        Process.Start(new ProcessStartInfo
        {
            FileName = scriptPath,
            WorkingDirectory = installDirectory,
            UseShellExecute = true,
        });
    }

    private void SetInstallingState(bool installing, string status)
    {
        _installButton.Enabled = !installing;
        _cancelButton.Enabled = !installing;
        _directoryTextBox.Enabled = !installing;
        _desktopShortcutCheckBox.Enabled = !installing;
        _launchAfterInstallCheckBox.Enabled = !installing;
        _progressBar.Visible = installing;
        _statusLabel.Text = status;
        UseWaitCursor = installing;
        Application.DoEvents();
    }
}

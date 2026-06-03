[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [ValidateSet("user", "machine")]
    [string]$Scope = "machine",

    [switch]$CoreOnly,

    [switch]$NoSilent,

    [switch]$Wizard,

    [switch]$IncludeDevMegaPack,

    [ValidateRange(0, 500)]
    [int]$DevGuiApps = 300,

    [ValidateRange(0, 500)]
    [int]$DevCliApps = 200,

    [switch]$IncludeWorkGamingMegaPack,

    [ValidateRange(0, 500)]
    [int]$WorkApps = 250,

    [ValidateRange(0, 500)]
    [int]$GamingApps = 250
)

$ErrorActionPreference = "Stop"

if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
    throw "winget is not installed. Install App Installer from Microsoft Store and run this script again."
}

$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).
    IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

try {
    $rawUi = $Host.UI.RawUI
    $rawUi.BufferSize = New-Object System.Management.Automation.Host.Size(700, 10000)
    $rawUi.WindowSize = New-Object System.Management.Automation.Host.Size(220, 60)
}
catch {
    # Some hosts do not permit resizing; this is optional.
}

$script:WingetSearchCache = @{}

function New-AppSpec {
    param(
        [Parameter(Mandatory)]
        [string]$Name,
        [Parameter(Mandatory)]
        [string]$Id
    )

    [pscustomobject]@{
        Name = $Name
        Id = $Id
    }
}

function Get-WingetSearchRows {
    param(
        [Parameter(Mandatory)]
        [string[]]$WingetArgs
    )

    $cacheKey = $WingetArgs -join [char]31
    if ($script:WingetSearchCache.ContainsKey($cacheKey)) {
        return $script:WingetSearchCache[$cacheKey]
    }

    $output = & winget @WingetArgs --source winget --accept-source-agreements --disable-interactivity 2>&1

    $header = $null
    foreach ($line in $output) {
        $s = [string]$line
        if ($s -match '^\s*Name\s+Id\s+Version') {
            $header = $s
            break
        }
    }

    if (-not $header) {
        $script:WingetSearchCache[$cacheKey] = @()
        return @()
    }

    $idStart = $header.IndexOf("Id")
    $versionStart = $header.IndexOf("Version")
    if ($idStart -lt 0 -or $versionStart -lt 0 -or $versionStart -le $idStart) {
        $script:WingetSearchCache[$cacheKey] = @()
        return @()
    }

    $map = @{}
    foreach ($line in $output) {
        $s = [string]$line
        if ([string]::IsNullOrWhiteSpace($s)) { continue }
        if ($s -eq $header) { continue }
        if ($s -match '^\s*[-]{3,}\s*$') { continue }
        if ($s -match '^\s*[|/\\-]\s*$') { continue }
        if ($s -match '^<additional entries truncated due to result limit>$') { continue }
        if ($s -match '^\s*Failed in attempting to update the source') { continue }
        if ($s.Length -lt $versionStart) { continue }

        $id = $s.Substring($idStart, $versionStart - $idStart).Trim()
        if ($id -notmatch '^[A-Za-z0-9][A-Za-z0-9._+-]*$') { continue }

        $name = $s.Substring(0, [Math]::Min($idStart, $s.Length)).Trim()
        if (-not $map.ContainsKey($id)) {
            $map[$id] = [pscustomobject]@{
                Name = $name
                Id = $id
            }
        }
    }

    $rows = @($map.Values | Sort-Object Id)
    $script:WingetSearchCache[$cacheKey] = $rows
    return $rows
}

function Merge-AppSets {
    param(
        [Parameter(Mandatory)]
        [array[]]$Sets
    )

    $map = @{}
    foreach ($set in $Sets) {
        foreach ($app in $set) {
            if (-not $app -or -not $app.Id) { continue }
            if (-not $map.ContainsKey($app.Id)) {
                $map[$app.Id] = $app
            }
        }
    }

    @($map.Values | Sort-Object Id)
}

function Read-WizardYesNo {
    param(
        [Parameter(Mandatory)]
        [string]$Prompt,
        [Parameter(Mandatory)]
        [bool]$Default
    )

    $hint = if ($Default) { "Y/n" } else { "y/N" }
    while ($true) {
        $inputValue = (Read-Host "$Prompt [$hint]").Trim().ToLowerInvariant()
        if ([string]::IsNullOrWhiteSpace($inputValue)) { return $Default }
        switch ($inputValue) {
            "y" { return $true }
            "yes" { return $true }
            "n" { return $false }
            "no" { return $false }
        }
        Write-Host "Please enter y or n." -ForegroundColor Yellow
    }
}

function Read-WizardInt {
    param(
        [Parameter(Mandatory)]
        [string]$Prompt,
        [Parameter(Mandatory)]
        [int]$Default,
        [int]$Min = 0,
        [int]$Max = 500
    )

    while ($true) {
        $inputValue = (Read-Host "$Prompt [$Default]").Trim()
        if ([string]::IsNullOrWhiteSpace($inputValue)) { return $Default }

        $parsed = 0
        if ([int]::TryParse($inputValue, [ref]$parsed) -and $parsed -ge $Min -and $parsed -le $Max) {
            return $parsed
        }

        Write-Host "Enter a number between $Min and $Max." -ForegroundColor Yellow
    }
}

function Get-OnOffLabel {
    param(
        [Parameter(Mandatory)]
        [bool]$Value
    )

    if ($Value) { return "ON" }
    return "OFF"
}

function Show-CuiWizardScreen {
    param(
        [Parameter(Mandatory)]
        [hashtable]$State,
        [Parameter(Mandatory)]
        [bool]$CanUseMachineScope
    )

    Clear-Host
    Write-Host "==============================================" -ForegroundColor Cyan
    Write-Host " Winget CUI Wizard" -ForegroundColor Cyan
    Write-Host "==============================================" -ForegroundColor Cyan
    Write-Host "Configure your install profile, then choose Start." -ForegroundColor Gray
    Write-Host ""
    Write-Host ("[1] Scope                 : {0}" -f $State.Scope) -ForegroundColor White
    if (-not $CanUseMachineScope -and $State.Scope -eq "machine") {
        Write-Host "    Note: machine scope needs Administrator. Script will auto-fallback to user." -ForegroundColor Yellow
    }
    Write-Host ("[2] Core Microsoft only   : {0}" -f (Get-OnOffLabel -Value ([bool]$State.CoreOnly))) -ForegroundColor White
    Write-Host ("[3] Silent installers     : {0}" -f (Get-OnOffLabel -Value (-not [bool]$State.NoSilent))) -ForegroundColor White
    Write-Host ("[4] Dev Mega Pack         : {0}" -f (Get-OnOffLabel -Value ([bool]$State.IncludeDevMegaPack))) -ForegroundColor White
    Write-Host ("[5] Dev GUI apps count    : {0} (max 500)" -f $State.DevGuiApps) -ForegroundColor White
    Write-Host ("[6] Dev CLI apps count    : {0} (max 500)" -f $State.DevCliApps) -ForegroundColor White
    Write-Host ("[7] Work/Gaming Pack      : {0}" -f (Get-OnOffLabel -Value ([bool]$State.IncludeWorkGamingMegaPack))) -ForegroundColor White
    Write-Host ("[8] Work apps count       : {0} (max 500)" -f $State.WorkApps) -ForegroundColor White
    Write-Host ("[9] Gaming apps count     : {0} (max 500)" -f $State.GamingApps) -ForegroundColor White
    Write-Host ""
    Write-Host "[10] Start install" -ForegroundColor Green
    Write-Host "[11] Cancel wizard" -ForegroundColor Red
    Write-Host ""
}

function Start-InstallWizard {
    param(
        [Parameter(Mandatory)]
        [hashtable]$State,
        [Parameter(Mandatory)]
        [bool]$CanUseMachineScope
    )

    while ($true) {
        Show-CuiWizardScreen -State $State -CanUseMachineScope $CanUseMachineScope
        $selection = (Read-Host "Select option [1-11]").Trim()

        switch ($selection) {
            "1" {
                $State.Scope = if ($State.Scope -eq "machine") { "user" } else { "machine" }
            }
            "2" {
                $State.CoreOnly = -not [bool]$State.CoreOnly
            }
            "3" {
                $State.NoSilent = -not [bool]$State.NoSilent
            }
            "4" {
                $State.IncludeDevMegaPack = -not [bool]$State.IncludeDevMegaPack
            }
            "5" {
                $State.DevGuiApps = Read-WizardInt -Prompt "Dev GUI apps count" -Default ([int]$State.DevGuiApps) -Min 0 -Max 500
            }
            "6" {
                $State.DevCliApps = Read-WizardInt -Prompt "Dev CLI apps count" -Default ([int]$State.DevCliApps) -Min 0 -Max 500
            }
            "7" {
                $State.IncludeWorkGamingMegaPack = -not [bool]$State.IncludeWorkGamingMegaPack
            }
            "8" {
                $State.WorkApps = Read-WizardInt -Prompt "Work apps count" -Default ([int]$State.WorkApps) -Min 0 -Max 500
            }
            "9" {
                $State.GamingApps = Read-WizardInt -Prompt "Gaming apps count" -Default ([int]$State.GamingApps) -Min 0 -Max 500
            }
            "10" {
                Clear-Host
                Write-Host "Wizard summary:" -ForegroundColor Cyan
                Write-Host "  Scope: $($State.Scope)"
                Write-Host "  CoreOnly: $($State.CoreOnly)"
                Write-Host "  Silent installers: $(-not [bool]$State.NoSilent)"
                Write-Host "  Dev pack: $($State.IncludeDevMegaPack) (GUI=$($State.DevGuiApps), CLI=$($State.DevCliApps))"
                Write-Host "  Work/Gaming pack: $($State.IncludeWorkGamingMegaPack) (Work=$($State.WorkApps), Gaming=$($State.GamingApps))"
                Write-Host ""

                $proceed = Read-WizardYesNo -Prompt "Run install now?" -Default $true
                if ($proceed) {
                    return $State
                }
            }
            "11" {
                throw "Wizard canceled by user."
            }
            default {
                Write-Host "Invalid option. Choose 1-11." -ForegroundColor Yellow
                Start-Sleep -Milliseconds 800
            }
        }
    }
}

function Get-DevMegaPack {
    param(
        [int]$GuiCount,
        [int]$CliCount
    )

    $GuiCount = [Math]::Min([Math]::Max($GuiCount, 0), 500)
    $CliCount = [Math]::Min([Math]::Max($CliCount, 0), 500)

    $guiQueries = @(
        "ide", "editor", "studio", "workbench", "designer", "database", "sql",
        "api client", "debugger", "profiler", "decompiler", "inspector", "visual code"
    )
    $cliQueries = @(
        "cli", "command line", "terminal", "shell", "sdk", "compiler", "linter",
        "formatter", "build tool", "runtime", "devops", "kubernetes", "terraform",
        "ansible", "helm", "kubectl", "git cli", "dotnet tool", "node cli",
        "python cli", "powershell module"
    )

    $guiRows = foreach ($query in $guiQueries) {
        Get-WingetSearchRows -WingetArgs @("search", "--query", $query, "--count", "1000")
    }
    $cliRows = foreach ($query in $cliQueries) {
        Get-WingetSearchRows -WingetArgs @("search", "--query", $query, "--count", "1000")
    }

    $guiInclude = '(?i)(developer|development|dev|code|studio|ide|editor|workbench|designer|debug|profiler|inspect|database|sql|db|api|client|modeler|builder|notebook|test|automation|visual|devops|data|schema)'
    $guiExclude = '(?i)(game|wallpaper|music|video|stream|vpn|driver|antivirus|browser|font|theme|discord|telegram|weather|camera|calendar|notepad|word|office|photo|image viewer|pdf reader|chat|social|mail)'
    $guiCliExclude = '(?i)(\bcli\b|command line|terminal|shell)'

    $cliInclude = '(?i)(\bcli\b|command line|terminal|shell|sdk|compiler|linter|formatter|runtime|tool|ctl|kubectl|terraform|ansible|helm|git|node|python|rust|go|java|dotnet|powershell|nuget|npm|pnpm|yarn|pip|cargo|maven|gradle|cmake|msbuild|devops)'
    $cliExclude = '(?i)(game|wallpaper|music|video|vpn|driver|font|theme|browser|chat|mail|calendar|camera|image|photo)'

    $guiCandidates = @(
        $guiRows |
        Where-Object {
            ($_.Name -match $guiInclude -or $_.Id -match $guiInclude) -and
            $_.Name -notmatch $guiExclude -and $_.Id -notmatch $guiExclude -and
            $_.Name -notmatch $guiCliExclude -and $_.Id -notmatch $guiCliExclude
        } |
        Sort-Object Id -Unique
    )

    $cliCandidates = @(
        $cliRows |
        Where-Object {
            ($_.Name -match $cliInclude -or $_.Id -match $cliInclude) -and
            $_.Name -notmatch $cliExclude -and $_.Id -notmatch $cliExclude
        } |
        Sort-Object Id -Unique
    )

    $selectedGui = @($guiCandidates | Select-Object -First $GuiCount)
    $selectedCli = @($cliCandidates | Select-Object -First $CliCount)

    if ($selectedGui.Count -lt $GuiCount) {
        Write-Warning "Dev GUI pack requested $GuiCount apps, found $($selectedGui.Count)."
    }
    if ($selectedCli.Count -lt $CliCount) {
        Write-Warning "Dev CLI pack requested $CliCount apps, found $($selectedCli.Count)."
    }

    $combined = @($selectedGui + $selectedCli | Sort-Object Id -Unique)
    @($combined | ForEach-Object { New-AppSpec -Name "[Dev] $($_.Name)" -Id $_.Id })
}

function Get-WorkGamingMegaPack {
    param(
        [int]$WorkCount,
        [int]$GamingCount
    )

    $WorkCount = [Math]::Min([Math]::Max($WorkCount, 0), 500)
    $GamingCount = [Math]::Min([Math]::Max($GamingCount, 0), 500)

    $workQueries = @(
        "productivity", "office", "calendar", "tasks", "project management", "mind map",
        "diagram", "notes", "meeting", "collaboration", "communication", "remote desktop",
        "vpn client", "pdf", "whiteboard", "file sync", "cloud drive", "email"
    )
    $gamingQueries = @(
        "gaming", "game launcher", "steam", "epic games", "gog", "ubisoft", "xbox",
        "controller", "emulator", "retro", "fps", "benchmark", "capture", "streaming",
        "obs", "overclock", "mod manager", "game tools"
    )

    $workRows = foreach ($query in $workQueries) {
        Get-WingetSearchRows -WingetArgs @("search", "--query", $query, "--count", "1000")
    }
    $gamingRows = foreach ($query in $gamingQueries) {
        Get-WingetSearchRows -WingetArgs @("search", "--query", $query, "--count", "1000")
    }

    $workInclude = '(?i)(office|productivity|task|project|note|calendar|meeting|remote|desktop|collab|communication|chat|pdf|mail|browser|vpn|diagram|whiteboard|docs|sync|cloud|drive|workspace)'
    $workExclude = '(?i)(driver|sdk|runtime|redistributable|firmware|game|gaming|emulator|benchmark|mod)'

    $gamingInclude = '(?i)(game|gaming|launcher|steam|epic|gog|ubisoft|xbox|controller|emulator|retro|fps|benchmark|capture|stream|obs|overclock|mod|overlay|rtss|afterburner)'
    $gamingExclude = '(?i)(office|calendar|pdf|mail|accounting|invoice|crm|erp)'

    $workCandidates = @(
        $workRows |
        Where-Object {
            ($_.Name -match $workInclude -or $_.Id -match $workInclude) -and
            $_.Name -notmatch $workExclude -and $_.Id -notmatch $workExclude
        } |
        Sort-Object Id -Unique
    )

    $gamingCandidates = @(
        $gamingRows |
        Where-Object {
            ($_.Name -match $gamingInclude -or $_.Id -match $gamingInclude) -and
            $_.Name -notmatch $gamingExclude -and $_.Id -notmatch $gamingExclude
        } |
        Sort-Object Id -Unique
    )

    $selectedWork = @($workCandidates | Select-Object -First $WorkCount)
    $selectedGaming = @($gamingCandidates | Select-Object -First $GamingCount)

    if ($selectedWork.Count -lt $WorkCount) {
        Write-Warning "Work pack requested $WorkCount apps, found $($selectedWork.Count)."
    }
    if ($selectedGaming.Count -lt $GamingCount) {
        Write-Warning "Gaming pack requested $GamingCount apps, found $($selectedGaming.Count)."
    }

    $combined = @($selectedWork + $selectedGaming | Sort-Object Id -Unique)
    @($combined | ForEach-Object { New-AppSpec -Name "[Work/Gaming] $($_.Name)" -Id $_.Id })
}

# Core business apps used in most Microsoft enterprise environments.
$coreApps = @(
    (New-AppSpec -Name "Microsoft 365 Apps for enterprise" -Id "Microsoft.Office"),
    (New-AppSpec -Name "Microsoft Teams" -Id "Microsoft.Teams"),
    (New-AppSpec -Name "Microsoft OneDrive" -Id "Microsoft.OneDrive"),
    (New-AppSpec -Name "Microsoft Edge" -Id "Microsoft.Edge"),
    (New-AppSpec -Name "Microsoft Edge WebView2 Runtime" -Id "Microsoft.EdgeWebView2Runtime"),
    (New-AppSpec -Name "Power Automate for desktop" -Id "Microsoft.PowerAutomateDesktop"),
    (New-AppSpec -Name "Power BI Desktop" -Id "Microsoft.PowerBI"),
    (New-AppSpec -Name "Microsoft Remote Desktop" -Id "Microsoft.RemoteDesktopClient")
)

# Optional enterprise IT/admin tooling.
$enterpriseApps = @(
    (New-AppSpec -Name "Microsoft Azure Data Studio" -Id "Microsoft.Azure.DataStudio"),
    (New-AppSpec -Name "Microsoft Azure Storage Explorer" -Id "Microsoft.Azure.StorageExplorer"),
    (New-AppSpec -Name "Microsoft SQL Server Management Studio" -Id "Microsoft.SQLServerManagementStudio"),
    (New-AppSpec -Name "Microsoft Data Migration Assistant" -Id "Microsoft.DataMigrationAssistant"),
    (New-AppSpec -Name "Microsoft SqlPackage" -Id "Microsoft.SqlPackage"),
    (New-AppSpec -Name "Microsoft Sqlcmd" -Id "Microsoft.Sqlcmd"),
    (New-AppSpec -Name "Microsoft ODBC Driver 18 for SQL Server" -Id "Microsoft.msodbcsql.18"),
    (New-AppSpec -Name "Windows Admin Center" -Id "Microsoft.WindowsAdminCenter"),
    (New-AppSpec -Name "Sysinternals Suite" -Id "Microsoft.Sysinternals.Suite"),
    (New-AppSpec -Name "PowerShell 7" -Id "Microsoft.PowerShell"),
    (New-AppSpec -Name "Microsoft Visual Studio Code" -Id "Microsoft.VisualStudioCode"),
    (New-AppSpec -Name "Microsoft Windows Terminal" -Id "Microsoft.WindowsTerminal"),
    (New-AppSpec -Name "Microsoft PowerToys" -Id "Microsoft.PowerToys"),
    (New-AppSpec -Name "Microsoft Git" -Id "Microsoft.Git"),
    (New-AppSpec -Name "Office Deployment Tool" -Id "Microsoft.OfficeDeploymentTool"),
    (New-AppSpec -Name "Microsoft Visio Viewer" -Id "Microsoft.VisioViewer"),
    (New-AppSpec -Name "Windows App" -Id "Microsoft.WindowsApp"),
    (New-AppSpec -Name "Azure VPN Client" -Id "Microsoft.AzureVPNClient"),
    (New-AppSpec -Name "Global Secure Access Client" -Id "Microsoft.GlobalSecureAccessClient"),
    (New-AppSpec -Name "FSLogix" -Id "Microsoft.FSLogix"),
    (New-AppSpec -Name "Win32 Content Prep Tool" -Id "Microsoft.Win32ContentPrepTool"),
    (New-AppSpec -Name "Microsoft Azure CLI" -Id "Microsoft.AzureCLI"),
    (New-AppSpec -Name "Azure Developer CLI" -Id "Microsoft.Azd"),
    (New-AppSpec -Name "Bicep CLI" -Id "Microsoft.Bicep"),
    (New-AppSpec -Name "AzCopy v10" -Id "Microsoft.Azure.AZCopy.10"),
    (New-AppSpec -Name "Microsoft .NET Runtime 8" -Id "Microsoft.DotNet.Runtime.8"),
    (New-AppSpec -Name "Microsoft .NET Desktop Runtime 8" -Id "Microsoft.DotNet.DesktopRuntime.8"),
    (New-AppSpec -Name "Microsoft Visual C++ Redistributable 2015+ (x64)" -Id "Microsoft.VCRedist.2015+.x64"),
    (New-AppSpec -Name "MFCMAPI" -Id "Microsoft.MFCMapi")
)

if ($Wizard) {
    $wizardState = @{
        Scope = $Scope
        CoreOnly = [bool]$CoreOnly
        NoSilent = [bool]$NoSilent
        IncludeDevMegaPack = [bool]$IncludeDevMegaPack
        DevGuiApps = $DevGuiApps
        DevCliApps = $DevCliApps
        IncludeWorkGamingMegaPack = [bool]$IncludeWorkGamingMegaPack
        WorkApps = $WorkApps
        GamingApps = $GamingApps
    }

    $wizardState = Start-InstallWizard -State $wizardState -CanUseMachineScope $isAdmin

    $Scope = [string]$wizardState.Scope
    $CoreOnly = [bool]$wizardState.CoreOnly
    $NoSilent = [bool]$wizardState.NoSilent
    $IncludeDevMegaPack = [bool]$wizardState.IncludeDevMegaPack
    $DevGuiApps = [int]$wizardState.DevGuiApps
    $DevCliApps = [int]$wizardState.DevCliApps
    $IncludeWorkGamingMegaPack = [bool]$wizardState.IncludeWorkGamingMegaPack
    $WorkApps = [int]$wizardState.WorkApps
    $GamingApps = [int]$wizardState.GamingApps
}

if ($Scope -eq "machine" -and -not $isAdmin) {
    if ($Wizard) {
        Write-Warning "Machine scope requires Administrator. Switching to user scope for this run."
        $Scope = "user"
    }
    else {
        throw "Machine scope requires an elevated PowerShell session. Re-run as Administrator, use -Scope user, or run with -Wizard."
    }
}

$appSets = @()
$appSets += ,$coreApps
if (-not $CoreOnly) {
    $appSets += ,$enterpriseApps
}

if ($IncludeDevMegaPack) {
    Write-Host "Building Dev Mega Pack (GUI=$DevGuiApps, CLI=$DevCliApps)..." -ForegroundColor Cyan
    $devPack = Get-DevMegaPack -GuiCount $DevGuiApps -CliCount $DevCliApps
    Write-Host "Dev Mega Pack prepared: $($devPack.Count) package IDs." -ForegroundColor Cyan
    $appSets += ,$devPack
}

if ($IncludeWorkGamingMegaPack) {
    Write-Host "Building Work & Gaming Mega Pack (Work=$WorkApps, Gaming=$GamingApps)..." -ForegroundColor Cyan
    $workGamingPack = Get-WorkGamingMegaPack -WorkCount $WorkApps -GamingCount $GamingApps
    Write-Host "Work & Gaming Mega Pack prepared: $($workGamingPack.Count) package IDs." -ForegroundColor Cyan
    $appSets += ,$workGamingPack
}

$appsToInstall = Merge-AppSets -Sets $appSets
Write-Host ""
Write-Host "Total unique packages queued: $($appsToInstall.Count)" -ForegroundColor Green

$installed = New-Object System.Collections.Generic.List[string]
$skipped = New-Object System.Collections.Generic.List[string]
$failed = New-Object System.Collections.Generic.List[string]

foreach ($app in $appsToInstall) {
    Write-Host ""
    Write-Host "Checking $($app.Name) [$($app.Id)]..." -ForegroundColor Cyan

    $searchOutput = & winget search --id $app.Id --exact --source winget --accept-source-agreements --disable-interactivity 2>&1
    if ($LASTEXITCODE -ne 0 -or ($searchOutput -join "`n") -match "No package found matching input criteria") {
        Write-Warning "Package not available in winget source: $($app.Id). Skipping."
        $skipped.Add($app.Id)
        continue
    }

    $installArgs = @(
        "install",
        "--id", $app.Id,
        "--exact",
        "--source", "winget",
        "--scope", $Scope,
        "--accept-package-agreements",
        "--accept-source-agreements",
        "--disable-interactivity"
    )

    if (-not $NoSilent) {
        $installArgs += "--silent"
    }

    $displayCommand = "winget " + ($installArgs -join " ")
    if ($PSCmdlet.ShouldProcess($app.Name, $displayCommand)) {
        & winget @installArgs
        if ($LASTEXITCODE -eq 0) {
            Write-Host "Installed/updated: $($app.Name)" -ForegroundColor Green
            $installed.Add($app.Id)
        }
        else {
            Write-Warning "Install failed for $($app.Name) (exit code $LASTEXITCODE)."
            $failed.Add($app.Id)
        }
    }
}

Write-Host ""
Write-Host "Done." -ForegroundColor Green
Write-Host "Installed/Updated: $($installed.Count)"
if ($installed.Count -gt 0) { Write-Host ("  - " + ($installed -join "`n  - ")) }
Write-Host "Skipped: $($skipped.Count)"
if ($skipped.Count -gt 0) { Write-Host ("  - " + ($skipped -join "`n  - ")) }
Write-Host "Failed: $($failed.Count)"
if ($failed.Count -gt 0) {
    Write-Host ("  - " + ($failed -join "`n  - ")) -ForegroundColor Yellow
    exit 1
}

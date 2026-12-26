Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path

function Read-RepositoryText {
    param([Parameter(Mandatory = $true)][string]$RelativePath)

    return Get-Content `
        -LiteralPath (Join-Path $repositoryRoot $RelativePath) `
        -Raw `
        -Encoding UTF8
}

[xml]$build = Read-RepositoryText -RelativePath "Directory.Build.props"
$versionNode = $build.SelectSingleNode("/Project/PropertyGroup/Version")
$version = [string]$versionNode.InnerText
if ($version -notmatch "^[0-9]+[.][0-9]+[.][0-9]+$") {
    throw "Directory.Build.props must contain a stable semantic Version."
}

$sdk = Read-RepositoryText -RelativePath "global.json" | ConvertFrom-Json
$sdkVersion = [string]$sdk.sdk.version
if ($sdkVersion -notmatch '^10\.0\.\d+$' -or [version]$sdkVersion -lt [version]'10.0.405') {
    throw "global.json must pin a stable .NET 10 SDK at or above 10.0.405 (GHSA-5rmc-f92p-8qg2)."
}

$readmeNeedles = [Collections.Generic.List[string]]::new()
foreach ($needle in @(
    "open-source PDF diff",
    "[.NET SDK pinned by global.json](global.json)",
    "DOCX diff",
    "document regression testing CLI",
    "dotnet tool install --global DocRefract.Tool --version $version",
    "dotnet tool update --global DocRefract.Tool --version $version",
    "gh release download v$version",
    "docrefract demo --out report",
    "dnx DocRefract.Tool@$version -- demo --out report",
    "https://jinyounghub.github.io/docrefract/",
    "uses: jinyounghub/docrefract@v$version"
)) {
    $readmeNeedles.Add($needle)
}

$nativeExtensions = [ordered]@{
    "linux-x64" = ".tar.gz"
    "linux-arm64" = ".tar.gz"
    "osx-x64" = ".tar.gz"
    "osx-arm64" = ".tar.gz"
    "win-x64" = ".zip"
    "win-arm64" = ".zip"
}
foreach ($runtimeIdentifier in $nativeExtensions.Keys) {
    $readmeNeedles.Add(
        "docrefract-$version-$runtimeIdentifier$($nativeExtensions[$runtimeIdentifier])"
    )
}

foreach ($runtimeIdentifier in $nativeExtensions.Keys) {
    foreach ($projectName in @("DocRefract.Cli", "DocRefract.Core")) {
        $lockRelativePath = "eng/native-locks/$projectName.$runtimeIdentifier.lock.json"
        $lockPath = Join-Path $repositoryRoot $lockRelativePath
        if (-not (Test-Path -LiteralPath $lockPath -PathType Leaf)) {
            throw "Missing native dependency lock: $lockRelativePath"
        }
        $lock = Get-Content -LiteralPath $lockPath -Raw -Encoding UTF8 |
            ConvertFrom-Json
        $targetName = "net10.0/$runtimeIdentifier"
        if ($null -eq $lock.dependencies.PSObject.Properties[$targetName]) {
            throw "$lockRelativePath is missing target $targetName."
        }
    }
}
$checks = @(
    [pscustomobject]@{
        Path = "README.md"
        Needles = @($readmeNeedles)
    },
    [pscustomobject]@{
        Path = "action.yml"
        Needles = @(
            "description: Compare PDF/DOCX documents in deterministic regression tests and upload semantic diff reports.",
            "default: $version"
        )
    },
    [pscustomobject]@{
        Path = "docs/diff-json.md"
        Needles = @("""toolVersion"": ""$version""")
    },
    [pscustomobject]@{
        Path = "docs/site/index.html"
        Needles = @(
            "DocRefract.Tool@$version",
            "/packages/DocRefract.Tool/$version",
            "docrefract@v$version",
            "/releases/tag/v$version"
        )
    },
    [pscustomobject]@{
        Path = "examples/github-actions/document-regression.yml"
        Needles = @("uses: jinyounghub/docrefract@v$version")
    },
    [pscustomobject]@{
        Path = ".github/ISSUE_TEMPLATE/bug.yml"
        Needles = @("placeholder: $version")
    },
    [pscustomobject]@{
        Path = "CHANGELOG.md"
        Needles = @(
            "[Unreleased]: https://github.com/jinyounghub/docrefract/compare/v$version...HEAD"
        )
    }
)

foreach ($check in $checks) {
    $content = Read-RepositoryText -RelativePath $check.Path
    foreach ($needle in $check.Needles) {
        if ($content.IndexOf($needle, [StringComparison]::Ordinal) -lt 0) {
            throw "$($check.Path) is not synchronized with version $version; missing: $needle"
        }
    }
}

[xml]$cliProject = Read-RepositoryText `
    -RelativePath "src/DocRefract.Cli/DocRefract.Cli.csproj"
if ($null -ne $cliProject.SelectSingleNode("/Project/PropertyGroup/Version")) {
    throw "The CLI project must inherit Version from Directory.Build.props."
}

$requiredPackageMetadata = [ordered]@{
    PackageId = "DocRefract.Tool"
    Title = "DocRefract - PDF and DOCX Document Regression CLI"
    PackageRequireLicenseAcceptance = "false"
    PackageIcon = "docrefract-icon.png"
    PackageReleaseNotes = 'https://github.com/jinyounghub/docrefract/releases/tag/v$(Version)'
}
foreach ($propertyName in $requiredPackageMetadata.Keys) {
    $node = $cliProject.SelectSingleNode("/Project/PropertyGroup/$propertyName")
    $expected = $requiredPackageMetadata[$propertyName]
    if ($null -eq $node -or [string]$node.InnerText -cne $expected) {
        throw "CLI package metadata $propertyName must be '$expected'."
    }
}

$descriptionNode = $cliProject.SelectSingleNode("/Project/PropertyGroup/Description")
if ($null -eq $descriptionNode -or [string]::IsNullOrWhiteSpace($descriptionNode.InnerText)) {
    throw "CLI package metadata must include a Description."
}

$tagsNode = $cliProject.SelectSingleNode("/Project/PropertyGroup/PackageTags")
$packageTags = @()
if ($null -ne $tagsNode) {
    $packageTags = @(
        $tagsNode.InnerText.Split(";") |
            ForEach-Object { $_.Trim() } |
            Where-Object { $_.Length -gt 0 }
    )
}
foreach ($requiredTag in @(
    "compare",
    "comparison",
    "word-diff",
    "pdf-diff",
    "docx-diff",
    "pdf-comparison",
    "docx-comparison",
    "document-comparison",
    "document-testing",
    "regression-testing",
    "ci",
    "github-action",
    "github-actions"
)) {
    if ($packageTags -notcontains $requiredTag) {
        throw "CLI PackageTags is missing '$requiredTag'."
    }
}

$changelog = Read-RepositoryText -RelativePath "CHANGELOG.md"
$heading = '(?m)^## \[' + [regex]::Escape($version) + '\] - (\d{4}-\d{2}-\d{2})\r?$'
if ($changelog -notmatch $heading) {
    throw "Missing dated changelog entry for $version."
}
[void][DateTime]::ParseExact($Matches[1], "yyyy-MM-dd", [Globalization.CultureInfo]::InvariantCulture)

if ([string]$sdk.sdk.rollForward -cne "disable") {
    throw "global.json must disable SDK roll-forward."
}

foreach ($workflow in @(
    "action.yml",
    ".github/workflows/ci.yml",
    ".github/workflows/pages.yml",
    ".github/workflows/action-test.yml",
    ".github/workflows/native.yml",
    ".github/workflows/release.yml"
)) {
    $workflowContent = Read-RepositoryText -RelativePath $workflow
    # Release jobs install the SDK separately. A single correct pin is not enough.
    $pins = [regex]::Matches($workflowContent, '(?m)^[ \t]*dotnet-version:[ \t]*([^\r\n]*)')
    $setups = [regex]::Matches($workflowContent, '(?m)^[ \t]*(?:- )?uses: actions/setup-dotnet@')
    if ($pins.Count -eq 0 -or $pins.Count -ne $setups.Count) {
        throw "$workflow must pin every actions/setup-dotnet step."
    }
    foreach ($pin in $pins) {
        if ($pin.Groups[1].Value.Trim() -cne $sdkVersion) {
            throw "$workflow must pin every actions/setup-dotnet step to SDK $sdkVersion."
        }
    }
}

foreach ($workflow in @(
    ".github/workflows/native.yml",
    ".github/workflows/release.yml"
)) {
    $workflowContent = Read-RepositoryText -RelativePath $workflow
    $runtimeLockNeedle = '-p:RuntimeIdentifier=$' + '{{ matrix.rid }}'
    if (
        $workflowContent.IndexOf(
            $runtimeLockNeedle,
            [StringComparison]::Ordinal
        ) -lt 0 -or
        $workflowContent.IndexOf(
            "-p:SelfContained=true",
            [StringComparison]::Ordinal
        ) -lt 0 -or
        $workflowContent.IndexOf("--force-evaluate", [StringComparison]::Ordinal) -ge 0
    ) {
        throw "$workflow must restore self-contained RID-specific lock files in locked mode."
    }
}
$ciWorkflow = Read-RepositoryText -RelativePath ".github/workflows/ci.yml"
if (
    $ciWorkflow.IndexOf(
        "./tools/ci/normalize-nupkg.ps1",
        [StringComparison]::Ordinal
    ) -lt 0
) {
    throw "CI must normalize the NuGet package before smoke installation."
}

$releaseWorkflow = Read-RepositoryText -RelativePath ".github/workflows/release.yml"
foreach ($needle in @(
    "./tools/ci/normalize-nupkg.ps1",
    "IMMUTABLE_RELEASES_ATTESTED_TAG",
    "Published GitHub release is not immutable."
)) {
    if ($releaseWorkflow.IndexOf($needle, [StringComparison]::Ordinal) -lt 0) {
        throw "Release workflow is missing its package immutability contract: $needle"
    }
}

foreach ($needle in @(
    "gh api --paginate --slurp",
    "Multiple GitHub releases found for exact tag"
)) {
    $count = [regex]::Matches(
        $releaseWorkflow,
        [regex]::Escape($needle)
    ).Count
    if ($count -ne 2) {
        throw "Release workflow must use the draft lookup contract twice: $needle"
    }
}

foreach ($script in @(
    "tools/ci/build-native-distribution.ps1",
    "tools/ci/verify-native-release-asset.ps1"
)) {
    $scriptContent = Read-RepositoryText -RelativePath $script
    if (
        $scriptContent.IndexOf(
            '$global:LASTEXITCODE = 0',
            [StringComparison]::Ordinal
        ) -lt 0
    ) {
        throw "$script must clear expected native smoke exit codes before returning."
    }
}

$automaticVariableNames = [Collections.Generic.HashSet[string]]::new(
    [StringComparer]::OrdinalIgnoreCase
)
foreach ($name in @("IsWindows", "IsLinux", "IsMacOS", "IsCoreCLR", "Input", "Matches")) {
    [void]$automaticVariableNames.Add($name)
}

$powerShellFiles = @(
    Get-ChildItem -LiteralPath (Join-Path $repositoryRoot "tools") -Recurse -File |
        Where-Object { $_.Extension -in @(".ps1", ".psm1") }
)
foreach ($file in $powerShellFiles) {
    $tokens = $null
    $parseErrors = $null
    $content = Get-Content -LiteralPath $file.FullName -Raw -Encoding UTF8
    $ast = [Management.Automation.Language.Parser]::ParseInput(
        $content,
        [ref]$tokens,
        [ref]$parseErrors
    )
    if (@($parseErrors).Count -ne 0) {
        throw "PowerShell syntax validation failed for $($file.FullName)."
    }

    $collisions = @(
        $ast.FindAll(
            {
                param($node)

                if ($node -is [Management.Automation.Language.ParameterAst]) {
                    return $automaticVariableNames.Contains(
                        $node.Name.VariablePath.UserPath
                    )
                }
                if ($node -is [Management.Automation.Language.AssignmentStatementAst]) {
                    $assignedVariables = @(
                        $node.Left.FindAll(
                            {
                                param($candidate)
                                $candidate -is [Management.Automation.Language.VariableExpressionAst]
                            },
                            $true
                        )
                    )
                    return @(
                        $assignedVariables |
                            Where-Object {
                                $automaticVariableNames.Contains(
                                    $_.VariablePath.UserPath
                                )
                            }
                    ).Count -ne 0
                }
                return $false
            },
            $true
        )
    )
    if ($collisions.Count -ne 0) {
        $relativePath = $file.FullName.Substring($repositoryRoot.Length + 1)
        throw "$relativePath assigns or declares a protected PowerShell automatic variable."
    }
}

Write-Host "Versioned package, NuGet install, native assets, Action, demo, report, documentation, issue metadata, and SDK pin are synchronized at $version."

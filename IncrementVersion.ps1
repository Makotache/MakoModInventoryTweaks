$projectDir = $PSScriptRoot

$assemblyInfo = Join-Path $projectDir "Properties\AssemblyInfo.cs"
$buildInfo = Join-Path $projectDir "Utils\BuildInfo.cs"

# Récupération de la version actuelle
$content = [System.IO.File]::ReadAllText($assemblyInfo)

$pattern = 'AssemblyVersion\("(\d+)\.(\d+)\.(\d+)\.(\d+)"\)'

$match = [regex]::Match($content, $pattern)

if (-not $match.Success) {
    throw "AssemblyVersion introuvable dans AssemblyInfo.cs"
}

$major = $match.Groups[1].Value
$minor = $match.Groups[2].Value
$build = $match.Groups[3].Value
$revision = [int]$match.Groups[4].Value + 1

$version = "$major.$minor.$build.$revision"

# Mise à jour AssemblyInfo.cs
$content = [regex]::Replace(
    $content,
    '(AssemblyVersion|AssemblyFileVersion)\("\d+\.\d+\.\d+\.\d+"\)',
    {
        param($m)
        return "$($m.Groups[1].Value)(`"$version`")"
    }
)

[System.IO.File]::WriteAllText(
    $assemblyInfo,
    $content,
    [System.Text.UTF8Encoding]::new($false)
)

# Mise à jour BuildInfo.cs
$buildContent = @"
namespace MakoModInventoryTweaks
{
    public static class BuildInfo
    {
        public const string Version = "$version";
    }
}
"@

[System.IO.File]::WriteAllText(
    $buildInfo,
    $buildContent,
    [System.Text.UTF8Encoding]::new($false)
)

Write-Host "Version mise à jour : $version"
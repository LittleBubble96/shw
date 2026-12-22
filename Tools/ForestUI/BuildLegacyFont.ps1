# Windows WPF subset for the launch screens and legacy debugging controls.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore
$assets = (Resolve-Path "$PSScriptRoot/../../TEngine/UnityProject/Assets").Path
$base = "$assets/AssetArt/Font/ResourceHanRoundedCN-Medium"
$face = [Windows.Media.GlyphTypeface]::new([uri]"$base.ttf")
$ids = [Collections.Generic.HashSet[uint16]]::new()
[void]$ids.Add(0)
$chars = [Collections.Generic.HashSet[char]]::new()
foreach ($code in 32..126) { [void]$chars.Add([char]$code) }
foreach ($folder in 'Launcher','GameScripts/HotFix/GameLogic','GameScripts/Procedure','AssetRaw/Develop/GM') {
    if (!(Test-Path "$assets/$folder")) { continue }
    foreach ($file in Get-ChildItem "$assets/$folder" -File -Recurse -Include *.cs,*.prefab) {
        $text = [IO.File]::ReadAllText($file.FullName)
        foreach ($match in [regex]::Matches($text,'[^\x00-\x7f]|\\u[0-9a-fA-F]{4}')) {
            [void]$chars.Add([char][regex]::Unescape($match.Value))
        }
    }
}
foreach ($ch in $chars) {
    $id = $face.CharacterToGlyphMap[[int]$ch]
    if ($id) { [void]$ids.Add($id) }
}
[IO.File]::WriteAllBytes("$base-Legacy.ttf",$face.ComputeSubset([uint16[]]($ids | Sort-Object)))
Write-Output "Legacy UI glyphs: $($ids.Count)"

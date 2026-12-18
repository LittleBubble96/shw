"""Rebuild ForestText.ttf with fontTools from UI strings, including disabled controls."""
from pathlib import Path
from fontTools import subset
from fontTools.ttLib import TTFont

assets = Path(__file__).resolve().parents[2] / "TEngine/UnityProject/Assets"
src = assets / "AssetArt/Font/TaiWanQuanZiKuZhengKaiTi-2.ttf"
chars = set("".join(chr(i) for i in range(32, 127)) + "−×·，。～：")
for folder in ["GameScripts/HotFix/GameLogic/Game/Forest",
               "GameScripts/HotFix/GameLogic/UI/Forest", "Scenes/Editor"]:
    for path in (assets / folder).rglob("*.cs"):
        chars.update(c for c in path.read_text(encoding="utf8") if ord(c)>127)
font = TTFont(src)
missing = chars - set(map(chr, font.getBestCmap()))
if missing:
    print("Missing glyphs", sorted(missing))
subsetter = subset.Subsetter()
subsetter.populate(text="".join(chars))
subsetter.subset(font)
font.save(assets / "AssetRaw/UI/Forest/ForestText.ttf")

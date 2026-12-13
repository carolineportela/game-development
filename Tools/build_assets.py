"""
Regenera todos os assets do Sugar Rush Girl dentro do projeto Unity.
Uso (na raiz do repositório):  python Tools/build_assets.py
- Sprites  -> Assets/Art/...      (FX vão para Assets/Resources/FX)
- Áudios   -> Assets/Resources/Audio
- Fases    -> Assets/Levels/levelN.txt
"""
import os
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
TOOLS = os.path.join(ROOT, "Tools")
ASSETS = os.path.join(ROOT, "Assets")


def run(script, out):
    subprocess.check_call([sys.executable, os.path.join(TOOLS, script), out])


def main():
    tmp = tempfile.mkdtemp()
    sprites = os.path.join(tmp, "sprites")
    run("gen_sprites.py", sprites)

    art = os.path.join(ASSETS, "Art")
    fx = os.path.join(ASSETS, "Resources", "FX")
    os.makedirs(fx, exist_ok=True)
    for folder in os.listdir(sprites):
        src = os.path.join(sprites, folder)
        dst = fx if folder == "FX" else os.path.join(art, folder)
        os.makedirs(dst, exist_ok=True)
        for f in os.listdir(src):
            shutil.copy2(os.path.join(src, f), os.path.join(dst, f))

    run("gen_audio.py", os.path.join(ASSETS, "Resources", "Audio"))
    run("gen_levels.py", os.path.join(ASSETS, "Levels"))
    shutil.rmtree(tmp, ignore_errors=True)
    print("Assets atualizados em", ASSETS)


if __name__ == "__main__":
    main()

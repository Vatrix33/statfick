#!/usr/bin/env bash
# Setup script for the Claude Code cloud environment (claude.ai/code: the environment's
# "Setup script" field; paste this file or use "Choose file"). It runs as root on Ubuntu 24.04
# before a session starts, and what it installs is cached with the environment (it must finish in
# about five minutes). The default "Trusted" network access is enough.
#   - .NET 10 SDK (Ubuntu's own package)
#   - Vulkan on the CPU (Mesa's lavapipe: the cloud has no GPU; the tests pass on it)
#   - fontconfig, Xvfb and the libraries Electron needs (reference harnesses; Chromium runs under Xvfb)
#   - Pillow (the reference scripts crop screenshots with it)
#   - binutils and cabextract (the packages, M12: check-packages.sh reads the native libraries' needs with objdump;
#     publish.sh takes the Visual C++ runtime out of Microsoft's redistributable with cabextract)
#   - Electron 44.5.0 (Chromium 152) in the cache Tools/Scripts/chromium.sh uses
#   - Blender 5.2.0 where Tools/Scripts/env.sh looks for it (the user's CLOUD-1, 2026-12-25; about 400 MB): blender.org isn't
#     among the hosts a session may reach, so it is Blender's own Python module from PyPI (bpy), with a small `blender` in front
#     that starts it as the program is started, headless
set -uo pipefail
export DEBIAN_FRONTEND=noninteractive
apt-get update -qq
apt-get install -y -qq --no-install-recommends \
  dotnet-sdk-10.0 \
  mesa-vulkan-drivers libvulkan1 vulkan-tools \
  fontconfig xvfb xauth \
  libgtk-3-0t64 libnss3 libasound2t64 libgbm1 libxss1 libxtst6 libatk-bridge2.0-0t64 libcups2t64 \
  libdrm2 libxkbcommon0 libxcomposite1 libxdamage1 libxrandr2 libpango-1.0-0 libcairo2 \
  libgl1 libegl1 libegl-mesa0 libgl1-mesa-dri libsm6 libice6 libxi6 libxfixes3 libxrender1 \
  python3-pil binutils cabextract >/dev/null || echo "setup: some packages failed to install"
ELECTRON_DIR="$HOME/.cache/stat-fick-build/electron-44.5.0"
mkdir -p "$ELECTRON_DIR"
(
  cd "$ELECTRON_DIR" &&
    npm install --no-save --no-audit --no-fund --no-update-notifier --loglevel=error electron@44.5.0 &&
    { [ -x node_modules/electron/dist/electron ] || (cd node_modules/electron && node install.js); }
) || echo "setup: Electron 44.5.0 wasn't installed (Tools/Scripts/chromium.sh installs it when needed)"
BLENDER_DIR="$HOME/.cache/stat-fick-build/blender-5.2/blender-5.2.0-linux-x64"
mkdir -p "$BLENDER_DIR"
(
  cd "$BLENDER_DIR"
  # The module is made for Python 3.13 alone; uv brings one where the machine has none.
  if command -v python3.13 >/dev/null; then python3.13 -m venv python; else uv venv -q --seed --python 3.13 python; fi &&
    python/bin/python -m pip install -q --no-cache-dir --disable-pip-version-check bpy==5.2.0 &&
    cat >module.py <<'PYTHON' &&
# Blender's Python module started as the program is: -b --factory-startup [-t N] --python-exit-code 1 --python x.py [-- args]; --version
import os, runpy, sys, traceback
given = sys.argv[1:]
threads, script, failed, i = None, None, 0, 0
while i < len(given) and given[i] != "--":
    if given[i] == "--version":
        import bpy
        print("Blender", bpy.app.version_string)
        sys.exit(0)
    if given[i] in ("-t", "--threads", "-P", "--python", "--python-exit-code"):
        if given[i] in ("-t", "--threads"):
            threads = int(given[i + 1])
        elif given[i] == "--python-exit-code":
            failed = int(given[i + 1])
        else:
            script = given[i + 1]
        i += 1
    i += 1
if threads:  # The module has no -t: it takes as many threads as the processors it may use.
    os.sched_setaffinity(0, sorted(os.sched_getaffinity(0))[:threads])
import bpy
bpy.ops.wm.read_factory_settings(use_empty=False)
if threads:
    bpy.context.scene.render.threads_mode, bpy.context.scene.render.threads = "FIXED", threads
sys.argv = ["blender", *given]
sys.path.insert(0, os.path.dirname(os.path.abspath(script)))
code = 0
try:
    runpy.run_path(script, run_name="__main__")
except SystemExit as end:
    code = end.code if isinstance(end.code, int) else 1 if end.code else 0
except BaseException:
    traceback.print_exc()
    code = failed or 1
sys.stdout.flush()
sys.stderr.flush()
os._exit(code)
PYTHON
    printf '#!/usr/bin/env bash\nexec "%s/python/bin/python" "%s/module.py" "$@"\n' "$BLENDER_DIR" "$BLENDER_DIR" >blender &&
    chmod +x blender && ./blender --version
) || echo "setup: Blender 5.2.0 wasn't installed (only what makes models and rooms needs it)"
dotnet --version || true
exit 0

"""Publish the browser modules as one version matching the game's frame layout."""
from hashlib import sha256
import json
from pathlib import Path
import sys

root = Path(sys.argv[1])
modules = sorted(root.glob("*.js"))
digest = sha256((root / "_framework" / "Browser.dll").read_bytes())
for module in modules:
    digest.update(module.name.encode())
    digest.update(module.read_bytes())

# Changing just the entry URL leaves relative imports in the old cache.
# Import maps resolve those imports against the same directory on subpaths too.
version = digest.hexdigest()[:16]
imports = {f"./{m.name}": f"./{m.name}?v={version}" for m in modules}
html = (Path(__file__).parent / "wwwroot" / "index.html").read_text()
entry = '<script type="module" src="game.js"></script>'
if entry not in html:
    raise SystemExit("Missing browser module entry point")
scripts = (f'<script type="importmap">{json.dumps({"imports": imports})}</script>'
           f'<script type="module" src="game.js?v={version}"></script>')
(root / "index.html").write_text(html.replace(entry, scripts))

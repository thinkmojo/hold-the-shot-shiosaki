"""Bundle the demo into one offline HTML file. Uses only the Python standard library."""
import base64
import json
from pathlib import Path

src = Path(__file__).resolve().parent
project = src.parent
media = {}
for key, name, mime in [
    ("harbor", "harbor.jpg", "image/jpeg"),
    ("bellback", "bellback.webp", "image/webp"),
    ("sailfin", "sailfin.webp", "image/webp"),
    ("crane", "crane.webp", "image/webp"),
    ("ferry", "ferry.webp", "image/webp"),
    ("1946", "1946.mp3", "audio/mpeg"),
    ("1986", "1986.mp3", "audio/mpeg"),
]:
    encoded = base64.b64encode((project / "assets" / name).read_bytes()).decode("ascii")
    media[key] = f"data:{mime};base64,{encoded}"
bundle = "const MEDIA=" + json.dumps(media, separators=(",", ":")) + ";\n"
bundle += "\n".join((src / name).read_text() for name in ["simulation.js", "renderer.js", "game.js"])
page = (src / "page.html").read_text().replace("/* STYLES */", (src / "style.css").read_text()).replace("/* BUNDLE */", bundle)
(project / "Hold the Shot.html").write_text(page)

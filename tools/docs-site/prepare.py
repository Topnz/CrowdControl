"""Prepares the source of the documentation site in tools/docs-site/out/docs.

Nothing in the repo is changed; everything is written to out/ (git ignored):
  1. a copy of docs/,
  2. the README as the front page (index.md),
  3. every .puml and .drawio file rendered to SVG next to its source,
     plus a page per folder that shows its diagrams,
  4. contracts/ with a page per OpenAPI, AsyncAPI and schema folder,
  5. the code reference, one page per type in the same style for Java and
     C# and JavaScript (codepages.py): the Java doclet, DocFX and jsmodel.py
     write the model, from the Javadoc, /// XML and JSDoc comments.

Then `mkdocs build` (or `mkdocs serve`) from the repo root builds the site.

Usage:
  python tools/docs-site/prepare.py --plantuml <plantuml.jar> --drawio "<draw.io command>"
      [--docfx <docfx command>]
  python tools/docs-site/prepare.py --skip-diagrams --skip-code   # quick
The code reference needs a JDK 21 (javac, javadoc; Maven comes with
ingestion-server's wrapper), the .NET 10 SDK and `dotnet tool install -g docfx`.
"""
import argparse
import concurrent.futures
import os
import pathlib
import re
import shlex
import shutil
import subprocess
import sys

import yaml

from codepages import CodeBase, write_code_pages
from hooks import BRANCH, REPO, rewrite_links
from jsmodel import write_model

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parent.parent
OUT = HERE / "out" / "docs"

TREE = f"https://github.com/{REPO}/tree/{BRANCH}/"
BLOB = f"https://github.com/{REPO}/blob/{BRANCH}/"

# Titles of the generated diagram pages (diagrams are in Danish).
FOLDER_TITLES = {
    "ssd": "Systemsekvensdiagrammer",
    "c1": "C1 – Systemkontekst",
    "c2": "C2 – Containere",
    "c3": "C3 – Komponenter",
    "c4": "C4 – Kode",
    "klassediagram": "Klassediagrammer",
    "kommunikationsprotokol": "Kommunikationsprotokoller",
    "sekvensdiagrammer": "Sekvensdiagrammer",
    "Databasediagrammer": "Databasediagrammer",
}


def repo_path(path):
    """The repo path of a file in OUT (its source is in docs/)."""
    return "docs/" + path.relative_to(OUT).as_posix()


def copy_docs():
    if OUT.exists():
        shutil.rmtree(OUT)
    shutil.copytree(ROOT / "docs", OUT, ignore=shutil.ignore_patterns("*.bak"))
    shutil.copytree(HERE / "stylesheets", OUT / "stylesheets")
    shutil.copytree(HERE / "javascripts", OUT / "javascripts")
    # The dashboard's logo mark and Inter font (with its licence), so the site looks like it
    wwwroot = ROOT / "dashboard" / "src" / "CrowdControl.Dashboard" / "wwwroot"
    (OUT / "assets").mkdir(exist_ok=True)
    shutil.copy(wwwroot / "favicon.svg", OUT / "assets" / "logo.svg")
    shutil.copytree(wwwroot / "fonts" / "inter", OUT / "fonts" / "inter")
    readme = (ROOT / "README.md").read_text(encoding="utf-8")
    (OUT / "index.md").write_text(rewrite_links(readme, "", str(ROOT), str(OUT)), encoding="utf-8")
    for page in OUT.rglob("*.md"):
        text = page.read_text(encoding="utf-8")
        if WORD_BULLET.search(text):
            page.write_text(word_list_to_markdown(text, page.stem), encoding="utf-8")


# Text pasted from Word: "•<tab>" items, "o<tab>" sub-items, plain lines as headings.
WORD_BULLET = re.compile(r"^[•o]\t", re.M)
WORD_LABEL = re.compile(r"^([A-ZÆØÅ][\wæøå ]{1,30}):\s")
STORY_ID = re.compile(r"^(ID-\d+\.)\s")


def word_list_to_markdown(text, stem):
    """Turns a list pasted from Word (user-stories.md) into Markdown:
    plain lines become headings (UC… one level below), • and o become a list
    and a sub-list, and a leading "Label:" or "ID-14." is set in bold."""

    def emphasise(item):
        item = WORD_LABEL.sub(r"**\1:** ", item)
        return STORY_ID.sub(r"**\1** ", item)

    out = [f"# {stem.replace('-', ' ').capitalize()}", ""]
    for line in text.splitlines():
        if line.startswith("•\t"):
            out.append("- " + emphasise(line[2:]))
        elif line.startswith("o\t"):
            out.append("    - " + emphasise(line[2:]))
        elif line.strip():
            level = "###" if line.startswith("UC") else "##"
            out += ["", f"{level} {line.strip()}", ""]
    return "\n".join(out) + "\n"


def render_plantuml(jar, source):
    # -pipe renders exactly one SVG named after the source file; the working
    # directory makes the relative !include paths work.
    with open(source, "rb") as stdin:
        result = subprocess.run(
            ["java", "-Djava.awt.headless=true", "-DPLANTUML_LIMIT_SIZE=16384",
             "-jar", str(jar), "-tsvg", "-charset", "UTF-8", "-pipe"],
            stdin=stdin, capture_output=True, cwd=source.parent,
        )
    if result.returncode != 0 or not result.stdout:
        return f"{repo_path(source)}: {result.stderr.decode(errors='replace').strip()}"
    source.with_suffix(".svg").write_bytes(result.stdout)
    return None


def render_drawio(command, source):
    # Light theme: an adaptive SVG (the default) turns the diagram's colours into odd dark
    # ones on the dark theme; the page gives diagrams a white background instead (theme.css).
    target = source.with_suffix(".svg")
    result = subprocess.run(
        [part.strip('"') for part in shlex.split(command, posix=os.name != "nt")] + ["-x", "-f", "svg", "--theme", "light", "-o", str(target), str(source)],
        capture_output=True,
    )
    if result.returncode != 0 or not target.exists():
        return f"{repo_path(source)}: {result.stderr.decode(errors='replace').strip()}"
    return None


def render_diagrams(jar, drawio):
    errors = []
    pumls = sorted(OUT.rglob("*.puml"))
    with concurrent.futures.ThreadPoolExecutor(max_workers=os.cpu_count() or 2) as pool:
        errors += [e for e in pool.map(lambda p: render_plantuml(jar, p), pumls) if e]
    # draw.io is an Electron app: one file at a time.
    errors += [e for e in (render_drawio(drawio, p) for p in sorted(OUT.rglob("*.drawio"))) if e]
    return errors


def diagram_pages():
    folders = {p.parent for ext in ("*.puml", "*.drawio", "*.asta") for p in OUT.rglob(ext)}
    for folder in sorted(folders):
        if (folder / "index.md").exists() or (folder / "README.md").exists():
            continue
        title = FOLDER_TITLES.get(folder.name, folder.name)
        lines = [f"# {title}", "",
                 f"Tegnet ud fra filerne i [`{repo_path(folder)}`]({TREE}{repo_path(folder)}). "
                 "Klik på et diagram for at se det i fuld størrelse.", ""]
        for source in sorted(folder.iterdir(), key=lambda p: p.name.lower()):
            if source.suffix not in (".puml", ".drawio"):
                continue
            name = source.stem
            svg = source.with_suffix(".svg")
            lines += [f"## {name}", ""]
            if svg.exists():
                lines += [f"[![{name}](<{svg.name}>)](<{svg.name}>)", ""]
            else:
                lines += ["_Ikke tegnet i denne version af sitet._", ""]
            src = repo_path(source).replace(" ", "%20")
            lines += [f"Kilde: [`{source.name}`]({BLOB}{src})", ""]
        astas = sorted(folder.glob("*.asta"))
        if astas:
            lines += ["## Astah-filer", "", "Åbnes i Astah Professional:", ""]
            lines += [f"- [`{a.name}`]({BLOB}{repo_path(a).replace(' ', '%20')})" for a in astas]
            lines.append("")
        (folder / "index.md").write_text("\n".join(lines), encoding="utf-8")


def contract_pages():
    src = ROOT / "contracts"
    out = OUT / "contracts"
    shutil.copytree(src, out)
    index = ["# Contracts", "",
             "The contracts between the containers, kept in "
             f"[`contracts/`]({TREE}contracts). They are the only thing the containers share.", ""]

    def spec_page(folder, heading, render):
        nonlocal index
        files = sorted((out / folder).glob("*.yaml"))
        if not files:
            return
        index += [f"## {heading}", ""]
        for spec in files:
            data = yaml.safe_load(spec.read_text(encoding="utf-8")) or {}
            info = data.get("info", {})
            title = info.get("title", spec.stem)
            version = info.get("version")
            body = [f"# {title}", ""]
            if version:
                body += [f"Version {version}. Source: [`contracts/{folder}/{spec.name}`]"
                         f"({BLOB}contracts/{folder}/{spec.name})", ""]
            if info.get("description"):
                body += [info["description"].strip(), ""]
            body += render(spec)
            (out / folder / f"{spec.stem}.md").write_text("\n".join(body), encoding="utf-8")
            index.append(f"- [{title}]({folder}/{spec.stem}.md)")
        index.append("")

    spec_page("openapi", "REST (OpenAPI)",
              lambda spec: [f'<swagger-ui src="{spec.name}"/>', ""])
    spec_page("asyncapi", "Messages (AsyncAPI)",
              lambda spec: ["```yaml", spec.read_text(encoding="utf-8").rstrip(), "```", ""])

    index += ["## JSON Schemas", ""]
    for folder in sorted(p for p in (out / "schemas").iterdir() if p.is_dir()):
        body = [f"# Schemas: {folder.name}", "",
                f"Source: [`contracts/schemas/{folder.name}`]({TREE}contracts/schemas/{folder.name})", ""]
        for schema in sorted(folder.glob("*.json")):
            body += [f"## {schema.name}", "", "```json",
                     schema.read_text(encoding="utf-8").rstrip(), "```", ""]
        (folder / "index.md").write_text("\n".join(body), encoding="utf-8")
        index.append(f"- [{folder.name}](schemas/{folder.name}/index.md)")
    index.append("")
    (out / "index.md").write_text("\n".join(index), encoding="utf-8")


def run(command, cwd):
    print("  $", " ".join(command), flush=True)
    result = subprocess.run(command, cwd=cwd)
    if result.returncode != 0:
        raise SystemExit(f"Failed ({result.returncode}): {' '.join(command)}")


def code_pages(docfx):
    models = HERE / "out" / "models"
    if models.exists():
        shutil.rmtree(models)
    models.mkdir(parents=True)

    # Java: the doclet writes the same model as DocFX, from the Javadoc comments.
    ingestion = ROOT / "ingestion-server"
    mvnw = str(ingestion / ("mvnw.cmd" if os.name == "nt" else "mvnw"))
    run([mvnw, "-q", "-B", "-DskipTests", "-Dmdep.outputFile=target/docs-classpath.txt",
         "package", "dependency:build-classpath"], ingestion)
    classpath = set()
    for file in ingestion.glob("*/target/docs-classpath.txt"):
        classpath.update(p for p in file.read_text(encoding="utf-8").strip().split(os.pathsep) if p)
    doclet = HERE / "out" / "doclet"
    run(["javac", "-d", str(doclet), str(HERE / "java-doclet" / "DocfxModelDoclet.java")], HERE)
    run(["javadoc", "-quiet", "-doclet", "dk.crowdcontrol.docs.DocfxModelDoclet", "-docletpath", str(doclet),
         "-d", str(models / "ingestion"), "--repo-root", str(ROOT),
         "--source-path", os.pathsep.join(str(p) for p in sorted(ingestion.glob("*/src/main/java"))),
         "-classpath", os.pathsep.join(sorted(classpath)),
         "-subpackages", "dk.crowdcontrol.ingestion"], ROOT)

    # C#: DocFX reads the projects' source and their /// comments.
    config = HERE / "docfx" / "docfx.json"
    run([p.strip('"') for p in shlex.split(docfx, posix=os.name != "nt")] + ["metadata", str(config)], config.parent)

    # JavaScript: the mobile app's JSDoc comments.
    write_model(ROOT / "mobile-app" / "app.js", ROOT, models / "mobile", "mobile-app")

    write_code_pages(OUT / "code", [
        CodeBase("Ingestion-server", "java", models / "ingestion", "dk.crowdcontrol.ingestion", "ingestion-server"),
        CodeBase("Processing-server", "csharp", models / "processing", "CrowdControl", "processing-server"),
        CodeBase("Dashboard", "csharp", models / "dashboard", "CrowdControl.Dashboard", "dashboard"),
        CodeBase("Mobile app", "javascript", models / "mobile", "mobile-app", "mobile-app"),
    ])


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--plantuml", type=pathlib.Path, help="path to plantuml.jar")
    parser.add_argument("--drawio", help='draw.io command, e.g. "drawio" or "xvfb-run -a drawio --no-sandbox"')
    parser.add_argument("--skip-diagrams", action="store_true", help="do not render diagrams")
    parser.add_argument("--docfx", default="docfx", help='DocFX command (default "docfx")')
    parser.add_argument("--skip-code", action="store_true", help="no code reference")
    args = parser.parse_args()
    if not args.skip_diagrams and not (args.plantuml and args.drawio):
        parser.error("give --plantuml and --drawio, or --skip-diagrams")

    copy_docs()
    if not args.skip_diagrams:
        errors = render_diagrams(args.plantuml.resolve(), args.drawio)
        if errors:
            print("Diagrams that could not be rendered:", *errors, sep="\n  ", file=sys.stderr)
            return 1
    diagram_pages()
    contract_pages()
    if not args.skip_code:
        code_pages(args.docfx)
    print(f"Prepared {OUT.relative_to(ROOT)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

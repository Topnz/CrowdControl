"""Writes the site's code reference as Markdown pages, the same for Java and C#.

The input is DocFX's ManagedReference model: the YAML that `docfx metadata`
writes for the C# solutions, and the JSON the Java doclet
(java-doclet/DocfxModelDoclet.java) writes in the same shape. Every type gets
a page (summary, signature, a member overview, then each member with a
parameter table and a link to its source line on GitHub), every namespace or
package an index page, and every code base an overview page.
"""
import html
import json
import pathlib
import posixpath
import re

import yaml

from hooks import BRANCH, REPO

SOURCE = f"https://github.com/{REPO}/blob/{BRANCH}/"
LOADER = getattr(yaml, "CSafeLoader", yaml.SafeLoader)

TYPE_KINDS = ("Class", "Struct", "Interface", "Enum", "Delegate", "Annotation")
TYPE_GROUPS = [("Classes", "class"), ("Records", "record"), ("Structs", "struct"),
               ("Interfaces", "interface"), ("Enums", "enum"), ("Delegates", "delegate"),
               ("Annotations", "annotation")]
MEMBER_GROUPS = [("Constructors", "Constructor"), ("Properties", "Property"), ("Fields", "Field"),
                 ("Events", "Event"), ("Methods", "Method"), ("Operators", "Operator")]
NOT_BASE_TYPES = {"System.Object", "System.ValueType", "System.Enum", "java.lang.Object",
                  "java.lang.Record", "java.lang.Enum"}
BADGES = ("static", "abstract", "virtual", "override", "sealed", "readonly", "async", "default", "final")


class CodeBase:
    """One code base: its model files, the namespace its pages start from and where they go."""

    def __init__(self, title, language, model_dir, root_namespace, folder):
        self.title = title
        self.language = language  # "csharp" or "java"
        self.model_dir = pathlib.Path(model_dir)
        self.root = root_namespace
        self.folder = folder  # relative to the code/ folder of the site
        self.items = {}
        self.refs = {}
        self.types = []
        self.members = {}  # type uid -> [member items]
        self.namespaces = {}  # namespace -> namespace item (may be None)
        self.pages = {}  # uid -> (page, anchor)

    @property
    def namespace_word(self):
        return "package" if self.language == "java" else "namespace"

    @property
    def unit_word(self):
        return "Module" if self.language == "java" else "Assembly"


def write_code_pages(code_dir, code_bases):
    code_dir = pathlib.Path(code_dir)
    for base in code_bases:
        load(base)
        place(base)
    for base in code_bases:
        for type_item in base.types:
            page = base.pages[type_item["uid"]][0]
            write(code_dir / base.folder / page, type_page(base, type_item, page))
        for namespace in all_namespaces(base):
            page = namespace_page_path(base, namespace)
            write(code_dir / base.folder / page, namespace_page(base, namespace, page))
    lines = ["# Code", "",
             "The code's own documentation: generated from the comments in the code "
             "(Javadoc for Java, `///` XML comments for C#) every time the site is built.", "",
             "| Code base | Language | Types |", "| --- | --- | --- |"]
    for base in code_bases:
        language = "Java" if base.language == "java" else "C#"
        lines.append(f"| [{base.title}]({base.folder}/index.md) | {language} | {len(base.types)} |")
    write(code_dir / "index.md", "\n".join(lines) + "\n")


# ---- loading and placing ---------------------------------------------------

def load(base):
    for file in sorted(base.model_dir.iterdir()):
        if file.suffix == ".json":
            data = json.loads(file.read_text(encoding="utf-8"))
        elif file.suffix == ".yml" and file.name not in ("toc.yml",):
            data = yaml.load(file.read_text(encoding="utf-8"), Loader=LOADER)
        else:
            continue
        for item in data.get("items", []):
            base.items[item["uid"]] = item
        for ref in data.get("references", []):
            base.refs.setdefault(ref["uid"], ref)
    for item in base.items.values():
        if item.get("type") in TYPE_KINDS:
            if not item["name"].startswith("_"):  # Blazor's generated _Imports
                base.types.append(item)
        elif item.get("type") == "Namespace":
            base.namespaces[item["uid"]] = item
    for item in base.items.values():
        parent = item.get("parent")
        if parent in base.items and base.items[parent].get("type") in TYPE_KINDS:
            base.members.setdefault(parent, []).append(item)
    base.types.sort(key=lambda t: t["uid"])
    for type_item in base.types:
        base.namespaces.setdefault(type_item["namespace"], None)


def folder_of(base, namespace):
    if namespace == base.root:
        return ""
    if namespace.startswith(base.root + "."):
        namespace = namespace[len(base.root) + 1:]
    return namespace.replace(".", "/")


def namespace_page_path(base, namespace):
    folder = folder_of(base, namespace)
    return f"{folder}/index.md" if folder else "index.md"


def all_namespaces(base):
    """Every namespace with types, its parents down to the root, and the root."""
    result = {base.root}
    for namespace in base.namespaces:
        if namespace == base.root or not namespace.startswith(base.root + "."):
            result.add(namespace)
            continue
        parts = namespace.split(".")
        for i in range(len(base.root.split(".")) + 1, len(parts) + 1):
            result.add(".".join(parts[:i]))
    return sorted(result)


def place(base):
    for namespace in all_namespaces(base):
        base.pages[namespace] = (namespace_page_path(base, namespace), None)
    for type_item in base.types:
        folder = folder_of(base, type_item["namespace"])
        page = f"{folder}/{type_item['name']}.md" if folder else f"{type_item['name']}.md"
        base.pages[type_item["uid"]] = (page, None)
        used = set()
        for member in base.members.get(type_item["uid"], []):
            anchor = slug(member["name"])
            while anchor in used:
                anchor += "-1"
            used.add(anchor)
            base.pages[member["uid"]] = (page, anchor)


def slug(text):
    text = re.sub(r"[^a-z0-9]+", "-", text.lower()).strip("-")
    return text or "member"


# ---- pages -----------------------------------------------------------------

def type_page(base, item, page):
    kind = kind_of(item)
    out = front_matter(item["name"])
    out += [f"# {esc(item['name'])}", ""]
    meta = [f'<span class="api-kind api-kind-{kind}">{kind}</span>',
            f"{base.namespace_word} [{esc(item['namespace'])}]({rel(page, namespace_page_path(base, item['namespace']))})"]
    if item.get("assemblies"):
        meta.append(f"{base.unit_word.lower()} `{item['assemblies'][0]}`")
    source = source_link(item)
    if source:
        meta.append(source)
    out += [" · ".join(meta), ""]
    summary = comment(base, item.get("summary"), page)
    if summary:
        out += [summary, ""]
    remarks = comment(base, item.get("remarks"), page)
    if remarks:
        out += [remarks, ""]
    out += code_block(base, item)

    relations = []
    bases = [u for u in item.get("inheritance", []) if u not in NOT_BASE_TYPES]
    if bases:
        relations.append(f"**Extends:** {type_md(base, bases[-1], page)}")
    if item.get("implements"):
        label = "Extends" if item["type"] == "Interface" else "Implements"
        relations.append(f"**{label}:** " + ", ".join(type_md(base, u, page) for u in item["implements"]))
    if item["type"] == "Interface":
        implemented_by = [t for t in base.types
                          if any(strip_generics(u) == item["uid"] for u in t.get("implements", []))]
        if implemented_by:
            relations.append("**Implemented by:** " + ", ".join(
                f"[{esc(t['name'])}]({rel(page, base.pages[t['uid']][0])})" for t in implemented_by))
    if relations:
        out += ["  \n".join(relations), ""]

    members = base.members.get(item["uid"], [])
    groups = [(heading, [m for m in members if m.get("type") == kind_name])
              for heading, kind_name in MEMBER_GROUPS]
    if item["type"] == "Enum":
        groups = [("Values" if h == "Fields" else h, ms) for h, ms in groups]
    groups = [(h, ms) for h, ms in groups if ms]
    if groups:
        out += ['<div class="api-overview" markdown>', ""]
        for heading, ms in groups:
            links = " · ".join(f"[{esc(short_name(m))}](#{base.pages[m['uid']][1]})" for m in ms)
            out += [f"**{heading}:** {links}  "]
        out += ["", "</div>", ""]
    for heading, ms in groups:
        out += [f"## {heading}", ""]
        for member in ms:
            out += member_section(base, member, page)
    return "\n".join(out) + "\n"


def member_section(base, member, page):
    anchor = base.pages[member["uid"]][1]
    out = [f"### {esc(member['name'])} {{ #{anchor} }}", ""]
    syntax = member.get("syntax", {})
    content = syntax.get("content", "")
    badges = [b for b in BADGES if re.search(rf"\b{b}\b", content.split("(")[0])]
    meta = [f'<span class="api-badge">{b}</span>' for b in badges]
    source = source_link(member)
    if source:
        meta.append(source)
    if meta:
        out += [" ".join(meta), ""]
    summary = comment(base, member.get("summary"), page)
    if summary:
        out += [summary, ""]
    remarks = comment(base, member.get("remarks"), page)
    if remarks:
        out += [remarks, ""]
    out += code_block(base, member)

    parameters = syntax.get("parameters") or []
    if parameters:
        out += ["| Parameter | Type | Description |", "| --- | --- | --- |"]
        for p in parameters:
            out.append(f"| `{p['id']}` | {cell(type_md(base, p.get('type'), page))} "
                       f"| {cell(comment(base, p.get('description'), page))} |")
        out.append("")
    ret = syntax.get("return")
    if ret and ret.get("type"):
        label = "Returns" if member.get("type") in ("Method", "Operator") else "Type"
        line = f"**{label}:** {type_md(base, ret['type'], page)}"
        description = comment(base, ret.get("description"), page)
        if description:
            line += " – " + one_line(description)
        out += [line, ""]
    exceptions = member.get("exceptions") or []
    if exceptions:
        out += ["| Throws | When |", "| --- | --- |"]
        for e in exceptions:
            out.append(f"| {cell(type_md(base, e.get('type'), page))} "
                       f"| {cell(comment(base, e.get('description'), page))} |")
        out.append("")
    return out


def namespace_page(base, namespace, page):
    is_root = namespace == base.root
    title = base.title if is_root else namespace.split(".")[-1]
    out = front_matter(title)
    out += [f"# {esc(base.title if is_root else namespace)}", ""]
    item = base.namespaces.get(namespace)
    types_here = [t for t in base.types if t["namespace"] == namespace and "." not in t["name"]]
    nested = [t for t in base.types if t["namespace"] == namespace and "." in t["name"]]
    if is_root:
        out += [f"The {base.namespace_word}s of {base.title}, generated from the comments in the code. "
                f"Start with a {base.namespace_word}, or search for a class at the top.", ""]
    else:
        meta = [f'<span class="api-kind api-kind-{base.namespace_word}">{base.namespace_word}</span>']
        units = sorted({t["assemblies"][0] for t in types_here + nested if t.get("assemblies")})
        if units:
            meta.append(f"{base.unit_word.lower()} " + ", ".join(f"`{u}`" for u in units))
        out += [" · ".join(meta), ""]
    summary = comment(base, (item or {}).get("summary"), page)
    if summary:
        out += [summary, ""]

    children = sorted(n for n in all_namespaces(base)
                      if n != namespace and n.rsplit(".", 1)[0] == namespace)
    if is_root:
        children = [n for n in all_namespaces(base) if n != namespace]
    if children:
        out += [f"## {base.namespace_word.capitalize()}s", "",
                f"| {base.namespace_word.capitalize()} | Types |", "| --- | --- |"]
        for child in children:
            count = sum(1 for t in base.types if t["namespace"] == child)
            name = child if is_root else child.split(".")[-1]
            out.append(f"| [{esc(name)}]({rel(page, namespace_page_path(base, child))}) | {count} |")
        out.append("")
    for heading, kind in TYPE_GROUPS:
        group = [t for t in types_here + nested if kind_of(t) == kind]
        if not group:
            continue
        out += [f"## {heading}", "", "| Name | Description |", "| --- | --- |"]
        for t in group:
            description = first_paragraph(comment(base, t.get("summary"), page))
            out.append(f"| [{esc(t['name'])}]({rel(page, base.pages[t['uid']][0])}) | {cell(description)} |")
        out.append("")
    return "\n".join(out) + "\n"


# ---- pieces ----------------------------------------------------------------

def front_matter(title):
    return ["---", "title: " + json.dumps(title), "---", ""]


def kind_of(item):
    content = item.get("syntax", {}).get("content", "")
    if re.search(r"\brecord\b", content.split("(")[0]):
        return "record"
    return item["type"].lower()


def short_name(member):
    return member["name"].split("(")[0]


def code_block(base, item):
    content = item.get("syntax", {}).get("content")
    if not content:
        return []
    return [f"```{base.language}", content, "```", ""]


def source_link(item):
    source = item.get("source") or {}
    path = (source.get("remote") or {}).get("path") or source.get("path")
    if not path or path.startswith(".."):
        return None
    url = SOURCE + path.replace(" ", "%20")
    if source.get("startLine"):
        url += f"#L{int(source['startLine']) + (1 if 'remote' in source else 0)}"
    return f"[:material-github: Source]({url}){{ .api-source }}"


def rel(from_page, to_page):
    return posixpath.relpath(to_page, posixpath.dirname(from_page) or ".")


def esc(text):
    return html.escape(str(text), quote=False)


def cell(text):
    return one_line(text).replace("|", "\\|") if text else ""


def one_line(text):
    return re.sub(r"\s*\n\s*\n\s*", "<br>", text.strip()).replace("\n", " ")


def first_paragraph(text):
    return text.strip().split("\n\n")[0] if text else ""


def strip_generics(uid):
    return re.sub(r"\{.*\}$", "", uid or "")


def link(base, uid, name, from_page):
    target = base.pages.get(uid) or base.pages.get(strip_generics(uid))
    if target:
        page, anchor = target
        href = rel(from_page, page) + (f"#{anchor}" if anchor else "")
        return f"[{esc(name)}]({href})"
    ref = base.refs.get(uid, {})
    href = ref.get("href", "")
    if href.startswith("http"):
        return f"[{esc(name)}]({href})"
    return esc(name)


def type_md(base, uid, from_page):
    if not uid:
        return ""
    ref = base.refs.get(uid)
    spec = (ref or {}).get(f"spec.{base.language}")
    if spec:
        parts = []
        for part in spec:
            if part.get("uid"):
                parts.append(link(base, part["uid"], part.get("name", part["uid"]), from_page))
            elif part.get("href", "").startswith("http"):
                parts.append(f"[{esc(part['name'])}]({part['href']})")
            else:
                parts.append(esc(part.get("name", "")))
        return "".join(parts)
    item = base.items.get(uid)
    name = (item or {}).get("name") or (ref or {}).get("name") or uid.split(".")[-1]
    return link(base, uid, name, from_page)


def display_name(base, uid):
    item = base.items.get(uid)
    if item:
        if item.get("type") in TYPE_KINDS or item.get("type") == "Namespace":
            return item["name"]
        parent = base.items.get(item.get("parent"), {})
        return f"{parent.get('name', '')}.{short_name(item)}".lstrip(".")
    ref = base.refs.get(uid)
    if ref and ref.get("name"):
        return ref["name"]
    return re.sub(r"\(.*\)$", "", uid).split(".")[-1]


_XREF = re.compile(r'<xref href="([^"?]+)(?:\?[^"]*)?"([^>]*)>(.*?)</xref>', re.S)


def comment(base, text, from_page):
    """The HTML of a doc comment (DocFX or the Java doclet) as Markdown."""
    if not text:
        return ""
    blocks = []

    def keep(markdown):
        blocks.append(markdown)
        return f"\x00{len(blocks) - 1}\x00"

    def pre(match):
        body = html.unescape(re.sub(r"</?code[^>]*>", "", match.group(1))).strip("\n")
        lines = body.split("\n")
        indent = min((len(l) - len(l.lstrip()) for l in lines if l.strip()), default=0)
        body = "\n".join(l[indent:] for l in lines)
        return "\n\n" + keep(f"```{base.language}\n{body}\n```") + "\n\n"

    def xref(match):
        uid, attrs, inner = match.groups()
        text_attr = re.search(r'text="([^"]*)"', attrs)
        name = html.unescape(text_attr.group(1)) if text_attr else (inner.strip() or display_name(base, uid))
        return keep(link(base, uid, name, from_page))

    text = re.sub(r"<pre[^>]*>(.*?)</pre>", pre, text, flags=re.S)
    text = _XREF.sub(xref, text)
    text = re.sub(r'<a href="([^"]+)"[^>]*>(.*?)</a>', lambda m: keep(f"[{m.group(2)}]({m.group(1)})"), text, flags=re.S)
    text = re.sub(r"<code[^>]*>(.*?)</code>", lambda m: keep(f"`{html.unescape(m.group(1))}`"), text, flags=re.S)
    text = re.sub(r"</?(em|i)>", "*", text)
    text = re.sub(r"</?(strong|b)>", "**", text)
    text = re.sub(r"<br\s*/?>", "  \n", text)
    text = re.sub(r"</?p>", "\n\n", text)
    text = re.sub(r"</?(ul|ol)>", "\n\n", text)
    text = re.sub(r"<li>\s*", "\n- ", text)
    text = re.sub(r"</li>", "", text)
    lines = [line.strip() for line in text.split("\n")]
    text = "\n".join(lines)
    text = re.sub(r"\n{3,}", "\n\n", text).strip()
    while True:  # list items close together
        squeezed = re.sub(r"(\n- [^\n]*)\n\n(?=- )", r"\1\n", text)
        if squeezed == text:
            break
        text = squeezed
    return re.sub(r"\x00(\d+)\x00", lambda m: blocks[int(m.group(1))], text)


def write(path, text):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")

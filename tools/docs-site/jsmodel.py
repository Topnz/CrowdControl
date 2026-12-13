"""Reads the JSDoc comments of a plain script (the mobile app's app.js) into the
same model as DocFX and the Java doclet, so codepages.py can show it like the
rest of the code: one page for the script (@file), its functions and its
top-level variables, each with @param, @returns and @type.
"""
import html
import json
import pathlib
import re

_COMMENT = re.compile(r"/\*\*(.*?)\*/(?=[ \t]*\n?([^\n]*))", re.S)
_FUNCTION = re.compile(r"^(?:export\s+)?(async\s+)?function\s*\*?\s*(\w+)\s*\(([^)]*)\)")
_VARIABLE = re.compile(r"^(?:export\s+)?(const|let|var)\s+(\w+)\s*=\s*(.*?);?\s*$")


def _tag_type(text):
    """Splits '{type} rest' (braces may nest) into (type, rest)."""
    text = text.strip()
    if not text.startswith("{"):
        return None, text
    depth = 0
    for i, ch in enumerate(text):
        depth += ch == "{"
        depth -= ch == "}"
        if depth == 0:
            return text[1:i].strip(), text[i + 1:].strip()
    return None, text


def _parse(comment):
    lines = [re.sub(r"^\s*\* ?", "", line) for line in comment.strip("\n").split("\n")]
    text = "\n".join(lines).strip()
    parts = re.split(r"(?m)^@(?=\w)|(?<=\S)\s@(?=type\b)", text)
    tags = []
    for part in parts[1:]:
        name, _, rest = part.partition(" ")
        name = name.strip()
        # @file keeps its paragraphs; other tags are one line
        tags.append((name, rest.strip() if name == "file" else " ".join(rest.split())))
    return html.escape(parts[0].strip(), quote=False), tags


def write_model(script, repo_root, out_dir, namespace):
    script = pathlib.Path(script)
    source = script.read_text(encoding="utf-8")
    path = script.resolve().relative_to(pathlib.Path(repo_root).resolve()).as_posix()
    uid = f"{namespace}.{script.name}"
    refs = {}

    def type_uid(text):
        refs.setdefault(text, {"uid": text, "name": text})
        return text

    file_item = {"uid": uid, "name": script.name, "fullName": path, "type": "Script",
                 "namespace": namespace, "source": {"path": path, "startLine": 1},
                 "syntax": {}}
    items = [file_item]
    for match in _COMMENT.finditer(source):
        summary, tags = _parse(match.group(1))
        tag_names = [name for name, _ in tags]
        declaration = match.group(2).strip()
        line = source.count("\n", 0, match.start(2)) + 1
        if "file" in tag_names:
            file_item["summary"] = html.escape(" ".join(rest for name, rest in tags if name == "file"), quote=False) + (
                "\n\n" + summary if summary else "")
            continue
        function = _FUNCTION.match(declaration)
        variable = _VARIABLE.match(declaration)
        item = {"parent": uid, "source": {"path": path, "startLine": line}}
        if summary:
            item["summary"] = summary
        syntax = {}
        if function:
            is_async, name, params = function.groups()
            param_names = [p.strip().split("=")[0].strip() for p in params.split(",") if p.strip()]
            item.update(uid=f"{uid}.{name}({','.join(param_names)})", name=f"{name}({', '.join(param_names)})",
                        type="Method")
            syntax["content"] = f"{'async ' if is_async else ''}function {name}({', '.join(param_names)})"
            documented = {}
            for tag, rest in tags:
                if tag == "param":
                    type_text, rest = _tag_type(rest)
                    pname, _, description = rest.partition(" ")
                    documented[pname.strip("[]").split("=")[0]] = (type_text, description.strip())
            if param_names:
                syntax["parameters"] = []
                for pname in param_names:
                    type_text, description = documented.get(pname, (None, ""))
                    entry = {"id": pname}
                    if type_text:
                        entry["type"] = type_uid(type_text)
                    if description:
                        entry["description"] = html.escape(description, quote=False)
                    syntax["parameters"].append(entry)
            for tag, rest in tags:
                if tag in ("returns", "return"):
                    type_text, description = _tag_type(rest)
                    syntax["return"] = {"type": type_uid(type_text or "*")}
                    if description:
                        syntax["return"]["description"] = html.escape(description, quote=False)
        elif variable:
            kind, name, value = variable.groups()
            item.update(uid=f"{uid}.{name}", name=name, type="Field")
            syntax["content"] = f"{kind} {name} = {value}".rstrip(";")
            for tag, rest in tags:
                if tag == "type":
                    type_text, _ = _tag_type(rest)
                    if type_text:
                        syntax["return"] = {"type": type_uid(type_text)}
        else:
            continue
        item["syntax"] = syntax
        items.append(item)

    out_dir = pathlib.Path(out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)
    (out_dir / f"{uid}.json").write_text(
        json.dumps({"items": items, "references": list(refs.values())}, ensure_ascii=False, indent=1),
        encoding="utf-8")

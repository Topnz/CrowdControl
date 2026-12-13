package dk.crowdcontrol.docs;

import com.sun.source.doctree.DocCommentTree;
import com.sun.source.doctree.DocTree;
import com.sun.source.doctree.EntityTree;
import com.sun.source.doctree.LinkTree;
import com.sun.source.doctree.LiteralTree;
import com.sun.source.doctree.ParamTree;
import com.sun.source.doctree.ReferenceTree;
import com.sun.source.doctree.ReturnTree;
import com.sun.source.doctree.SummaryTree;
import com.sun.source.doctree.TextTree;
import com.sun.source.doctree.ThrowsTree;
import com.sun.source.tree.CompilationUnitTree;
import com.sun.source.tree.Tree;
import com.sun.source.util.DocTreePath;
import com.sun.source.util.DocTrees;
import com.sun.source.util.TreePath;
import jdk.javadoc.doclet.Doclet;
import jdk.javadoc.doclet.DocletEnvironment;
import jdk.javadoc.doclet.Reporter;

import javax.lang.model.SourceVersion;
import javax.lang.model.element.Element;
import javax.lang.model.element.ElementKind;
import javax.lang.model.element.ExecutableElement;
import javax.lang.model.element.Modifier;
import javax.lang.model.element.PackageElement;
import javax.lang.model.element.RecordComponentElement;
import javax.lang.model.element.TypeElement;
import javax.lang.model.element.TypeParameterElement;
import javax.lang.model.element.VariableElement;
import javax.lang.model.type.ArrayType;
import javax.lang.model.type.DeclaredType;
import javax.lang.model.type.TypeKind;
import javax.lang.model.type.TypeMirror;
import javax.lang.model.type.WildcardType;
import javax.lang.model.util.ElementFilter;
import javax.lang.model.util.Elements;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.TreeMap;
import java.util.TreeSet;
import java.util.function.Consumer;
import java.util.stream.Collectors;

/**
 * A javadoc doclet that writes the Java code's documentation in the same
 * model as DocFX's ManagedReference YAML (as JSON): one file per type and per
 * package, with {@code items} and {@code references}. tools/docs-site/codepages.py
 * turns both into the site's code pages, so Java and C# look the same.
 *
 * <p>Comments keep their HTML; {@code {@link}} becomes {@code <xref href="uid">},
 * {@code {@code}} becomes {@code <code>}, as in DocFX.
 *
 * <p>Options: {@code -d <dir>} (output folder) and {@code --repo-root <dir>}
 * (source paths are written relative to it).
 */
public final class DocfxModelDoclet implements Doclet {

    private Path outDir = Paths.get("out");
    private Path repoRoot = Paths.get(".");

    private DocTrees trees;
    private Elements elements;
    private DocletEnvironment env;
    private final Set<TypeElement> types = new TreeSet<>(Comparator.comparing(t -> t.getQualifiedName().toString()));
    /** References used by the file being written, by uid. */
    private Map<String, Map<String, Object>> references;

    @Override
    public void init(Locale locale, Reporter reporter) {
    }

    @Override
    public String getName() {
        return "DocFX model";
    }

    @Override
    public SourceVersion getSupportedSourceVersion() {
        return SourceVersion.latest();
    }

    @Override
    public Set<? extends Option> getSupportedOptions() {
        return Set.of(
                option("-d", "Output folder", "<dir>", value -> outDir = Paths.get(value)),
                option("--repo-root", "Folder source paths are relative to", "<dir>",
                        value -> repoRoot = Paths.get(value).toAbsolutePath().normalize()));
    }

    @Override
    public boolean run(DocletEnvironment environment) {
        env = environment;
        trees = environment.getDocTrees();
        elements = environment.getElementUtils();
        for (TypeElement type : ElementFilter.typesIn(environment.getIncludedElements())) {
            addWithNested(type);
        }
        Map<PackageElement, List<TypeElement>> byPackage = new TreeMap<>(
                Comparator.comparing(p -> p.getQualifiedName().toString()));
        for (TypeElement type : types) {
            byPackage.computeIfAbsent(elements.getPackageOf(type), p -> new ArrayList<>()).add(type);
            references = new TreeMap<>();
            List<Object> items = new ArrayList<>();
            items.add(typeItem(type));
            for (Element member : members(type)) {
                items.add(memberItem(type, member));
            }
            write(uid(type) + ".json", Map.of("items", items, "references", new ArrayList<>(references.values())));
        }
        byPackage.forEach((pkg, list) -> {
            references = new TreeMap<>();
            Map<String, Object> item = new LinkedHashMap<>();
            item.put("uid", pkg.getQualifiedName().toString());
            item.put("name", pkg.getQualifiedName().toString());
            item.put("fullName", pkg.getQualifiedName().toString());
            item.put("type", "Namespace");
            item.put("children", list.stream().filter(t -> !(t.getEnclosingElement() instanceof TypeElement))
                    .map(this::uid).toList());
            item.put("assemblies", List.of(moduleOf(list.get(0))));
            putComment(item, pkg);
            write(pkg.getQualifiedName() + ".json", Map.of("items", List.of(item),
                    "references", new ArrayList<>(references.values())));
        });
        return true;
    }

    private void addWithNested(TypeElement type) {
        if (!env.isIncluded(type) || !types.add(type)) {
            return;
        }
        for (TypeElement nested : ElementFilter.typesIn(type.getEnclosedElements())) {
            addWithNested(nested);
        }
    }

    private List<Element> members(TypeElement type) {
        List<Element> members = new ArrayList<>();
        if (type.getKind() == ElementKind.RECORD) {
            members.addAll(type.getRecordComponents());
        }
        type.getEnclosedElements().stream()
                .filter(env::isIncluded)
                .filter(e -> elements.getOrigin(e) == Elements.Origin.EXPLICIT)
                .filter(e -> !(e instanceof TypeElement))
                .filter(e -> !(e instanceof RecordComponentElement))
                .filter(e -> !isRecordAccessor(type, e))
                .forEach(members::add);
        return members;
    }

    // ---- items -------------------------------------------------------------

    private Map<String, Object> typeItem(TypeElement type) {
        Map<String, Object> item = new LinkedHashMap<>();
        item.put("uid", uid(type));
        item.put("name", typeName(type));
        item.put("fullName", type.getQualifiedName().toString());
        item.put("type", switch (type.getKind()) {
            case INTERFACE -> "Interface";
            case ENUM -> "Enum";
            case ANNOTATION_TYPE -> "Annotation";
            default -> "Class";
        });
        item.put("namespace", elements.getPackageOf(type).getQualifiedName().toString());
        item.put("assemblies", List.of(moduleOf(type)));
        putSource(item, type);
        putComment(item, type);
        item.put("syntax", Map.of("content", signature(type)));
        if (type.getKind() == ElementKind.CLASS && type.getSuperclass().getKind() == TypeKind.DECLARED
                && !isJavaLang(type.getSuperclass())) {
            item.put("inheritance", List.of(typeRef(type.getSuperclass())));
        }
        if (!type.getInterfaces().isEmpty()) {
            item.put("implements", type.getInterfaces().stream().map(this::typeRef).toList());
        }
        return item;
    }

    private Map<String, Object> memberItem(TypeElement type, Element member) {
        Map<String, Object> item = new LinkedHashMap<>();
        item.put("uid", uid(member));
        item.put("name", memberName(member));
        item.put("parent", uid(type));
        item.put("type", switch (member.getKind()) {
            case CONSTRUCTOR -> "Constructor";
            case METHOD -> "Method";
            case RECORD_COMPONENT -> "Property";
            default -> "Field";
        });
        putSource(item, member);
        Map<String, Object> syntax = new LinkedHashMap<>();
        if (member instanceof RecordComponentElement component) {
            String doc = paramDocs(type).get(component.getSimpleName().toString());
            if (doc != null && !doc.isBlank()) {
                item.put("summary", doc);
            }
            syntax.put("content", plain(component.asType()) + " " + component.getSimpleName() + "()");
            syntax.put("return", Map.of("type", typeRef(component.asType())));
        } else {
            putComment(item, member);
            syntax.put("content", signature(member));
        }
        if (member instanceof ExecutableElement method) {
            Map<String, String> docs = paramDocs(method);
            if (!method.getParameters().isEmpty()) {
                List<Object> parameters = new ArrayList<>();
                for (VariableElement parameter : method.getParameters()) {
                    Map<String, Object> p = new LinkedHashMap<>();
                    p.put("id", parameter.getSimpleName().toString());
                    p.put("type", typeRef(parameter.asType()));
                    String doc = docs.get(parameter.getSimpleName().toString());
                    if (doc != null && !doc.isBlank()) {
                        p.put("description", doc);
                    }
                    parameters.add(p);
                }
                syntax.put("parameters", parameters);
            }
            if (method.getKind() == ElementKind.METHOD && method.getReturnType().getKind() != TypeKind.VOID) {
                Map<String, Object> ret = new LinkedHashMap<>();
                ret.put("type", typeRef(method.getReturnType()));
                String doc = returnDoc(method);
                if (!doc.isBlank()) {
                    ret.put("description", doc);
                }
                syntax.put("return", ret);
            }
            List<Object> exceptions = throwsDocs(method);
            if (!exceptions.isEmpty()) {
                item.put("exceptions", exceptions);
            }
        } else if (member instanceof VariableElement field && field.getKind() == ElementKind.FIELD) {
            syntax.put("return", Map.of("type", typeRef(field.asType())));
        }
        item.put("syntax", syntax);
        return item;
    }

    private void putSource(Map<String, Object> item, Element element) {
        TreePath path = trees.getPath(element);
        if (path == null) {
            return;
        }
        CompilationUnitTree unit = path.getCompilationUnit();
        Tree tree = path.getLeaf();
        long position = trees.getSourcePositions().getStartPosition(unit, tree);
        Path file = Paths.get(unit.getSourceFile().toUri()).toAbsolutePath().normalize();
        Map<String, Object> source = new LinkedHashMap<>();
        source.put("path", repoRoot.relativize(file).toString().replace('\\', '/'));
        if (position >= 0) {
            source.put("startLine", (int) unit.getLineMap().getLineNumber(position));
        }
        item.put("source", source);
    }

    // ---- comments ----------------------------------------------------------

    private void putComment(Map<String, Object> item, Element element) {
        DocCommentTree doc = trees.getDocCommentTree(element);
        if (doc == null) {
            return;
        }
        String body = render(doc.getFullBody(), root(element, doc)).strip();
        if (!body.isEmpty()) {
            item.put("summary", body);
        }
    }

    private DocTreePath root(Element element, DocCommentTree doc) {
        TreePath path = trees.getPath(element);
        return path == null ? null : new DocTreePath(path, doc);
    }

    private Map<String, String> paramDocs(Element element) {
        Map<String, String> result = new LinkedHashMap<>();
        DocCommentTree doc = trees.getDocCommentTree(element);
        if (doc == null) {
            return result;
        }
        for (DocTree tag : doc.getBlockTags()) {
            if (tag instanceof ParamTree param && !param.isTypeParameter()) {
                result.put(param.getName().getName().toString(),
                        render(param.getDescription(), root(element, doc)).strip());
            }
        }
        return result;
    }

    private String returnDoc(Element element) {
        DocCommentTree doc = trees.getDocCommentTree(element);
        if (doc == null) {
            return "";
        }
        for (DocTree tag : doc.getBlockTags()) {
            if (tag instanceof ReturnTree ret) {
                return render(ret.getDescription(), root(element, doc)).strip();
            }
        }
        return "";
    }

    private List<Object> throwsDocs(Element element) {
        List<Object> result = new ArrayList<>();
        DocCommentTree doc = trees.getDocCommentTree(element);
        if (doc == null) {
            return result;
        }
        DocTreePath root = root(element, doc);
        for (DocTree tag : doc.getBlockTags()) {
            if (tag instanceof ThrowsTree t) {
                Element target = resolve(root, t.getExceptionName());
                Map<String, Object> exception = new LinkedHashMap<>();
                exception.put("type", target instanceof TypeElement te ? typeRef(te.asType())
                        : t.getExceptionName().getSignature());
                String description = render(t.getDescription(), root).strip();
                if (!description.isEmpty()) {
                    exception.put("description", description);
                }
                result.add(exception);
            }
        }
        return result;
    }

    private String render(List<? extends DocTree> nodes, DocTreePath root) {
        StringBuilder out = new StringBuilder();
        for (DocTree node : nodes) {
            switch (node.getKind()) {
                case TEXT -> out.append(((TextTree) node).getBody());
                case CODE -> out.append("<code>").append(escape(((LiteralTree) node).getBody().getBody()))
                        .append("</code>");
                case LITERAL -> out.append(escape(((LiteralTree) node).getBody().getBody()));
                case ENTITY -> out.append('&').append(((EntityTree) node).getName()).append(';');
                case LINK, LINK_PLAIN -> {
                    LinkTree link = (LinkTree) node;
                    Element target = resolve(root, link.getReference());
                    String label = link.getLabel().isEmpty() ? null : render(link.getLabel(), root).strip();
                    if (target != null && uid(target) != null) {
                        String uid = uid(target);
                        reference(uid, label != null ? label : linkName(target));
                        out.append("<xref href=\"").append(uid).append('"');
                        if (label != null) {
                            out.append(" text=\"").append(label.replace("\"", "&quot;")).append('"');
                        }
                        out.append("></xref>");
                    } else {
                        out.append("<code>").append(escape(label != null ? label
                                : stripPackages(link.getReference().getSignature().replace('#', '.')))).append("</code>");
                    }
                }
                case SUMMARY -> out.append(render(((SummaryTree) node).getSummary(), root));
                case INHERIT_DOC -> { }
                default -> out.append(node);
            }
        }
        return out.toString();
    }

    private Element resolve(DocTreePath root, ReferenceTree reference) {
        if (root == null) {
            return null;
        }
        try {
            return trees.getElement(new DocTreePath(root, reference));
        } catch (RuntimeException e) {
            return null;
        }
    }

    // ---- uids and references -------------------------------------------------

    private String uid(Element element) {
        if (element instanceof TypeElement type) {
            return type.getQualifiedName().toString();
        }
        if (element instanceof PackageElement pkg) {
            return pkg.getQualifiedName().toString();
        }
        Element parent = element.getEnclosingElement();
        if (!(parent instanceof TypeElement type)) {
            return null;
        }
        if (element instanceof ExecutableElement method) {
            String name = method.getKind() == ElementKind.CONSTRUCTOR ? "#ctor" : method.getSimpleName().toString();
            return uid(type) + "." + name + "(" + method.getParameters().stream()
                    .map(p -> erasure(p.asType())).collect(Collectors.joining(",")) + ")";
        }
        return uid(type) + "." + element.getSimpleName();
    }

    private String linkName(Element element) {
        if (element instanceof TypeElement type) {
            return typeName(type);
        }
        if (element instanceof PackageElement pkg) {
            return pkg.getQualifiedName().toString();
        }
        return memberName(element);
    }

    /** The uid of a type as DocFX writes it (generics in braces), adding its reference. */
    private String typeRef(TypeMirror type) {
        switch (type.getKind()) {
            case DECLARED -> {
                DeclaredType declared = (DeclaredType) type;
                TypeElement element = (TypeElement) declared.asElement();
                String base = element.getQualifiedName().toString();
                reference(base, typeName(element));
                if (declared.getTypeArguments().isEmpty()) {
                    return base;
                }
                List<String> args = declared.getTypeArguments().stream().map(this::typeRef).toList();
                String uid = base + "{" + String.join(",", args) + "}";
                List<Object> spec = new ArrayList<>();
                spec.add(part(base, typeName(element)));
                spec.add(part(null, "<"));
                for (int i = 0; i < args.size(); i++) {
                    if (i > 0) {
                        spec.add(part(null, ", "));
                    }
                    spec.addAll(specOf(args.get(i)));
                }
                spec.add(part(null, ">"));
                Map<String, Object> ref = reference(uid, plain(type));
                ref.put("spec.java", spec);
                return uid;
            }
            case ARRAY -> {
                String component = typeRef(((ArrayType) type).getComponentType());
                String uid = component + "[]";
                List<Object> spec = new ArrayList<>(specOf(component));
                spec.add(part(null, "[]"));
                reference(uid, plain(type)).put("spec.java", spec);
                return uid;
            }
            case WILDCARD -> {
                WildcardType wildcard = (WildcardType) type;
                String uid;
                List<Object> spec = new ArrayList<>();
                if (wildcard.getExtendsBound() != null) {
                    String bound = typeRef(wildcard.getExtendsBound());
                    uid = "? extends " + bound;
                    spec.add(part(null, "? extends "));
                    spec.addAll(specOf(bound));
                } else if (wildcard.getSuperBound() != null) {
                    String bound = typeRef(wildcard.getSuperBound());
                    uid = "? super " + bound;
                    spec.add(part(null, "? super "));
                    spec.addAll(specOf(bound));
                } else {
                    uid = "?";
                    spec.add(part(null, "?"));
                }
                reference(uid, plain(type)).put("spec.java", spec);
                return uid;
            }
            default -> {
                String name = stripPackages(type.toString());
                reference(name, name);
                return name;
            }
        }
    }

    private List<Object> specOf(String uid) {
        Map<String, Object> ref = references.get(uid);
        if (ref != null && ref.get("spec.java") instanceof List<?> spec) {
            return new ArrayList<>(spec);
        }
        return List.of(part(uid, ref == null ? uid : (String) ref.get("name")));
    }

    private static Map<String, Object> part(String uid, String name) {
        Map<String, Object> part = new LinkedHashMap<>();
        if (uid != null) {
            part.put("uid", uid);
        }
        part.put("name", name);
        return part;
    }

    private Map<String, Object> reference(String uid, String name) {
        return references.computeIfAbsent(uid, u -> {
            Map<String, Object> ref = new LinkedHashMap<>();
            ref.put("uid", u);
            ref.put("name", name);
            String href = javaApiHref(u);
            if (href != null) {
                ref.put("href", href);
            }
            return ref;
        });
    }

    /** Links java.* types in java.base to Oracle's Javadoc. */
    private static String javaApiHref(String uid) {
        if (!uid.matches("java\\.(lang|util|time|io|nio|net|math|text)(\\.[a-z]+)*\\.[A-Z][\\w.]*")) {
            return null;
        }
        int typeStart = uid.split("\\.[A-Z]")[0].length() + 1;
        String pkg = uid.substring(0, typeStart - 1);
        String name = uid.substring(typeStart);
        return "https://docs.oracle.com/en/java/javase/21/docs/api/java.base/" + pkg.replace('.', '/') + "/" + name
                + ".html";
    }

    // ---- names and signatures ----------------------------------------------

    private String signature(Element element) {
        StringBuilder s = new StringBuilder();
        s.append(modifiers(element));
        if (element instanceof TypeElement type) {
            s.append(switch (type.getKind()) {
                case INTERFACE -> "interface ";
                case ENUM -> "enum ";
                case RECORD -> "record ";
                case ANNOTATION_TYPE -> "@interface ";
                default -> "class ";
            });
            s.append(type.getSimpleName()).append(typeParameters(type.getTypeParameters()));
            if (type.getKind() == ElementKind.RECORD) {
                s.append('(').append(type.getRecordComponents().stream()
                        .map(c -> plain(c.asType()) + " " + c.getSimpleName())
                        .collect(Collectors.joining(", "))).append(')');
            }
            if (type.getKind() == ElementKind.CLASS && type.getSuperclass().getKind() == TypeKind.DECLARED
                    && !isJavaLang(type.getSuperclass())) {
                s.append(" extends ").append(plain(type.getSuperclass()));
            }
            if (!type.getInterfaces().isEmpty()) {
                s.append(type.getKind() == ElementKind.INTERFACE ? " extends " : " implements ");
                s.append(type.getInterfaces().stream().map(this::plain).collect(Collectors.joining(", ")));
            }
        } else if (element instanceof ExecutableElement method) {
            String typeParameters = typeParameters(method.getTypeParameters());
            if (!typeParameters.isEmpty()) {
                s.append(typeParameters).append(' ');
            }
            if (method.getKind() == ElementKind.CONSTRUCTOR) {
                s.append(method.getEnclosingElement().getSimpleName());
            } else {
                s.append(plain(method.getReturnType())).append(' ').append(method.getSimpleName());
            }
            s.append('(').append(method.getParameters().stream()
                    .map(p -> plain(p.asType()) + " " + p.getSimpleName())
                    .collect(Collectors.joining(", "))).append(')');
            if (!method.getThrownTypes().isEmpty()) {
                s.append(" throws ").append(method.getThrownTypes().stream().map(this::plain)
                        .collect(Collectors.joining(", ")));
            }
        } else if (element instanceof VariableElement field) {
            if (field.getKind() == ElementKind.ENUM_CONSTANT) {
                return field.getSimpleName().toString();
            }
            s.append(plain(field.asType())).append(' ').append(field.getSimpleName());
            Object constant = field.getConstantValue();
            if (constant != null) {
                s.append(" = ").append(constant instanceof String text ? "\"" + text + "\"" : constant);
            }
        }
        return s.toString();
    }

    private String modifiers(Element element) {
        ElementKind kind = element.getKind();
        boolean inInterface = element.getEnclosingElement() != null
                && element.getEnclosingElement().getKind() == ElementKind.INTERFACE;
        StringBuilder s = new StringBuilder();
        for (Modifier modifier : element.getModifiers()) {
            boolean implicit = switch (modifier) {
                case ABSTRACT -> kind == ElementKind.INTERFACE || inInterface;
                case FINAL -> kind == ElementKind.ENUM || kind == ElementKind.RECORD;
                case STATIC -> (kind == ElementKind.ENUM || kind == ElementKind.RECORD
                        || kind == ElementKind.INTERFACE) && element.getEnclosingElement() instanceof TypeElement;
                default -> false;
            };
            if (!implicit) {
                s.append(modifier).append(' ');
            }
        }
        return s.toString();
    }

    private String typeParameters(List<? extends TypeParameterElement> parameters) {
        if (parameters.isEmpty()) {
            return "";
        }
        return "<" + parameters.stream().map(p -> {
            List<String> bounds = p.getBounds().stream().filter(b -> !isJavaLang(b)).map(this::plain).toList();
            return p.getSimpleName() + (bounds.isEmpty() ? "" : " extends " + String.join(" & ", bounds));
        }).collect(Collectors.joining(", ")) + ">";
    }

    private String plain(TypeMirror type) {
        return stripPackages(type.toString());
    }

    private static String stripPackages(String text) {
        return text.replaceAll("\\b(?:[a-z_][\\w]*\\.)+(?=[A-Z_@])", "");
    }

    private static boolean isJavaLang(TypeMirror type) {
        String name = erasure(type);
        return name.equals("java.lang.Object") || name.equals("java.lang.Record") || name.equals("java.lang.Enum");
    }

    private static String erasure(TypeMirror type) {
        String name = type.toString().replaceAll("@\\S+\\s+", "");
        int generic = name.indexOf('<');
        return generic < 0 ? name : name.substring(0, generic) + (name.endsWith("[]") ? "[]" : "");
    }

    private boolean isRecordAccessor(TypeElement type, Element member) {
        if (type.getKind() != ElementKind.RECORD || !(member instanceof ExecutableElement method)
                || !method.getParameters().isEmpty()) {
            return false;
        }
        return type.getRecordComponents().stream().anyMatch(c -> c.getSimpleName().contentEquals(method.getSimpleName()));
    }

    private String memberName(Element member) {
        if (member instanceof ExecutableElement method) {
            String name = method.getKind() == ElementKind.CONSTRUCTOR
                    ? method.getEnclosingElement().getSimpleName().toString()
                    : method.getSimpleName().toString();
            return name + "(" + method.getParameters().stream()
                    .map(p -> stripPackages(erasure(p.asType())))
                    .collect(Collectors.joining(", ")) + ")";
        }
        return member.getSimpleName().toString();
    }

    private static String typeName(TypeElement type) {
        StringBuilder name = new StringBuilder(type.getSimpleName());
        Element e = type.getEnclosingElement();
        while (e instanceof TypeElement outer) {
            name.insert(0, outer.getSimpleName() + ".");
            e = outer.getEnclosingElement();
        }
        return name.toString();
    }

    private String moduleOf(TypeElement type) {
        TreePath path = trees.getPath(type);
        if (path == null) {
            return "?";
        }
        String file = path.getCompilationUnit().getSourceFile().toUri().getPath();
        int src = file.indexOf("/src/main/java/");
        if (src < 0) {
            return "?";
        }
        String before = file.substring(0, src);
        return before.substring(before.lastIndexOf('/') + 1);
    }

    private static String escape(String text) {
        return text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;");
    }

    // ---- output ------------------------------------------------------------

    private void write(String fileName, Object content) {
        Path file = outDir.resolve(fileName);
        try {
            Files.createDirectories(outDir);
            Files.writeString(file, json(content), StandardCharsets.UTF_8);
        } catch (IOException e) {
            throw new UncheckedIOException(e);
        }
    }

    private static String json(Object value) {
        if (value == null) {
            return "null";
        }
        if (value instanceof String text) {
            StringBuilder s = new StringBuilder("\"");
            for (char c : text.toCharArray()) {
                switch (c) {
                    case '"' -> s.append("\\\"");
                    case '\\' -> s.append("\\\\");
                    case '\n' -> s.append("\\n");
                    case '\r' -> s.append("\\r");
                    case '\t' -> s.append("\\t");
                    default -> {
                        if (c < 0x20) {
                            s.append(String.format("\\u%04x", (int) c));
                        } else {
                            s.append(c);
                        }
                    }
                }
            }
            return s.append('"').toString();
        }
        if (value instanceof Number || value instanceof Boolean) {
            return value.toString();
        }
        if (value instanceof Map<?, ?> map) {
            return map.entrySet().stream().map(e -> json(e.getKey().toString()) + ":" + json(e.getValue()))
                    .collect(Collectors.joining(",", "{", "}"));
        }
        if (value instanceof List<?> list) {
            return list.stream().map(DocfxModelDoclet::json).collect(Collectors.joining(",", "[", "]"));
        }
        return json(value.toString());
    }

    private static Option option(String name, String description, String parameter, Consumer<String> setter) {
        return new Option() {
            @Override
            public int getArgumentCount() {
                return 1;
            }

            @Override
            public String getDescription() {
                return description;
            }

            @Override
            public Kind getKind() {
                return Kind.STANDARD;
            }

            @Override
            public List<String> getNames() {
                return List.of(name);
            }

            @Override
            public String getParameters() {
                return parameter;
            }

            @Override
            public boolean process(String option, List<String> arguments) {
                setter.accept(arguments.get(0));
                return true;
            }
        };
    }
}

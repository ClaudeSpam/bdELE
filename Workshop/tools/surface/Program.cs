using System.Collections.Immutable; using System.Reflection.Metadata; using System.Reflection.PortableExecutable;
// lists every member of one assembly that another assembly calls
var r = new PEReader(File.OpenRead(args[0])).GetMetadataReader(); var want = args[1]; var P = new Prov();
string Name(TypeReferenceHandle h) { var t = r.GetTypeReference(h); var n = r.GetString(t.Name); return t.ResolutionScope.Kind == HandleKind.TypeReference ? Name((TypeReferenceHandle)t.ResolutionScope) + "+" + n : (t.Namespace.IsNil ? "" : r.GetString(t.Namespace) + ".") + n; }
bool From(TypeReferenceHandle h) { var s = r.GetTypeReference(h).ResolutionScope; return s.Kind == HandleKind.TypeReference ? From((TypeReferenceHandle)s) : s.Kind == HandleKind.AssemblyReference && r.GetString(r.GetAssemblyReference((AssemblyReferenceHandle)s).Name) == want; }
var o = new SortedDictionary<string, SortedSet<string>>();
foreach (var h in r.TypeReferences) if (From(h)) o[Name(h)] = new();
foreach (var h in r.MemberReferences) { var m = r.GetMemberReference(h); if (m.Parent.Kind != HandleKind.TypeReference || !From((TypeReferenceHandle)m.Parent)) continue; var n = r.GetString(m.Name);
  o[Name((TypeReferenceHandle)m.Parent)].Add(m.GetKind() == MemberReferenceKind.Field ? $"{m.DecodeFieldSignature(P, null)} {n}" : Sig(m.DecodeMethodSignature(P, null), n)); }
string Sig(MethodSignature<string> s, string n) => $"{(s.Header.IsInstance ? "" : "static ")}{s.ReturnType} {n}({string.Join(", ", s.ParameterTypes)})";
int c = 0; foreach (var (k, v) in o) { Console.WriteLine($"## {k}"); foreach (var m in v) { Console.WriteLine("  " + m); c++; } } Console.WriteLine($"TOTAL types {o.Count} members {c}");
class Prov : ISignatureTypeProvider<string, object> {
 public string GetArrayType(string e, ArrayShape s) => e + "[,]"; public string GetByReferenceType(string e) => "ref " + e; public string GetFunctionPointerType(MethodSignature<string> s) => "fn";
 public string GetGenericInstantiation(string g, ImmutableArray<string> a) => g + "<" + string.Join(",", a) + ">"; public string GetGenericMethodParameter(object c, int i) => "M" + i; public string GetGenericTypeParameter(object c, int i) => "T" + i;
 public string GetModifiedType(string m, string u, bool r) => u; public string GetPinnedType(string e) => e; public string GetPointerType(string e) => e + "*"; public string GetPrimitiveType(PrimitiveTypeCode t) => t.ToString(); public string GetSZArrayType(string e) => e + "[]";
 public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) => r.GetString(r.GetTypeDefinition(h).Name); public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) => r.GetString(r.GetTypeReference(h).Name); public string GetTypeFromSpecification(MetadataReader r, object c, TypeSpecificationHandle h, byte k) => "spec"; }

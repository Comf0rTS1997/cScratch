using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace cScratch.Tests.Privacy;

/// <summary>Reads method bodies, P/Invoke imports and type definitions from metadata without loading the assembly.</summary>
internal static class PrivacyIlScanner
{
    private const string NamespaceSeparator = ".";
    private const string NestedTypeSeparator = "+";
    private const string MemberSeparator = ".";
    private const string ModuleSuffix = ".dll";

    /// <summary>Every member of another assembly that any method body references, attributed to its caller.</summary>
    public static IReadOnlyList<PrivacyIlCall> ScanCalls(string assemblyPath)
    {
        return Read(assemblyPath, (portableExecutable, reader) =>
        {
            List<PrivacyIlCall> calls = [];
            foreach (MethodDefinitionHandle handle in reader.MethodDefinitions)
            {
                MethodDefinition method = reader.GetMethodDefinition(handle);
                if (method.RelativeVirtualAddress != 0)
                {
                    BlobReader il = portableExecutable.GetMethodBody(method.RelativeVirtualAddress).GetILReader();
                    AddCalls(reader, ref il, DescribeCaller(reader, method), calls);
                }
            }

            return calls;
        });
    }

    public static IReadOnlyList<PrivacyNativeImport> ScanNativeImports(string assemblyPath)
    {
        return Read(assemblyPath, (_, reader) =>
        {
            List<PrivacyNativeImport> imports = [];
            foreach (MethodDefinitionHandle handle in reader.MethodDefinitions)
            {
                MethodDefinition method = reader.GetMethodDefinition(handle);
                if ((method.Attributes & MethodAttributes.PinvokeImpl) != 0)
                {
                    imports.Add(DescribeImport(reader, method));
                }
            }

            return imports;
        });
    }

    /// <summary>Full names of every type the assembly defines, nested types included.</summary>
    public static IReadOnlyList<string> ScanTypeDefinitions(string assemblyPath)
    {
        return Read(assemblyPath, (_, reader) => reader.TypeDefinitions.Select(handle => GetDefinitionName(reader, handle)).ToList());
    }

    /// <summary>Classes marked [ComImport], which `new` turns into a CoCreateInstance call.</summary>
    public static IReadOnlyList<string> ScanComClasses(string assemblyPath)
    {
        return Read(assemblyPath, (_, reader) => reader.TypeDefinitions
            .Where(handle => IsComClass(reader.GetTypeDefinition(handle).Attributes))
            .Select(handle => GetDefinitionName(reader, handle))
            .ToList());
    }

    private static T Read<T>(string assemblyPath, Func<PEReader, MetadataReader, T> read)
    {
        using (FileStream stream = File.OpenRead(assemblyPath))
        {
            using (PEReader portableExecutable = new(stream))
            {
                return read(portableExecutable, portableExecutable.GetMetadataReader());
            }
        }
    }

    private static void AddCalls(MetadataReader reader, ref BlobReader il, (string Type, string Member) caller, List<PrivacyIlCall> calls)
    {
        while (il.RemainingBytes > 0)
        {
            OpCode opCode = PrivacyIlOpCodes.Read(ref il);
            if (!PrivacyIlOpCodes.HasMemberToken(opCode))
            {
                PrivacyIlOpCodes.SkipOperand(ref il, opCode);
                continue;
            }

            PrivacyIlCall? call = DescribeTarget(reader, MetadataTokens.EntityHandle(il.ReadInt32()), caller);
            if (call is not null)
            {
                calls.Add(call);
            }
        }
    }

    private static PrivacyIlCall? DescribeTarget(MetadataReader reader, EntityHandle handle, (string Type, string Member) caller)
    {
        if (handle.Kind == HandleKind.MethodSpecification)
        {
            handle = reader.GetMethodSpecification((MethodSpecificationHandle)handle).Method;
        }

        if (handle.Kind != HandleKind.MemberReference)
        {
            return null;
        }

        MemberReference member = reader.GetMemberReference((MemberReferenceHandle)handle);
        string? targetType = GetTypeName(reader, member.Parent);
        if (targetType is null)
        {
            return null;
        }

        return new PrivacyIlCall(caller.Type, caller.Member, targetType, reader.GetString(member.Name), FirstParameterIsString(reader, member));
    }

    private static (string Type, string Member) DescribeCaller(MetadataReader reader, MethodDefinition method)
    {
        string member = reader.GetString(method.Name);
        TypeDefinitionHandle typeHandle = method.GetDeclaringType();
        TypeDefinition type = reader.GetTypeDefinition(typeHandle);
        while (type.IsNested)
        {
            member = reader.GetString(type.Name) + MemberSeparator + member;
            typeHandle = type.GetDeclaringType();
            type = reader.GetTypeDefinition(typeHandle);
        }

        return (GetDefinitionName(reader, typeHandle), member);
    }

    private static PrivacyNativeImport DescribeImport(MetadataReader reader, MethodDefinition method)
    {
        MethodImport import = method.GetImport();
        string module = reader.GetString(reader.GetModuleReference(import.Module).Name).ToLowerInvariant();
        if (module.EndsWith(ModuleSuffix, StringComparison.Ordinal))
        {
            module = module[..^ModuleSuffix.Length];
        }

        string entryPoint = import.Name.IsNil ? reader.GetString(method.Name) : reader.GetString(import.Name);
        return new PrivacyNativeImport(DescribeCaller(reader, method).Type, module, entryPoint);
    }

    private static bool IsComClass(TypeAttributes attributes)
    {
        return (attributes & TypeAttributes.Import) != 0 && (attributes & TypeAttributes.Interface) == 0;
    }

    private static string? GetTypeName(MetadataReader reader, EntityHandle handle)
    {
        return handle.Kind switch
        {
            HandleKind.TypeReference => GetReferenceName(reader, (TypeReferenceHandle)handle),
            HandleKind.TypeDefinition => GetDefinitionName(reader, (TypeDefinitionHandle)handle),
            HandleKind.TypeSpecification => GetGenericTypeName(reader, (TypeSpecificationHandle)handle),
            _ => null
        };
    }

    // Only generic instantiations are resolved; arrays and pointers carry no interesting members.
    private static string? GetGenericTypeName(MetadataReader reader, TypeSpecificationHandle handle)
    {
        BlobReader signature = reader.GetBlobReader(reader.GetTypeSpecification(handle).Signature);
        bool isGeneric = signature.ReadSignatureTypeCode() == SignatureTypeCode.GenericTypeInstance
            && signature.ReadSignatureTypeCode() == SignatureTypeCode.TypeHandle;
        return isGeneric ? GetTypeName(reader, signature.ReadTypeHandle()) : null;
    }

    private static string GetReferenceName(MetadataReader reader, TypeReferenceHandle handle)
    {
        TypeReference type = reader.GetTypeReference(handle);
        if (type.ResolutionScope.Kind == HandleKind.TypeReference)
        {
            return GetReferenceName(reader, (TypeReferenceHandle)type.ResolutionScope) + NestedTypeSeparator + reader.GetString(type.Name);
        }

        return Join(reader.GetString(type.Namespace), reader.GetString(type.Name));
    }

    private static string GetDefinitionName(MetadataReader reader, TypeDefinitionHandle handle)
    {
        TypeDefinition type = reader.GetTypeDefinition(handle);
        if (type.IsNested)
        {
            return GetDefinitionName(reader, type.GetDeclaringType()) + NestedTypeSeparator + reader.GetString(type.Name);
        }

        return Join(reader.GetString(type.Namespace), reader.GetString(type.Name));
    }

    private static string Join(string namespaceName, string name)
    {
        return namespaceName.Length == 0 ? name : namespaceName + NamespaceSeparator + name;
    }

    private static bool? FirstParameterIsString(MetadataReader reader, MemberReference member)
    {
        if (member.GetKind() != MemberReferenceKind.Method)
        {
            return false;
        }

        BlobReader signature = reader.GetBlobReader(member.Signature);
        if (signature.ReadSignatureHeader().IsGeneric)
        {
            signature.ReadCompressedInteger();
        }

        if (signature.ReadCompressedInteger() == 0)
        {
            return false;
        }

        return SkipSimpleType(ref signature) ? signature.ReadSignatureTypeCode() == SignatureTypeCode.String : null;
    }

    // Skips a return type made of one primitive or one named type; anything richer is reported as undecodable.
    private static bool SkipSimpleType(ref BlobReader signature)
    {
        SignatureTypeCode code = signature.ReadSignatureTypeCode();
        if (code == SignatureTypeCode.TypeHandle)
        {
            signature.ReadTypeHandle();
            return true;
        }

        return code is >= SignatureTypeCode.Void and <= SignatureTypeCode.String
            or SignatureTypeCode.IntPtr or SignatureTypeCode.UIntPtr or SignatureTypeCode.Object or SignatureTypeCode.TypedReference;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace HugsLogPublisher;

/// <summary>
/// Tools for working with the Harmony library.
/// </summary>
internal static class HarmonyUtility
{
    private const int DefaultPatchPriority = 400;

    // looked up by name because they only exist in newer Harmony versions (2.4 and 3.0 for inner finalizers)
    private static readonly FieldInfo InnerPrefixes = typeof(HarmonyLib.Patches).GetField("InnerPrefixes");
    private static readonly FieldInfo InnerPostfixes = typeof(HarmonyLib.Patches).GetField("InnerPostfixes");
    private static readonly FieldInfo InnerFinalizers = typeof(HarmonyLib.Patches).GetField("InnerFinalizers");

    /// <summary>
    /// Produces a human-readable list of all methods patched by all Harmony instances and their respective patches.
    /// </summary>
    public static string DescribeAllPatchedMethods()
    {
        try
        {
            return DescribePatchedMethodsList(Harmony.GetAllPatchedMethods());
        }
        catch (Exception e)
        {
            return "Could not retrieve patched methods from the Harmony library:\n" + e;
        }
    }

    /// <summary>
    /// Produces a human-readable list of Harmony patches on a given set of methods.
    /// </summary>
    public static string DescribePatchedMethodsList(IEnumerable<MethodBase> patchedMethods)
    {
        try
        {
            var methodList = patchedMethods.ToList();
            // generate method name strings so we can sort the patches alphabetically
            var namedMethodList = new List<NameMethodPair>(methodList.Count);
            foreach (var method in methodList)
            {
                if (method == null) continue;
                var nestedName = GetNestedMemberName(method);
                namedMethodList.Add(new NameMethodPair(nestedName, method));
            }

            if (namedMethodList.Count == 0)
            {
                return "No patches have been reported.";
            }

            // sort patches by patched method name
            namedMethodList.Sort((m1, m2) => string.Compare(m1.MethodName, m2.MethodName, StringComparison.Ordinal));

            var builder = new StringBuilder();
            foreach (var pair in namedMethodList)
            {
                // write patched method
                builder.Append(pair.MethodName);
                builder.Append(": ");
                // write patches
                var patches = Harmony.GetPatchInfo(pair.Method);
                if (HasActivePatches(patches))
                {
                    // write prefixes
                    if (patches.Prefixes is { Count: > 0 })
                    {
                        builder.Append("PRE: ");
                        AppendPatchList(patches.Prefixes, builder);
                    }

                    // write postfixes
                    if (patches.Postfixes is { Count: > 0 })
                    {
                        EnsureEndsWithSpace(builder);
                        builder.Append("post: ");
                        AppendPatchList(patches.Postfixes, builder);
                    }

                    // write transpilers
                    if (patches.Transpilers is { Count: > 0 })
                    {
                        EnsureEndsWithSpace(builder);
                        builder.Append("TRANS: ");
                        AppendPatchList(patches.Transpilers, builder);
                    }

                    // write finalizers
                    if (patches.Finalizers is { Count: > 0 })
                    {
                        EnsureEndsWithSpace(builder);
                        builder.Append("FIN: ");
                        AppendPatchList(patches.Finalizers, builder);
                    }

                    // write infixes
                    if (GetInfixes(patches, InnerPrefixes) is { Count: > 0 } innerPrefixes)
                    {
                        EnsureEndsWithSpace(builder);
                        builder.Append("PRE-inner: ");
                        AppendPatchList(innerPrefixes, builder);
                    }

                    if (GetInfixes(patches, InnerPostfixes) is { Count: > 0 } innerPostfixes)
                    {
                        EnsureEndsWithSpace(builder);
                        builder.Append("post-inner: ");
                        AppendPatchList(innerPostfixes, builder);
                    }

                    if (GetInfixes(patches, InnerFinalizers) is { Count: > 0 } innerFinalizers)
                    {
                        EnsureEndsWithSpace(builder);
                        builder.Append("FIN-inner: ");
                        AppendPatchList(innerFinalizers, builder);
                    }
                }
                else
                {
                    builder.Append("(no patches)");
                }

                builder.AppendLine();
            }

            return builder.ToString();
        }
        catch (Exception e)
        {
            return "An exception occurred while collating patch data:\n" + e;
        }
    }

    /// <summary>
    /// Produces a human-readable list of all Harmony versions present and their respective owners.
    /// </summary>
    /// <returns></returns>
    public static string DescribeHarmonyVersions()
    {
        try
        {
            var modVersionPairs = Harmony.VersionInfo(out _);
            return "Harmony versions present: " +
                   modVersionPairs.GroupBy(kv => kv.Value, kv => kv.Key).OrderByDescending(grp => grp.Key)
                       .Select(grp => $"{grp.Key}: {grp.Join(", ")}").Join("; ");
        }
        catch (Exception e)
        {
            return "An exception occurred while collating Harmony version data:\n" + e;
        }
    }

    internal static string GetNestedMemberName(MemberInfo member, int maxParentTypes = 10)
    {
        var sb = new StringBuilder(member.Name);
        var currentDepth = 0;
        var currentType = member.DeclaringType;
        while (currentType != null && currentDepth < maxParentTypes)
        {
            sb.Insert(0, '.');
            sb.Insert(0, currentType.Name);
            currentType = currentType.DeclaringType;
            currentDepth++;
        }

        return sb.ToString();
    }

    private static void AppendPatchList(IEnumerable<Patch> patchList, StringBuilder builder)
    {
        // ensure that patches appear in the same order they execute
        var sortedPatches = new List<Patch>(patchList);
        sortedPatches.Sort();

        var isFirstEntry = true;
        foreach (var patch in sortedPatches)
        {
            if (!isFirstEntry)
            {
                builder.Append(", ");
            }

            isFirstEntry = false;
            // write priority if set
            if (patch.priority != DefaultPatchPriority)
            {
                builder.AppendFormat("[{0}]", patch.priority);
            }

            // write full destination method name
            builder.Append(patch.PatchMethod.FullName());
        }
    }

    private static bool HasActivePatches(HarmonyLib.Patches patches)
    {
        return patches != null &&
               ((patches.Prefixes != null && patches.Prefixes.Count != 0) ||
                (patches.Postfixes != null && patches.Postfixes.Count != 0) ||
                (patches.Transpilers != null && patches.Transpilers.Count != 0) ||
                (patches.Finalizers != null && patches.Finalizers.Count != 0) ||
                GetInfixes(patches, InnerPrefixes) is { Count: > 0 } ||
                GetInfixes(patches, InnerPostfixes) is { Count: > 0 } ||
                GetInfixes(patches, InnerFinalizers) is { Count: > 0 });
    }

    private static ICollection<Patch> GetInfixes(HarmonyLib.Patches patches, FieldInfo field)
    {
        return field?.GetValue(patches) as ICollection<Patch>;
    }

    private static void EnsureEndsWithSpace(StringBuilder builder)
    {
        if (builder[builder.Length - 1] != ' ')
        {
            builder.Append(" ");
        }
    }

    private struct NameMethodPair
    {
        public readonly string MethodName;
        public readonly MethodBase Method;

        public NameMethodPair(string methodName, MethodBase method)
        {
            MethodName = methodName;
            Method = method;
        }
    }
}

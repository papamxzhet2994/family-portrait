// Diagnostic harness only: uses System.Text.Json instead of Unity JsonUtility.
using System;
using System.Reflection;
using System.Text.Json;

namespace UnityEngine
{
    internal enum RuntimeInitializeLoadType { SubsystemRegistration }
    internal sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        internal RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType _) { }
    }

    internal static class Application
    {
        internal static bool isBatchMode => true;
        internal static string persistentDataPath => throw new NotSupportedException("Set explicit test path.");
    }
    internal static class JsonUtility
    {
        private static readonly JsonSerializerOptions Settings = new JsonSerializerOptions { IncludeFields = true };
        internal static string ToJson(object value) => JsonSerializer.Serialize(value, Settings);
        internal static T FromJson<T>(string text)
        {
            try { return JsonSerializer.Deserialize<T>(text, Settings); }
            catch (JsonException ex) { throw new ArgumentException("Malformed JSON.", ex); }
        }
    }
}

namespace NUnit.Framework
{
    internal sealed class SetUpAttribute : Attribute { }
    internal sealed class TearDownAttribute : Attribute { }
    internal sealed class TestAttribute : Attribute { }

    internal static class Assert
    {
        internal static void AreEqual(object expected, object actual)
        {
            if (!Equals(expected, actual))
                throw new Exception($"Expected {expected}; got {actual}");
        }

        internal static void AreNotEqual(object expected, object actual)
        {
            if (Equals(expected, actual))
                throw new Exception($"Expected {expected} and {actual} to differ.");
        }
    }
}

internal static class StandaloneProgram
{
    public static void Main()
    {
        var suite = new FamilyPortrait.Tests.RunSaveStoreTests();
        int passed = 0;
        foreach (MethodInfo method in suite.GetType().GetMethods())
        {
            if (method.GetCustomAttribute<NUnit.Framework.TestAttribute>() == null) continue;
            try
            {
                suite.SetUp();
                method.Invoke(suite, null);
                Console.WriteLine("PASS " + method.Name);
                passed++;
            }
            finally { suite.TearDown(); }
        }
        Console.WriteLine($"{passed} checks passed with the standalone JSON adapter.");
    }
}

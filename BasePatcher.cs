using HarmonyLib;
using StardewModdingAPI;
using System.Reflection;

namespace ImproveGame;

public class BasePatcher
{
    public static BindingFlags AllFlags = BindingFlags.Static | BindingFlags.Public
         | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

    readonly Type thisType;
    public BasePatcher()
    {
        thisType = GetType();
    }

    static bool MatchesParameters(ParameterInfo[] parameters, Type[] paramTypes)
    {
        if (parameters.Length != paramTypes.Length)
            return false;

        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i].ParameterType != paramTypes[i])
                return false;
        }
        return true;
    }

    static bool MatchesParameterNames(ParameterInfo[] parameters, string[] paramTypeNames)
    {
        if (parameters.Length != paramTypeNames.Length)
            return false;

        for (int i = 0; i < parameters.Length; i++)
        {
            if (!string.Equals(parameters[i].ParameterType.Name, paramTypeNames[i], StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    public ConstructorInfo? GetConstructor(Type type, Type[] paramTypes)
    {
        var ctor = type.GetConstructors(AllFlags).FirstOrDefault(c => MatchesParameters(c.GetParameters(), paramTypes));
        if (ctor == null)
            LogError("error not found constructor: " + type);
        return ctor;
    }
    public ConstructorInfo? GetConstructor(Type type, string[] paramTypeNames)
    {
        var ctor = type.GetConstructors(AllFlags).FirstOrDefault(c => MatchesParameterNames(c.GetParameters(), paramTypeNames));
        if (ctor == null)
            LogError("error not found constructor: " + type);
        return ctor;
    }
    public MethodInfo? GetMethod(string name) => GetMethod(thisType, name);
    public MethodInfo? GetMethod(Type type, string name, string[] paramTypeNames)
    {
        var method = type.GetMethods(AllFlags).FirstOrDefault(m =>
            m.Name == name && MatchesParameterNames(m.GetParameters(), paramTypeNames));
        if (method == null)
            Log("error not found method: " + type + "::" + name + ", paramTypeCount: " + paramTypeNames.Length);
        return method;
    }
    public MethodInfo? GetMethod(Type type, string name)
        => type.GetMethods(AllFlags).FirstOrDefault(m => m.Name == name);

    readonly Dictionary<string, Assembly> cacheAssembly = new();
    public Type? GetType(string asmName, string fullTypeName)
    {
        if (!cacheAssembly.TryGetValue(asmName, out Assembly? assembly))
        {
            try
            {
                assembly = Assembly.Load(asmName);
            }
            catch (Exception ex)
            {
                LogError($"error load assembly: {asmName}, {ex.Message}");
                return null;
            }
            cacheAssembly.Add(asmName, assembly);
        }
        return assembly.GetType(fullTypeName);
    }
    public object? ReadField(object obj, string fieldName)
    {
        var field = obj?.GetType().GetField(fieldName, AllFlags);
        var val = field?.GetValue(obj);
        if (val == null)
        {
            Log($"error read field:{fieldName},obj:{obj} is null");
            return default;
        }
        return val;
    }
    public T? ReadField<T>(object obj, string fieldName)
    {
        return ReadField(obj, fieldName) is T value ? value : default;
    }
    public List<T>? ReadFieldList<T>(object obj, string fieldName)
    {
        var val = ReadField(obj, fieldName);
        if (val == null)
            return null;

        return (List<T>)val;
    }

    public void WriteField(object obj, string fieldName, object value)
    {
        var field = obj?.GetType().GetField(fieldName, AllFlags);
        field?.SetValue(obj, value);
    }
    public PropertyInfo? GetProperty(Type type, string name)
    {
        return type.GetProperty(name, AllFlags);
    }

    static Harmony? harmony => ModEntry.Instance?.harmony;
    public void PatchPrefix(MethodInfo original, string prefixMethodName)
    {
        var prefixMethod = GetMethod(prefixMethodName);
        if (harmony == null || original == null || prefixMethod == null)
        {
            LogError($"error patch prefix: {original} || {prefixMethodName}");
            return;
        }
        harmony.Patch(original, prefix: new HarmonyMethod(prefixMethod));
        Log("patched method prefix: " + original, LogLevel.Info);
    }

    public void PatchPostfix(MethodInfo original, string postfixMethodName)
    {
        var postfixMethod = GetMethod(postfixMethodName);
        if (harmony == null || original == null || postfixMethod == null)
        {
            LogError($"error patch postfix: {original} || {postfixMethodName}");
            return;
        }
        harmony.Patch(original, postfix: new HarmonyMethod(postfixMethod));
        Log("patched method postfix: " + original, LogLevel.Info);
    }
    public void PatchPostfix(ConstructorInfo ctor, string postfixMethodName)
    {
        var postfixMethod = GetMethod(postfixMethodName);
        if (harmony == null || ctor == null || postfixMethod == null)
        {
            LogError($"error patch postfix ctor: {ctor} || {postfixMethodName}");
            return;
        }
        harmony.Patch(ctor, postfix: new HarmonyMethod(postfixMethod));
        Log("patched ctor postfix: " + ctor, LogLevel.Info);
    }


    public static void Log(string msg, LogLevel logLevel = LogLevel.Trace)
    {
        msg = $"[Patcher Tool] {msg}";
        Logger.Log(msg, logLevel);
    }
    public static void LogError(string msg) => Log(msg, LogLevel.Error);
    public static void LogWarn(string msg) => Log(msg, LogLevel.Warn);
    public static void Log(object? obj)
    {
        if (obj == null)
            Log("obj null");
        else
            Log(obj.ToString() ?? "obj null");
    }
}

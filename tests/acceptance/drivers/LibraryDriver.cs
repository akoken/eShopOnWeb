using System.Collections.Generic;
using System.Reflection;   // the one forbidden import lives ONLY in the driver layer

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// library-shape seeded driver: loads the SUT assembly and resolves/invokes
// its public surface in-process - the ONLY class in acceptance/ allowed to
// reflect over the SUT.
public sealed class LibraryDriver : IAcceptanceDriver
{
    private readonly Assembly _assembly;

    public LibraryDriver(string assemblyPath)
    {
        _assembly = Assembly.LoadFrom(assemblyPath);
    }

    // Passive probe: resolve a public type by full name.
    public Result Fetch(string target)
    {
        var type = _assembly.GetType(target, false, true);
        var observation = new Dictionary<string, object>
        {
            ["kind"] = "library",
            ["value"] = type == null ? null : type.FullName,
        };
        return new Result(type != null, observation);
    }

    // Active named operation: invoke a public static method
    // "Full.Type.Name.Method"; parameters["args"] (object[]) are its arguments.
    public Result Exec(string action, IReadOnlyDictionary<string, object> parameters)
    {
        var split = action == null ? -1 : action.LastIndexOf('.');
        var type = split > 0 ? _assembly.GetType(action.Substring(0, split), false, true) : null;
        var method = type == null
            ? null
            : type.GetMethod(action.Substring(split + 1), BindingFlags.Public | BindingFlags.Static);
        if (method == null)
        {
            var missing = new Dictionary<string, object>
            {
                ["kind"] = "library",
                ["error"] = "no public static method for \"" + action + "\"",
            };
            return new Result(false, missing);
        }
        object argsValue = null;
        var hasArgs = parameters != null && parameters.TryGetValue("args", out argsValue);
        var args = hasArgs && argsValue is object[] provided ? provided : new object[0];
        var observation = new Dictionary<string, object>
        {
            ["kind"] = "library",
            ["value"] = method.Invoke(null, args),
        };
        return new Result(true, observation);
    }
}

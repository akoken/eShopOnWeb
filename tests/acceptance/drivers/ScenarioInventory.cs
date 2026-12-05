using System.Collections.Generic;
using System.Linq;
using System.Reflection;   // reflection stays in the driver layer, like HTTP
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// Reads the acceptance assembly's own test inventory, so the harness can
// refuse a run in which a scenario was switched off instead of run.
public static class ScenarioInventory
{
    // Every acceptance test that would be skipped: an [Ignore]d test class
    // (all its tests) or an [Ignore]d test method, as "Class.Method".
    public static IReadOnlyList<string> SkippedScenarios()
    {
        var skipped = new List<string>();
        var testClasses = typeof(ScenarioInventory).Assembly.GetTypes()
            .Where(type => type.GetCustomAttribute<TestClassAttribute>() != null);
        foreach (var testClass in testClasses)
        {
            var classIgnored = testClass.GetCustomAttribute<IgnoreAttribute>() != null;
            var testMethods = testClass.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                .Where(method => method.GetCustomAttribute<TestMethodAttribute>() != null);
            foreach (var method in testMethods)
            {
                if (classIgnored || method.GetCustomAttribute<IgnoreAttribute>() != null)
                {
                    skipped.Add(testClass.Name + "." + method.Name);
                }
            }
        }
        return skipped;
    }
}

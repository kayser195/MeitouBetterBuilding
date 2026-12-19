using System.Globalization;
using MeitouBetterBuilding.Tests;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// The real settings file must never be read: MeitouClient's data folder is pointed at an empty temporary folder.
string empty = Path.Combine(Path.GetTempPath(), "meitoubetterbuilding-tests", "data-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(empty);
Meitou.Content.DataFolder.Use(empty);

var checks = new Checks();
foreach (var (name, run) in DataPassTests.All.Concat(PlacementTests.All).Concat(GatewayTests.All).Concat(SettingsTests.All)
             .Concat(WorkshopTests.All))
{
    checks.Begin(name);
    try
    {
        run(checks);
    }
    catch (Exception e)
    {
        checks.Fail("threw " + e);
    }
}

Directory.Delete(empty, recursive: true);
Console.WriteLine($"{checks.Tests} tests, {checks.Passed} checks passed, {checks.Failed} failed");
return checks.Failed;

namespace MeitouBetterBuilding.Tests
{
    /// <summary>
    /// The runner's checks: each failure is printed with its test's name.
    /// </summary>
    sealed class Checks
    {
        string _test = "";

        public int Tests { get; private set; }

        public int Passed { get; private set; }

        public int Failed { get; private set; }

        public void Begin(string name)
        {
            _test = name;
            Tests++;
        }

        public void That(bool condition, string what, string? actual = null)
        {
            if (condition)
            {
                Passed++;
                return;
            }

            Fail(what + (actual is null ? "" : " (got " + actual + ")"));
        }

        public void Equal(float expected, float actual, string what) =>
            That(MathF.Abs(expected - actual) < 1e-3f, $"{what}: {expected}", actual.ToString(CultureInfo.InvariantCulture));

        public void Fail(string what)
        {
            Failed++;
            Console.WriteLine($"FAIL {_test}: {what}");
        }
    }
}

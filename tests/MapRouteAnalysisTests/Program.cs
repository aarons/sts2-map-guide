using MapGuide.MapGuideCode;
using MegaCrit.Sts2.Core.Map;
using static MapGuide.MapGuideCode.MapEncounterAnalysis;

Dictionary<string, string[]> graph = new()
{
    ["start"] = ["left", "right"],
    ["left"] = ["leftNext"],
    ["right"] = ["rightNext"],
    ["leftNext"] = ["boss"],
    ["rightNext"] = ["boss"],
    ["boss"] = [],
};
void Check(string name, string[] legalDestinations, params string[] expected)
{
    var actual = MapRouteAnalysis.Descendants(legalDestinations, point => graph[point]);
    if (!actual.SetEquals(expected))
        throw new Exception($"{name}: got {string.Join(", ", actual)}");
    Console.WriteLine($"PASS: {name}");
}
Check("Normal travel excludes abandoned branch and visited ancestors", ["leftNext"], "leftNext", "boss");
Check("Free travel includes alternate next destinations", ["leftNext", "rightNext"], "leftNext", "rightNext", "boss");
Check("Start includes every connected branch", ["start"], "start", "left", "right", "leftNext", "rightNext", "boss");
Check("No legal destinations means no gold candidates", []);
Check("Boss destination", ["boss"], "boss");
Check("Exhausted movement effect removes alternate branch", ["leftNext"], "leftNext", "boss");
graph["boss"] = ["leftNext"];
Check("Shared descendants and cycles terminate", ["leftNext", "rightNext"], "leftNext", "rightNext", "boss");

var root = new MapPoint(0, MapPointType.Unassigned);
var left = root.Connect(new MapPoint(1, MapPointType.Elite));
var right = root.Connect(new MapPoint(1, MapPointType.Elite));
left.Connect(new MapPoint(2, MapPointType.RestSite));
right.Connect(new MapPoint(2, MapPointType.Elite));
var cache = new Dictionary<MapPoint, EncounterCounts>();
var allMaximum = CountRowMaximums(left, cache);
var accessible = MapRouteAnalysis.Descendants([left], point => point.Children);
var reachableMaximum = CountRowMaximums(left, cache, accessible.Contains);
if (allMaximum.Elite != 2 || reachableMaximum.Elite != 1 || reachableMaximum.RestSite != 1)
    throw new Exception("Unreachable higher count must not suppress reachable gold.");
if (CountRowMaximums(left, cache, _ => false) != new EncounterCounts())
    throw new Exception("Empty comparison must have zero maxima.");
if (CountMaximumEncountersFrom(left, cache) != new EncounterCounts(RestSite: 1, Elite: 1))
    throw new Exception("Counts must include hovered encounter and keep independent maxima.");
var jumpAccessible = MapRouteAnalysis.Descendants([left, right], point => point.Children);
if (CountRowMaximums(left, cache, jumpAccessible.Contains) != allMaximum)
    throw new Exception("A legal jump must restore the alternate branch to comparison.");
var tied = root.Connect(new MapPoint(1, MapPointType.Elite));
if (CountMaximumEncountersFrom(tied, cache).Elite != reachableMaximum.Elite)
    throw new Exception("Tied positive counts must both qualify for gold.");
Console.WriteLine("PASS: Row comparison, unreachable maxima, jumps, empty scope, inclusive counts, ties");

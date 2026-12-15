using AwesomeAssertions;
using Humans.Shifts.Services;
using Humans.Shifts.Models;

namespace Humans.Shifts.Tests.Models;

/// <summary>
/// The page builder orders departments by need, then name, and places each promoted sub-team next to its parent.
/// </summary>
public class ShiftBrowsePageBuilderPieSortTests
{
    [HumansFact]
    public void Pies_PromotedSubteam_FollowsItsParent()
    {
        var mangoId = Guid.NewGuid();
        var pies = new List<DepartmentCoveragePie>
        {
            new(Guid.NewGuid(), "Apple Slice",
                IsSubTeam: true, ParentTeamName: "Mango",
                RequestedHours: 4m, FilledHours: 0m),
            new(Guid.NewGuid(), "Banana",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 4m, FilledHours: 0m),
            new(mangoId, "Mango",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 4m, FilledHours: 0m),
        };

        var ordered = ShiftBrowsePageBuilder.OrderPiesGroupedByParent(pies, _ => 0);

        // Pure alphabetical would give: Apple Slice, Banana, Mango.
        // Grouped-by-parent: each promoted sub-team follows its parent.
        ordered.Select(p => p.TeamName).Should().Equal("Banana", "Mango", "Apple Slice");
    }

    [HumansFact]
    public void TopLevelOnly_FallsBackToAlphabetical()
    {
        var pies = new List<DepartmentCoveragePie>
        {
            new(Guid.NewGuid(), "Charlie",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 1m, FilledHours: 0m),
            new(Guid.NewGuid(), "Alpha",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 1m, FilledHours: 0m),
            new(Guid.NewGuid(), "Bravo",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 1m, FilledHours: 0m),
        };

        var ordered = ShiftBrowsePageBuilder.OrderPiesGroupedByParent(pies, _ => 0);

        ordered.Select(p => p.TeamName).Should().Equal("Alpha", "Bravo", "Charlie");
    }

    [HumansFact]
    public void MultipleSubteamsUnderSameParent_SortAlphabeticallyAfterParent()
    {
        var parentId = Guid.NewGuid();
        var pies = new List<DepartmentCoveragePie>
        {
            new(Guid.NewGuid(), "Zeta",
                IsSubTeam: true, ParentTeamName: "Mango",
                RequestedHours: 1m, FilledHours: 0m),
            new(parentId, "Mango",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 1m, FilledHours: 0m),
            new(Guid.NewGuid(), "Alpha",
                IsSubTeam: true, ParentTeamName: "Mango",
                RequestedHours: 1m, FilledHours: 0m),
        };

        var ordered = ShiftBrowsePageBuilder.OrderPiesGroupedByParent(pies, _ => 0);

        ordered.Select(p => p.TeamName).Should().Equal("Mango", "Alpha", "Zeta");
    }

    [HumansFact]
    public void NeediestFamily_ComesFirst_LedByItsNeediestPie()
    {
        var pies = new List<DepartmentCoveragePie>
        {
            new(Guid.NewGuid(), "Alpha",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 1m, FilledHours: 0m),
            new(Guid.NewGuid(), "Mango",
                IsSubTeam: false, ParentTeamName: null,
                RequestedHours: 1m, FilledHours: 0m),
            new(Guid.NewGuid(), "Zeta",
                IsSubTeam: true, ParentTeamName: "Mango",
                RequestedHours: 1m, FilledHours: 0m),
        };
        var need = new Dictionary<string, double>(StringComparer.Ordinal) { ["Alpha"] = 5, ["Mango"] = 1, ["Zeta"] = 9 };

        var ordered = ShiftBrowsePageBuilder.OrderPiesGroupedByParent(pies, p => need[p.TeamName]);

        ordered.Select(p => p.TeamName).Should().Equal("Mango", "Zeta", "Alpha");
    }
}

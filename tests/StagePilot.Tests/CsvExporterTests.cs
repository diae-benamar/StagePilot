using StagePilot.Core.Applications;
using static StagePilot.Tests.TestData;

namespace StagePilot.Tests;

public class CsvExporterTests
{
    private static string ExportRow(ApplicationDetails details)
    {
        var application = JobApplication.Create(Owner, details, Now);
        var csv = CsvExporter.Export([application], status => status.ToString(), date => date);
        return csv.Split("\r\n")[1];
    }

    [Fact]
    public void Separators_and_quotes_are_escaped() =>
        Assert.StartsWith("\"Data; \"\"Lab\"\"\";", ExportRow(Details(company: "Data; \"Lab\"")));

    [Fact]
    public void Formulas_are_neutralised() =>
        Assert.StartsWith("'=1+1;", ExportRow(Details(company: "=1+1")));
}

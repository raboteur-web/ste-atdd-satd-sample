using Guardrails.Core.Gherkin;
using Guardrails.Core.Satd;

namespace Guardrails.Tests;

public sealed class SatdScannerTests
{
    private static readonly SatdScanner Scanner = new(new Dictionary<string, Criterion>
    {
        ["AC-12"] = new("AC-12", "Reject an expired token", Critical: true, "specs/a.feature", 1),
        ["AC-13"] = new("AC-13", "Issue a token", Critical: false, "specs/a.feature", 2),
    });

    private static SatdReport Scan(string source) => Scanner.ScanSource("Sample.cs", source);

    [Fact]
    public void A_valid_marker_is_declared_debt()
    {
        var report = Scan("""
            // SATD(type=design, spec=AC-13):
            // The store keeps the tokens in memory. Use a shared store.
            class Store { }
            """);

        var marker = Assert.Single(report.Markers);
        Assert.Equal("AC-13", marker.Spec);
        Assert.Equal("design", marker.Type);
        Assert.True(report.Passed);
    }

    [Fact]
    public void A_marker_without_a_criterion_is_refused()
    {
        var report = Scan("// SATD(type=design): Add a retry.\nclass A { }");

        Assert.Contains(report.InvalidMarkers, finding => finding.Rule == "SATD-001");
        Assert.False(report.Passed);
    }

    [Fact]
    public void A_marker_on_a_critical_criterion_is_refused()
    {
        var report = Scan("// SATD(type=defect, spec=AC-12): The expiry check is not complete.\nclass A { }");

        Assert.Contains(report.InvalidMarkers, finding => finding.Rule == "SATD-003");
    }

    [Fact]
    public void A_marker_on_an_unknown_criterion_is_refused()
    {
        var report = Scan("// SATD(type=design, spec=AC-99): Add a cache.\nclass A { }");

        Assert.Contains(report.InvalidMarkers, finding => finding.Rule == "SATD-002");
    }

    [Theory]
    [InlineData("class A { void M() { } } // TODO add a backoff", "UND-001")]
    [InlineData("class A { [Fact(Skip = \"flaky\")] void M() { } }", "UND-002")]
    [InlineData("#pragma warning disable CS0168\nclass A { }", "UND-003")]
    [InlineData("class A { void M() { try { } catch { } } }", "UND-004")]
    [InlineData("class A { void M() => throw new System.NotImplementedException(); }", "UND-005")]
    public void Undeclared_debt_is_detected(string source, string rule)
    {
        var report = Scan(source);

        var signal = Assert.Single(report.Undeclared);
        Assert.Equal(rule, signal.Rule);
        Assert.Equal(1.0, report.UndeclaredRatio);
    }

    [Fact]
    public void Text_in_a_string_is_not_debt()
    {
        var report = Scan("class A { string S = \"TODO NotImplementedException\"; }");

        Assert.Empty(report.Signals);
    }

    [Fact]
    public void A_marker_inside_an_empty_catch_declares_the_debt()
    {
        var report = Scan("""
            class A
            {
                void M()
                {
                    try { }
                    catch
                    {
                        // SATD(type=defect, spec=AC-13):
                        // The error is ignored. Write it in the log.
                    }
                }
            }
            """);

        Assert.True(Assert.Single(report.Signals).Declared);
        Assert.Equal(0, report.UndeclaredDebt);
    }

    [Fact]
    public void The_ratio_counts_the_undeclared_part_of_the_detected_debt()
    {
        var report = Scan("""
            // SATD(type=design, spec=AC-13): Use a shared store.
            class A
            {
                void M() => throw new System.NotImplementedException();
            }
            """);

        Assert.Equal(1, report.DeclaredDebt);
        Assert.Equal(1, report.UndeclaredDebt);
        Assert.Equal(0.5, report.UndeclaredRatio);
    }
}

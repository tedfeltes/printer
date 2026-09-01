using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.Pens;

namespace PNC1050.Tests;

public class PenSorterTests
{
    [Fact]
    public void ByNumber_Groups_Pens_Ascending_Stable_Within_Group()
    {
        var doc = new VectorDocument();
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(10, 0), 3));
        doc.Add(new LineEntity(new Point2D(0, 1), new Point2D(5, 1), 1));
        doc.Add(new LineEntity(new Point2D(0, 2), new Point2D(1, 2), 2));
        doc.Add(new LineEntity(new Point2D(0, 3), new Point2D(20, 3), 1)); // longer pen-1, after first pen-1

        var sorted = PenSorter.Sort(doc, PenSortMode.ByNumber);
        var pens = sorted.Entities.Select(e => e.PenNumber).ToList();

        Assert.Equal(new[] { 1, 1, 2, 3 }, pens);
        // Stable: first pen-1 entity remains the short y=1 line before the longer y=3 line
        var pen1 = sorted.Entities.Where(e => e.PenNumber == 1).Cast<LineEntity>().ToList();
        Assert.Equal(1, pen1[0].Start.Y, 6);
        Assert.Equal(3, pen1[1].Start.Y, 6);
    }

    [Fact]
    public void ByTotalLength_Orders_Longest_Pen_Group_First()
    {
        var doc = new VectorDocument();
        // Pen 1: 10 mm total
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(10, 0), 1));
        // Pen 2: 100 mm total
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(100, 0), 2));
        // Pen 3: 50 mm total
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(50, 0), 3));

        var sorted = PenSorter.Sort(doc, PenSortMode.ByTotalLength);
        var pens = sorted.Entities.Select(e => e.PenNumber).ToList();

        Assert.Equal(new[] { 2, 3, 1 }, pens);
    }

    [Fact]
    public void None_Preserves_Order()
    {
        var doc = new VectorDocument();
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(1, 0), 3));
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(1, 0), 1));
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(1, 0), 2));

        var sorted = PenSorter.Sort(doc, PenSortMode.None);
        Assert.Equal(new[] { 3, 1, 2 }, sorted.Entities.Select(e => e.PenNumber));
    }

    [Fact]
    public void GeometryToMachine_Emits_One_SelectPen_Per_Group_After_Sort()
    {
        var doc = new VectorDocument();
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(1, 0), 2));
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(1, 0), 1));
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(1, 0), 2));
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(1, 0), 1));

        var sorted = PenSorter.Sort(doc, PenSortMode.ByNumber);
        var commands = new CammGl3.GeometryToMachine().Convert(sorted);
        var selectPens = commands.OfType<MachineAbstraction.SelectPenCommand>().Select(c => c.PenNumber).ToList();

        // After grouping: SP1 once for both pen-1 lines, SP2 once for both pen-2 lines
        Assert.Equal(new[] { 1, 2 }, selectPens);
    }

    [Fact]
    public void Summarize_Reports_Path_Lengths()
    {
        var doc = new VectorDocument();
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(10, 0), 1));
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(5, 0), 1));
        var summary = PenSorter.Summarize(doc);
        Assert.Single(summary);
        Assert.Equal(1, summary[0].PenNumber);
        Assert.Equal(2, summary[0].EntityCount);
        Assert.Equal(15, summary[0].TotalLengthMm, 6);
    }
}

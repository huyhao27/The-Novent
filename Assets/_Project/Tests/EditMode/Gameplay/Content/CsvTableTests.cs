using System;
using NUnit.Framework;
using Novent.Gameplay.Content;

namespace Novent.Tests.Gameplay.Content
{
    public class CsvTableTests
    {
        [Test]
        public void Parse_ByteOrderMarkAndCrLf_FirstColumnIsTheId()
        {
            var rows = CsvTable.Parse("T", "\uFEFFID,Value\r\nA,1\r\n\r\n");

            Assert.That(rows.Count, Is.EqualTo(1));
            Assert.That(rows[0].Id, Is.EqualTo("A"));
            Assert.That(rows[0].Int("Value"), Is.EqualTo(1));
        }

        [Test]
        public void Parse_QuotedCell_KeepsCommasQuotesAndLineBreaks()
        {
            var rows = CsvTable.Parse("T", "ID,Text\nA,\"one, \"\"two\"\"\nthree\"");

            Assert.That(rows[0].Text("Text"), Is.EqualTo("one, \"two\"\nthree"));
        }

        [Test]
        public void Cells_BlankOrUnknownColumn_ReturnTheFallback()
        {
            var row = CsvTable.Parse("T", "ID,A\nx,")[0];

            Assert.That(row.Has("A"), Is.False);
            Assert.That(row.Float("A", 2.5f), Is.EqualTo(2.5f));
            Assert.That(row.Text("Nope", "z"), Is.EqualTo("z"));
            Assert.That(row.List("A"), Is.Empty);
        }

        [Test]
        public void List_PipeSeparated_SplitsValues()
        {
            var row = CsvTable.Parse("T", "ID,L\nx,a|b")[0];

            Assert.That(row.List("L"), Is.EqualTo(new[] { "a", "b" }));
        }

        [Test]
        public void Float_NotANumber_NamesTableRowAndColumn()
        {
            var row = CsvTable.Parse("Speeds", "ID,Max\nfast,abc")[0];

            var error = Assert.Throws<InvalidOperationException>(() => row.Float("Max"));

            Assert.That(error.Message, Does.Contain("Speeds").And.Contain("fast").And.Contain("Max"));
        }

        [Test]
        public void Parse_UnquotedComma_Throws()
        {
            Assert.Throws<FormatException>(() => CsvTable.Parse("T", "ID,A\nx,1,2"));
        }

        [Test]
        public void Parse_RepeatedId_Throws()
        {
            Assert.Throws<FormatException>(() => CsvTable.Parse("T", "ID\nx\nx"));
        }

        [Test]
        public void Parse_CompositeKey_JoinsTheColumns()
        {
            var rows = CsvTable.Parse("T", "A,B\n1,x\n1,y", "A", "B");

            Assert.That(rows[1].Id, Is.EqualTo("1/y"));
        }
    }
}

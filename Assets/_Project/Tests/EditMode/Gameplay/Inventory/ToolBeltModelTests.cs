using System;
using Novent.Gameplay.Inventory;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Inventory
{
    public class ToolBeltModelTests
    {
        private ToolCatalogTable _catalog;
        private ToolBeltModel _model;

        [SetUp]
        public void SetUp()
        {
            _catalog = ToolCatalogTable.CreateDefault();
            _model = new ToolBeltModel(_catalog, 3, _catalog.StarterToolIds);
        }

        [Test]
        public void Constructor_InitializesSlotCountAndStarterTools()
        {
            Assert.That(_model.SlotCount, Is.EqualTo(3));
            Assert.That(_model.GetToolAt(0), Is.EqualTo("TOL-101"));
            Assert.That(_model.GetToolAt(1), Is.EqualTo("TOL-102"));
            Assert.That(_model.GetToolAt(2), Is.EqualTo(string.Empty));
            Assert.That(_model.ActiveSlotIndex, Is.EqualTo(0));
            Assert.That(_model.ActiveToolId, Is.EqualTo("TOL-101"));
            Assert.That(_model.HasTool("TOL-102"), Is.True);
            Assert.That(_model.HasTool("TOL-103"), Is.False);
        }

        [Test]
        public void TryEquip_ValidToolIntoEmptySlot_EquipsAndRaisesChanged()
        {
            var changed = 0;
            _model.Changed += () => changed++;

            Assert.That(_model.TryEquip(2, "TOL-103", out var activeToolChanged, out _), Is.True);
            Assert.That(activeToolChanged, Is.False);
            Assert.That(_model.GetToolAt(2), Is.EqualTo("TOL-103"));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void TryEquip_InvalidOrUnknownToolOrOutOfRange_ReturnsFalse()
        {
            Assert.That(_model.TryEquip(-1, "TOL-103", out _, out _), Is.False);
            Assert.That(_model.TryEquip(3, "TOL-103", out _, out _), Is.False);
            Assert.That(_model.TryEquip(2, "", out _, out _), Is.False);
            Assert.That(_model.TryEquip(2, "UNKNOWN-TOOL", out _, out _), Is.False);
            Assert.That(_model.TryEquip(0, "TOL-101", out _, out _), Is.False);
        }

        [Test]
        public void TryEquip_ToolAlreadyInOtherSlot_SwapsWithoutDuplicates()
        {
            Assert.That(_model.TryEquip(2, "TOL-101", out var activeToolChanged, out var prevTool), Is.True);

            Assert.That(activeToolChanged, Is.True);
            Assert.That(prevTool, Is.EqualTo("TOL-101"));
            Assert.That(_model.GetToolAt(0), Is.EqualTo(string.Empty));
            Assert.That(_model.GetToolAt(2), Is.EqualTo("TOL-101"));
            Assert.That(_model.ActiveToolId, Is.EqualTo(string.Empty));

            Assert.That(_model.TryEquip(1, "TOL-101", out _, out _), Is.True);
            Assert.That(_model.GetToolAt(1), Is.EqualTo("TOL-101"));
            Assert.That(_model.GetToolAt(2), Is.EqualTo("TOL-102"));
        }

        [Test]
        public void TryEquip_IntoActiveSlot_ReportsActiveToolChanged()
        {
            Assert.That(_model.TryEquip(0, "TOL-104", out var activeToolChanged, out var prevTool), Is.True);

            Assert.That(activeToolChanged, Is.True);
            Assert.That(prevTool, Is.EqualTo("TOL-101"));
            Assert.That(_model.ActiveToolId, Is.EqualTo("TOL-104"));
        }

        [Test]
        public void TryUnequip_OccupiedSlot_ClearsSlotAndReportsActiveToolChangedWhenActive()
        {
            Assert.That(_model.TryUnequip(1, out var inactiveChanged, out _), Is.True);
            Assert.That(inactiveChanged, Is.False);
            Assert.That(_model.GetToolAt(1), Is.EqualTo(string.Empty));

            Assert.That(_model.TryUnequip(0, out var activeChanged, out var prevTool), Is.True);
            Assert.That(activeChanged, Is.True);
            Assert.That(prevTool, Is.EqualTo("TOL-101"));
            Assert.That(_model.ActiveSlotIndex, Is.EqualTo(0));
            Assert.That(_model.ActiveToolId, Is.EqualTo(string.Empty));
        }

        [Test]
        public void TryUnequip_EmptyOrOutOfRange_ReturnsFalse()
        {
            Assert.That(_model.TryUnequip(2, out _, out _), Is.False);
            Assert.That(_model.TryUnequip(-1, out _, out _), Is.False);
            Assert.That(_model.TryUnequip(3, out _, out _), Is.False);
        }

        [Test]
        public void TrySelectSlot_OccupiedOrEmptySlot_UpdatesActiveSlotAndRaisesChanged()
        {
            var changed = 0;
            _model.Changed += () => changed++;

            Assert.That(_model.TrySelectSlot(2, out var prevSlot, out var prevTool), Is.True);
            Assert.That(prevSlot, Is.EqualTo(0));
            Assert.That(prevTool, Is.EqualTo("TOL-101"));
            Assert.That(_model.ActiveSlotIndex, Is.EqualTo(2));
            Assert.That(_model.ActiveToolId, Is.EqualTo(string.Empty));

            Assert.That(_model.TrySelectSlot(1, out prevSlot, out prevTool), Is.True);
            Assert.That(prevSlot, Is.EqualTo(2));
            Assert.That(prevTool, Is.EqualTo(string.Empty));
            Assert.That(_model.ActiveSlotIndex, Is.EqualTo(1));
            Assert.That(_model.ActiveToolId, Is.EqualTo("TOL-102"));
            Assert.That(changed, Is.EqualTo(2));
        }

        [Test]
        public void TrySelectSlot_SameSlotOrOutOfRange_ReturnsFalse()
        {
            Assert.That(_model.TrySelectSlot(0, out _, out _), Is.False);
            Assert.That(_model.TrySelectSlot(-1, out _, out _), Is.False);
            Assert.That(_model.TrySelectSlot(3, out _, out _), Is.False);
        }

        [Test]
        public void SetSlotCount_GrowPreservesToolsAndAppendsEmptySlots()
        {
            Assert.That(_model.SetSlotCount(5, out var activeChanged, out _, out _), Is.True);
            Assert.That(activeChanged, Is.False);
            Assert.That(_model.SlotCount, Is.EqualTo(5));
            Assert.That(_model.GetToolAt(0), Is.EqualTo("TOL-101"));
            Assert.That(_model.GetToolAt(1), Is.EqualTo("TOL-102"));
            Assert.That(_model.GetToolAt(3), Is.EqualTo(string.Empty));
            Assert.That(_model.GetToolAt(4), Is.EqualTo(string.Empty));
        }

        [Test]
        public void SetSlotCount_ShrinkClampsActiveSlotAndReportsActiveChanged()
        {
            _model.TryEquip(2, "TOL-103", out _, out _);
            _model.TrySelectSlot(2, out _, out _);

            Assert.That(_model.SetSlotCount(2, out var activeChanged, out var prevSlot, out var prevTool), Is.True);
            Assert.That(activeChanged, Is.True);
            Assert.That(prevSlot, Is.EqualTo(2));
            Assert.That(prevTool, Is.EqualTo("TOL-103"));
            Assert.That(_model.SlotCount, Is.EqualTo(2));
            Assert.That(_model.ActiveSlotIndex, Is.EqualTo(1));
            Assert.That(_model.ActiveToolId, Is.EqualTo("TOL-102"));
        }

        [Test]
        public void ReplaceSnapshot_AppliesSlotsDeduplicatesAndClampsActiveIndex()
        {
            _model.ReplaceSnapshot(new[] { "TOL-103", "TOL-103", "TOL-104", "" }, 99);

            Assert.That(_model.SlotCount, Is.EqualTo(4));
            Assert.That(_model.GetToolAt(0), Is.EqualTo("TOL-103"));
            Assert.That(_model.GetToolAt(1), Is.EqualTo(string.Empty));
            Assert.That(_model.GetToolAt(2), Is.EqualTo("TOL-104"));
            Assert.That(_model.GetToolAt(3), Is.EqualTo(string.Empty));
            Assert.That(_model.ActiveSlotIndex, Is.EqualTo(3));
            Assert.That(_model.ActiveToolId, Is.EqualTo(string.Empty));
        }
    }
}

using System;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Simulation;
using Novent.Tests.Gameplay.Chapter;
using Novent.Tests.Support;
using Novent.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using FixedSimulation = Novent.Gameplay.Simulation.Simulation;
using Object = UnityEngine.Object;

namespace Novent.Tests.UI
{
    public class PanelServiceTests
    {
        private GameObject _parent;
        private GameObject _testPanelPrefab;
        private GameObject _otherPanelPrefab;
        private PanelRegistry _registry;
        private PanelService _panels;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("Canvas");
            _testPanelPrefab = new GameObject("TestPanel", typeof(CanvasGroup), typeof(TestPanel));
            _otherPanelPrefab = new GameObject("OtherTestPanel", typeof(CanvasGroup), typeof(OtherTestPanel));
            _registry = ScriptableObject.CreateInstance<PanelRegistry>();
            var serialized = new SerializedObject(_registry);
            var list = serialized.FindProperty("_panels");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = _testPanelPrefab.GetComponent<TestPanel>();
            list.GetArrayElementAtIndex(1).objectReferenceValue = _otherPanelPrefab.GetComponent<OtherTestPanel>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _panels = new PanelService(_registry, _parent.transform);
        }

        [TearDown]
        public void TearDown()
        {
            _panels.Dispose();
            Services.Reset();
            Object.DestroyImmediate(_parent);
            Object.DestroyImmediate(_testPanelPrefab);
            Object.DestroyImmediate(_otherPanelPrefab);
            Object.DestroyImmediate(_registry);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Open_PausingPanel_StopsOnlyASoloSimulation(bool startsWithCrew)
        {
            var session = new CrewSession();
            if (startsWithCrew)
            {
                session.Join(7);
            }
            var simulation = new FixedSimulation();
            Services.Register<ISimulation>(simulation);
            Services.Register<INetSession>(session);

            var panel = _panels.Open<TestPanel>();
            Assert.That(panel.PausesGame, Is.True);
            Assert.That(simulation.IsPaused, Is.EqualTo(!startsWithCrew));
            simulation.StepOnce();
            Assert.That(simulation.Tick, Is.EqualTo(startsWithCrew ? 1 : 0));

            if (!startsWithCrew)
            {
                session.Join(7);
                _panels.Refresh();
                Assert.That(simulation.IsPaused, Is.False);
                simulation.StepOnce();
                Assert.That(simulation.Tick, Is.EqualTo(1));
            }
        }

        [Test]
        public void Open_ShowsPanelOnTop()
        {
            var panel = _panels.Open<TestPanel>();

            Assert.That(panel.IsOpen, Is.True);
            Assert.That(_panels.Top, Is.SameAs(panel));
            Assert.That(panel.GetComponent<CanvasGroup>().blocksRaycasts, Is.True);
            Assert.That(panel.transform.parent, Is.SameAs(_parent.transform));
        }

        [Test]
        public void Close_PanelThatResetsItsOwnAlpha_StaysOutOfSight()
        {
            var panel = _panels.Open<TestPanel>();
            panel.Closed = () => panel.GetComponent<CanvasGroup>().alpha = 1f;

            _panels.Close(panel);

            Assert.That(panel.GetComponent<CanvasGroup>().alpha, Is.Zero);
        }

        [Test]
        public void Open_Twice_ReusesInstance()
        {
            var first = _panels.Open<TestPanel>();

            var second = _panels.Open<TestPanel>();

            Assert.That(second, Is.SameAs(first));
            Assert.That(_parent.transform.childCount, Is.EqualTo(1));
        }

        [TestCase(true, 0f)]
        [TestCase(false, 1f)]
        public void Open_OverAnotherPanel_HidesItOnlyWhenFullScreen(bool isFullScreen, float alphaBelow)
        {
            var serialized = new SerializedObject(_otherPanelPrefab.GetComponent<OtherTestPanel>());
            serialized.FindProperty("_isFullScreen").boolValue = isFullScreen;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var below = _panels.Open<TestPanel>();

            _panels.Open<OtherTestPanel>();
            var alphaWhileUnder = below.GetComponent<CanvasGroup>().alpha;
            _panels.Close<OtherTestPanel>();

            Assert.That(alphaWhileUnder, Is.EqualTo(alphaBelow));
            Assert.That(below.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
        }

        [Test]
        public void Open_FullScreenWithoutInput_HidesTheHud()
        {
            var hudFields = new SerializedObject(_otherPanelPrefab.GetComponent<OtherTestPanel>());
            hudFields.FindProperty("_layer").intValue = (int)PanelLayer.Hud;
            hudFields.ApplyModifiedPropertiesWithoutUndo();
            var mapFields = new SerializedObject(_testPanelPrefab.GetComponent<TestPanel>());
            mapFields.FindProperty("_takesInput").boolValue = false;
            mapFields.FindProperty("_isFullScreen").boolValue = true;
            mapFields.ApplyModifiedPropertiesWithoutUndo();
            var hud = _panels.Open<OtherTestPanel>();

            _panels.Open<TestPanel>();

            Assert.That(hud.GetComponent<CanvasGroup>().alpha, Is.EqualTo(0f));
        }

        [Test]
        public void Open_ScreenOverHud_HidesTheHudUntilItCloses()
        {
            var serialized = new SerializedObject(_otherPanelPrefab.GetComponent<OtherTestPanel>());
            serialized.FindProperty("_layer").intValue = (int)PanelLayer.Hud;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var hud = _panels.Open<OtherTestPanel>();

            _panels.Open<TestPanel>();
            var coveredAlpha = hud.GetComponent<CanvasGroup>().alpha;
            _panels.Close<TestPanel>();

            Assert.That(coveredAlpha, Is.EqualTo(0f));
            Assert.That(hud.IsOpen, Is.True);
            Assert.That(hud.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f));
        }

        [Test]
        public void Back_ClosesTopAndRevealsPanelBelow()
        {
            var below = _panels.Open<TestPanel>();
            var top = _panels.Open<OtherTestPanel>();

            var consumed = _panels.Back();

            Assert.That(consumed, Is.True);
            Assert.That(top.IsOpen, Is.False);
            Assert.That(_panels.Top, Is.SameAs(below));
        }

        [Test]
        public void Back_WithNoPanels_NotConsumed()
        {
            Assert.That(_panels.Back(), Is.False);
        }

        [Test]
        public void Back_TopDestroyedElsewhere_ClosesNextPanel()
        {
            var below = _panels.Open<TestPanel>();
            var top = _panels.Open<OtherTestPanel>();
            Object.DestroyImmediate(top.gameObject);

            var consumed = _panels.Back();

            Assert.That(consumed, Is.True);
            Assert.That(below.IsOpen, Is.False);
        }

        [Test]
        public void Open_PanelMissingFromRegistry_ThrowsWithName()
        {
            var error = Assert.Throws<InvalidOperationException>(() => _panels.Open<UnregisteredTestPanel>());

            StringAssert.Contains(nameof(UnregisteredTestPanel), error.Message);
        }
    }
}

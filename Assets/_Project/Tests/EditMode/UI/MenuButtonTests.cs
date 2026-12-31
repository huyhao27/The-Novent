using Novent.UI.Menu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Novent.Tests.UI
{
    public sealed class MenuButtonTests
    {
        [Test]
        public void Poster_HoverFocusClickAndSubmit_UseDifferentActions()
        {
            var root = new GameObject("Poster", typeof(RectTransform));
            try
            {
                var button = root.AddComponent<MenuButton>();
                var selected = 0;
                var clicked = 0;
                var submitted = 0;
                button.Selected = () => selected++;
                button.onClick.AddListener(() => clicked++);
                button.Submitted = () => submitted++;
                var pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                var action = new BaseEventData(null);

                button.OnPointerEnter(pointer);
                Assert.That(selected, Is.Zero);
                button.OnSelect(action);
                Assert.That(selected, Is.EqualTo(1));
                button.OnPointerClick(pointer);
                Assert.That(clicked, Is.EqualTo(1));
                Assert.That(submitted, Is.Zero);
                button.OnSubmit(action);
                Assert.That(submitted, Is.EqualTo(1));
                Assert.That(clicked, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}

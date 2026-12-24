using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.UI.Flow;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class UiInboxTests
    {
        private readonly List<string> _shown = new();
        private UiInbox _inbox;

        [SetUp]
        public void SetUp()
        {
            _shown.Clear();
            _inbox = new UiInbox();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus<NoticePostedEvent>.Unsubscribe(HandleNotice);
            _inbox.Dispose();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RepeatOpeningNotices_NoticeWhileTheWorldOpened_IsShownOnce(bool isNoticeFirst)
        {
            if (isNoticeFirst)
            {
                Post("abandoned");
            }
            EventBus<WorldOpenedEvent>.Publish(default);
            if (!isNoticeFirst)
            {
                Post("abandoned");
            }
            EventBus<NoticePostedEvent>.Subscribe(HandleNotice);

            _inbox.RepeatOpeningNotices();
            _inbox.RepeatOpeningNotices();

            Assert.That(_shown, Is.EqualTo(new[] { "abandoned" }));
        }

        [Test]
        public void RepeatOpeningNotices_NoWorldOpened_ShowsNothing()
        {
            Post("cargo-full");
            EventBus<NoticePostedEvent>.Subscribe(HandleNotice);

            _inbox.RepeatOpeningNotices();

            Assert.That(_shown, Is.Empty);
        }

        private static void Post(string key)
        {
            EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(new TextRef(key)));
        }

        private void HandleNotice(NoticePostedEvent e)
        {
            _shown.Add(e.Text.Key);
        }
    }
}

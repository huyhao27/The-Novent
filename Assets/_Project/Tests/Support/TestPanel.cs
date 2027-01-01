using System;
using Novent.UI;

namespace Novent.Tests.Support
{
    public sealed class TestPanel : Panel
    {
        public Action Closed { get; set; }

        protected override void OnClosed()
        {
            Closed?.Invoke();
        }
    }
}

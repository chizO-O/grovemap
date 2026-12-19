using System;
using System.Windows.Forms;

namespace iMPrints.WinForms.Services
{
    /// <summary>UI-thread-only gate for list loads and CRUD requests. Do not allow a second
    /// mutation or a branch change while a previous operation is still in flight.</summary>
    internal sealed class UiOperationScope : IDisposable
    {
        private readonly Form form;
        private readonly bool wasEnabled, wasWaiting;
        private bool disposed;

        internal static bool IsBusy { get; private set; }

        private UiOperationScope(Form form)
        {
            this.form = form;
            wasEnabled = form.Enabled;
            wasWaiting = form.UseWaitCursor;
            IsBusy = true;
            form.UseWaitCursor = true;
            form.Enabled = false;
        }

        internal static UiOperationScope TryBegin(Form form)
        {
            if (IsBusy || form.IsDisposed || form.Disposing) return null;
            return new UiOperationScope(form);
        }

        /// <summary>Use at entry points which can replace the current form or change the session.</summary>
        internal static bool CanNavigate()
        {
            if (!IsBusy) return true;
            UiHelper.Warn("Please wait for the current request to finish before leaving this module.");
            return false;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                if (!form.IsDisposed && !form.Disposing)
                {
                    form.UseWaitCursor = wasWaiting;
                    form.Enabled = wasEnabled;
                }
            }
            finally { IsBusy = false; }
        }
    }
}

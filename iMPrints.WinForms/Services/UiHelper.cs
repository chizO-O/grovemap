using System;
using System.Windows.Forms;

namespace iMPrints.WinForms.Services
{
    public static class UiHelper
    {
        private const string Title = "iMPrints CRM";

        public static void ShowError(Exception ex)
        {
            MessageBox.Show(ex.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        public static void Warn(string message)
        {
            MessageBox.Show(message, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool ValidateInput(string error)
        {
            if (string.IsNullOrEmpty(error)) return true;
            Warn(error);
            return false;
        }

        public static void Info(string message)
        {
            MessageBox.Show(message, Title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static bool Confirm(string message)
        {
            return MessageBox.Show(message, Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}

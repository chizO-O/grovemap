using System;
using System.Windows.Forms;
using iMPrints.WinForms.Forms;

namespace iMPrints.WinForms
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Login -> Main -> (Log out) -> Login ...
            while (true)
            {
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) break;
                }

                using (var main = new MainForm())
                {
                    Application.Run(main);
                    if (!main.LoggedOut) break;
                }
            }
        }
    }
}

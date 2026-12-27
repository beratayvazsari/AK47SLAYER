using System;
using System.Windows.Forms;

namespace AK47SLAYER
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            DatabaseHelper.Initialize();
            Application.Run(new LoginForm());
        }
    }
}

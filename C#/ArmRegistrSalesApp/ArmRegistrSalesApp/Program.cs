using System;
using System.Text;
using System.Windows.Forms;

namespace ArmRegistrSalesApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SalesForm());
        }
    }
}

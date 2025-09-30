using System;
using System.Threading;
using System.Windows.Forms;

namespace WinFormsApp
{
    internal static class Program
    {
        private static Mutex? mutex = null;
        private const string MUTEX_NAME = "YamamottoADK_SingleInstance";

        [STAThread]
        static void Main()
        {
            // Verificar se já existe uma instância rodando
            bool createdNew;
            mutex = new Mutex(true, MUTEX_NAME, out createdNew);

            if (!createdNew)
            {
                // Já existe uma instância rodando
                MessageBox.Show("Yamamotto ADK já está sendo executado.\nVerifique o ícone na bandeja do sistema.", 
                    "Yamamotto ADK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                ApplicationConfiguration.Initialize();
                Application.Run(new MainForm());
            }
            finally
            {
                // Liberar o mutex quando a aplicação terminar
                mutex?.ReleaseMutex();
                mutex?.Dispose();
            }
        }
    }
}

using Microsoft.Win32;
using System;
using System.IO;
using System.Windows.Forms;

namespace WinFormsApp
{
    /// <summary>
    /// Gerencia a inicialização automática da aplicação com o Windows
    /// </summary>
    public static class AutoStartManager
    {
        private const string APP_NAME = "YamamottoADK";
        private const string REGISTRY_KEY = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

        /// <summary>
        /// Verifica se a aplicação está configurada para iniciar com o Windows
        /// </summary>
        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY, false))
                {
                    return key?.GetValue(APP_NAME) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Habilita ou desabilita a inicialização automática
        /// </summary>
        public static bool SetAutoStart(bool enable)
        {
            try
            {
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(REGISTRY_KEY, true))
                {
                    if (key == null)
                        return false;

                    if (enable)
                    {
                        string exePath = Application.ExecutablePath;
                        key.SetValue(APP_NAME, $"\"{exePath}\"");
                    }
                    else
                    {
                        key.DeleteValue(APP_NAME, false);
                    }
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Cria um atalho na pasta Startup do usuário (método alternativo)
        /// </summary>
        public static bool CreateStartupShortcut()
        {
            try
            {
                string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string shortcutPath = Path.Combine(startupFolder, $"{APP_NAME}.lnk");
                string exePath = Application.ExecutablePath;

                // Usar Windows Script Host para criar atalho
                var wshType = Type.GetTypeFromProgID("WScript.Shell");
                if (wshType == null) return false;

                var shell = Activator.CreateInstance(wshType);
                if (shell == null) return false;

                dynamic? shortcut = shell.GetType().InvokeMember("CreateShortcut", 
                    System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });

                if (shortcut == null) return false;

                shortcut.TargetPath = exePath;
                shortcut.WorkingDirectory = Path.GetDirectoryName(exePath);
                shortcut.Description = "Yamamotto ADK - Integração com fechaduras digitais";
                shortcut.Save();

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Remove o atalho da pasta Startup
        /// </summary>
        public static bool RemoveStartupShortcut()
        {
            try
            {
                string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string shortcutPath = Path.Combine(startupFolder, $"{APP_NAME}.lnk");

                if (File.Exists(shortcutPath))
                {
                    File.Delete(shortcutPath);
                    return true;
                }
                return true; // Já não existe
            }
            catch
            {
                return false;
            }
        }
    }
}
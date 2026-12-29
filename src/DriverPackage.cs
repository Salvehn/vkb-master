using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading;

namespace Rudder
{
    // Optional interactive installation, only from the user's explicit install action.
    // Source: https://github.com/BrunnerInnovation/vJoy/releases/download/v2.2.2.0/vJoySetup_v2.2.2.0_Win10_Win11.exe
    // Authenticode verified with Get-AuthenticodeSignature before packaging: Brunner Elektronik AG.
    public static class DriverPackage
    {
        private const string Installer = "vJoySetup_v2.2.2.0_Win10_Win11.exe";
        private const string Sha256 = "EF569A3105CD301B89580F18F60C66B339E95296ACF2C0DFCAF4B4BBF8AB68FE";

        // Keep the returned process open until it exits. UAC cancellation propagates
        // as a Win32Exception (1223). The caller can inspect ExitCode after exit.
        public static Process Install()
        {
            PreparedInstaller package = new PreparedInstaller();
            Process process = null;
            try
            {
                using (package.Image)
                {
                    process = Process.Start(new ProcessStartInfo
                    {
                        FileName = package.Image.Name,
                        WorkingDirectory = Path.GetDirectoryName(package.Image.Name),
                        UseShellExecute = true
                    });
                    if (process == null) throw new InvalidOperationException(L.T("Не удалось запустить установщик vJoy.","Could not start the vJoy installer."));
                }
                process.Exited += delegate { package.Dispose(); };
                process.EnableRaisingEvents = true;
                return process;
            }
            catch
            {
                if (process != null) process.Dispose();
                package.Dispose();
                throw;
            }
        }

        // Separation allows verification of the embedded payload without ever running it.
        internal sealed class PreparedInstaller : IDisposable
        {
            internal readonly FileStream Image;
            private readonly string folder, path;
            private bool created;

            internal PreparedInstaller()
            {
                folder = Path.Combine(Path.GetTempPath(), "Rudder-vJoy-" + Guid.NewGuid().ToString("N"));
                path = Path.Combine(folder, Installer);
                try
                {
                    using (Stream resource = typeof(DriverPackage).Assembly.GetManifestResourceStream("vjoy.exe"))
                    {
                        if (resource == null) throw new FileNotFoundException(L.T("В сборке отсутствует установщик vJoy.","The vJoy installer is missing."));
                        Directory.CreateDirectory(folder);
                        using (FileStream output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            created = true;
                            resource.CopyTo(output);
                        }
                    }
                    // This read-only handle prevents replacement or modification
                    // between checking the exact bytes on disk and starting setup.
                    Image = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using (SHA256 hash = SHA256.Create())
                    {
                        string actual = BitConverter.ToString(hash.ComputeHash(Image)).Replace("-", "");
                        if (!String.Equals(actual, Sha256, StringComparison.Ordinal))
                            throw new InvalidDataException(L.T("Проверка SHA-256 не пройдена. Установка vJoy отменена.","SHA-256 mismatch. vJoy installation canceled."));
                    }
                    Image.Position = 0;
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                if (Image != null) Image.Dispose();
                if (!created) return;
                // Some antivirus scanners briefly retain a handle after setup exits.
                // Never recursively delete a folder or remove any other files.
                for (int attempt = 0; attempt < 4; ++attempt)
                {
                    try
                    {
                        File.Delete(path);
                        Directory.Delete(folder, false);
                        created = false;
                        break;
                    }
                    catch (DirectoryNotFoundException) { break; }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    if (attempt < 3) Thread.Sleep(150);
                }
            }
        }
    }
}

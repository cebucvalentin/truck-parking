using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ParkingApp.Client
{
    static class Program
    {
        private static readonly List<Process> proceseServicii = new List<Process>();

        /// <summary>
        /// Punctul principal de intrare pentru aplicație.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 1. Pornește serviciile backend și web la startup
            PornesteServiciileSistemului();

            // 2. Curăță și închide serviciile deschise la închiderea aplicației desktop
            Application.ApplicationExit += (s, e) => OpresteServiciileSistemului();

            // 3. Rulează fereastra principală
            Application.Run(new FormMain());
        }

        private static void PornesteServiciileSistemului()
        {
            try
            {
                string caleBase = AppDomain.CurrentDomain.BaseDirectory;
                DirectoryInfo? dirCurrent = new DirectoryInfo(caleBase);

                // Căutăm directorul rădăcină 'parkingapp' urcând în sus din folderul de execuție
                while (dirCurrent != null && !Directory.Exists(Path.Combine(dirCurrent.FullName, "ParkingApp.Api")))
                {
                    dirCurrent = dirCurrent.Parent;
                }

                // Calea de fallback pe structura locală în caz că rulăm din alt folder
                string caleRadaCina = dirCurrent?.FullName ?? Directory.GetCurrentDirectory();

                // Lista căilor către proiectele pe care le lansăm cu dotnet run
                string[] proiecte = new string[]
                {
                    Path.Combine(caleRadaCina, "ParkingApp.Api", "ParkingApp.Api.csproj"),
                    Path.Combine(caleRadaCina, "ParkingApp.Web", "ParkingApp.Web.csproj")
                };

                foreach (var caleProiect in proiecte)
                {
                    if (File.Exists(caleProiect))
                    {
                        ProcessStartInfo startInfo = new ProcessStartInfo
                        {
                            FileName = "dotnet",
                            Arguments = $"run --project \"{caleProiect}\"",
                            WorkingDirectory = Path.GetDirectoryName(caleProiect),
                            UseShellExecute = true,
                            WindowStyle = ProcessWindowStyle.Minimized // Pornește minimizat în taskbar
                        };

                        Process? p = Process.Start(startInfo);
                        if (p != null)
                        {
                            proceseServicii.Add(p);
                        }
                    }
                }

                // Pauză scurtă de 2 secunde pentru a da timp API-ului și Web-ului să deschidă porturile HTTP
                Thread.Sleep(2000);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Eroare la pornire servicii: {ex.Message}");
            }
        }

        private static void OpresteServiciileSistemului()
        {
            foreach (var p in proceseServicii)
            {
                try
                {
                    if (!p.HasExited)
                    {
                        p.Kill(true); // Închide procesul dotnet și toate sub-procesele aferente
                        p.Dispose();
                    }
                }
                catch { }
            }
        }
    }
}
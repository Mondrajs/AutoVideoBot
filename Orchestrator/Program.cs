using System.Diagnostics;

namespace Orchestrator
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Auto Video Bot Orchestrator ===");

            // Determine paths
            // BaseDirectory is usually bin/Debug/netX.X/
            // We need to go up 4 levels to reach the Solution root
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string solutionRoot = Path.GetFullPath(Path.Combine(baseDir, "../../../../"));
            
            string assetsPath = Path.Combine(solutionRoot, "Assets");
            string workerPath = Path.Combine(solutionRoot, "Worker", "worker.py");

            Console.WriteLine($"Solution Root: {solutionRoot}");
            
            if (!Directory.Exists(assetsPath))
            {
                Console.WriteLine($"Error: Assets folder not found at {assetsPath}");
                return;
            }
            if (!File.Exists(workerPath))
            {
                Console.WriteLine($"Error: Worker script not found at {workerPath}");
                return;
            }

            // Scan files
            var images = Directory.GetFiles(assetsPath, "*.*")
                .Where(s => s.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || 
                            s.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) || 
                            s.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var audios = Directory.GetFiles(assetsPath, "*.*")
                .Where(s => s.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || 
                            s.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (images.Count == 0)
            {
                Console.WriteLine("No images found in Assets folder. Please add some .jpg or .png files.");
                return;
            }
            if (audios.Count == 0)
            {
                Console.WriteLine("No audio found in Assets folder. Please add some .mp3 files.");
                return;
            }

            Console.WriteLine($"Found {images.Count} images and {audios.Count} audio files.");

            // User Input
            Console.WriteLine("\n--- Configuration ---");
            
            // Image Selection
            Console.Write($"How many images to use? (Max {images.Count}, default 5): ");
            string countInput = Console.ReadLine();
            int count = int.TryParse(countInput, out int c) ? c : 5;
            if (count > images.Count) count = images.Count;
            if (count < 1) count = 1;

            // Randomly select images
            Random rnd = new Random();
            var selectedImages = images.OrderBy(x => rnd.Next()).Take(count).ToList();
            
            // Audio Selection
            var selectedAudio = audios[rnd.Next(audios.Count)];

            Console.WriteLine("\nSelected Content:");
            foreach (var img in selectedImages) Console.WriteLine($"- {Path.GetFileName(img)}");
            Console.WriteLine($"Audio: {Path.GetFileName(selectedAudio)}");

            // Settings
            Console.Write("\nEnter video duration (seconds) [default 15]: ");
            string durationInput = Console.ReadLine();
            double duration = double.TryParse(durationInput, out double d) ? d : 15.0;

            Console.Write("Enter format (v=vertical 9:16, h=horizontal 16:9) [default v]: ");
            string formatInput = Console.ReadLine();
            string format = (formatInput?.Trim().ToLower() == "h") ? "horizontal" : "vertical";

            string outputPath = Path.Combine(assetsPath, $"output_{DateTime.Now:yyyyMMdd_HHmmss}.mp4");

            // Execution
            Console.WriteLine("\n--- Processing ---");
            Console.WriteLine("Calling Python Worker...");

            var argsBuilder = new System.Text.StringBuilder();
            argsBuilder.Append($"\"{workerPath}\"");
            argsBuilder.Append(" --images");
            foreach (var img in selectedImages) argsBuilder.Append($" \"{img}\"");
            argsBuilder.Append($" --audio \"{selectedAudio}\"");
            argsBuilder.Append($" --output \"{outputPath}\"");
            argsBuilder.Append($" --duration {duration}");
            argsBuilder.Append($" --format {format}");

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = "python"; 
            psi.Arguments = argsBuilder.ToString();
            psi.UseShellExecute = false;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.CreateNoWindow = true;

            try 
            {
                using (Process process = Process.Start(psi))
                {
                    if (process == null)
                    {
                        Console.WriteLine("Failed to start python process.");
                        return;
                    }

                    process.OutputDataReceived += (sender, e) => { if(!string.IsNullOrEmpty(e.Data)) Console.WriteLine($"[Worker] {e.Data}"); };
                    process.ErrorDataReceived += (sender, e) => { if(!string.IsNullOrEmpty(e.Data)) Console.WriteLine($"[Worker Error] {e.Data}"); };

                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    process.WaitForExit();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred: {ex.Message}");
                Console.WriteLine("Make sure 'python' is installed and in your PATH.");
            }

            Console.WriteLine("\nJob Finished.");
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}

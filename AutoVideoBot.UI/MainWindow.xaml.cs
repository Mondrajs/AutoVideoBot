using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace AutoVideoBot.UI;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void BtnAddImages_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog openFileDialog = new OpenFileDialog();
        openFileDialog.Multiselect = true;
        openFileDialog.Filter = "Image files (*.jpg, *.jpeg, *.png)|*.jpg;*.jpeg;*.png|All files (*.*)|*.*";
        if (openFileDialog.ShowDialog() == true)
        {
            foreach (string filename in openFileDialog.FileNames)
            {
                LstImages.Items.Add(filename);
            }
        }
    }

    private void BtnSelectAudio_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog openFileDialog = new OpenFileDialog();
        openFileDialog.Filter = "Audio files (*.mp3, *.wav)|*.mp3;*.wav|All files (*.*)|*.*";
        if (openFileDialog.ShowDialog() == true)
        {
            TxtAudioPath.Text = openFileDialog.FileName;
        }
    }

    private async void BtnCreateVideo_Click(object sender, RoutedEventArgs e)
    {
        if (LstImages.Items.Count == 0)
        {
            MessageBox.Show("Lütfen en az bir resim ekleyin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (string.IsNullOrEmpty(TxtAudioPath.Text))
        {
            MessageBox.Show("Lütfen bir müzik dosyası seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        BtnCreateVideo.IsEnabled = false;
        TxtStatus.Text = "İşleniyor... Lütfen bekleyin.";

        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string workerPath = "";
            string assetsPath = "";
            string executable = "python";
            string argumentsPrefix = "";

            // 1. Check for standalone distribution structure (Worker folder next to exe)
            string localWorkerDir = System.IO.Path.Combine(baseDir, "Worker");
            string localWorkerExe = System.IO.Path.Combine(localWorkerDir, "worker.exe");
            string localWorkerScript = System.IO.Path.Combine(localWorkerDir, "worker.py");

            if (File.Exists(localWorkerExe))
            {
                workerPath = localWorkerExe;
                executable = workerPath; // Run the exe directly
                argumentsPrefix = ""; // No python prefix needed
                assetsPath = System.IO.Path.Combine(baseDir, "Assets");
            }
            else if (File.Exists(localWorkerScript))
            {
                workerPath = localWorkerScript;
                executable = "python";
                argumentsPrefix = $"\"{workerPath}\" ";
                assetsPath = System.IO.Path.Combine(baseDir, "Assets");
            }
            else
            {
                // 2. Fallback to Development structure (../../../../)
                string solutionRoot = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, "../../../../"));
                workerPath = System.IO.Path.Combine(solutionRoot, "Worker", "worker.py");
                assetsPath = System.IO.Path.Combine(solutionRoot, "Assets");
                executable = "python";
                argumentsPrefix = $"\"{workerPath}\" ";
            }
            
            // Ensure Assets folder exists for output
            if (!Directory.Exists(assetsPath)) Directory.CreateDirectory(assetsPath);

            string outputPath = System.IO.Path.Combine(assetsPath, $"output_{DateTime.Now:yyyyMMdd_HHmmss}.mp4");
            double duration = SldDuration.Value;
            string format = ((ComboBoxItem)CmbFormat.SelectedItem).Tag.ToString();

            // Build Arguments
            var argsBuilder = new StringBuilder();
            argsBuilder.Append(argumentsPrefix);
            argsBuilder.Append(" --images");
            foreach (var item in LstImages.Items)
            {
                argsBuilder.Append($" \"{item}\"");
            }
            argsBuilder.Append($" --audio \"{TxtAudioPath.Text}\"");
            argsBuilder.Append($" --output \"{outputPath}\"");
            argsBuilder.Append($" --duration {duration}");
            argsBuilder.Append($" --format {format}");

            // Run Process
            await Task.Run(() =>
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = executable;
                psi.Arguments = argsBuilder.ToString();
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.CreateNoWindow = true;

                using (Process process = Process.Start(psi))
                {
                    process.WaitForExit();
                    // We could read output here if needed
                }
            });

            TxtStatus.Text = "Tamamlandı!";
            MessageBox.Show($"Video başarıyla oluşturuldu:\n{outputPath}", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            TxtStatus.Text = "Hata oluştu.";
            MessageBox.Show($"Bir hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnCreateVideo.IsEnabled = true;
        }
    }
}
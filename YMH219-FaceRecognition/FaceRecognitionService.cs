using OpenCvSharp;
using OpenCvSharp.Face;

namespace YMH219_FaceRecognition;

/// <summary>
/// Yüz örneklerini klasörde saklar, LBPH ile eğitir ve yeni yüzleri tanır.
/// Örnekler: %LocalAppData%\YMH219-FaceRecognition\Samples\KişiAdı\*.png
/// </summary>
public class FaceRecognitionService : IDisposable
{
    public const int FaceSize = 200;
    public const double MaxAcceptedDistance = 85.0;

    private LBPHFaceRecognizer? _recognizer;
    private Dictionary<int, string> _labelNames = new();
    private Dictionary<string, int> _sampleCounts = new();

    public FaceRecognitionService(string? samplesRoot = null)
    {
        SamplesRoot = samplesRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YMH219-FaceRecognition", "Samples");
    }

    public string SamplesRoot { get; }

    /// <summary>En az bir örnekle eğitilmiş model var mı?</summary>
    public bool IsTrained => _recognizer != null && _labelNames.Count > 0;

    /// <summary>Etiketi (kişi adı) kurallara uygun mu kontrol eder.</summary>
    public static bool IsValidLabel(string label, out string errorMessage)
    {
        errorMessage = "";
        if (string.IsNullOrWhiteSpace(label))
        {
            errorMessage = "Etiket (kişi adı) boş olamaz.";
            return false;
        }
        if (label.Trim().Length > 30)
        {
            errorMessage = "Etiket en fazla 30 karakter olabilir.";
            return false;
        }
        if (label.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            errorMessage = "Etiket \\ / : * ? \" < > | gibi karakterler içeremez.";
            return false;
        }
        return true;
    }

    /// <summary>LBPH uzaklığını (küçük = iyi) yaklaşık 0-100 arası bir güven yüzdesine çevirir.</summary>
    public static double ToConfidencePercent(double distance)
    {
        return Math.Clamp(100.0 - distance, 0.0, 100.0);
    }

    /// <summary>Kayıtlı tüm örnekleri okuyup modeli yeniden eğitir.</summary>
    public bool TryTrain(out string errorMessage)
    {
        errorMessage = "";
        var images = new List<Mat>();
        var ids = new List<int>();
        var names = new Dictionary<int, string>();
        var counts = new Dictionary<string, int>();

        try
        {
            if (Directory.Exists(SamplesRoot))
            {
                int nextId = 0;
                var folders = Directory.GetDirectories(SamplesRoot)
                                       .OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase);
                foreach (string folder in folders)
                {
                    int count = 0;
                    foreach (string file in Directory.GetFiles(folder, "*.png"))
                    {
                        Mat image = Cv2.ImDecode(File.ReadAllBytes(file), ImreadModes.Grayscale);
                        if (image.Empty())
                        {
                            image.Dispose();
                            continue;
                        }
                        images.Add(image);
                        ids.Add(nextId);
                        count++;
                    }

                    if (count > 0)
                    {
                        string name = Path.GetFileName(folder);
                        names[nextId] = name;
                        counts[name] = count;
                        nextId++;
                    }
                }
            }

            if (images.Count == 0)
            {
                ResetModel();
                return true;
            }

            var recognizer = LBPHFaceRecognizer.Create();
            recognizer.Train(images, ids);

            _recognizer?.Dispose();
            _recognizer = recognizer;
            _labelNames = names;
            _sampleCounts = counts;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or OpenCVException or OpenCvSharpException)
        {
            errorMessage = $"Eğitim sırasında hata oluştu: {ex.Message}";
            return false;
        }
        finally
        {
            foreach (Mat image in images)
                image.Dispose();
        }
    }

    /// <summary>Karedeki yüzü örnek olarak diske kaydeder ve modeli yeniden eğitir.</summary>
    public bool TryAddSample(string label, Mat frame, Rect area, out string errorMessage)
    {
        label = label.Trim();
        if (!IsValidLabel(label, out errorMessage))
            return false;

        try
        {
            string folder = Path.Combine(SamplesRoot, label);
            Directory.CreateDirectory(folder);

            using var face = PrepareFace(frame, area);
            if (!Cv2.ImEncode(".png", face, out byte[] bytes))
            {
                errorMessage = "Örnek görüntü kaydedilemedi (kodlama hatası).";
                return false;
            }

            string file = Path.Combine(folder, $"ornek-{DateTime.Now:yyyyMMdd-HHmmssfff}.png");
            File.WriteAllBytes(file, bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or OpenCVException or OpenCvSharpException)
        {
            errorMessage = $"Örnek kaydedilemedi: {ex.Message}";
            return false;
        }

        return TryTrain(out errorMessage);
    }

    /// <summary>Verilen yüz bölgesini tanır. Yeterince eşleşirse true ve etiketi döner.</summary>
    public bool TryRecognize(Mat frame, Rect area, out string label, out double distance)
    {
        label = "";
        distance = double.MaxValue;
        if (!IsTrained)
            return false;

        try
        {
            using var face = PrepareFace(frame, area);
            _recognizer!.Predict(face, out int id, out double predictedDistance);
            distance = predictedDistance;

            if (predictedDistance <= MaxAcceptedDistance && _labelNames.TryGetValue(id, out string? name))
            {
                label = name;
                return true;
            }
            return false;
        }
        catch (Exception ex) when (ex is OpenCVException or OpenCvSharpException)
        {
            return false;
        }
    }

    /// <summary>Kayıtlı tüm örnekleri siler.</summary>
    public bool TryClearSamples(out string errorMessage)
    {
        errorMessage = "";
        try
        {
            if (Directory.Exists(SamplesRoot))
                Directory.Delete(SamplesRoot, recursive: true);
            ResetModel();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            errorMessage = $"Örnekler silinemedi: {ex.Message}";
            return false;
        }
    }

    /// <summary>Her etiket için örnek sayısını gösteren kısa özet.</summary>
    public string GetSummary()
    {
        if (_sampleCounts.Count == 0)
            return "Henüz örnek yok. En az 2 farklı etiket ekleyin.";

        return string.Join(Environment.NewLine, _sampleCounts.Select(p => $"{p.Key}: {p.Value} örnek"));
    }

    // Yüzü kırpar, gri yapar, 200x200'e küçültür ve ışığı dengeler.
    // Örnek eklerken ve tanırken aynı işlem uygulanır.
    private static Mat PrepareFace(Mat frame, Rect area)
    {
        using var crop = new Mat(frame, area);
        using var gray = new Mat();
        Cv2.CvtColor(crop, gray, ColorConversionCodes.BGR2GRAY);
        using var resized = new Mat();
        Cv2.Resize(gray, resized, new OpenCvSharp.Size(FaceSize, FaceSize));
        var equalized = new Mat();
        Cv2.EqualizeHist(resized, equalized);
        return equalized;
    }

    private void ResetModel()
    {
        _recognizer?.Dispose();
        _recognizer = null;
        _labelNames = new Dictionary<int, string>();
        _sampleCounts = new Dictionary<string, int>();
    }

    public void Dispose()
    {
        _recognizer?.Dispose();
        _recognizer = null;
    }
}
using OpenCvSharp;

namespace YMH219_FaceRecognition;

/// <summary>Haar Cascade modeli ile görüntüdeki yüzleri bulur.</summary>
public class FaceDetector : IDisposable
{
    public const string ModelFileName = "haarcascade_frontalface_default.xml";

    private CascadeClassifier? _cascade;

    public bool IsLoaded => _cascade != null;

    /// <summary>Model dosyasını yükler. Başarısız olursa errorMessage dolar.</summary>
    public bool TryLoad(out string errorMessage)
    {
        errorMessage = "";
        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, ModelFileName);
            if (!File.Exists(path))
            {
                errorMessage = $"Model dosyası bulunamadı: {ModelFileName}" + Environment.NewLine +
                               $"Beklenen klasör: {AppContext.BaseDirectory}";
                return false;
            }

            var cascade = new CascadeClassifier(GetAsciiSafePath(path));
            if (cascade.Empty())
            {
                cascade.Dispose();
                errorMessage = "Model dosyası yüklenemedi, dosya bozuk olabilir.";
                return false;
            }

            _cascade?.Dispose();
            _cascade = cascade;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OpenCVException
                                       or OpenCvSharpException or DllNotFoundException
                                       or BadImageFormatException or TypeInitializationException)
        {
            errorMessage = $"Model yüklenirken hata oluştu: {ex.Message}";
            return false;
        }
    }

    /// <summary>Renkli (BGR) karedeki tüm yüzlerin dikdörtgenlerini döndürür.</summary>
    public Rect[] Detect(Mat frame)
    {
        if (_cascade == null)
            throw new InvalidOperationException("Yüz algılama modeli yüklenmedi.");

        using var gray = new Mat();
        Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
        using var equalized = new Mat();
        Cv2.EqualizeHist(gray, equalized);

        return _cascade.DetectMultiScale(equalized, 1.1, 5, HaarDetectionTypes.ScaleImage, new OpenCvSharp.Size(60, 60));
    }

    // OpenCV, yolda Türkçe harf (ö, ş, ı...) varsa dosyayı bulamayabilir.
    // Böyle bir durumda modeli ProgramData klasörüne kopyalayıp oradan okuruz.
    private static string GetAsciiSafePath(string path)
    {
        if (path.All(c => c < 128))
            return path;

        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "YMH219-FaceRecognition");
        Directory.CreateDirectory(folder);
        string target = Path.Combine(folder, ModelFileName);
        File.Copy(path, target, overwrite: true);
        return target;
    }

    public void Dispose()
    {
        _cascade?.Dispose();
        _cascade = null;
    }
}
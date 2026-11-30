using OpenCvSharp;

namespace YMH219_FaceRecognition;

/// <summary>Web kamerasını açar, kapatır ve kare okur.</summary>
public class CameraSource : IDisposable
{
    private VideoCapture? _capture;

    public bool IsRunning => _capture != null && _capture.IsOpened();

    /// <summary>Kamerayı açar. Kamera yoksa veya açılamazsa false döner ve errorMessage dolar.</summary>
    public bool TryStart(int cameraIndex, out string errorMessage)
    {
        errorMessage = "";
        if (IsRunning)
            return true;

        try
        {
            var capture = new VideoCapture(cameraIndex, VideoCaptureAPIs.DSHOW);
            if (!capture.IsOpened())
            {
                capture.Dispose();
                capture = new VideoCapture(cameraIndex);
            }

            if (!capture.IsOpened())
            {
                capture.Dispose();
                errorMessage = "Kamera açılamadı. Kameranın bağlı olduğundan, başka bir uygulama tarafından " +
                               "kullanılmadığından ve Windows Ayarlar > Gizlilik ve güvenlik > Kamera bölümünde " +
                               "masaüstü uygulamalarına izin verildiğinden emin olun.";
                return false;
            }

            capture.Set(VideoCaptureProperties.FrameWidth, 640);
            capture.Set(VideoCaptureProperties.FrameHeight, 480);
            _capture = capture;
            return true;
        }
        catch (Exception ex) when (ex is OpenCVException or OpenCvSharpException or DllNotFoundException
                                       or BadImageFormatException or TypeInitializationException)
        {
            errorMessage = $"Kamera başlatılırken hata oluştu: {ex.Message}";
            return false;
        }
    }

    /// <summary>Kameradan bir kare okuyup frame içine yazar. Başarısızsa false döner.</summary>
    public bool TryReadFrame(Mat frame)
    {
        if (_capture == null || !_capture.IsOpened())
            return false;

        try
        {
            return _capture.Read(frame) && !frame.Empty();
        }
        catch (Exception ex) when (ex is OpenCVException or OpenCvSharpException)
        {
            return false;
        }
    }

    public void Stop()
    {
        _capture?.Release();
        _capture?.Dispose();
        _capture = null;
    }

    public void Dispose() => Stop();
}
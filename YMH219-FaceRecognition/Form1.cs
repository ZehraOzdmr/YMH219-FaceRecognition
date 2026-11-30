using OpenCvSharp.Extensions;
using Mat = OpenCvSharp.Mat;

namespace YMH219_FaceRecognition;

public partial class Form1 : Form
{
    private readonly FaceDetector _detector = new();
    private readonly FaceRecognitionService _recognition = new();
    private readonly CameraSource _camera = new();
    private readonly System.Windows.Forms.Timer _timer = new();

    private Mat? _currentFrame;
    private List<FaceInfo> _currentFaces = new();
    private int _failedReads;

    private PictureBox picView = null!;
    private Button btnStartCamera = null!;
    private Button btnStopCamera = null!;
    private Button btnPickImage = null!;
    private Button btnAddSample = null!;
    private Button btnClearSamples = null!;
    private Label lblLabelCaption = null!;
    private TextBox txtLabel = null!;
    private Label lblResult = null!;
    private Label lblSamples = null!;
    private Label lblStatus = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();

        btnStartCamera.Click += (s, e) => StartCamera();
        btnStopCamera.Click += (s, e) => StopCamera();
        btnPickImage.Click += (s, e) => PickImage();
        btnAddSample.Click += (s, e) => AddSample();
        btnClearSamples.Click += (s, e) => ClearSamples();

        _timer.Interval = 40;
        _timer.Tick += (s, e) => ProcessCameraFrame();

        Shown += (s, e) => LoadModelAndSamples();
        FormClosing += (s, e) => Cleanup();

        UpdateUiState();
    }

    private void BuildUi()
    {
        Text = "YMH219 Yüz Algılama ve Tanıma";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(1055, 545);

        picView = new PictureBox
        {
            Location = new Point(15, 15),
            Size = new Size(600, 450),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.Black,
            SizeMode = PictureBoxSizeMode.Zoom
        };

        btnStartCamera = new Button { Text = "Kamerayı Başlat", Location = new Point(635, 15), Size = new Size(195, 40) };
        btnStopCamera = new Button { Text = "Kamerayı Durdur", Location = new Point(840, 15), Size = new Size(195, 40) };
        btnPickImage = new Button { Text = "Görüntü Seç...", Location = new Point(635, 65), Size = new Size(400, 40) };

        lblLabelCaption = new Label
        {
            Text = "Örnek eklemek için kişi adı (etiket):",
            Location = new Point(635, 125),
            AutoSize = true
        };
        txtLabel = new TextBox { Location = new Point(635, 152), Width = 400, MaxLength = 30 };
        btnAddSample = new Button { Text = "Yüzü Örnek Olarak Ekle", Location = new Point(635, 190), Size = new Size(400, 40) };
        btnClearSamples = new Button { Text = "Tüm Örnekleri Sil", Location = new Point(635, 240), Size = new Size(400, 40) };

        lblResult = new Label
        {
            Text = "Henüz yüz yok.",
            Location = new Point(635, 300),
            Size = new Size(400, 80),
            AutoSize = false,
            Font = new Font("Segoe UI", 13f, FontStyle.Bold)
        };
        lblSamples = new Label
        {
            Location = new Point(635, 390),
            Size = new Size(400, 80),
            AutoSize = false,
            ForeColor = Color.DimGray
        };
        lblStatus = new Label
        {
            Location = new Point(15, 480),
            Size = new Size(1020, 50),
            AutoSize = false,
            ForeColor = Color.DimGray
        };

        Controls.AddRange(new Control[]
        {
            picView, btnStartCamera, btnStopCamera, btnPickImage, lblLabelCaption, txtLabel,
            btnAddSample, btnClearSamples, lblResult, lblSamples, lblStatus
        });
    }

    // ---------- Başlangıç ----------

    private void LoadModelAndSamples()
    {
        if (!_detector.TryLoad(out string modelError))
        {
            SetStatus(modelError, true);
            MessageBox.Show(modelError, "Model dosyası hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            UpdateUiState();
            return;
        }

        if (!_recognition.TryTrain(out string trainError))
            SetStatus(trainError, true);
        else
            SetStatus("Model yüklendi. Kamerayı başlatın veya bir görüntü seçin.", false);

        RefreshSampleSummary();
        UpdateUiState();
    }

    // ---------- Kamera ----------

    private void StartCamera()
    {
        bool started;
        string error;
        Cursor = Cursors.WaitCursor;
        try
        {
            started = _camera.TryStart(0, out error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }

        if (!started)
        {
            SetStatus(error, true);
            MessageBox.Show(error, "Kamera hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _failedReads = 0;
        _timer.Start();
        SetStatus("Kamera çalışıyor.", false);
        UpdateUiState();
    }

    private void StopCamera()
    {
        _timer.Stop();
        _camera.Stop();
        SetStatus("Kamera durduruldu.", false);
        UpdateUiState();
    }

    private void ProcessCameraFrame()
    {
        using var frame = new Mat();
        if (!_camera.TryReadFrame(frame))
        {
            // Kamera ilk açıldığında birkaç kare boş gelebilir, bu yüzden hemen durdurmuyoruz.
            _failedReads++;
            if (_failedReads >= 30)
            {
                StopCamera();
                SetStatus("Kameradan görüntü alınamadı, kamera durduruldu.", true);
            }
            return;
        }

        _failedReads = 0;
        ShowFrame(frame);
    }

    // ---------- Görüntü seçme ----------

    private void PickImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Bir görüntü seçin",
            Filter = "Görüntü dosyaları|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar|*.*"
        };
        if (dialog.ShowDialog() != DialogResult.OK)
            return;

        if (_camera.IsRunning)
            StopCamera();

        try
        {
            byte[] bytes = File.ReadAllBytes(dialog.FileName);
            using var image = OpenCvSharp.Cv2.ImDecode(bytes, OpenCvSharp.ImreadModes.Color);
            if (image.Empty())
            {
                SetStatus("Seçilen dosya geçerli bir görüntü değil.", true);
                return;
            }

            using var work = ScaleDown(image, 960);
            ShowFrame(work);
            SetStatus($"Görüntü yüklendi: {Path.GetFileName(dialog.FileName)} - {_currentFaces.Count} yüz bulundu.", false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or OpenCvSharp.OpenCVException or OpenCvSharp.OpenCvSharpException)
        {
            SetStatus($"Görüntü açılamadı: {ex.Message}", true);
        }
    }

    // Büyük fotoğrafları küçültür, yoksa yüz bulma çok yavaşlar.
    private static Mat ScaleDown(Mat source, int maxSide)
    {
        int longest = Math.Max(source.Width, source.Height);
        if (longest <= maxSide)
            return source.Clone();

        double scale = (double)maxSide / longest;
        var result = new Mat();
        OpenCvSharp.Cv2.Resize(source, result, new OpenCvSharp.Size(), scale, scale);
        return result;
    }

    // ---------- Kareyi analiz et ve göster ----------

    private void ShowFrame(Mat frame)
    {
        try
        {
            _currentFaces = AnalyzeFrame(frame);
        }
        catch (Exception ex) when (ex is InvalidOperationException
                                       or OpenCvSharp.OpenCVException or OpenCvSharp.OpenCvSharpException)
        {
            StopCamera();
            SetStatus($"Yüz analizi hatası: {ex.Message}", true);
            return;
        }

        _currentFrame?.Dispose();
        _currentFrame = frame.Clone();

        Bitmap bitmap = BitmapConverter.ToBitmap(frame);
        DrawFaces(bitmap, _currentFaces);
        Image? old = picView.Image;
        picView.Image = bitmap;
        old?.Dispose();

        UpdateResultText();
        UpdateUiState();
    }

    private List<FaceInfo> AnalyzeFrame(Mat frame)
    {
        var list = new List<FaceInfo>();
        foreach (var area in _detector.Detect(frame))
        {
            bool known = _recognition.TryRecognize(frame, area, out string label, out double distance);
            string name = !_recognition.IsTrained ? "Yüz" : (known ? label : "Bilinmiyor");
            list.Add(new FaceInfo(area, name, distance, known));
        }
        return list;
    }

    // Çerçeve ve yazıyı GDI+ ile çiziyoruz, böylece Türkçe harfler (ö, ş, ı) düzgün görünür.
    private static void DrawFaces(Bitmap bitmap, List<FaceInfo> faces)
    {
        using var g = Graphics.FromImage(bitmap);
        using var font = new Font("Segoe UI", 13f, FontStyle.Bold);

        foreach (var face in faces)
        {
            Color color = face.IsRecognized ? Color.LimeGreen
                        : face.Label == "Bilinmiyor" ? Color.Red
                        : Color.DeepSkyBlue;
            using var pen = new Pen(color, 3);
            using var brush = new SolidBrush(color);

            var r = face.Area;
            g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);

            string text = face.IsRecognized
                ? $"{face.Label} (%{FaceRecognitionService.ToConfidencePercent(face.Distance):0})"
                : face.Label;
            SizeF textSize = g.MeasureString(text, font);
            float textY = Math.Max(0, r.Y - textSize.Height - 2);
            g.FillRectangle(Brushes.Black, r.X, textY, textSize.Width, textSize.Height);
            g.DrawString(text, font, brush, r.X, textY);
        }
    }

    // ---------- Örnek ekleme / silme ----------

    private void AddSample()
    {
        if (_currentFrame == null || _currentFaces.Count == 0)
        {
            SetStatus("Önce bir yüz görünmeli (kamerayı başlatın veya yüzlü bir görüntü seçin).", true);
            return;
        }

        FaceInfo target = _currentFaces.OrderByDescending(f => f.Area.Width * f.Area.Height).First();
        if (!_recognition.TryAddSample(txtLabel.Text, _currentFrame, target.Area, out string error))
        {
            SetStatus(error, true);
            return;
        }

        SetStatus($"Örnek eklendi: {txtLabel.Text.Trim()}", false);
        RefreshSampleSummary();
    }

    private void ClearSamples()
    {
        DialogResult answer = MessageBox.Show("Kayıtlı tüm örnekler silinecek. Emin misiniz?", "Onay",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
            return;

        if (!_recognition.TryClearSamples(out string error))
        {
            SetStatus(error, true);
            return;
        }

        SetStatus("Tüm örnekler silindi.", false);
        RefreshSampleSummary();
    }

    // ---------- Arayüz yardımcıları ----------

    private void UpdateResultText()
    {
        if (_currentFaces.Count == 0)
        {
            lblResult.Text = "Yüz bulunamadı.";
            return;
        }

        FaceInfo main = _currentFaces.OrderByDescending(f => f.Area.Width * f.Area.Height).First();
        string countText = _currentFaces.Count > 1 ? $"{_currentFaces.Count} yüz bulundu. " : "";

        if (!_recognition.IsTrained)
            lblResult.Text = countText + "Yüz bulundu. Tanıma için örnek ekleyin.";
        else if (main.IsRecognized)
            lblResult.Text = $"{countText}Tahmin: {main.Label}{Environment.NewLine}" +
                             $"Güven: %{FaceRecognitionService.ToConfidencePercent(main.Distance):0}  (uzaklık: {main.Distance:0.0})";
        else
            lblResult.Text = $"{countText}Tahmin: Bilinmiyor{Environment.NewLine}(uzaklık: {main.Distance:0.0})";
    }

    private void RefreshSampleSummary()
    {
        lblSamples.Text = "Kayıtlı örnekler:" + Environment.NewLine + _recognition.GetSummary();
    }

    private void UpdateUiState()
    {
        bool modelReady = _detector.IsLoaded;
        bool cameraOn = _camera.IsRunning;

        btnStartCamera.Enabled = modelReady && !cameraOn;
        btnStopCamera.Enabled = cameraOn;
        btnPickImage.Enabled = modelReady;
        btnAddSample.Enabled = modelReady && _currentFaces.Count > 0;
        btnClearSamples.Enabled = true;
    }

    private void SetStatus(string text, bool isError)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Color.Firebrick : Color.DimGray;
    }

    private void Cleanup()
    {
        _timer.Stop();
        _timer.Dispose();
        _camera.Dispose();
        _currentFrame?.Dispose();
        _recognition.Dispose();
        _detector.Dispose();
        picView.Image?.Dispose();
    }
}
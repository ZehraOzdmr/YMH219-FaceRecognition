namespace YMH219_FaceRecognition;

/// <summary>Bir karedeki tek bir yüzün sonucu: konumu, etiketi ve tahmin uzaklığı.</summary>
public class FaceInfo
{
    public FaceInfo(OpenCvSharp.Rect area, string label, double distance, bool isRecognized)
    {
        Area = area;
        Label = label;
        Distance = distance;
        IsRecognized = isRecognized;
    }

    /// <summary>Yüzün görüntüdeki dikdörtgeni.</summary>
    public OpenCvSharp.Rect Area { get; }

    /// <summary>Tahmin edilen kişi adı ("Bilinmiyor" olabilir).</summary>
    public string Label { get; }

    /// <summary>LBPH uzaklığı. Küçük olması daha iyi eşleşme demektir.</summary>
    public double Distance { get; }

    /// <summary>Yüz örneklerden biriyle yeterince eşleştiyse true.</summary>
    public bool IsRecognized { get; }
}
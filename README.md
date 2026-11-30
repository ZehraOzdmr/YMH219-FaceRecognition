# YMH219 Yüz Algılama ve Tanıma

Kameradan veya seçilen bir resimden yüz bölgesini bulan ve kayıtlı örneklerle karşılaştırarak kişiyi tahmin eden bir Windows Forms uygulamasıdır. Yüzler dikdörtgenle işaretlenir, tahmin edilen kişi adı ve güven skoru ekranda gösterilir. Bu proje "Nesne Tabanlı Programlama (YMH 219)" dersi OpenCV ek uygulama ödevi için hazırlanmıştır.

## Kullanılan Teknolojiler / NuGet Paketleri

- C# ve .NET (Windows Forms), Visual Studio
- NuGet paketleri: `OpenCvSharp4`, `OpenCvSharp4.runtime.win`, `OpenCvSharp4.Extensions` (4.14.0.20261127)
- Yüz algılama: Haar Cascade modeli `haarcascade_frontalface_default.xml` (OpenCV projesinden alınmıştır: https://github.com/opencv/opencv)
- Yüz tanıma: LBPH (Local Binary Patterns Histograms) yöntemi, `LBPHFaceRecognizer`
- Git ve GitHub

## Kurulum ve Çalıştırma

1. Depoyu indirin: Code > Download ZIP ya da `git clone` ile kopyalayın.
2. Klasördeki `YMH219-FaceRecognition` çözüm dosyasını Visual Studio ile açın. NuGet paketleri ilk açılışta otomatik indirilir (internet gerekir).
3. `F5` tuşuna basarak çalıştırın. Model dosyası projeye dahildir, ayrıca indirmeniz gerekmez.
4. Kamera için Windows Ayarlar > Gizlilik ve güvenlik > Kamera bölümünde "Masaüstü uygulamalarının kameranıza erişmesine izin verin" seçeneği açık olmalıdır.
5. Örnek yüzler, bu bilgisayardaki `%LocalAppData%\YMH219-FaceRecognition\Samples\EtiketAdı` klasörüne kaydedilir. Bu klasör depoda yer almaz.

## Temel Özellikler

- Kamerayı Başlat / Kamerayı Durdur düğmeleri
- Görüntü Seç düğmesi ile bilgisayardaki bir resimden yüz algılama
- Bulunan her yüzün dikdörtgenle işaretlenmesi
- Tahmin edilen etiket (kişi adı), güven yüzdesi ve LBPH uzaklığının gösterilmesi. Uzaklık 85'ten büyükse yüz "Bilinmiyor" olarak işaretlenir.
- "Yüzü Örnek Olarak Ekle" ile yeni örnek kaydetme (her örnek bir etiket altında saklanır, en az 2 farklı etiket gerekir) ve model her eklemede yeniden eğitilir
- Tüm örnekleri silme (onay sorulur)
- Gizlilik modu: yüz bölgesi ekranda pikselleştirilir, tanıma etkilenmez
- Hata yönetimi:
  - Kamera bulunamazsa veya açılamazsa kullanıcıya açıklama gösterilir.
  - Model dosyası eksik veya bozuksa hata mesajı gösterilir ve algılama düğmeleri kapatılır.
  - Geçersiz bir resim seçilirse uyarı verilir.
  - Boş veya geçersiz etiket kabul edilmez.

## Sınıf Yapısı

| Sınıf | Görevi |
|-------|--------|
| `FaceDetector` | Haar Cascade modelini yükler ve karedeki yüzlerin dikdörtgenlerini bulur. |
| `FaceRecognitionService` | Örnekleri klasörde saklar, LBPH modelini eğitir ve yüzü tanır. |
| `CameraSource` | Web kamerasını açar, kapatır ve kare okur. |
| `FaceInfo` | Bir yüzün konumunu, etiketini ve uzaklığını tutan veri sınıfı. |
| `Form1` | Arayüz. Kamera karelerini Timer ile okur, sonucu PictureBox'ta gösterir. |

## Ekran Görüntüleri

Birinci örnek yüz tanındı:

<img width="1063" height="582" alt="Ekran görüntüsü 2026-11-30 222239" src="https://github.com/user-attachments/assets/d8391f96-d0d8-40af-9e1a-e1a721558e03" />


İkinci örnek yüz tanındı:

<img width="1052" height="582" alt="Ekran görüntüsü 2026-11-30 222255" src="https://github.com/user-attachments/assets/ac579935-cd76-4568-ab42-bcc7f4a4e39e" />


Ekran görüntülerindeki yüzler gerçek kişilere ait değildir, yapay zekâ ile üretilmiştir (kaynak: https://thispersondoesnotexist.com).

## Bilinen Sınırlamalar ve Geliştirme Notları

- Haar Cascade yalnızca karşıdan bakan yüzleri iyi bulur, yan dönmüş yüzlerde başarısızdır.
- LBPH ışık ve poz değişikliğinden etkilenir. Daha iyi sonuç için her etiket için farklı ışık ve açılarda birkaç örnek eklemek gerekir.
- Ekran görüntülerinde test edilen resimler aynı zamanda örnek olarak eklendiği için güven değeri yüksek çıkar. Bu, basit bir tanıma gösterimidir.
- Uzaklık eşiği (85) sabittir, arayüzden değiştirilemez.
- Yalnızca bilgisayardaki ilk kamera (0 numaralı kamera) kullanılır.
- Geliştirme fikirleri: eşiği arayüzden ayarlamak, algılanan yüzleri ayrı klasöre kaydetmek, daha güçlü bir yüz algılama modeli kullanmak.

## Gizlilik ve Kapsam

Uygulama yalnızca ders kapsamında, yerel ve gönüllü (ya da yapay zekâ ile üretilmiş) örneklerle kullanılmak üzere yazılmıştır. Örnek görüntüler bu bilgisayardan dışarı gönderilmez.

## Öğrenci Bilgileri

- Ad Soyad: Zehra Özdemir
- Öğrenci No: 250541082
- Ders: Nesne Tabanlı Programlama (YMH 219)
- GitHub: https://github.com/250541082-Zehra# YMH219-FaceRecognition

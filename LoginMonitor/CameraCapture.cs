using System.IO;
using System.Threading.Tasks;
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace LoginMonitor;

/// <summary>
/// Handles camera capture operations.
/// </summary>
public class CameraCapture
{
    private MediaCapture? _mediaCapture;

    /// <summary>
    /// Initializes the camera for capture.
    /// </summary>
    public async Task<bool> InitializeAsync()
    {
        try
        {
            _mediaCapture = new MediaCapture();
            await _mediaCapture.InitializeAsync();
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to initialize camera: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Captures a photo and saves it to the specified path.
    /// </summary>
    public async Task<bool> CapturePhotoAsync(string filePath)
    {
        if (_mediaCapture == null) return false;

        try
        {
            var imageEncodingProperties = ImageEncodingProperties.CreateJpeg();
            var stream = new InMemoryRandomAccessStream();

            await _mediaCapture.CapturePhotoToStreamAsync(imageEncodingProperties, stream);

            using var fileStream = File.OpenWrite(filePath);
            stream.Seek(0);
            await stream.AsStreamForRead().CopyToAsync(fileStream);

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to capture photo: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Disposes the camera resources.
    /// </summary>
    public void Dispose()
    {
        _mediaCapture?.Dispose();
        _mediaCapture = null;
    }
}

using NAudio.Wave;
using Microsoft.Playwright;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Azure.Storage.Blobs;

namespace TeamsAutoJoin.Infrastructure.Services;

public class AudioRecordingService
{
  private WaveInEvent? _waveIn;
  private WaveFileWriter? _writer;
  private string _outputFile = "";

  private readonly ILogger<AudioRecordingService> _logger;
  private readonly string _connectionString;
  private readonly string _containerName;

  public AudioRecordingService(
      IConfiguration config,
      ILogger<AudioRecordingService> logger)
  {
    _logger = logger;
    _connectionString = config["AzureStorage:ConnectionString"]!;
    _containerName = config["AzureStorage:ContainerName"] ?? "recordings";
  }

  public async Task StartWhenMeetingIsReady(IPage page)
  {
    _logger.LogInformation(">>> Esperando que la reunión esté lista...");
    try
    {
      await page.WaitForSelectorAsync(
          "button:has-text('Leave'), button:has-text('Salir')",
          new() { Timeout = 60000 });

      _logger.LogInformation(">>> Confirmado: dentro de la reunión");
      StartRecording();
      await MonitorMeeting(page);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> No se pudo detectar entrada a la reunión");
    }
  }

  private void StartRecording()
  {
    _logger.LogInformation(">>> Buscando dispositivo de audio...");

    // Intentar WASAPI loopback primero (captura audio del sistema, no micrófono)
    try
    {
      var enumerator = new NAudio.CoreAudioApi.MMDeviceEnumerator();
      var wasapiDevice = enumerator.GetDefaultAudioEndpoint(
          NAudio.CoreAudioApi.DataFlow.Render,
          NAudio.CoreAudioApi.Role.Multimedia);

      var folder = Path.Combine(Directory.GetCurrentDirectory(), "Recordings");
      Directory.CreateDirectory(folder);
      _outputFile = Path.Combine(folder,
          $"meeting_{DateTime.Now:yyyyMMdd_HHmmss}.wav");

      var capture = new NAudio.Wave.WasapiLoopbackCapture(wasapiDevice);
      _writer = new WaveFileWriter(_outputFile, capture.WaveFormat);

      capture.DataAvailable += (s, e) =>
      {
        _writer?.Write(e.Buffer, 0, e.BytesRecorded);
      };

      capture.RecordingStopped += (s, e) =>
      {
        _writer?.Dispose();
        _writer = null;
        capture.Dispose();
        _logger.LogInformation(">>> Grabación WASAPI detenida");
      };

      capture.StartRecording();
      _waveIn = null; // no usamos WaveInEvent en este modo

      // Guardar referencia para poder detenerla
      _wasapiCapture = capture;

      _logger.LogInformation(">>> Grabando con WASAPI loopback (audio del sistema)");
      _logger.LogInformation(">>> Archivo: {File}", _outputFile);
      return;
    }
    catch (Exception ex)
    {
      _logger.LogWarning(">>> WASAPI loopback no disponible: {M}, usando micrófono", ex.Message);
    }

    // Fallback: buscar VB-Audio o Stereo Mix
    int deviceIndex = 0;
    string selectedDevice = WaveInEvent.GetCapabilities(0).ProductName;

    for (int i = 0; i < WaveInEvent.DeviceCount; i++)
    {
      var name = WaveInEvent.GetCapabilities(i).ProductName;
      _logger.LogInformation(">>> Dispositivo {I}: {Name}", i, name);

      if (name.Contains("CABLE", StringComparison.OrdinalIgnoreCase) ||
          name.Contains("Stereo Mix", StringComparison.OrdinalIgnoreCase) ||
          name.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase))
      {
        deviceIndex = i;
        selectedDevice = name;
        break;
      }
    }

    _logger.LogInformation(">>> Usando: {D}", selectedDevice);

    var folder2 = Path.Combine(Directory.GetCurrentDirectory(), "Recordings");
    Directory.CreateDirectory(folder2);
    _outputFile = Path.Combine(folder2,
        $"meeting_{DateTime.Now:yyyyMMdd_HHmmss}.wav");

    _waveIn = new WaveInEvent
    {
      DeviceNumber = deviceIndex,
      WaveFormat = new WaveFormat(16000, 1)
    };

    _writer = new WaveFileWriter(_outputFile, _waveIn.WaveFormat);

    _waveIn.DataAvailable += (s, e) =>
    {
      _writer?.Write(e.Buffer, 0, e.BytesRecorded);
    };

    _waveIn.RecordingStopped += (s, e) =>
    {
      _writer?.Dispose();
      _writer = null;
      _logger.LogInformation(">>> Grabación detenida");
    };

    _waveIn.StartRecording();
    _logger.LogInformation(">>> Grabando en: {File}", _outputFile);
  }

  private async Task MonitorMeeting(IPage page)
  {
    _logger.LogInformation(">>> Monitoreando reunión...");

    while (true)
    {
      try
      {
        var leave = await page.QuerySelectorAsync(
            "button:has-text('Leave'), button:has-text('Salir')");

        if (leave == null)
        {
          _logger.LogInformation(">>> Reunión terminada");
          break;
        }

        await Task.Delay(5000);
      }
      catch
      {
        break;
      }
    }

    await StopAndUploadAsync();
  }

  private WasapiLoopbackCapture? _wasapiCapture;

  private async Task StopAndUploadAsync()
  {
    try
    {
      _logger.LogInformation(">>> Deteniendo grabación...");

      if (_wasapiCapture != null)
      {
        _wasapiCapture.StopRecording();
        _wasapiCapture = null;
      }
      else
      {
        _waveIn?.StopRecording();
        _waveIn?.Dispose();
        _waveIn = null;
      }

      await Task.Delay(1000);

      _logger.LogInformation(">>> Archivo guardado: {File}", _outputFile);

      if (!string.IsNullOrEmpty(_connectionString) && File.Exists(_outputFile))
        await UploadToAzureAsync(_outputFile);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> Error al detener: {Message}", ex.Message);
    }
  }

  private async Task UploadToAzureAsync(string filePath)
  {
    try
    {
      _logger.LogInformation(">>> Subiendo a Azure Blob Storage...");

      var blobServiceClient = new BlobServiceClient(_connectionString);
      var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);

      await containerClient.CreateIfNotExistsAsync();

      var fileName = Path.GetFileName(filePath);
      var blobClient = containerClient.GetBlobClient(fileName);

      // Abrir y cerrar el stream explícitamente antes de eliminar
      using (var stream = File.OpenRead(filePath))
      {
        await blobClient.UploadAsync(stream, overwrite: true);
      }

      _logger.LogInformation(">>> Subido exitosamente: {Name}", fileName);

      // Esperar un momento y luego eliminar
      await Task.Delay(500);
      File.Delete(filePath);
      _logger.LogInformation(">>> Archivo local eliminado");
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> Error al subir a Azure: {Message}", ex.Message);
    }
  }
}

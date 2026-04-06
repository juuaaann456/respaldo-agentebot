using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace TeamsAutoJoin.Infrastructure.Services;

public class TranscriptionService
{
  private readonly ILogger<TranscriptionService> _logger;
  private readonly string _speechKey;
  private readonly string _speechRegion;

  private SpeechRecognizer? _recognizer;
  private PushAudioInputStream? _pushStream;
  private readonly ConcurrentQueue<string> _transcriptions = new();
  private bool _isRunning = false;
  private string _outputFile = "";

  public TranscriptionService(
      IConfiguration config,
      ILogger<TranscriptionService> logger)
  {
    _logger = logger;
    _speechKey = config["AzureSpeech:Key"]!;
    _speechRegion = config["AzureSpeech:Region"]!;
  }

  public async Task StartAsync(string meetingName)
  {
    try
    {
      _logger.LogInformation(">>> Iniciando transcripción...");

      var folder = Path.Combine(Directory.GetCurrentDirectory(), "Transcriptions");
      Directory.CreateDirectory(folder);
      _outputFile = Path.Combine(folder,
          $"transcription_{meetingName}_{DateTime.Now:yyyyMMdd_HHmmss}.txt");

      var config = SpeechConfig.FromSubscription(_speechKey, _speechRegion);
      config.SpeechRecognitionLanguage = "es-MX";
      config.EnableDictation();

      _pushStream = AudioInputStream.CreatePushStream(
          AudioStreamFormat.GetWaveFormatPCM(16000, 16, 1));

      var audioConfig = AudioConfig.FromStreamInput(_pushStream);
      _recognizer = new SpeechRecognizer(config, audioConfig);

      _recognizer.Recognized += (s, e) =>
      {
        if (e.Result.Reason == ResultReason.RecognizedSpeech &&
                  !string.IsNullOrWhiteSpace(e.Result.Text))
        {
          var line = $"[{DateTime.Now:HH:mm:ss}] {e.Result.Text}";
          _logger.LogInformation(">>> Transcripción: {Text}", line);
          _transcriptions.Enqueue(line);
          File.AppendAllText(_outputFile, line + Environment.NewLine);
        }
      };

      _recognizer.Canceled += (s, e) =>
      {
        _logger.LogWarning(">>> Transcripción cancelada: {Reason}", e.Reason);
      };

      await _recognizer.StartContinuousRecognitionAsync();
      _isRunning = true;
      _logger.LogInformation(">>> Transcripción iniciada: {File}", _outputFile);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> Error iniciando transcripción");
      throw;
    }
  }

  public void PushAudio(byte[] audioData)
  {
    if (_isRunning && _pushStream != null)
    {
      _pushStream.Write(audioData);
    }
  }

  public async Task StopAsync()
  {
    try
    {
      if (_recognizer != null && _isRunning)
      {
        _logger.LogInformation(">>> Deteniendo transcripción...");
        await _recognizer.StopContinuousRecognitionAsync();
        _pushStream?.Close();
        _recognizer.Dispose();
        _isRunning = false;
        _logger.LogInformation(">>> Transcripción guardada: {File}", _outputFile);
      }
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> Error deteniendo transcripción");
    }
  }

  public List<string> GetTranscriptions() => _transcriptions.ToList();
  public string GetOutputFile() => _outputFile;
}

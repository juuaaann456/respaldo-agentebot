using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using TeamsAutoJoin.Infrastructure.Services;

namespace TeamsAutoJoin.Api.Controllers;

[ApiController]
[Route("api/audio")]
public class AudioStreamController : ControllerBase
{
  private readonly TranscriptionService _transcriptionService;
  private readonly ILogger<AudioStreamController> _logger;

  public AudioStreamController(
      TranscriptionService transcriptionService,
      ILogger<AudioStreamController> logger)
  {
    _transcriptionService = transcriptionService;
    _logger = logger;
  }

  [HttpPost("chunk")]
  public IActionResult ReceiveAudioChunk([FromBody] AudioChunkRequest request)
  {
    try
    {
      if (request.AudioData != null && request.AudioData.Length > 0)
      {
        var audioBytes = Convert.FromBase64String(request.AudioData);
        _transcriptionService.PushAudio(audioBytes);
      }
      return Ok();
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> Error recibiendo chunk de audio");
      return StatusCode(500);
    }
  }

  [HttpPost("start")]
  public async Task<IActionResult> StartTranscription([FromBody] StartRequest request)
  {
    await _transcriptionService.StartAsync(request.MeetingName ?? "meeting");
    return Ok();
  }

  [HttpPost("stop")]
  public async Task<IActionResult> StopTranscription()
  {
    await _transcriptionService.StopAsync();
    return Ok(new { file = _transcriptionService.GetOutputFile() });
  }
}

public class AudioChunkRequest
{
  public string? AudioData { get; set; }
}

public class StartRequest
{
  public string? MeetingName { get; set; }
}

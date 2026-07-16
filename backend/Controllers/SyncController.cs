using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using POSModern.Api.Services;

namespace POSModern.Api.Controllers;

// NOTE: legacy LocalDB→server sync. Superseded by the PWA/cloud model (EPIC 2, Phase 3).
// Locked to platform admin so it can't run cross-tenant in the multi-tenant build.
[ApiController]
[Authorize(Policy = "PlatformAdmin")]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
    private readonly SyncService _sync;
    public SyncController(SyncService sync) => _sync = sync;

    [HttpGet("status")]
    public async Task<SyncStatusDto> Status() => await _sync.GetStatusAsync();

    [HttpPost("push")]
    public async Task<ActionResult<SyncResultDto>> Push()
    {
        var result = await _sync.PushAsync();
        return result.Success ? Ok(result) : StatusCode(502, result);
    }
}

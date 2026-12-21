using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Miyar.Application.Common;
using Miyar.Application.Users;

namespace Miyar.Api.Controllers;

/// <summary>Account management. Every action here is admin-only.</summary>
[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly UserService _service;

    public UsersController(UserService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<UserDto>>> GetAll(
        [FromQuery] int? departmentId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(await _service.ListAsync(departmentId, search, page, pageSize, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await _service.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var created = await _service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, UpdateUserRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.UpdateAsync(id, request, cancellationToken));

    /// <summary>One person's own record: profile and every complaint against them.</summary>
    [HttpGet("{id:int}/profile")]
    public async Task<ActionResult<UserProfileDto>> Profile(int id, CancellationToken cancellationToken) =>
        Ok(await _service.GetProfileAsync(id, cancellationToken));

    [HttpPost("{id:int}/complaints")]
    public async Task<ActionResult<ComplaintDto>> AddComplaint(int id, CreateComplaintRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.AddComplaintAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/complaints/{complaintId:int}/resolve")]
    public async Task<ActionResult<ComplaintDto>> ResolveComplaint(
        int id, int complaintId, ResolveComplaintRequest request, CancellationToken cancellationToken) =>
        Ok(await _service.ResolveComplaintAsync(id, complaintId, request, cancellationToken));

    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _service.ResetPasswordAsync(id, request, cancellationToken);
        return NoContent();
    }
}

using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Apps.Konnet.Features.LiveLocation;
using DoWhatta.API.Product.Apps.Konnet.Features.PartnerTasks;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.DTO.Features.PartnerTasks.Models;
using DoWhatta.Platform.Entities;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class PartnerTaskController(IMediator mediator, IKonnetHomeService home, IPartnerTaskRepository tasks, IFieldPartnerRepository partners, ILiveLocationService live) : ControllerBase
    {
        /// <summary>Allowed task statuses, as the Add Task page lists them.</summary>
        public static readonly string[] Statuses = { "Pending", "In Progress", "Check-in", "Completed" };
        [HttpGet("GetAll")]
        public async Task<List<PartnerTaskResponse>> GetAll() =>
            await mediator.Send(new FindAllPartnerTaskQuery());

        [HttpPost]
        public async Task<ActionResult<PartnerTaskResponse>> Create([FromBody] AddPartnerTaskRequest request, CancellationToken ct)
        {
            // Only an Admin gives out tasks (the Add Task page is Admin's). A field partner moves their own task on with PATCH {id}/status.
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can add a task.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            if (EndsBeforeStart(request) is { } badTimes) return badTimes;
            if (await NotApproved(request.FieldPartnerId, ct) is { } refused) return refused;
            return await mediator.Send(new AddPartnerTaskCommand(request), ct);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<PartnerTaskResponse>> Update(int id, [FromBody] AddPartnerTaskRequest request, CancellationToken ct)
        {
            // Only an Admin rewrites or reassigns a task. A field partner moves their own task on with PATCH {id}/status.
            if (!KonnetCaller.From(User).IsAdmin)
                return Problem("Only an Admin can change a task.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            if (EndsBeforeStart(request) is { } badTimes) return badTimes;
            if (await NotApproved(request.FieldPartnerId, ct) is { } refused) return refused;
            request.Id = id;
            return await mediator.Send(new UpdatePartnerTaskCommand(request), ct);
        }

        /// <summary>The end of a task must be after its start (when both are given).</summary>
        private ActionResult? EndsBeforeStart(AddPartnerTaskRequest request)
        {
            if (request.StartTime is not { } start || request.EndTime is not { } end || end > start) return null;
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
                { [nameof(AddPartnerTaskRequest.EndTime)] = ["End time must be after the start time"] })
                { Status = StatusCodes.Status400BadRequest, Title = "One or more validation errors occurred." });
        }

        /// <summary>A task can be given only to an approved field partner of this organization.</summary>
        private async Task<ActionResult?> NotApproved(int fieldPartnerId, CancellationToken ct)
        {
            var partner = (await partners.FindAllAsync(p => p.Id == fieldPartnerId && !p.IsDeleted, ct)).FirstOrDefault();
            if (partner is not null && partner.ApprovalStatus == ApprovalStatuses.Approved) return null;
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
                { [nameof(AddPartnerTaskRequest.FieldPartnerId)] = ["Choose an approved field partner"] })
                { Status = StatusCodes.Status400BadRequest, Title = "One or more validation errors occurred." });
        }

        /// <summary>The signed-in field partner's own tasks (found by the mobile number in the token).</summary>
        [HttpGet("mine")]
        public async Task<ActionResult<List<HomeTask>>> GetMine(CancellationToken ct)
        {
            var caller = KonnetCaller.From(User);
            if (caller.Mobile is null) return Problem("Sign in with your mobile number (OTP) first.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            return await home.MyTasks(caller, ct);
        }

        /// <summary>
        /// One task, in the shape of a "mine" row. 404 when it does not exist; 403 when a non-admin asks for another
        /// field partner's task (same rule as the status change).
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<HomeTask>> GetById(int id, CancellationToken ct)
        {
            var task = await tasks.FindByIdAsync(id, ct);
            if (task is null) return NotFound();

            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                var partner = await home.FindFieldPartner(caller, ct);
                if (partner is null || partner.Id != task.FieldPartnerId)
                    return Problem("You can see only your own tasks.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            }
            var row = (await home.MyTasksFor(task.FieldPartnerId, ct)).FirstOrDefault(t => t.Id == task.Id);
            return row is null ? NotFound() : row;
        }

        /// <summary>
        /// Moves a task on (Pending, In Progress, Check-in, Completed), optionally with notes. A field partner may change
        /// only their own tasks; Admin may change any.
        /// </summary>
        [HttpPatch("{id:int}/status")]
        public async Task<ActionResult<HomeTask>> SetStatus(int id, [FromBody] PartnerTaskStatusRequest request, CancellationToken ct)
        {
            var status = Statuses.FirstOrDefault(s => string.Equals(s, request.Status?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (status is null)
                return Problem($"Status must be one of: {string.Join(", ", Statuses)}.", statusCode: StatusCodes.Status400BadRequest, title: "Bad Request");

            var task = await tasks.FindByIdAsync(id, ct);
            if (task is null) return NotFound();

            var caller = KonnetCaller.From(User);
            if (!caller.IsAdmin)
            {
                var partner = await home.FindFieldPartner(caller, ct);
                if (partner is null || partner.Id != task.FieldPartnerId)
                    return Problem("You can change only your own tasks.", statusCode: StatusCodes.Status403Forbidden, title: "Forbidden");
            }

            task.Status = status;
            if (request.Notes is not null) task.Notes = request.Notes;
            task = await tasks.UpdateAsync(task, ct);
            await live.ForgetIfIdle(task.FieldPartnerId, DateTime.UtcNow, ct);   // a finished task ends location sharing
            return (await home.MyTasksFor(task.FieldPartnerId, ct)).First(t => t.Id == task.Id);
        }
    }

    public sealed class PartnerTaskStatusRequest
    {
        public string? Status { get; set; }
        /// <summary>Optional; replaces the task's notes when sent.</summary>
        public string? Notes { get; set; }
    }
}

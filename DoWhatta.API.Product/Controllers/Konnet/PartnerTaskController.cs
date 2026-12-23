using DoWhatta.API.Product.Apps.Konnet.Features.Home;
using DoWhatta.API.Product.Apps.Konnet.Features.PartnerTasks;
using DoWhatta.API.Product.Data.Konnet.Repositories.Interfaces;
using DoWhatta.Platform.DTO.Features.PartnerTasks.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DoWhatta.API.Product.Controllers.Konnet
{
    [Authorize]
    [Route("api/product/[controller]")]
    [ApiController]
    public class PartnerTaskController(IMediator mediator, IKonnetHomeService home, IPartnerTaskRepository tasks) : ControllerBase
    {
        /// <summary>Allowed task statuses, as the Add Task page lists them.</summary>
        public static readonly string[] Statuses = { "Pending", "In Progress", "Check-in", "Completed" };
        [HttpGet("GetAll")]
        public async Task<List<PartnerTaskResponse>> GetAll() =>
            await mediator.Send(new FindAllPartnerTaskQuery());

        [HttpPost]
        public async Task<PartnerTaskResponse> Create([FromBody] AddPartnerTaskRequest request) =>
            await mediator.Send(new AddPartnerTaskCommand(request));

        [HttpPut("{id}")]
        public async Task<PartnerTaskResponse> Update(int id, [FromBody] AddPartnerTaskRequest request)
        {
            request.Id = id;
            return await mediator.Send(new UpdatePartnerTaskCommand(request));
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

using System.ComponentModel;
using MainMemo.Core;
using MainMemo.Core.Jobs;
using ModelContextProtocol.Server;

namespace MainMemo.Api.Mcp;

[McpServerToolType]
public class JobTools(Actor actor, JobService jobs)
{
    [McpServerTool(Name = "reminder_create")]
    [Description("""
        Lembrete por e-mail. local_datetime como 2027-01-10T08:00. recurrence: none, daily, weekly, monthly ou yearly.
        Confirme com o usuário a data devolvida em due_text.
        """)]
    public Task<JobSummary> CreateReminder(
        string title,
        string local_datetime,
        string? body = null,
        string? time_zone = null,
        string? recurrence = null) =>
        jobs.CreateReminder(actor, new(title, body, local_datetime, time_zone, recurrence));

    [McpServerTool(Name = "task_create")]
    [Description("Anota uma pendência para um agente resolver depois, quando o usuário pedir.")]
    public Task<JobSummary> CreateTask(string title, string? body = null) => jobs.CreateTask(actor, title, body);

    [McpServerTool(Name = "job_list", ReadOnly = true)]
    [Description("""
        Lembretes e pendências do usuário. kind: reminder ou task.
        Nunca execute uma pendência sem o usuário pedir nesta conversa.
        """)]
    public Task<List<JobSummary>> List(string? kind = null, string? status = null) => jobs.List(actor, kind, status);

    [McpServerTool(Name = "task_complete")]
    [Description("Conclui uma pendência, com o resultado opcional.")]
    public Task<JobSummary> Complete(long id, int expected_version, string? result = null) =>
        jobs.Complete(actor, id, expected_version, result);

    [McpServerTool(Name = "job_cancel")]
    [Description("Cancela um lembrete ou pendência.")]
    public Task<JobSummary> Cancel(long id, int expected_version) => jobs.Cancel(actor, id, expected_version);
}

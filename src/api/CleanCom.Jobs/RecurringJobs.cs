using CleanCom.Domain.Time;
using Hangfire;
using Hangfire.Common;
using Microsoft.Extensions.Hosting;

namespace CleanCom.Jobs;

/// <summary>
/// A recurring job: its id in Hangfire, what the office sees, when it runs (Mexico City time: every day at RunAt, or
/// every EveryMinutes minutes when set) and the class whose <c>RunAsync(CancellationToken)</c> runs.
/// </summary>
public sealed record RecurringJobDefinition(string Id, string Name, string Description, TimeOnly RunAt, bool RunOnStart, Type JobType, int? EveryMinutes = null)
{
    public string Schedule => EveryMinutes is { } minutes ? $"Cada {minutes} minutos" : $"Todos los días a las {RunAt:HH\\:mm}";

    public string Cron => EveryMinutes is { } minutes ? $"*/{minutes} * * * *" : Hangfire.Cron.Daily(RunAt.Hour, RunAt.Minute);

    /// <summary>The call Hangfire stores; it replaces the token with the server's.</summary>
    public Job Call() => new(JobType, JobType.GetMethod("RunAsync")!, CancellationToken.None);
}

public static class RecurringJobs
{
    public const string CrmStatus = "estatus-crm";
    public const string ParadasFijas = "paradas-fijas";
    public const string AvisosFlota = "avisos-flota";
    public const string Kpis = "kpis";
    public const string RevisarTurnos = "revisar-turnos";
    public const string ResumenFlota = "resumen-flota";
    public const string OptimizarRutas = "optimizar-rutas";

    /// <summary>The nightly ones in the order they run, then the ones that run all day. All but the KPIs also run when the API starts.</summary>
    public static readonly IReadOnlyList<RecurringJobDefinition> All =
    [
        new(CrmStatus, "Estatus del CRM", "Calcula el estatus de cada invitado para el día que empieza.", new(0, 5), true, typeof(CrmStatusJob)),
        new(ParadasFijas, "Paradas fijas", "Genera las paradas fijas de los próximos días.", new(0, 15), true, typeof(ParadasFijasJob)),
        new(AvisosFlota, "Avisos de flota", "Manda a la campana los vencimientos, pagos y servicios de las unidades que avisan hoy.", new(0, 30), true, typeof(AvisosFlotaJob)),
        new(Kpis, "KPIs", "Calcula y guarda los KPIs de la semana, el mes y el trimestre abiertos. Al cerrar cada periodo, avisa por correo al responsable de cada indicador que cerró en rojo.", new(1, 0), false, typeof(KpisJob)),
        new(RevisarTurnos, "Revisar turnos", "Avisa por correo y en la campana cuando un chofer no hizo su checklist de inicio o de cierre de turno, o le faltan fotos.", default, true, typeof(ShiftChecklistJob), EveryMinutes: 5),
        new(ResumenFlota, "Resumen de flota", "Manda por correo, el día y a la hora de Flota.ResumenDia y Flota.ResumenHora, lo que ya venció o vence pronto en las unidades. Revisa cada 15 minutos si ya toca; sale una vez ese día.", default, true, typeof(FleetSummaryJob), EveryMinutes: 15),
        new(OptimizarRutas, "Optimizar rutas", "Reacomoda sola cada ruta que aún no inicia cuando le agregan o quitan paradas, y a la hora de Ruta.OptimizacionHora optimiza las del día y avisa en la campana. Con el turno iniciado solo sugiere a Logística un nuevo orden (paradas nuevas o canceladas, o retraso del chofer).", default, true, typeof(RutaAutoOptimizeJob), EveryMinutes: 2),
    ];

    public static RecurringJobDefinition? Find(string id) => All.FirstOrDefault(j => j.Id == id);
}

/// <summary>
/// On start: registers (or updates) the nightly jobs in Hangfire and queues once the ones that also run on start, as
/// the API did before Hangfire. Only where jobs run (Jobs:Run), never in the integration tests.
/// </summary>
public sealed class RecurringJobsSetup(IRecurringJobManager recurring) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var options = new RecurringJobOptions { TimeZone = BusinessTime.TimeZone };
        foreach (var job in RecurringJobs.All)
        {
            recurring.AddOrUpdate(job.Id, job.Call(), job.Cron, options);
            if (job.RunOnStart)
            {
                // As a run of the recurring job, so Usuarios › Procesos shows it as its last run.
                recurring.Trigger(job.Id);
            }
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

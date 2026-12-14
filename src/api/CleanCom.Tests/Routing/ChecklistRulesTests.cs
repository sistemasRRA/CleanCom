using CleanCom.Domain.Routing;

namespace CleanCom.Tests.Routing;

/// <summary>docs/03-reglas-de-negocio.md, Checklist del turno.</summary>
public class ChecklistRulesTests
{
    private static readonly DateTimeOffset Created = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FilledAt = new(2026, 12, 14, 15, 5, 0, TimeSpan.Zero);

    private static ChecklistItem Item(int id, string name, bool atStart = true, bool atEnd = true, bool active = true, DateTimeOffset? created = null) =>
        new() { Id = id, Name = name, SortOrder = id * 10, AtStart = atStart, AtEnd = atEnd, Active = active, CreatedAt = created ?? Created };

    private static readonly ChecklistItem[] Items =
    [
        Item(1, "Tablero: kilometraje"),
        Item(2, "Estado de las llantas"),
        Item(3, "Selfie con uniforme"),
        Item(4, "Estado de la caja", atEnd: false),
        Item(5, "Punto quitado", active: false),
        Item(6, "Punto nuevo", created: FilledAt.AddMinutes(10)),
    ];

    private static readonly int[] Known = [.. Items.Select(i => i.Id)];

    [Fact]
    public void Required_are_the_active_points_of_the_moment_that_existed_when_filled_in()
    {
        Assert.Equal([1, 2, 3, 4], ChecklistRules.Required(Items, ShiftMoment.Inicio, FilledAt).Select(i => i.Id));
        // "Estado de la caja" is only asked at the start.
        Assert.Equal([1, 2, 3], ChecklistRules.Required(Items, ShiftMoment.Fin, FilledAt).Select(i => i.Id));
    }

    [Fact]
    public void A_complete_checklist_is_valid()
    {
        var required = ChecklistRules.Required(Items, ShiftMoment.Inicio, FilledAt);
        var answers = new[]
        {
            new ChecklistAnswerInput(1, ChecklistResult.Bien, null),
            new ChecklistAnswerInput(2, ChecklistResult.ConProblemas, "Llanta trasera baja"),
            new ChecklistAnswerInput(3, ChecklistResult.Bien, "Uniforme limpio"),
            new ChecklistAnswerInput(4, ChecklistResult.Bien, null),
        };
        Assert.Null(ChecklistRules.Validate(required, Known, answers));
    }

    [Fact]
    public void The_shift_does_not_start_with_points_missing()
    {
        var required = ChecklistRules.Required(Items, ShiftMoment.Inicio, FilledAt);
        var answers = new[] { new ChecklistAnswerInput(1, ChecklistResult.Bien, null), new ChecklistAnswerInput(4, ChecklistResult.Bien, null) };
        Assert.Equal("Completa el checklist: falta Estado de las llantas y Selfie con uniforme.", ChecklistRules.Validate(required, Known, answers));
        Assert.Equal("Completa el checklist: falta Tablero: kilometraje, Estado de las llantas, Selfie con uniforme y Estado de la caja.",
            ChecklistRules.Validate(required, Known, []));
    }

    [Fact]
    public void A_point_with_problems_says_what()
    {
        var required = ChecklistRules.Required(Items, ShiftMoment.Fin, FilledAt);
        var answers = new[]
        {
            new ChecklistAnswerInput(1, ChecklistResult.Bien, null),
            new ChecklistAnswerInput(2, ChecklistResult.ConProblemas, "  "),
            new ChecklistAnswerInput(3, ChecklistResult.Bien, null),
        };
        Assert.Equal("Escribe qué problema tiene Estado de las llantas.", ChecklistRules.Validate(required, Known, answers));
    }

    [Fact]
    public void Repeated_or_unknown_points_are_rejected()
    {
        var required = ChecklistRules.Required(Items, ShiftMoment.Fin, FilledAt);
        Assert.Equal("El checklist trae un punto repetido.", ChecklistRules.Validate(required, Known,
            [new(1, ChecklistResult.Bien, null), new(1, ChecklistResult.Bien, null)]));
        Assert.Equal("El checklist trae un punto que no existe. Actualiza la app.", ChecklistRules.Validate(required, Known,
            [new(99, ChecklistResult.Bien, null)]));
    }

    [Fact]
    public void An_inactive_point_answered_by_an_old_app_is_accepted()
    {
        var required = ChecklistRules.Required(Items, ShiftMoment.Fin, FilledAt);
        var answers = new[]
        {
            new ChecklistAnswerInput(1, ChecklistResult.Bien, null),
            new ChecklistAnswerInput(2, ChecklistResult.Bien, null),
            new ChecklistAnswerInput(3, ChecklistResult.Bien, null),
            new ChecklistAnswerInput(5, ChecklistResult.Bien, null),
        };
        Assert.Null(ChecklistRules.Validate(required, Known, answers));
    }

    [Theory]
    // Departure from the base 9:00 and 20 minutes to gather the evidence: the start is checked at 9:20.
    [InlineData("09:00", 20, "09:20")]
    // Return 18:00 (Ruta.RegresoMaximo): the end is checked at 18:20; on Saturday 14:00 → 14:20.
    [InlineData("18:00", 20, "18:20")]
    [InlineData("14:00", 20, "14:20")]
    public void The_deadline_is_the_reference_plus_the_tolerance(string reference, int tolerance, string expected)
    {
        Assert.Equal(TimeOnly.Parse(expected), ChecklistRules.Deadline(TimeOnly.Parse(reference), tolerance));
    }

    [Fact]
    public void Missing_says_what_the_notice_reports()
    {
        ChecklistAnswerState[] complete = [new(1, "Tablero: kilometraje", true), new(3, "Selfie con uniforme", true)];
        ChecklistAnswerState[] noPhotos = [new(1, "Tablero: kilometraje", false), new(2, "Estado de las llantas", true), new(3, "Selfie con uniforme", false)];

        Assert.Equal("no ha iniciado su turno ni hecho el checklist de inicio", ChecklistRules.Missing(ShiftMoment.Inicio, false, false, []));
        Assert.Equal("no ha cerrado su turno ni hecho el checklist de cierre", ChecklistRules.Missing(ShiftMoment.Fin, false, false, []));
        Assert.Equal("cerró su turno sin checklist de cierre", ChecklistRules.Missing(ShiftMoment.Fin, true, false, []));
        Assert.Equal("oficina cerró su turno; no hizo el checklist de cierre", ChecklistRules.Missing(ShiftMoment.Fin, true, true, []));
        Assert.Equal("faltan fotos del checklist de inicio: Tablero: kilometraje, Selfie con uniforme",
            ChecklistRules.Missing(ShiftMoment.Inicio, true, false, noPhotos));
        Assert.Null(ChecklistRules.Missing(ShiftMoment.Inicio, true, false, complete));
    }

    [Fact]
    public void Recipients_are_split_by_commas_semicolons_or_spaces()
    {
        Assert.Equal(["hola@cleancom.mx", "marketing@7clean.mx", "administracion@7clean.mx"],
            ChecklistRules.Recipients("hola@cleancom.mx, marketing@7clean.mx;administracion@7clean.mx  hola@cleancom.mx"));
        Assert.True(ChecklistRules.IsEmail("luismiguel@ruizripol.mx"));
        Assert.False(ChecklistRules.IsEmail("luismiguel@ruizripol"));
        Assert.False(ChecklistRules.IsEmail("@7clean.mx"));
    }
}

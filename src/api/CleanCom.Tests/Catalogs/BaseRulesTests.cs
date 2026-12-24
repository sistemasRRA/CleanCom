using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Operations;

namespace CleanCom.Tests.Catalogs;

/// <summary>
/// docs/03-reglas-de-negocio.md, Rutas y optimización: the rutas leave from and return to the base of Tiendas y bodegas.
/// </summary>
public class BaseRulesTests
{
    [Theory]
    [InlineData(LugarType.Base, true, true)]
    [InlineData(LugarType.Base, false, false)]
    [InlineData(LugarType.Bodega, true, false)]
    [InlineData(LugarType.Tienda, true, false)]
    public void Only_an_active_lugar_of_type_base_is_the_base(LugarType type, bool active, bool expected) =>
        Assert.Equal(expected, BaseRules.IsBase(type, active));

    [Fact]
    public void Moving_the_base_means_editing_its_address_and_coordinates()
    {
        Assert.Null(BaseRules.Conflict("Leones", wasBase: true, willBeBase: true, otherBase: null));
    }

    [Fact]
    public void The_base_cannot_be_deactivated_or_turned_into_a_tienda()
    {
        var conflict = BaseRules.Conflict("Leones", wasBase: true, willBeBase: false, otherBase: null);

        Assert.Equal("Leones es la base: de ahí salen y ahí regresan las rutas. Para mover la base, cambia su dirección y coordenadas.", conflict);
    }

    [Fact]
    public void A_second_active_base_is_rejected()
    {
        var conflict = BaseRules.Conflict("Leones 2", wasBase: false, willBeBase: true, otherBase: "Leones");

        Assert.StartsWith("Ya hay una base activa: Leones.", conflict);
    }

    [Fact]
    public void Bodegas_and_tiendas_are_saved_freely()
    {
        Assert.Null(BaseRules.Conflict("Bodega EXO", wasBase: false, willBeBase: false, otherBase: "Leones"));
    }

    [Theory]
    [InlineData(SettingKeys.BaseAddress)]
    [InlineData(SettingKeys.BaseLocation)]
    public void The_old_base_settings_are_retired(string key) =>
        Assert.True(SettingCatalog.Find(key)!.Retired);
}

using WhatAreWeEating.Core.Services;

namespace WhatAreWeEating.Tests;

/// <summary>
/// El registro aceptaba direcciones como «x&lt;otro@example.com&gt;»: al enviar el correo se interpreta como
/// «nombre y dirección», y llega a una dirección distinta de la registrada.
/// </summary>
public class CorreoConCaracteresReservadosTests
{
    [Theory]
    [InlineData("x<otro@example.com>")]
    [InlineData("<otro@example.com>")]
    [InlineData("otro@example.com>")]
    [InlineData("a,b@example.com")]
    [InlineData("a;b@example.com")]
    [InlineData("a:b@example.com")]
    [InlineData("\"ana\"@example.com")]
    [InlineData("ana(nota)@example.com")]
    [InlineData("ana@[127.0.0.1].com")]
    [InlineData("ana\\b@example.com")]
    public void IsValid_ConCaracterReservadoDeDirecciones_RechazaElCorreo(string correo)
    {
        // Preparar
        var validador = new EmailValidator();

        // Actuar
        var valido = validador.IsValid(correo);

        // Verificar
        Assert.False(valido);
    }

    [Theory]
    [InlineData("ana.perez+recetas@example.com")]
    [InlineData("o'neil_1-2@sub.example-sitio.do")]
    [InlineData("josé@example.com")]
    public void IsValid_SinCaracteresReservados_AceptaElCorreo(string correo)
    {
        // Preparar
        var validador = new EmailValidator();

        // Actuar
        var valido = validador.IsValid(correo);

        // Verificar
        Assert.True(valido);
    }
}

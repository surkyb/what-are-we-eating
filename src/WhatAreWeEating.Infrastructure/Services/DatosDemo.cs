namespace WhatAreWeEating.Infrastructure.Services;

/// <summary>Contenido de la instalación de demostración. Solo textos y cantidades; las reglas están en el sembrador.</summary>
internal static class DatosDemo
{
    internal sealed record Linea(string Ingrediente, decimal Cantidad);

    internal sealed record Plato(string Nombre, string Categoria, string Descripcion, string Instrucciones, Linea[] Ingredientes);

    // Los nombres de las categorías contienen las palabras con las que las sugerencias por clima reconocen
    // platos calientes («sopa», «caldo») y frescos («ensalada», «jugo», «postre»)
    internal static readonly string[] Categorias = ["Sopas y caldos", "Ensaladas", "Platos fuertes", "Desayunos", "Jugos y postres"];

    internal static readonly (string Nombre, string Unidad)[] Ingredientes =
    [
        ("Aceite", "ml"), ("Aguacate", "unidad"), ("Agua", "ml"), ("Ajo", "diente"), ("Arroz", "g"), ("Azúcar", "g"),
        ("Cebolla", "unidad"), ("Guineo maduro", "unidad"), ("Huevo", "unidad"), ("Leche", "ml"), ("Limón", "unidad"),
        ("Papa", "g"), ("Plátano verde", "unidad"), ("Pollo", "g"), ("Sal", "g"), ("Tomate", "unidad"), ("Zanahoria", "g")
    ];

    internal static readonly Plato[] Platos =
    [
        new("Sopa de pollo", "Sopas y caldos", "Sopa casera con vegetales.",
            "Sofríe el ajo y la cebolla. Agrega el pollo, el agua y la sal, y hierve 20 minutos. Añade la papa y la zanahoria en trozos y cocina hasta que ablanden.",
            [new("Pollo", 500), new("Papa", 300), new("Zanahoria", 150), new("Cebolla", 1), new("Ajo", 2), new("Agua", 1500), new("Sal", 10)]),
        new("Caldo de vegetales", "Sopas y caldos", "Ligero y rápido.",
            "Hierve en el agua la cebolla, el ajo, la zanahoria y la papa durante 30 minutos. Sazona con sal.",
            [new("Zanahoria", 200), new("Papa", 200), new("Cebolla", 1), new("Ajo", 2), new("Agua", 1200), new("Sal", 8)]),
        new("Ensalada de aguacate y tomate", "Ensaladas", "Fresca, sin cocción.",
            "Corta el aguacate, el tomate y la cebolla. Mezcla con el jugo del limón, el aceite y la sal.",
            [new("Aguacate", 1), new("Tomate", 2), new("Cebolla", 1), new("Limón", 1), new("Aceite", 15), new("Sal", 3)]),
        new("Arroz blanco", "Platos fuertes", "La base de la bandera dominicana.",
            "Calienta el agua con el aceite y la sal. Cuando hierva, agrega el arroz, deja secar y tapa a fuego bajo 20 minutos.",
            [new("Arroz", 400), new("Agua", 700), new("Aceite", 20), new("Sal", 8)]),
        new("Pollo guisado", "Platos fuertes", "Pollo en salsa de tomate.",
            "Dora el pollo en el aceite. Agrega ajo, cebolla y tomate picados, un poco de agua y sal. Tapa y cocina 35 minutos.",
            [new("Pollo", 700), new("Tomate", 2), new("Cebolla", 1), new("Ajo", 3), new("Aceite", 20), new("Agua", 250), new("Sal", 8)]),
        new("Mangú", "Desayunos", "Puré de plátano verde con cebolla.",
            "Hierve los plátanos hasta que ablanden y májalos con parte del agua, el aceite y la sal. Sirve con la cebolla salteada por encima.",
            [new("Plátano verde", 3), new("Cebolla", 1), new("Aceite", 30), new("Agua", 1000), new("Sal", 8)]),
        new("Huevos revueltos", "Desayunos", "Listos en cinco minutos.",
            "Bate los huevos con la sal y cocínalos en el aceite a fuego medio, removiendo.",
            [new("Huevo", 3), new("Aceite", 10), new("Sal", 2)]),
        new("Jugo de limón", "Jugos y postres", "Bien frío.",
            "Mezcla el jugo de los limones con el agua y el azúcar. Sirve con hielo.",
            [new("Limón", 4), new("Azúcar", 80), new("Agua", 1000)]),
        new("Batida de guineo", "Jugos y postres", "Cremosa y dulce.",
            "Licúa el guineo con la leche y el azúcar. Sirve fría.",
            [new("Guineo maduro", 2), new("Leche", 500), new("Azúcar", 20)])
    ];
}

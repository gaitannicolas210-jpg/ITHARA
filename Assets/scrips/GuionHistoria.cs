using System.Collections.Generic;
using UnityEngine;

// Todo el guion del juego (GDD v1.1, secciones 3.4 y 3.5). Cada escena es una lista de líneas "HABLANTE|texto".
// Para cambiar un diálogo basta con editar el texto aquí: Historia.cs decide cuándo se reproduce cada escena.
// Hablantes: M Michael · V Adrian Voss (mensaje de voz) · A Adorador · S Sumo Sacerdote · SL Sumo Sacerdote a lo lejos
//            AC Acólito · VI Vigilante · OR Oráculo Menor · SA Sacerdote · Q Voz del Quiebre
//            CE El Centinela · AL El Alguacil · FU El Fugitivo · FE La Fe · DE El Devoto · N narración (indicación de escena)
public static class GuionHistoria
{
    public enum Estilo { Normal, Telefono, Interior, Lejano, Narracion }

    public class Hablante
    {
        public string nombre;
        public Color color;
        public Estilo estilo;
        public string retrato; // Clave del retrato que busca PantallaHistoria
    }

    public struct Linea
    {
        public Hablante hablante;
        public string texto;
    }

    private static readonly Dictionary<string, Hablante> hablantes = new Dictionary<string, Hablante>
    {
        ["M"]  = H("MICHAEL", new Color(0.95f, 0.82f, 0.6f), Estilo.Normal, "michael"),
        ["V"]  = H("ADRIAN VOSS  (mensaje de voz)", new Color(0.65f, 0.8f, 1f), Estilo.Telefono, "telefono"),
        ["A"]  = H("ADORADOR", new Color(0.85f, 0.25f, 0.25f), Estilo.Normal, "adorador"),
        ["S"]  = H("SUMO SACERDOTE", new Color(1f, 0.35f, 0.2f), Estilo.Normal, "sumo"),
        ["SL"] = H("SUMO SACERDOTE  (a lo lejos)", new Color(1f, 0.35f, 0.2f), Estilo.Lejano, "sumo"),
        ["AC"] = H("ACÓLITO DE LA VIGILIA", new Color(0.9f, 0.4f, 0.35f), Estilo.Normal, "acolito"),
        ["VI"] = H("VIGILANTE", new Color(0.95f, 0.3f, 0.3f), Estilo.Normal, "vigilante"),
        ["OR"] = H("ORÁCULO MENOR", new Color(1f, 0.45f, 0.3f), Estilo.Normal, "oraculo"),
        ["SA"] = H("SACERDOTE", new Color(1f, 0.5f, 0.35f), Estilo.Normal, "sacerdote"),
        ["Q"]  = H("VOZ DEL QUIEBRE", new Color(0.75f, 0.55f, 1f), Estilo.Interior, "quiebre"),
        ["CE"] = H("EL CENTINELA", new Color(0.55f, 0.78f, 1f), Estilo.Interior, "centinela"),
        ["AL"] = H("EL ALGUACIL", new Color(1f, 0.75f, 0.3f), Estilo.Interior, "alguacil"),
        ["FU"] = H("EL FUGITIVO", new Color(0.55f, 1f, 0.55f), Estilo.Interior, "fugitivo"),
        ["FE"] = H("LA FE", new Color(1f, 0.95f, 0.75f), Estilo.Interior, "fe"),
        ["DE"] = H("EL DEVOTO", new Color(1f, 0.25f, 0.3f), Estilo.Interior, "devoto"),
        ["N"]  = H("", new Color(0.8f, 0.78f, 0.75f), Estilo.Narracion, null),
    };

    private static readonly Dictionary<string, string[]> escenas = new Dictionary<string, string[]>
    {
        // ------------------------------------------------------------ Prólogo
        ["prologo_voss"] = new[]
        {
            "N|Noche. Michael escucha un mensaje de voz en su teléfono.",
            "V|Michael, querido. Me dicen que eres el mejor en lo que haces y que nunca haces preguntas. Esta noche, la segunda virtud vale más que la primera.",
            "V|Un relicario al norte de la ciudad. Un objeto. Tráemelo y tu vida cambia. Pregunta de más y también cambiará... pero de otra forma.",
            "M|Un millonario sin rostro y un trabajo sin preguntas. Qué original. Entrar, salir, cobrar.",
        },
        ["prologo_altar"] = new[]
        {
            "N|Michael llega al altar. Hay dos pedestales.",
            "M|Dijo un objeto. Aquí hay dos.",
            "N|Toma el Ojo de Ithara y el fragmento tallado como una llave.",
        },
        ["prologo_alarma"] = new[]
        {
            "M|Perfecto. Siempre hay algo que nadie te dice.",
        },
        ["prologo_encuentro"] = new[]
        {
            "N|En plena huida, Michael choca de frente con el Sumo Sacerdote. Los adoradores levantan sus dagas, pero el sacerdote alza una mano y todos se detienen.",
            "S|Así que eras tú.",
            "M|Me equivoqué de iglesia. Ya me iba.",
            "S|Profanador. Qué nombre tan cruel... y qué verdad tan exacta.",
            "A|Maestro, ¿lo dejamos ir con los objetos sagrados?",
            "S|Que corra. Todos corren hacia el lugar al que deben llegar. Síganlo. Activen la llave.",
            "A|No corras, Profanador. El Quiebre corre más rápido que tú.",
        },
        ["prologo_trampa"] = new[]
        {
            "N|Michael llega a un callejón sin salida tras el relicario. Los adoradores lo rodean y lo golpean.",
            "M|Tranquilos. Les devuelvo lo que... ¡ah!",
            "A|Ya no hay nada que devolver.",
        },
        ["prologo_fisura"] = new[]
        {
            "N|Un adorador alza el Ojo de Ithara y lo estrella contra el suelo. La reliquia se parte y una luz rojiza abre una fisura en el aire.",
            "S|Gracias, Michael. Llegas justo a tiempo.",
            "N|La fisura los absorbe a todos.",
        },

        // ------------------------------------------------------------ Nivel 1
        ["n1_intro"] = new[]
        {
            "N|Michael despierta entre ruinas de épocas mezcladas. El cielo es gris y, por un instante, sus manos se ven dobles.",
            "M|Ok. Tranquilo. Estaba en la ciudad. Ahora estoy en... esto.",
            "Q|No estás solo.",
            "M|Genial. Ya oigo voces.",
        },
        ["n1_reloj"] = new[]
        {
            "N|El cuerpo deforme de una bestia. Lleva un reloj de pulsera en lo que fue una muñeca.",
            "M|Eso tiene un reloj. Eso era una persona.",
        },
        ["n1_jefe"] = new[]
        {
            "N|Un Acólito joven y nervioso le cierra el paso, con la daga temblando.",
            "AC|Quédate donde estás, Profanador. No puedo dejarte avanzar con eso en las manos.",
            "M|Chico, tienes voz de alguien que no quiere estar aquí.",
            "AC|Ninguno de nosotros quería. Estaba escrito. No deberías estar aquí... y aun así llegaste justo como decían.",
            "AC|El Quiebre ya empezó. ¿Lo sientes? Esas voces no son tuyas.",
            "M|¿Cómo sabes lo de las voces?",
        },
        ["n1_derrota"] = new[]
        {
            "N|Al caer, el Acólito se arrastra hacia atrás.",
            "AC|Profanador... o Elegido. Ya no importa cuál de los dos seas.",
        },
        ["n1_interior"] = new[]
        {
            "N|Michael, de pie en un vacío negro, frente a una silueta.",
            "M|¿Quién eres?",
            "CE|Lo que queda de ti cuando no tienes miedo. Respira. Yo me encargo de que nada te golpee dos veces.",
            "M|¿Me estoy volviendo loco?",
            "CE|Todavía no.",
        },
        ["n1_silueta"] = new[]
        {
            "N|Sobre una torre lejana, una silueta de túnica roja observa.",
            "SL|Uno.",
        },

        // ------------------------------------------------------------ Nivel 2
        ["n2_intro"] = new[]
        {
            "N|Ruinas verticales con plataformas que ceden. Michael sube mientras habla con El Centinela.",
            "M|¿Todas las voces vienen con instrucciones?",
            "CE|Solo la mía. Mantén el equilibrio.",
        },
        ["n2_jefe"] = new[]
        {
            "N|Un Vigilante lo observa sin moverse desde que empezó el nivel.",
            "VI|Te vi subir desde el primer piso. Torpe, pero terco. Casi merece respeto.",
            "M|¿Todos en tu secta hablan así o fue un seminario?",
            "VI|¿De verdad crees que ese trabajo llegó a ti por suerte? Alguien pagó muy bien por ponerte frente a nuestras puertas.",
            "M|Mi empleador no... Nadie sabía que había dos objetos.",
            "VI|Un hombre con la ambición temblándole en las manos. Qué fácil es mover piezas cuando creen que juegan solas.",
        },
        ["n2_derrota"] = new[]
        {
            "VI|Ya pagaron por ti, ladrón. Solo faltaba que cruzaras.",
            "M|Voss. ¿Voss lo sabía?",
            "AL|Deja de lloriquear, muchacho. No todo se esquiva. A veces hay que apuntar.",
            "M|Esto es un club de voces, ¿cierto?",
        },
        ["n2_silueta"] = new[]
        {
            "N|La silueta aparece de nuevo, en otro punto de las ruinas.",
            "SL|Dos.",
        },

        // ------------------------------------------------------------ Nivel 3
        ["n3_intro"] = new[]
        {
            "N|Zonas oscuras con tramos largos. El reflejo de Michael en los charcos tarda en copiar sus movimientos.",
            "M|Si esto sigue así, lo mejor será salir corriendo.",
        },
        ["n3_jefe"] = new[]
        {
            "N|El Oráculo Menor, ciego, habla desde la oscuridad.",
            "OR|Siempre imaginé que el elegido sería alguien luminoso.",
            "M|Perdón por decepcionarte.",
            "OR|La profecía nunca dijo tu nombre. Dijo: «aquel que no crea en nada». Tú solo llegaste primero.",
            "M|¿Primero?",
            "OR|Hubo otros antes. Las criaturas que dejaste atrás fueron como tú: personas. El Quiebre los venció.",
            "M|Entonces eso es lo que me espera.",
            "OR|Si no hubieras sido tú, habría sido otro ladrón. No te sientas especial.",
            "M|Gracias. Justo necesitaba un empujón de autoestima.",
        },
        ["n3_derrota"] = new[]
        {
            "OR|Sin fe, sin ataduras... el recipiente perfecto.",
            "N|Tres voces discuten dentro de la mente de Michael.",
            "FU|¿Para qué quedarnos a pelear? Correr siempre ha funcionado.",
            "M|Contigo... ¿sabes qué? No suena mal.",
            "CE|Es justo lo que no debes hacer.",
            "AL|Déjalo que corra. Pero hacia adelante.",
        },
        ["n3_silueta"] = new[]
        {
            "N|La silueta observa desde lo alto de un muro.",
            "SL|Tres.",
        },

        // ------------------------------------------------------------ Nivel 4
        ["n4_intro"] = new[]
        {
            "N|Ruinas ceremoniales llenas de trampas. Michael ve visiones: figuras de túnica roja arrodilladas ante algo que no alcanza a distinguir.",
        },
        ["n4_jefe"] = new[]
        {
            "N|Un Sacerdote anciano, amable, de voz paternal.",
            "SA|Pobre muchacho. Nadie te explicó nada, ¿verdad?",
            "M|Cada vez que alguien dice eso, me explican menos.",
            "SA|El Quiebre no es un castigo. Es la llave. Cada grieta en tu mente abre un poco más su tumba.",
            "M|Entonces cada vez que me hago más fuerte...",
            "SA|...nos acercas a ella. Sí. Por eso nadie de la Vigilia tocó el Ojo. Solo alguien como tú podía cargarlo.",
            "SA|No te odio, Michael. Te agradezco. Esa es la parte más cruel.",
        },
        ["n4_derrota"] = new[]
        {
            "SA|El sumo sacerdote te espera donde ella duerme.",
            "FE|No te rindas. Todavía no.",
            "M|Tú no me das órdenes. ¿Quién eres?",
            "FE|Lo que queda de tu esperanza. No la pierdas ahora.",
        },
        ["n4_silueta"] = new[]
        {
            "N|En el horizonte se ve el relicario, rodeado de velas rojo oscuro.",
            "SL|Cuatro.",
        },

        // ------------------------------------------------------------ Nivel 5
        ["n5_intro"] = new[]
        {
            "N|El camino hacia el relicario. Debajo, la cripta de Ithara. Michael avanza discutiendo con sus cuatro voces.",
            "M|Cuatro voces y ninguna sabe cómo volver a casa.",
        },
        ["n5_jefe"] = new[]
        {
            "N|El Sumo Sacerdote lo espera en la arena y detiene el combate antes de empezar.",
            "S|Llegaste. Nunca elegimos mal.",
            "S|Adrian Voss nunca trabajó para ti. Trabajó para esto.",
            "M|Voss... ¿desde el principio?",
            "S|Te elegimos por lo que no tienes: fe, ataduras, nadie que te espere. Eso te hacía perfecto.",
            "S|Este mundo ya se está consumiendo, Profanador. Solo tarda en darse cuenta.",
            "M|Qué conveniente: todo se acaba, así que entrégate.",
            "S|Dame el fragmento y tal vez encuentres el camino de regreso. Consérvalo, y los dos nos quedamos aquí.",
            "M|Dices «tal vez». Los villanos honestos son los peores.",
            "S|Nunca te mentí, Michael. Solo me callé lo que no preguntaste.",
        },
        ["n5_grieta"] = new[]
        {
            "N|Cada golpe de Michael deja una grieta en el piso.",
            "S|Cada grieta es una puerta, Michael. Sigue golpeando.",
        },
        ["n5_devoto"] = new[]
        {
            "N|Despierta El Devoto. Por las grietas del piso se ve algo enorme que respira: Ithara, dormida.",
            "DE|Deja de resistirte. Ya eres uno de nosotros.",
            "M|¡Cállate!",
            "DE|Tu rabia es una oración, ladrón.",
            "CE|No lo escuches.",
            "AL|Termina esto rápido.",
            "FU|¡Podemos huir ahora mismo!",
            "FE|Aguanta. Estamos contigo.",
            "M|Cinco voces. Qué familia. Pero soy yo quien decide.",
        },
        ["n5_derrota"] = new[]
        {
            "S|El fragmento nunca tuvo una sola dirección, Profanador. Solo te faltaba saber eso.",
            "S|Vuelve, Profanador... y dime si ese lugar todavía te reconoce.",
            "N|Michael activa el fragmento. Esta vez sabe cómo usarlo.",
        },

        // ------------------------------------------------------------ Final
        ["final"] = new[]
        {
            "N|Michael aparece de nuevo en su mundo. Todo está donde debería estar.",
            "M|Todo está donde lo dejé... y aun así, nada se siente igual.",
            "M|Es como si alguien me estuviera mirando.",
            "N|Por primera vez desde que llegó a Tempora, no oye ninguna voz. Y ese silencio lo inquieta más que todas.",
            "M|Esta... ¿de verdad es mi tierra?",
        },
    };

    // Nombre y descripción de cada fragmento (en el orden en que se despiertan)
    public static readonly string[] Fragmentos = { "centinela", "alguacil", "fugitivo", "fe", "devoto" };

    public static string NombreFragmento(string id)
    {
        switch (id)
        {
            case "centinela": return "EL CENTINELA";
            case "alguacil": return "EL ALGUACIL";
            case "fugitivo": return "EL FUGITIVO";
            case "fe": return "LA FE";
            default: return "EL DEVOTO";
        }
    }

    public static string DescripcionFragmento(string id)
    {
        switch (id)
        {
            case "centinela": return "La parte de ti que no tiene miedo";
            case "alguacil": return "Lo que hiciste para sobrevivir";
            case "fugitivo": return "El que prefiere escapar hacia adelante";
            case "fe": return "Lo que queda de tu esperanza";
            default: return "La parte de ti que ya se parece a ellos";
        }
    }

    public static Color ColorFragmento(string id)
    {
        switch (id)
        {
            case "centinela": return hablantes["CE"].color;
            case "alguacil": return hablantes["AL"].color;
            case "fugitivo": return hablantes["FU"].color;
            case "fe": return hablantes["FE"].color;
            default: return hablantes["DE"].color;
        }
    }

    public static bool Existe(string escena)
    {
        return escenas.ContainsKey(escena);
    }

    public static Linea[] Escena(string escena)
    {
        if (!escenas.TryGetValue(escena, out string[] texto))
        {
            Debug.LogWarning("Historia: no existe la escena de diálogo '" + escena + "'.");
            return new Linea[0];
        }

        Linea[] lineas = new Linea[texto.Length];
        for (int i = 0; i < texto.Length; i++)
        {
            int corte = texto[i].IndexOf('|');
            string clave = corte > 0 ? texto[i].Substring(0, corte) : "N";
            lineas[i] = new Linea
            {
                hablante = hablantes.TryGetValue(clave, out Hablante h) ? h : hablantes["N"],
                texto = corte > 0 ? texto[i].Substring(corte + 1) : texto[i],
            };
        }
        return lineas;
    }

    private static Hablante H(string nombre, Color color, Estilo estilo, string retrato)
    {
        return new Hablante { nombre = nombre, color = color, estilo = estilo, retrato = retrato };
    }
}

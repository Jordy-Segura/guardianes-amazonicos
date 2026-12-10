using System;
using System.Collections.Generic;
using UnityEngine;

namespace GuardianesAmazonicos.Models
{
    public enum TipoManoLSEC
    {
        Abierta,
        Indice,
        Pulgar,
        Garra,
        Pico,
        Caparazon,
        Relajada
    }

    public enum ExpresionSena
    {
        Normal,
        Alegre,
        Pregunta,
        Atento
    }

    /// <summary>
    /// Punto de control suavizado para interpolación Catmull-Rom de una seña LSEC.
    /// Coordenadas normalizadas en el espacio del Guardián (0..1 en X e Y).
    /// </summary>
    public readonly struct FotogramaClaveSena
    {
        public readonly float TiempoNorm;
        public readonly Vector2 ManoDerecha;
        public readonly Vector2 ManoIzquierda;
        public readonly float InclinacionCabeza;
        public readonly float RotacionManoDer;
        public readonly float RotacionManoIzq;

        public FotogramaClaveSena(
            float tiempoNorm,
            Vector2 manoDerecha,
            Vector2 manoIzquierda,
            float inclinacionCabeza = 0f,
            float rotacionManoDer = 0f,
            float rotacionManoIzq = 0f)
        {
            TiempoNorm = tiempoNorm;
            ManoDerecha = manoDerecha;
            ManoIzquierda = manoIzquierda;
            InclinacionCabeza = inclinacionCabeza;
            RotacionManoDer = rotacionManoDer;
            RotacionManoIzq = rotacionManoIzq;
        }
    }

    /// <summary>Definición coreográfica y lingüística de una glosa LSEC basada en CONADIS / FENASEC.</summary>
    public sealed class DefinicionSenaLSEC
    {
        public string Clave { get; }
        public string Etiqueta { get; }
        public TipoManoLSEC ManoDerecha { get; }
        public TipoManoLSEC ManoIzquierda { get; }
        public ExpresionSena Expresion { get; }
        public float Duracion { get; }
        public FotogramaClaveSena[] Claves { get; }

        public DefinicionSenaLSEC(
            string clave,
            string etiqueta,
            TipoManoLSEC manoDerecha,
            TipoManoLSEC manoIzquierda,
            ExpresionSena expresion,
            float duracion,
            FotogramaClaveSena[] claves)
        {
            Clave = clave;
            Etiqueta = etiqueta;
            ManoDerecha = manoDerecha;
            ManoIzquierda = manoIzquierda;
            Expresion = expresion;
            Duracion = duracion;
            Claves = claves;
        }
    }

    /// <summary>
    /// Catálogo centralizado de secuencias y trayectorias fluidas en Lengua de Señas
    /// Ecuatoriana (LSEC) para el Guardián animado en escena (AC-17, AC-19).
    /// </summary>
    public static class CatalogoSenasLSEC
    {
        private static readonly Vector2 REPOSO_DER = new Vector2(0.24f, 0.34f);
        private static readonly Vector2 REPOSO_IZQ = new Vector2(0.76f, 0.34f);

        private static readonly Dictionary<string, DefinicionSenaLSEC> SENAS = CrearCatalogo();

        private static readonly Dictionary<string, string[]> SECUENCIAS_POR_ARCHIVO =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "BienvenidaLSEC.mp4", new[] { "hola", "bienvenido", "selva", "amazonia", "aprender", "comenzar" } },
                { "senas_nivel_01_pregunta_02.mp4", new[] { "observar", "selva", "cual", "mono" } },
                { "senas_nivel_01_pregunta_03.mp4", new[] { "selva", "ave", "cual", "papagayo" } },
                { "senas_nivel_01_pregunta_04.mp4", new[] { "selva", "planta", "buscar", "encontrar" } },
                { "senas_nivel_01_pregunta_05.mp4", new[] { "observar", "selva", "cual", "leopardo" } },
                { "senas_nivel_01_pregunta_06.mp4", new[] { "tortuga", "vivir", "bien", "necesitar", "cual" } },
                { "senas_nivel_01_pregunta_07.mp4", new[] { "selva", "agua", "cual", "rio" } },
                { "senas_nivel_01_pregunta_08.mp4", new[] { "mariposa", "especial", "buscar", "encontrar" } },
                { "senas_nivel_01_pregunta_09.mp4", new[] { "observar", "selva", "fruta", "cual", "platano" } },
                { "senas_nivel_01_pregunta_10.mp4", new[] { "observar", "selva", "cual", "loro" } },
                { "senas_nivel_01_pregunta_11.mp4", new[] { "selva", "hoja", "cual", "arbol" } },
                { "senas_nivel_01_recompensa.mp4", new[] { "felicitacion", "excelente", "terminar", "ganar" } },
                { "senas_nivel_02_bienvenida.mp4", new[] { "hola", "mono", "cuidar", "selva", "proteger", "hogar" } },
                { "senas_nivel_02_pregunta_01.mp4", new[] { "mono", "hogar", "ayudar", "proteger", "cual" } }
            };

        public static DefinicionSenaLSEC[] ObtenerSecuenciaPorArchivo(string archivoVideo)
        {
            string[] claves = null;
            if (!string.IsNullOrWhiteSpace(archivoVideo))
            {
                SECUENCIAS_POR_ARCHIVO.TryGetValue(archivoVideo.Trim(), out claves);
            }

            if (claves == null || claves.Length == 0)
            {
                claves = new[] { "hola", "selva", "observar" };
            }

            List<DefinicionSenaLSEC> resultado = new List<DefinicionSenaLSEC>(claves.Length);
            foreach (string clave in claves)
            {
                if (SENAS.TryGetValue(clave, out DefinicionSenaLSEC def))
                {
                    resultado.Add(def);
                }
            }

            return resultado.ToArray();
        }

        private static FotogramaClaveSena F(float t, float rx, float ry, float lx, float ly, float cab = 0f, float rRot = 0f, float lRot = 0f)
        {
            return new FotogramaClaveSena(t, new Vector2(rx, ry), new Vector2(lx, ly), cab, rRot, lRot);
        }

        private static FotogramaClaveSena F1(float t, float rx, float ry, float cab = 0f, float rRot = 0f)
        {
            return new FotogramaClaveSena(t, new Vector2(rx, ry), REPOSO_IZQ, cab, rRot, 0f);
        }

        private static Dictionary<string, DefinicionSenaLSEC> CrearCatalogo()
        {
            return new Dictionary<string, DefinicionSenaLSEC>(StringComparer.OrdinalIgnoreCase)
            {
                ["hola"] = new DefinicionSenaLSEC("hola", "HOLA", TipoManoLSEC.Abierta, TipoManoLSEC.Relajada, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F1(0.00f, 0.30f, 0.66f, 2f, -8f),
                    F1(0.28f, 0.34f, 0.77f, 5f, 8f),
                    F1(0.55f, 0.22f, 0.75f, 4f, -14f),
                    F1(0.80f, 0.32f, 0.77f, 5f, 10f),
                    F1(1.00f, 0.24f, 0.72f, 2f, -6f)
                }),
                ["bienvenido"] = new DefinicionSenaLSEC("bienvenido", "BIENVENIDO", TipoManoLSEC.Pulgar, TipoManoLSEC.Pulgar, ExpresionSena.Alegre, 2.1f, new[]
                {
                    F(0.00f, 0.30f, 0.56f, 0.70f, 0.56f, 0f, -18f, 18f),
                    F(0.35f, 0.38f, 0.59f, 0.62f, 0.59f, 4f, -10f, 10f),
                    F(0.70f, 0.42f, 0.53f, 0.58f, 0.53f, 5f, -6f, 6f),
                    F(1.00f, 0.36f, 0.55f, 0.64f, 0.55f, 2f, -12f, 12f)
                }),
                ["selva"] = new DefinicionSenaLSEC("selva", "SELVA", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Normal, 2.2f, new[]
                {
                    F(0.00f, 0.34f, 0.50f, 0.66f, 0.50f, 0f, -6f, 6f),
                    F(0.32f, 0.28f, 0.72f, 0.72f, 0.66f, 3f, -14f, 14f),
                    F(0.65f, 0.36f, 0.75f, 0.64f, 0.72f, -2f, 8f, -8f),
                    F(1.00f, 0.29f, 0.68f, 0.71f, 0.66f, 0f, -10f, 10f)
                }),
                ["amazonia"] = new DefinicionSenaLSEC("amazonia", "AMAZONÍA", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.2f, new[]
                {
                    F(0.00f, 0.36f, 0.60f, 0.64f, 0.54f, 2f, -8f, 8f),
                    F(0.35f, 0.26f, 0.66f, 0.74f, 0.62f, 4f, -16f, 16f),
                    F(0.70f, 0.34f, 0.58f, 0.68f, 0.68f, -2f, 6f, -10f),
                    F(1.00f, 0.28f, 0.64f, 0.72f, 0.62f, 2f, -12f, 12f)
                }),
                ["aprender"] = new DefinicionSenaLSEC("aprender", "APRENDER", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.44f, 0.52f, 0.56f, 0.50f, -2f, -10f, 12f),
                    F(0.45f, 0.38f, 0.74f, 0.58f, 0.52f, 4f, 8f, 10f),
                    F(0.75f, 0.42f, 0.76f, 0.58f, 0.52f, 5f, 12f, 10f),
                    F(1.00f, 0.38f, 0.72f, 0.60f, 0.52f, 2f, 6f, 10f)
                }),
                ["comenzar"] = new DefinicionSenaLSEC("comenzar", "COMENZAR", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.42f, 0.52f, 0.58f, 0.52f, 0f, -12f, 12f),
                    F(0.40f, 0.32f, 0.58f, 0.68f, 0.58f, 3f, -20f, 20f),
                    F(0.75f, 0.28f, 0.62f, 0.72f, 0.62f, 4f, -14f, 14f),
                    F(1.00f, 0.32f, 0.58f, 0.68f, 0.58f, 2f, -10f, 10f)
                }),
                ["observar"] = new DefinicionSenaLSEC("observar", "OBSERVAR", TipoManoLSEC.Indice, TipoManoLSEC.Relajada, ExpresionSena.Atento, 2.0f, new[]
                {
                    F1(0.00f, 0.38f, 0.72f, -3f, 8f),
                    F1(0.35f, 0.34f, 0.74f, -5f, -4f),
                    F1(0.70f, 0.26f, 0.68f, -4f, -16f),
                    F1(1.00f, 0.30f, 0.70f, -2f, -10f)
                }),
                ["cual"] = new DefinicionSenaLSEC("cual", "¿CUÁL?", TipoManoLSEC.Pulgar, TipoManoLSEC.Pulgar, ExpresionSena.Pregunta, 2.1f, new[]
                {
                    F(0.00f, 0.36f, 0.58f, 0.64f, 0.52f, -5f, -8f, 8f),
                    F(0.28f, 0.36f, 0.50f, 0.64f, 0.60f, 5f, -12f, 12f),
                    F(0.56f, 0.36f, 0.60f, 0.64f, 0.50f, -5f, -8f, 8f),
                    F(0.84f, 0.36f, 0.50f, 0.64f, 0.59f, 4f, -12f, 12f),
                    F(1.00f, 0.36f, 0.56f, 0.64f, 0.55f, 0f, -8f, 8f)
                }),
                ["buscar"] = new DefinicionSenaLSEC("buscar", "BUSCAR", TipoManoLSEC.Indice, TipoManoLSEC.Relajada, ExpresionSena.Atento, 2.1f, new[]
                {
                    F1(0.00f, 0.38f, 0.66f, -3f, -6f),
                    F1(0.25f, 0.44f, 0.73f, 2f, 10f),
                    F1(0.50f, 0.36f, 0.75f, 4f, 0f),
                    F1(0.75f, 0.32f, 0.67f, -2f, -12f),
                    F1(1.00f, 0.40f, 0.70f, 0f, 4f)
                }),
                ["encontrar"] = new DefinicionSenaLSEC("encontrar", "ENCONTRAR", TipoManoLSEC.Indice, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.32f, 0.68f, 0.64f, 0.52f, -2f, -12f, 10f),
                    F(0.42f, 0.44f, 0.56f, 0.56f, 0.54f, 4f, 14f, -6f),
                    F(0.75f, 0.42f, 0.64f, 0.58f, 0.54f, 5f, 6f, -4f),
                    F(1.00f, 0.40f, 0.62f, 0.60f, 0.54f, 2f, 4f, -4f)
                }),
                ["mono"] = new DefinicionSenaLSEC("mono", "MONO", TipoManoLSEC.Garra, TipoManoLSEC.Garra, ExpresionSena.Alegre, 2.3f, new[]
                {
                    // Basado directamente en la seña oficial CONADIS de "mono araña": mano arriba de cabeza y mano en abdomen
                    F(0.00f, 0.34f, 0.78f, 0.56f, 0.46f, 3f, 18f, -12f),
                    F(0.32f, 0.44f, 0.87f, 0.54f, 0.49f, 5f, 26f, -18f),
                    F(0.64f, 0.38f, 0.84f, 0.56f, 0.45f, -3f, 14f, -10f),
                    F(1.00f, 0.44f, 0.86f, 0.54f, 0.48f, 3f, 22f, -14f)
                }),
                ["ave"] = new DefinicionSenaLSEC("ave", "AVE", TipoManoLSEC.Pico, TipoManoLSEC.Abierta, ExpresionSena.Normal, 2.2f, new[]
                {
                    F(0.00f, 0.42f, 0.68f, 0.72f, 0.56f, 2f, 10f, 14f),
                    F(0.35f, 0.24f, 0.70f, 0.76f, 0.70f, 0f, -20f, 20f),
                    F(0.68f, 0.28f, 0.58f, 0.72f, 0.58f, 2f, -10f, 10f),
                    F(1.00f, 0.24f, 0.69f, 0.76f, 0.69f, 0f, -18f, 18f)
                }),
                ["papagayo"] = new DefinicionSenaLSEC("papagayo", "GUACAMAYO", TipoManoLSEC.Pico, TipoManoLSEC.Relajada, ExpresionSena.Normal, 2.2f, new[]
                {
                    F1(0.00f, 0.44f, 0.71f, -2f, 14f),
                    F1(0.33f, 0.40f, 0.69f, 3f, 4f),
                    F1(0.66f, 0.45f, 0.72f, -2f, 16f),
                    F1(1.00f, 0.38f, 0.68f, 2f, 2f)
                }),
                ["loro"] = new DefinicionSenaLSEC("loro", "LORO", TipoManoLSEC.Pico, TipoManoLSEC.Relajada, ExpresionSena.Normal, 2.2f, new[]
                {
                    F1(0.00f, 0.44f, 0.72f, -2f, 12f),
                    F1(0.30f, 0.42f, 0.68f, 2f, 2f),
                    F1(0.62f, 0.45f, 0.72f, -2f, 14f),
                    F1(1.00f, 0.41f, 0.68f, 2f, 4f)
                }),
                ["planta"] = new DefinicionSenaLSEC("planta", "PLANTA", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Normal, 2.2f, new[]
                {
                    F(0.00f, 0.46f, 0.48f, 0.54f, 0.52f, 0f, 0f, 0f),
                    F(0.45f, 0.46f, 0.64f, 0.55f, 0.52f, 3f, -8f, 6f),
                    F(0.75f, 0.43f, 0.70f, 0.56f, 0.52f, 4f, -14f, 8f),
                    F(1.00f, 0.46f, 0.66f, 0.55f, 0.52f, 2f, -8f, 6f)
                }),
                ["hoja"] = new DefinicionSenaLSEC("hoja", "HOJA", TipoManoLSEC.Abierta, TipoManoLSEC.Indice, ExpresionSena.Normal, 2.0f, new[]
                {
                    F(0.00f, 0.40f, 0.60f, 0.58f, 0.56f, 2f, -12f, 8f),
                    F(0.38f, 0.36f, 0.64f, 0.58f, 0.56f, -2f, 10f, 8f),
                    F(0.72f, 0.40f, 0.59f, 0.58f, 0.56f, 2f, -14f, 8f),
                    F(1.00f, 0.37f, 0.63f, 0.58f, 0.56f, 0f, 6f, 8f)
                }),
                ["leopardo"] = new DefinicionSenaLSEC("leopardo", "JAGUAR", TipoManoLSEC.Garra, TipoManoLSEC.Garra, ExpresionSena.Atento, 2.2f, new[]
                {
                    F(0.00f, 0.38f, 0.64f, 0.62f, 0.64f, -3f, 8f, -8f),
                    F(0.33f, 0.30f, 0.56f, 0.70f, 0.56f, 3f, -12f, 12f),
                    F(0.66f, 0.38f, 0.62f, 0.62f, 0.62f, -3f, 8f, -8f),
                    F(1.00f, 0.31f, 0.55f, 0.69f, 0.55f, 2f, -10f, 10f)
                }),
                ["tortuga"] = new DefinicionSenaLSEC("tortuga", "TORTUGA", TipoManoLSEC.Caparazon, TipoManoLSEC.Pulgar, ExpresionSena.Normal, 2.2f, new[]
                {
                    F(0.00f, 0.45f, 0.56f, 0.54f, 0.52f, 0f, 8f, -8f),
                    F(0.35f, 0.46f, 0.58f, 0.56f, 0.54f, 3f, 12f, -4f),
                    F(0.70f, 0.45f, 0.56f, 0.53f, 0.52f, -2f, 6f, -10f),
                    F(1.00f, 0.46f, 0.57f, 0.55f, 0.54f, 2f, 10f, -6f)
                }),
                ["necesitar"] = new DefinicionSenaLSEC("necesitar", "NECESITAR", TipoManoLSEC.Indice, TipoManoLSEC.Relajada, ExpresionSena.Atento, 2.0f, new[]
                {
                    F1(0.00f, 0.36f, 0.62f, -2f, -4f),
                    F1(0.35f, 0.36f, 0.52f, 3f, -14f),
                    F1(0.68f, 0.36f, 0.60f, -2f, -4f),
                    F1(1.00f, 0.36f, 0.52f, 2f, -12f)
                }),
                ["vivir"] = new DefinicionSenaLSEC("vivir", "VIVIR", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.38f, 0.46f, 0.62f, 0.46f, 0f, 6f, -6f),
                    F(0.45f, 0.38f, 0.62f, 0.62f, 0.62f, 4f, 10f, -10f),
                    F(0.75f, 0.38f, 0.54f, 0.62f, 0.54f, 2f, 6f, -6f),
                    F(1.00f, 0.38f, 0.62f, 0.62f, 0.62f, 4f, 10f, -10f)
                }),
                ["bien"] = new DefinicionSenaLSEC("bien", "BIEN", TipoManoLSEC.Pulgar, TipoManoLSEC.Relajada, ExpresionSena.Alegre, 1.9f, new[]
                {
                    F1(0.00f, 0.42f, 0.66f, 2f, 8f),
                    F1(0.45f, 0.34f, 0.60f, 5f, -6f),
                    F1(1.00f, 0.32f, 0.62f, 4f, -8f)
                }),
                ["agua"] = new DefinicionSenaLSEC("agua", "AGUA", TipoManoLSEC.Abierta, TipoManoLSEC.Relajada, ExpresionSena.Normal, 2.0f, new[]
                {
                    F1(0.00f, 0.44f, 0.68f, 0f, 10f),
                    F1(0.32f, 0.42f, 0.64f, 2f, 4f),
                    F1(0.64f, 0.44f, 0.68f, 0f, 12f),
                    F1(1.00f, 0.42f, 0.64f, 2f, 4f)
                }),
                ["rio"] = new DefinicionSenaLSEC("rio", "RÍO", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Normal, 2.2f, new[]
                {
                    F(0.00f, 0.30f, 0.56f, 0.54f, 0.56f, -2f, -8f, 8f),
                    F(0.35f, 0.38f, 0.62f, 0.64f, 0.62f, 2f, 8f, -8f),
                    F(0.70f, 0.44f, 0.54f, 0.72f, 0.54f, -2f, -8f, 8f),
                    F(1.00f, 0.36f, 0.58f, 0.64f, 0.58f, 0f, 4f, -4f)
                }),
                ["mariposa"] = new DefinicionSenaLSEC("mariposa", "MARIPOSA", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.3f, new[]
                {
                    F(0.00f, 0.45f, 0.60f, 0.55f, 0.60f, 2f, -18f, 18f),
                    F(0.25f, 0.44f, 0.64f, 0.56f, 0.64f, 4f, -4f, 4f),
                    F(0.50f, 0.45f, 0.60f, 0.55f, 0.60f, 2f, -20f, 20f),
                    F(0.75f, 0.44f, 0.65f, 0.56f, 0.65f, 4f, -4f, 4f),
                    F(1.00f, 0.45f, 0.61f, 0.55f, 0.61f, 2f, -16f, 16f)
                }),
                ["fruta"] = new DefinicionSenaLSEC("fruta", "FRUTA", TipoManoLSEC.Garra, TipoManoLSEC.Relajada, ExpresionSena.Normal, 2.0f, new[]
                {
                    F1(0.00f, 0.42f, 0.69f, -2f, 10f),
                    F1(0.38f, 0.39f, 0.68f, 3f, -8f),
                    F1(0.72f, 0.42f, 0.70f, -2f, 12f),
                    F1(1.00f, 0.39f, 0.68f, 2f, -4f)
                }),
                ["platano"] = new DefinicionSenaLSEC("platano", "PLÁTANO", TipoManoLSEC.Pico, TipoManoLSEC.Indice, ExpresionSena.Normal, 2.2f, new[]
                {
                    // Movimiento de pelar el plátano hacia abajo sobre el dedo índice erguido
                    F(0.00f, 0.48f, 0.66f, 0.54f, 0.60f, 0f, 12f, 0f),
                    F(0.35f, 0.42f, 0.54f, 0.54f, 0.60f, 2f, -10f, 0f),
                    F(0.68f, 0.48f, 0.66f, 0.54f, 0.60f, -2f, 12f, 0f),
                    F(1.00f, 0.42f, 0.54f, 0.54f, 0.60f, 2f, -10f, 0f)
                }),
                ["arbol"] = new DefinicionSenaLSEC("arbol", "ÁRBOL", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Normal, 2.2f, new[]
                {
                    F(0.00f, 0.44f, 0.72f, 0.54f, 0.50f, 2f, -12f, 10f),
                    F(0.35f, 0.46f, 0.74f, 0.54f, 0.50f, -2f, 14f, 10f),
                    F(0.70f, 0.43f, 0.72f, 0.54f, 0.50f, 2f, -14f, 10f),
                    F(1.00f, 0.45f, 0.73f, 0.54f, 0.50f, 0f, 8f, 10f)
                }),
                ["especial"] = new DefinicionSenaLSEC("especial", "ESPECIAL", TipoManoLSEC.Abierta, TipoManoLSEC.Relajada, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F1(0.00f, 0.38f, 0.54f, 0f, -6f),
                    F1(0.45f, 0.34f, 0.74f, 5f, 10f),
                    F1(1.00f, 0.32f, 0.72f, 4f, 6f)
                }),
                ["felicitacion"] = new DefinicionSenaLSEC("felicitacion", "FELICIDADES", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.2f, new[]
                {
                    F(0.00f, 0.32f, 0.70f, 0.68f, 0.70f, 4f, -16f, 16f),
                    F(0.30f, 0.28f, 0.76f, 0.72f, 0.76f, -3f, 12f, -12f),
                    F(0.62f, 0.32f, 0.72f, 0.68f, 0.72f, 4f, -16f, 16f),
                    F(1.00f, 0.28f, 0.76f, 0.72f, 0.76f, 2f, 10f, -10f)
                }),
                ["excelente"] = new DefinicionSenaLSEC("excelente", "EXCELENTE", TipoManoLSEC.Pulgar, TipoManoLSEC.Pulgar, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.36f, 0.56f, 0.64f, 0.56f, 2f, -6f, 6f),
                    F(0.45f, 0.32f, 0.68f, 0.68f, 0.68f, 5f, -12f, 12f),
                    F(1.00f, 0.34f, 0.64f, 0.66f, 0.64f, 3f, -8f, 8f)
                }),
                ["terminar"] = new DefinicionSenaLSEC("terminar", "COMPLETAR", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.40f, 0.58f, 0.60f, 0.58f, 0f, 8f, -8f),
                    F(0.45f, 0.26f, 0.56f, 0.74f, 0.56f, 4f, -18f, 18f),
                    F(1.00f, 0.28f, 0.58f, 0.72f, 0.58f, 2f, -12f, 12f)
                }),
                ["ganar"] = new DefinicionSenaLSEC("ganar", "GANAR", TipoManoLSEC.Pulgar, TipoManoLSEC.Pulgar, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.36f, 0.54f, 0.64f, 0.54f, 2f, -8f, 8f),
                    F(0.45f, 0.28f, 0.76f, 0.72f, 0.76f, 5f, -14f, 14f),
                    F(1.00f, 0.30f, 0.72f, 0.70f, 0.72f, 3f, -10f, 10f)
                }),
                ["cuidar"] = new DefinicionSenaLSEC("cuidar", "CUIDAR", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.1f, new[]
                {
                    F(0.00f, 0.42f, 0.58f, 0.58f, 0.52f, 2f, 8f, -8f),
                    F(0.45f, 0.46f, 0.54f, 0.54f, 0.56f, 4f, -6f, 6f),
                    F(1.00f, 0.42f, 0.58f, 0.58f, 0.53f, 2f, 6f, -6f)
                }),
                ["proteger"] = new DefinicionSenaLSEC("proteger", "PROTEGER", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.1f, new[]
                {
                    F(0.00f, 0.44f, 0.54f, 0.56f, 0.54f, 0f, 10f, -10f),
                    F(0.45f, 0.34f, 0.58f, 0.66f, 0.58f, 3f, -12f, 12f),
                    F(1.00f, 0.38f, 0.56f, 0.62f, 0.56f, 2f, -6f, 6f)
                }),
                ["hogar"] = new DefinicionSenaLSEC("hogar", "HOGAR", TipoManoLSEC.Abierta, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.1f, new[]
                {
                    // Forma de techo triangular con ambas manos (seña universal/LSEC de hogar/casa)
                    F(0.00f, 0.46f, 0.68f, 0.54f, 0.68f, 2f, 26f, -26f),
                    F(0.45f, 0.36f, 0.60f, 0.64f, 0.60f, 4f, 18f, -18f),
                    F(0.80f, 0.36f, 0.48f, 0.64f, 0.48f, 2f, 0f, 0f),
                    F(1.00f, 0.36f, 0.50f, 0.64f, 0.50f, 2f, 0f, 0f)
                }),
                ["ayudar"] = new DefinicionSenaLSEC("ayudar", "AYUDAR", TipoManoLSEC.Pulgar, TipoManoLSEC.Abierta, ExpresionSena.Alegre, 2.0f, new[]
                {
                    F(0.00f, 0.44f, 0.52f, 0.54f, 0.48f, 0f, 6f, -6f),
                    F(0.45f, 0.44f, 0.64f, 0.54f, 0.60f, 4f, 8f, -4f),
                    F(1.00f, 0.44f, 0.60f, 0.54f, 0.56f, 2f, 6f, -6f)
                })
            };
        }
    }
}

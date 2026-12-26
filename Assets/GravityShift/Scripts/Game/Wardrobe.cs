using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityShift
{
    public enum CosmeticKind { Suit, Hat, Eyes, Trail }

    /// <summary>Artículo del vestuario. Se abre con estrellas, se compra con cristales o es gratis.</summary>
    [Serializable]
    public abstract class Cosmetic
    {
        [Tooltip("Identificador que se guarda en la partida. No lo cambies una vez publicado.")] public string id;
        public string name;
        [Tooltip("Precio en cristales. 0 si no se compra.")] public int price;
        [Tooltip("Estrellas necesarias. 0 si no hacen falta.")] public int stars;
    }

    [Serializable]
    public sealed class Suit : Cosmetic
    {
        public Color color = Color.white;
        [Tooltip("Botas, guantes y dibujo del casco")] public Color accent = Color.white;
        [Tooltip("Antena, núcleo y propulsores")] public Color light = Color.yellow;
        public Color visor = Color.blue;
        public Sprite pattern;
    }

    [Serializable]
    public sealed class Hat : Cosmetic
    {
        public Mesh model;
        [Tooltip("Pieza que gira sola, como una hélice")] public Mesh spinner;
        public bool hidesAntenna;
    }

    [Serializable]
    public sealed class EyeStyle : Cosmetic
    {
        public Sprite open, happy;
    }

    [Serializable]
    public sealed class TrailStyle : Cosmetic
    {
        [Tooltip("Usa los colores del traje en lugar de estos")] public bool suitColors;
        public Gradient gradient = new Gradient();
        public Sprite particle;
        public Color particleColor = Color.white;
        public float width = 0.5f;
    }

    /// <summary>Todo lo que lleva puesto el robot.</summary>
    public struct Look
    {
        public Suit suit;
        /// <summary>Mejora del traje: 0 básico, 1 pulido, 2 estelar.</summary>
        public int level;
        public Hat hat;
        public EyeStyle eyes;
        public TrailStyle trail;
    }

    /// <summary>Catálogo de aspectos del robot. Añade artículos en el inspector y saldrán en el juego.</summary>
    [CreateAssetMenu(menuName = "Gravity Shift/Vestuario")]
    public sealed class Wardrobe : ScriptableObject
    {
        public const int MaxLevel = 2;

        public Suit[] suits;
        public Hat[] hats;
        public EyeStyle[] eyes;
        public TrailStyle[] trails;
        [Tooltip("Cristales que cuesta cada mejora de traje")] public int[] upgradePrices = { 40, 90 };

        public IReadOnlyList<Cosmetic> Items(CosmeticKind kind) => kind switch
        {
            CosmeticKind.Suit => suits,
            CosmeticKind.Hat => hats,
            CosmeticKind.Eyes => eyes,
            _ => trails
        };

        /// <summary>El artículo que lleva puesto, o el primero si ya no existe o no está disponible.</summary>
        public Cosmetic Worn(CosmeticKind kind)
        {
            IReadOnlyList<Cosmetic> items = Items(kind);
            string id = Progress.Worn(kind);
            foreach (Cosmetic c in items) if (c.id == id && Progress.Unlocked(c)) return c;
            return items[0];
        }

        public Look Current() => new Look
        {
            suit = (Suit)Worn(CosmeticKind.Suit),
            level = Progress.SuitLevel(Worn(CosmeticKind.Suit).id),
            hat = (Hat)Worn(CosmeticKind.Hat),
            eyes = (EyeStyle)Worn(CosmeticKind.Eyes),
            trail = (TrailStyle)Worn(CosmeticKind.Trail)
        };
    }
}

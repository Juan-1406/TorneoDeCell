using System;
using UnityEngine;

public enum MomentoVozJefe { Entrada, Ataque, AtaquePotente, Danio, Parry, Acierto, Derrota, Transformacion, Retirada, Manotazo, RisaEntrada }

[CreateAssetMenu(menuName = "Torneo/Voces de jefe")]
public sealed class RecursosVocesJefe : ScriptableObject
{
    [Serializable]
    public sealed class Frase
    {
        public MomentoVozJefe momento;
        public AudioClip[] clips;
        [Range(0f, 1f)] public float probabilidad = 1f;
        [Min(0f)] public float descansoDelClip = 16f;
    }

    [Range(0f, 1f)] public float volumen = .85f;
    [Min(0f)] public float silencioEntreFrases = 6f;
    public Frase[] frases;
}

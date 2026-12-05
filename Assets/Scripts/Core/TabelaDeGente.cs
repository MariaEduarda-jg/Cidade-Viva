using System;
using System.Collections.Generic;
using UnityEngine;

// Quais pessoas da cidade mudam de cor (VariacaoDeGente) e quais cores podem sair.
// Gerado pelo GenteConstrutor em Assets/Resources/TabelaDeGente.asset (2026-12-04).
[Serializable]
public class ModeloDeGente
{
    public string nome;
    public Mesh malha;
    [Tooltip("Índice do material do corpo (-1 = não troca).")]
    public int pele = -1, camisa = -1, calca = -1, cabelo = -1;
    [Tooltip("Cabelo grisalho em vez das cores comuns.")]
    public bool idoso;
}

public class TabelaDeGente : ScriptableObject
{
    public List<ModeloDeGente> modelos = new List<ModeloDeGente>();
    public Material[] peles, camisas, calcas, cabelos, cabelosGrisalhos;

    public ModeloDeGente Buscar(Mesh malha)
    {
        if (malha == null) return null;
        foreach (ModeloDeGente m in modelos) if (m.malha == malha) return m;
        return null;
    }
}

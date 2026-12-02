using System.Collections.Generic;
using UnityEngine;

/// <summary>Crée (et recycle) les vagues de bactéries que la partie demande.</summary>
public class MicrobeSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject microbeWavePrefab;

    [Header("Position d'apparition")]
    [SerializeField] private float positionX = 11f;

    readonly Stack<MicrobeWave> pool = new Stack<MicrobeWave>();
    readonly List<MicrobeWave> active = new List<MicrobeWave>();

    public int ActiveCount { get { return active.Count; } }

    public void Preload()
    {
        if (pool.Count == 0 && active.Count == 0) pool.Push(Create());
    }

    public MicrobeWave Spawn(float topLaneY)
    {
        if (microbeWavePrefab == null)
        {
            Debug.LogError("MicrobeSpawner : aucun prefab de vague assigné.", this);
            return null;
        }
        MicrobeWave wave = pool.Count > 0 ? pool.Pop() : Create();
        wave.transform.position = new Vector3(positionX, topLaneY, 0f);
        wave.gameObject.SetActive(true);
        wave.Launch(this);
        active.Add(wave);
        return wave;
    }

    public void Release(MicrobeWave wave)
    {
        if (!active.Remove(wave)) return;
        wave.gameObject.SetActive(false);
        pool.Push(wave);
    }

    /// <summary>Fait avancer toutes les vagues d'un pas de simulation.</summary>
    public void Advance(float dt, float playerX, System.Func<bool> onReached)
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (i < active.Count) active[i].Advance(dt, playerX, onReached);
    }

    /// <summary>Retire toutes les vagues en cours (fin de partie, rejouer).</summary>
    public void ReleaseAll()
    {
        for (int i = active.Count - 1; i >= 0; i--) Release(active[i]);
    }

    MicrobeWave Create()
    {
        GameObject go = Instantiate(microbeWavePrefab);
        foreach (SpriteRenderer renderer in go.GetComponentsInChildren<SpriteRenderer>(true)) renderer.sortingOrder = 20;
        go.SetActive(false);
        MicrobeWave wave = go.GetComponent<MicrobeWave>();
        if (wave == null) wave = go.AddComponent<MicrobeWave>();
        return wave;
    }
}

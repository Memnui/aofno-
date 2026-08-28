using UnityEngine;
using System.Collections.Generic;

public class BirdGroup : MonoBehaviour
{
    [Header("Настройки триггера")]
    public float detectionRadius = 5f;
    public AudioClip scatterSound;

    private AudioSource _audioSource;
    private List<BirdIndividual> _childBirds = new List<BirdIndividual>();
    private bool _hasScattered = false;
    private Transform _player;

    void Start()
    {
        _player = GameObject.FindGameObjectWithTag("Player")?.transform;
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.spatialBlend = 1f;

        // Находим всех птиц, которых вы расставили внутри этого объекта
        _childBirds.AddRange(GetComponentsInChildren<BirdIndividual>());
    }

    void Update()
    {
        if (_hasScattered || _player == null) return;

        if (Vector3.Distance(transform.position, _player.position) < detectionRadius)
        {
            ScatterAll();
        }
    }

    void ScatterAll()
    {
        _hasScattered = true;
        if (scatterSound != null) _audioSource.PlayOneShot(scatterSound);

        foreach (var bird in _childBirds)
        {
            if (bird != null) bird.Scatter();
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0, 1, 1, 0.2f);
        Gizmos.DrawSphere(transform.position, detectionRadius);
    }
}
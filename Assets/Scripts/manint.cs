using UnityEngine;
using System.Collections.Generic;

public class InteractionManager : MonoBehaviour
{
    public static InteractionManager Instance;

    private Transform _player;
    private List<InteractableBase> _targetsInRange = new List<InteractableBase>();
    private InteractableBase _currentClosest;

    void Awake() => Instance = this;

    void Start()
    {
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) _player = playerObj.transform;
    }

    public void RegisterTarget(InteractableBase target)
    {
        if (!_targetsInRange.Contains(target)) _targetsInRange.Add(target);
    }

    public void UnregisterTarget(InteractableBase target)
    {
        if (target != null && target.hint != null) target.hint.Hide();
        _targetsInRange.Remove(target);
        if (_currentClosest == target) _currentClosest = null;
    }

    void Update()
    {
        if (_player == null || _targetsInRange.Count == 0)
        {
            if (_currentClosest != null) _currentClosest.hint.Hide();
            _currentClosest = null;
            return;
        }

        // Проверка: не занят ли игрок диалогом или телевизором
        bool isBusy = (DialogueManager.Instance != null && DialogueManager.Instance.dialoguePanel.activeInHierarchy) ||
                      (TVManager.Instance != null && TVManager.Instance.tvUIPanel.activeInHierarchy);

        if (isBusy)
        {
            if (_currentClosest != null) _currentClosest.hint.Hide();
            _currentClosest = null;
            return;
        }

        FindClosest();
    }

    void FindClosest()
    {
        InteractableBase bestTarget = null;
        float minDist = float.MaxValue;

        foreach (var target in _targetsInRange)
        {
            if (target == null) continue;
            float dist = Vector3.Distance(_player.position, target.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                bestTarget = target;
            }
        }

        if (_currentClosest != bestTarget)
        {
            if (_currentClosest != null) _currentClosest.hint.Hide();
            _currentClosest = bestTarget;
            if (_currentClosest != null) _currentClosest.hint.Show();
        }
    }
}
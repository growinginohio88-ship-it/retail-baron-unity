using UnityEngine;

namespace RetailBaron.Store
{
    /// <summary>
    /// Plays the team's character clips (Walk, Idle, WaitInLine, BrowseAndPick, Scan, Restock, CarryBox,
    /// WalkWithBasket, Walkout, BaronIdle...) on a glTF character. Works with glTFast's Legacy animation
    /// import (Animation component) or an Animator whose states use the same names.
    /// </summary>
    public class PersonAnimator : MonoBehaviour
    {
        Animation _legacy;
        Animator _animator;
        string _current;

        void Awake()
        {
            _legacy = GetComponentInChildren<Animation>();
            _animator = GetComponentInChildren<Animator>();
            if (_legacy != null)
                foreach (AnimationState s in _legacy) s.wrapMode = WrapMode.Loop;
        }

        public bool HasClips => _legacy != null || _animator != null;

        public void Play(string clip, float fade = 0.15f)
        {
            if (clip == _current) return;
            if (_legacy != null && _legacy[clip] != null) { _legacy.CrossFade(clip, fade); _current = clip; }
            else if (_animator != null && _animator.HasState(0, Animator.StringToHash(clip))) { _animator.CrossFade(clip, fade); _current = clip; }
        }
    }
}

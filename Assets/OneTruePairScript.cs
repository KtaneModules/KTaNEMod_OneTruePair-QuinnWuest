using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class OneTruePairScript : MonoBehaviour
{
    public KMBombModule Module;
    public KMBombInfo BombInfo;
    public KMAudio Audio;

    public KMSelectable ActivateSel;
    public GameObject SwitchObj;
    public SpriteRenderer[] ScreenSpriteRends;

    private int _moduleId;
    private static int _moduleIdCounter = 1;
    private bool _moduleSolved;

    public Sprite[] ColorSprites;
    public Sprite[] LetterSprites;
    public Sprite[] NumberSprites;
    public Sprite[] ShapeSprites;
    public Sprite[] FlagSprites;
    public Sprite[] AstrologySprites;
    public Sprite[] TunnelSprites;
    public Sprite[] EmojiSprites;

    private float FlagScaleMultiplier = 6f;
    private float EmojiScaleMultiplier = 2f;
    private float AstrologyScaleMultiplier = 4f;

    private readonly List<Sprite[]> _spriteOptions = new List<Sprite[]>();

    private bool _isActivated;
    private bool _switchFlipped;
    private Coroutine _switchAnimCoroutine;

    private const int _screenCount = 8;
    private const int _roundCount = 8;
    private const float _stageDuration = 4.454f;
    private const float _beatDuration = _stageDuration / 16f;
    private bool _acceptingInput;
    private bool _stageFlipped;
    private float _submissionDeadline;

    private const float _pulseMultiplier = 1.175f;
    private const float _pulseDuration = 0.22f;
    private Vector3[] _originalScales;
    private readonly Coroutine[] _pulseCoroutines = new Coroutine[_screenCount];

    private static readonly int[][] _trueDistributions =
    {
        new[] { 2, 1, 1, 1, 1, 1, 1 },
        new[] { 2, 1, 1, 1, 1, 1, 1 },
        new[] { 3, 2, 1, 1, 1 },
        new[] { 3, 2, 1, 1, 1 },
        new[] { 3, 2, 1, 1, 1 },
        new[] { 4, 2, 1, 1 },
        new[] { 4, 2, 1, 1 },
        new[] { 3, 3, 2 },
        new[] { 5, 2, 1 }
    };

    private static readonly int[][] _falseDistributions =
    {
        new[] { 1, 1, 1, 1, 1, 1, 1, 1 },
        new[] { 2, 2, 1, 1, 1, 1 },
        new[] { 2, 2, 1, 1, 1, 1 },
        new[] { 2, 2, 2, 1, 1 },
        new[] { 2, 2, 2, 1, 1 },
        new[] { 2, 2, 2, 2 },
        new[] { 3, 1, 1, 1, 1, 1 },
        new[] { 3, 2, 2, 1 },
        new[] { 3, 2, 2, 1 },
        new[] { 3, 3, 1, 1 },
        new[] { 4, 2, 2 },
        new[] { 4, 3, 1 }
    };

    public Sprite[] GreenLetterSprites;

    private static readonly string[] _congratulatoryMessages = new string[]
    {
        "GOODWORK", "WELLDONE", "NICEWORK", "GOODGAME", "VERYNICE", "HIGHFIVE", "HELLYEAH", "VERYCOOL", "MEGACOOL", "CONGRATS", "FABULOUS", "CHAMPION", "FLAWLESS", "SPLENDID", "COMPLETE", "LOVEBLAN"
    };

    private void Start()
    {
        _moduleId = _moduleIdCounter++;

        _originalScales = ScreenSpriteRends.Select(sr => sr.transform.localScale).ToArray();
        ClearScreens();

        _spriteOptions.AddRange(new[]
        {
            ColorSprites,
            LetterSprites,
            NumberSprites,
            ShapeSprites,
            FlagSprites,
            AstrologySprites,
            TunnelSprites,
            EmojiSprites
        });

        ActivateSel.OnInteract += ActivatePress;
    }

    private bool ActivatePress()
    {
        if (_moduleSolved)
            return false;
        if (_isActivated)
        {
            if (_acceptingInput && !_stageFlipped && Time.time < _submissionDeadline)
            {
                _stageFlipped = true;
                SetSwitch(!_switchFlipped);
                ActivateSel.AddInteractionPunch(0.25f);
                Audio.PlaySoundAtTransform(_switchFlipped ? "Switch1" : "Switch2", ActivateSel.transform);
            }
            return false;
        }
        if (_spriteOptions.Count == 0)
            return false;
        _acceptingInput = false;
        _stageFlipped = false;
        ClearScreens();
        SetSwitch(!_switchFlipped);
        _isActivated = true;
        StartCoroutine(PlayAnimation());
        return false;
    }

    private void SetSwitch(bool state)
    {
        _switchFlipped = state;
        if (_switchAnimCoroutine != null)
            StopCoroutine(_switchAnimCoroutine);
        _switchAnimCoroutine = StartCoroutine(AnimateSwitch(state));
    }

    private IEnumerator PlayAnimation()
    {
        var answers = Enumerable.Range(0, _roundCount).Select(i => i < _roundCount / 2).ToArray().Shuffle();
        var categories = _spriteOptions.ToArray().Shuffle();
        float start = Time.time;

        for (int round = 0; round < _roundCount; round++)
        {
            _stageFlipped = false;
            _acceptingInput = false;
            float stageStart = start + round * _stageDuration;
            _submissionDeadline = stageStart + _stageDuration;

            var pool = categories[round % categories.Length];
            var indices = GenerateRandomNumbers(pool.Length, answers[round]);
            var sprites = indices.Select(i => pool[i]).ToArray();

            var revealOrder = Enumerable.Range(0, _screenCount).ToArray().Shuffle();

            var pairs = sprites.GroupBy(s => s).Where(g => g.Count() == 2).Select(g => g.Key.name).ToArray();
            bool expectedFlip = pairs.Length == 1;

            Debug.LogFormat("[One True Pair #{0}] Stage {1}: {2}.", _moduleId, round + 1, sprites.Select(s => s.name).ToArray().Join(", "));

            if (expectedFlip)
                Debug.LogFormat("[One True Pair #{0}] There is exactly one pair! ({1}) Flip the switch.", _moduleId, pairs.Single());
            else if (pairs.Length == 0)
                Debug.LogFormat("[One True Pair #{0}] There are no pairs. Do not flip the switch.", _moduleId);
            else
                Debug.LogFormat("[One True Pair #{0}] There are multiple pairs ({1}). Do not flip the switch.", _moduleId, pairs.Join(", "));

            Audio.PlaySoundAtTransform($"nothing-dm-{round + 1:00}", transform);
            yield return StartCoroutine(PlaySingleStageAnimation(revealOrder, sprites, stageStart));

            _acceptingInput = false;
            ClearScreens();

            if (_stageFlipped != expectedFlip)
            {
                Debug.LogFormat("[One True Pair #{0}] Strike on stage {1}. Expected: {2}; submitted: {3}.", _moduleId, round + 1, expectedFlip ? "flip" : "no flip", _stageFlipped ? "flip" : "no flip");

                _stageFlipped = false;
                _isActivated = false;
                Module.HandleStrike();
                yield break;
            }

            Debug.LogFormat("[One True Pair #{0}] Stage {1} correct.", _moduleId, round + 1);
        }

        _moduleSolved = true;
        _isActivated = false;
        _acceptingInput = false;
        Debug.LogFormat("[One True Pair #{0}] Module solved.", _moduleId);
        Module.HandlePass();
        Audio.PlaySoundAtTransform("nothing-dm-solve", transform);
        yield return StartCoroutine(PlaySolveAnimation());
    }

    private int[] GenerateRandomNumbers(int maxCount, bool isTrue)
    {
        var distribution = (isTrue ? _trueDistributions : _falseDistributions).Where(d => d.Length <= maxCount).ToArray().PickRandom();
        var available = Enumerable.Range(0, maxCount).ToArray().Shuffle();
        return distribution.SelectMany((count, ix) => Enumerable.Repeat(available[ix], count)).ToArray().Shuffle();
    }

    private IEnumerator PlaySolveAnimation()
    {
        var messages = _congratulatoryMessages.ToArray().Shuffle().Take(2).ToArray();
        var order = Enumerable.Range(0, _screenCount).ToArray();
        float start = Time.time;

        for (int i = 0; i < messages.Length; i++)
        {
            var sprites = messages[i].Select(c => GreenLetterSprites[c - 'A']).ToArray();
            yield return StartCoroutine(PlaySingleStageAnimation(order, sprites, start + i * _stageDuration, false));
            ClearScreens();
        }
    }

    private IEnumerator PlaySingleStageAnimation(int[] revealOrder, Sprite[] sprites, float start, bool acceptInput = true)
    {
        for (int beat = 0; beat < _screenCount * 2; beat++)
        {
            float beatStart = start + beat * _beatDuration;
            while (Time.time < beatStart)
                yield return null;

            int ix = revealOrder[beat % _screenCount];
            if (_pulseCoroutines[ix] != null)
            {
                StopCoroutine(_pulseCoroutines[ix]);
                _pulseCoroutines[ix] = null;
            }

            if (beat < _screenCount)
                _pulseCoroutines[ix] = StartCoroutine(PulseIn(ix, sprites[ix], beatStart));
            else
            {
                _acceptingInput = acceptInput;
                _pulseCoroutines[ix] = StartCoroutine(PulseOut(ix, beatStart));
            }
        }

        while (Time.time < start + _stageDuration)
            yield return null;
    }

    private IEnumerator PulseIn(int ix, Sprite sprite, float start)
    {
        var renderer = ScreenSpriteRends[ix];
        var originalScale = GetSpriteScale(ix, sprite);
        var pulsedScale = originalScale * _pulseMultiplier;
        renderer.sprite = sprite;

        while (Time.time < start + _pulseDuration)
        {
            float elapsed = Time.time - start;
            renderer.transform.localScale = Vector3.Lerp(pulsedScale, originalScale, elapsed / _pulseDuration);
            yield return null;
        }

        renderer.transform.localScale = originalScale;
        _pulseCoroutines[ix] = null;
    }

    private IEnumerator PulseOut(int ix, float start)
    {
        var renderer = ScreenSpriteRends[ix];
        var originalScale = GetSpriteScale(ix, renderer.sprite);
        var pulsedScale = originalScale * _pulseMultiplier;

        while (Time.time < start + _pulseDuration)
        {
            float elapsed = Time.time - start;
            renderer.transform.localScale = Vector3.Lerp(pulsedScale, Vector3.zero, elapsed / _pulseDuration);
            yield return null;
        }

        renderer.sprite = null;
        renderer.transform.localScale = _originalScales[ix];
        _pulseCoroutines[ix] = null;
    }

    private void ClearScreens()
    {
        for (int ix = 0; ix < _screenCount; ix++)
        {
            if (_pulseCoroutines[ix] != null)
            {
                StopCoroutine(_pulseCoroutines[ix]);
                _pulseCoroutines[ix] = null;
            }

            ScreenSpriteRends[ix].sprite = null;
            ScreenSpriteRends[ix].transform.localScale = _originalScales[ix];
        }
    }

    private IEnumerator AnimateSwitch(bool dir)
    {
        float rotStart = SwitchObj.transform.localEulerAngles.y;
        float rotEnd = dir ? -30f : 0f;
        if (rotStart - rotEnd > 180f)
            rotEnd += 360f;
        if (rotEnd - rotStart > 180f)
            rotStart += 360f;
        var duration = 0.1f;
        var elapsed = 0f;
        while (elapsed < duration)
        {
            SwitchObj.transform.localEulerAngles = new Vector3(90f, Easing.InOutQuad(elapsed, rotStart, rotEnd, duration), 0f);
            yield return null;
            elapsed += Time.deltaTime;
        }
        SwitchObj.transform.localEulerAngles = new Vector3(90f, rotEnd, 0f);
        yield break;
    }

    private Vector3 GetSpriteScale(int ix, Sprite sprite)
    {
        var multiplier = FlagSprites != null && FlagSprites.Contains(sprite) ? FlagScaleMultiplier : EmojiSprites != null && EmojiSprites.Contains(sprite) ? EmojiScaleMultiplier : AstrologySprites != null && AstrologySprites.Contains(sprite) ? AstrologyScaleMultiplier : 1f;
        return _originalScales[ix] * multiplier;
    }
}

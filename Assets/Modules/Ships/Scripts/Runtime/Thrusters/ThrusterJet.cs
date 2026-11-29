using UnityEngine;

namespace LastFleet.Ships
{
    /// <summary>
    /// A maneuvering nozzle that puffs a steam jet along its +z axis whenever the ship's thrusters or
    /// turns need its push. Drop the prefab anywhere below a ship and point +z where the steam goes;
    /// the jet's scale in the prefab is its full-burn size.
    /// </summary>
    public sealed class ThrusterJet : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("Pivot of the steam quads at the nozzle mouth; it stretches along +z with the burn.")]
        [SerializeField] Transform _jet;
        [SerializeField] Color _steamColor = new Color(0.85f, 0.9f, 1f, 0.8f);
        [Tooltip("Seconds the jet takes to grow to full burn or vanish, so it puffs instead of blinking.")]
        [SerializeField, Min(0.01f)] float _responseSeconds = 0.12f;
        [Tooltip("Width of a weak puff, as a fraction of the full-burn width.")]
        [SerializeField, Range(0f, 1f)] float _minimumWidthFraction = 0.6f;
        [Tooltip("How much the jet length flutters, as a fraction of its length.")]
        [SerializeField, Range(0f, 1f)] float _flickerFraction = 0.15f;
        [SerializeField, Min(0f)] float _flickerPerSecond = 12f;

        ShipAgent _ship;
        Renderer[] _renderers;
        MaterialPropertyBlock _propertyBlock;
        Vector3 _fullBurnScale;
        float _intensity;
        float _flickerSeed;
        bool _isVisible = true;

        void Awake()
        {
            _ship = GetComponentInParent<ShipAgent>();
            if (_ship == null || _jet == null)
            {
                Debug.LogError("ThrusterJet needs a jet pivot and must sit below a ShipAgent.", this);
                enabled = false;
                return;
            }

            _renderers = _jet.GetComponentsInChildren<Renderer>(true);
            _propertyBlock = new MaterialPropertyBlock();
            _fullBurnScale = _jet.localScale;
            // Nozzles of one ship must not flutter in step.
            _flickerSeed = Random.value * 100f;
            SetVisible(false);
        }

        void OnDisable()
        {
            _intensity = 0f;
            SetVisible(false);
        }

        void LateUpdate()
        {
            Transform shipTransform = _ship.transform;
            float target = ThrusterFiring.Intensity(
                shipTransform.InverseTransformPoint(transform.position),
                shipTransform.InverseTransformDirection(transform.forward),
                _ship.LocalThrusterThrottle,
                _ship.TurnThrottle);
            _intensity = Mathf.MoveTowards(_intensity, target, Time.deltaTime / _responseSeconds);

            if (_intensity <= 0f)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            float flicker = 1f + _flickerFraction * (Mathf.PerlinNoise(_flickerSeed, Time.time * _flickerPerSecond) - 0.5f) * 2f;
            float width = Mathf.Lerp(_minimumWidthFraction, 1f, _intensity);
            _jet.localScale = new Vector3(_fullBurnScale.x * width, _fullBurnScale.y * width, _fullBurnScale.z * _intensity * flicker);

            Color color = _steamColor;
            color.a *= Mathf.Sqrt(_intensity);
            _propertyBlock.SetColor(BaseColorId, color);
            foreach (Renderer jetRenderer in _renderers)
            {
                jetRenderer.SetPropertyBlock(_propertyBlock);
            }
        }

        void SetVisible(bool visible)
        {
            if (_isVisible == visible || _renderers == null)
            {
                return;
            }
            _isVisible = visible;
            foreach (Renderer jetRenderer in _renderers)
            {
                jetRenderer.enabled = visible;
            }
        }
    }
}

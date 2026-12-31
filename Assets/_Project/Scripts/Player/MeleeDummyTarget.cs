using UnityEngine;

namespace DoNumberi.Player
{
    public class MeleeDummyTarget : MonoBehaviour, IMeleeTarget
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float flashDuration = 0.14f;
        [SerializeField] private float resetDelay = 2.0f;
        [SerializeField] private Color normalColor = new Color(0.78f, 0.56f, 0.34f);
        [SerializeField] private Color hitColor = new Color(0.92f, 0.22f, 0.22f);
        [SerializeField] private Color knockedOutColor = new Color(0.30f, 0.30f, 0.34f);

        public float CurrentHealth { get; private set; }
        public int HitCount { get; private set; }

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Quaternion _baseRotation;
        private Quaternion _tiltTarget;
        private float _flashTimer;
        private float _resetTimer;
        private bool _knockedOut;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            CurrentHealth = maxHealth;
            _baseRotation = transform.localRotation;
            _tiltTarget = _baseRotation;
            _renderers = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            SetColor(normalColor);
        }

        public bool ApplyLightMeleeHit(float damage, Vector3 hitPoint, Vector3 impulse)
        {
            HitCount++;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            _flashTimer = flashDuration;
            _resetTimer = resetDelay;

            Vector3 flatDir = new Vector3(impulse.x, 0f, impulse.z);
            if (flatDir.sqrMagnitude > 0.01f)
            {
                Vector3 axis = Vector3.Cross(Vector3.up, flatDir.normalized);
                float angle = CurrentHealth <= 0f ? 78f : 26f;
                _tiltTarget = Quaternion.AngleAxis(angle, axis) * _baseRotation;
            }

            if (CurrentHealth <= 0f && !_knockedOut)
            {
                _knockedOut = true;
                SetColor(knockedOutColor);
                return true;
            }

            SetColor(hitColor);
            return false;
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && !_knockedOut)
                {
                    SetColor(normalColor);
                }
            }

            if (_knockedOut)
            {
                _resetTimer -= Time.deltaTime;
                if (_resetTimer <= 0f)
                {
                    _knockedOut = false;
                    CurrentHealth = maxHealth;
                    _tiltTarget = _baseRotation;
                    SetColor(normalColor);
                }
            }
            else
            {
                _tiltTarget = Quaternion.Slerp(_tiltTarget, _baseRotation, Time.deltaTime * 5.5f);
            }

            transform.localRotation = Quaternion.Slerp(transform.localRotation, _tiltTarget, Time.deltaTime * 16f);
        }

        private void SetColor(Color color)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, color);
                _mpb.SetColor(ColorId, color);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}

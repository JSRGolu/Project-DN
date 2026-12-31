using UnityEngine;
using DoNumberi.Player;

namespace DoNumberi.LawAndTurf
{
    /// <summary>
    /// Hostile / Civilian NPC target (distinct from wooden practice MeleeDummyTarget!).
    /// Personal melee hits drop Izzat and raise Garmi; Pehelwan AI hits keep Aarav's Izzat clean!
    /// Auto-respawns after knockout so greybox testers can replay the loop freely.
    /// </summary>
    public class CivilianRivalNPC : MonoBehaviour, IMeleeTarget
    {
        [SerializeField] private string npcName = "Bhati Goon";
        [SerializeField] private float maxHealth = 75f;
        [SerializeField] private float respawnDelay = 6f;
        [SerializeField] private Color normalColor = new Color(0.84f, 0.28f, 0.26f);
        [SerializeField] private Color hitColor = new Color(1.0f, 0.90f, 0.25f);
        [SerializeField] private Color koColor = new Color(0.28f, 0.28f, 0.30f);

        public string NpcName => npcName;
        public float CurrentHealth { get; private set; }
        public bool IsKnockedOut { get; private set; }

        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;
        private Quaternion _baseRot;
        private float _flashTimer;
        private float _respawnTimer;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            CurrentHealth = maxHealth;
            _baseRot = transform.localRotation;
            _renderers = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            SetColor(normalColor);
        }

        public bool ApplyLightMeleeHit(float damage, Vector3 hitPoint, Vector3 impulse)
        {
            if (IsKnockedOut) return false;

            bool ko = ApplyDamageInternal(damage);
            if (HeatIzzatManager.Instance != null)
            {
                HeatIzzatManager.Instance.RecordPersonalViolence(ko);
            }
            return ko;
        }

        /// <summary>
        /// Called by hired PehelwanAI — zero personal Izzat penalty to Aarav!
        /// </summary>
        public bool ApplyPehelwanHit(float damage)
        {
            if (IsKnockedOut) return false;
            return ApplyDamageInternal(damage);
        }

        private bool ApplyDamageInternal(float damage)
        {
            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            _flashTimer = 0.16f;

            if (CurrentHealth <= 0f)
            {
                IsKnockedOut = true;
                _respawnTimer = respawnDelay;
                transform.localRotation = _baseRot * Quaternion.Euler(82f, 0f, 0f);
                SetColor(koColor);
                return true;
            }

            SetColor(hitColor);
            return false;
        }

        private void Update()
        {
            if (_flashTimer > 0f && !IsKnockedOut)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f) SetColor(normalColor);
            }

            if (IsKnockedOut)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    IsKnockedOut = false;
                    CurrentHealth = maxHealth;
                    transform.localRotation = _baseRot;
                    SetColor(normalColor);
                }
            }
        }

        private void SetColor(Color c)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, c);
                _mpb.SetColor(ColorId, c);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}

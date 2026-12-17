using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FamilyPortrait.Environment
{
    // One instance per authored room, without changes to the scene's ambient light.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class RoomLightRig : MonoBehaviour
    {
        [SerializeField] private Light window;
        [SerializeField] private MeshRenderer air;
        [SerializeField] private MeshRenderer motes;
        [SerializeField, Range(0, 1)] private float haze = .65f;
        [SerializeField, Range(0, 1)] private float dust = .85f;
        [SerializeField] private Color bounce = new(.53f,.66f,.81f);
        [SerializeField, Min(0)] private float bouncePower = 5.5f;
        private MaterialPropertyBlock block;
        private static readonly int Projector = Shader.PropertyToID("_Projector");
        private static readonly int Air = Shader.PropertyToID("_Air");
        private static readonly int Opening = Shader.PropertyToID("_Window");

        private static readonly int Player = Shader.PropertyToID("_PlayerFoot");
        private static readonly int Monster = Shader.PropertyToID("_MonsterFoot");
        private static readonly int Arms = Shader.PropertyToID("_Arms");
        private Transform player;
        private Transform monster;

        public void ConfigureFill(Light fill, Transform hero)
        {
            player = hero;
            var boss = transform.parent ? transform.parent.GetComponentInChildren<Enemies.BigMouth>(true) : null;
            monster = boss ? boss.transform : null;
            fill.color = bounce;
            fill.intensity = bouncePower;
        }

        private void OnEnable()
        {
            block ??= new MaterialPropertyBlock();
            Refresh();
        }

        private void LateUpdate() => Refresh();

        private static Vector4 Foot(Transform actor)
        {
            if (!actor || !actor.gameObject.activeInHierarchy) return Vector4.zero;
            Vector3 position = actor.position;
            return new Vector4(position.x, position.y, position.z, 1);
        }

        private void Refresh()
        {
            if (!air || !motes || !window) return;
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float density = Application.IsPlaying(gameObject) ? AccessibilitySettings.EffectsIntensity : 1f;
            air.enabled = pipeline && pipeline.supportsCameraDepthTexture;
            motes.enabled = density * dust > .001f;
            float lens = .5f / Mathf.Tan(window.spotAngle * Mathf.Deg2Rad * .5f);
            block.SetMatrix(Projector, Matrix4x4.Scale(new Vector3(lens,lens,1)) * window.transform.worldToLocalMatrix);
            block.SetTexture(Opening, window.cookie ? window.cookie : Texture2D.whiteTexture);
            block.SetVector(Air, new Vector4(Time.time, density * haze, density * dust, window.intensity / 390f));
            if (air.enabled)
            {
                block.SetVector(Player, Foot(player));
                block.SetVector(Monster, Foot(monster));
                if (monster)
                {
                    // The model has shoulder bones only. Project the base of its stance onto the rug.
                    Vector3 front = monster.position + monster.forward * 1.24f;
                    Vector3 reach = monster.right * 1.32f;
                    Vector3 left = front - reach, right = front + reach;
                    block.SetVector(Arms, new Vector4(left.x, left.z, right.x, right.z));
                }
                air.SetPropertyBlock(block);
            }
            if (motes.enabled) motes.SetPropertyBlock(block);
        }
    }
}

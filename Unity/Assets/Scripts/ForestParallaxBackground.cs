using UnityEngine;

namespace GodOfPickaxe
{
    [System.Serializable]
    public struct ParallaxLayerEntry
    {
        [SerializeField] private Transform _layerTransform;
        [SerializeField] private float _parallaxFactor;
        [SerializeField] private float _baseX;

        public Transform LayerTransform => _layerTransform;
        public float ParallaxFactor => _parallaxFactor;
        public float BaseX => _baseX;

        public ParallaxLayerEntry(Transform layerTransform, float parallaxFactor, float baseX)
        {
            _layerTransform = layerTransform;
            _parallaxFactor = parallaxFactor;
            _baseX = baseX;
        }
    }

    [DefaultExecutionOrder(100)]
    public class ForestParallaxBackground : MonoBehaviour
    {
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private ParallaxLayerEntry[] _layers;

        private void Awake()
        {
            if (_cameraTransform == null)
            {
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    _cameraTransform = mainCam.transform;
                }
            }
        }

        public void Configure(Transform cameraTransform, ParallaxLayerEntry[] layers)
        {
            _cameraTransform = cameraTransform;
            _layers = layers;
        }

        private const float TileWorldWidth = 13.92f;

        private void LateUpdate()
        {
            if (_cameraTransform == null || _layers == null)
            {
                return;
            }

            float camX = _cameraTransform.position.x;
            int count = _layers.Length;
            for (int i = 0; i < count; i++)
            {
                Transform layer = _layers[i].LayerTransform;
                if (layer == null)
                {
                    continue;
                }

                Vector3 pos = layer.position;
                if (layer.childCount == 0)
                {
                    pos.x = camX;
                }
                else
                {
                    float rawX = _layers[i].BaseX + camX * _layers[i].ParallaxFactor;
                    float offsetFromCam = rawX - camX;
                    float wrappedOffset = Mathf.Repeat(offsetFromCam + TileWorldWidth * 0.5f, TileWorldWidth) - TileWorldWidth * 0.5f;
                    pos.x = camX + wrappedOffset;
                }
                layer.position = pos;
            }
        }
    }
}

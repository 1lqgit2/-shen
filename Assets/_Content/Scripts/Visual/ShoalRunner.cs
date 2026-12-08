using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightShoal
{
    /// <summary>
    /// 关卡环境是 prefab 进场景后才实例化的，这里轮询等 GroundCollider 出现，再铺「踏石 + 提灯」光路。
    /// </summary>
    public class ShoalRunner : MonoBehaviour
    {
        bool _pending = true;
        float _since;

        void OnEnable() { SceneManager.sceneLoaded += OnScene; }
        void OnDisable() { SceneManager.sceneLoaded -= OnScene; }

        void OnScene(Scene s, LoadSceneMode m)
        {
            _pending = true;
            _since = 0f;
        }

        void Update()
        {
            if (!_pending) return;
            _since += Time.unscaledDeltaTime;
            if (_since > 8f) { _pending = false; return; }
            try
            {
                if (ShoalWorld.Build()) _pending = false;
            }
            catch (System.Exception e)
            {
                _pending = false;
                Debug.Log("[ShoalWorld] build failed: " + e.Message);
            }
        }
    }
}

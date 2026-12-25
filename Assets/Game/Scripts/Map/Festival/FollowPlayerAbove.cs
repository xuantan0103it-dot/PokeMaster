using UnityEngine;

namespace PokeMaster.Map
{
    /// <summary>Keeps falling petals above the player.</summary>
    public class FollowPlayerAbove : MonoBehaviour
    {
        [SerializeField] private float height = 9f;

        private Transform _player;

        private void LateUpdate()
        {
            if (_player == null)
            {
                var go = GameObject.FindGameObjectWithTag("Player");
                if (go == null) return;
                _player = go.transform;
            }
            transform.position = _player.position + Vector3.up * height;
        }
    }
}

using UnityEngine;

namespace Bipolar.SceneManagement
{
    [System.Serializable]
    public struct Optional<T>
        where T : class
    {
        [SerializeField]
        private bool use;

        [SerializeField]
        private T _value;
        public T Value
        {
            readonly get => use ? _value : default;
            set
            {
                _value = value;
                use = value != null;
            }
        }

        public static implicit operator T(Optional<T> optional) => optional.Value;

        public static implicit operator Optional<T>(T optionalValue) => new Optional<T> { Value = optionalValue };
    }
}

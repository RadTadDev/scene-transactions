using System;
using UnityEngine;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// A serializable scene reference that works in the Editor and in builds.
    /// </summary>
    [Serializable]
    public class SceneReference : ISerializationCallbackReceiver
    {
        [SerializeField] private string _sceneGuid;
        [SerializeField] private string _sceneName;

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
#if UNITY_EDITOR
            if (string.IsNullOrEmpty(_sceneGuid))
            {
                return;
            }

            var path = UnityEditor.AssetDatabase.GUIDToAssetPath(_sceneGuid);

            if (!string.IsNullOrEmpty(path))
            {
                _sceneName = System.IO.Path.GetFileNameWithoutExtension(path);
            }
#endif
        }
        void ISerializationCallbackReceiver.OnAfterDeserialize() { }

        /// <summary>
        /// Creates a new scene reference.
        /// </summary>
        /// <param name="sceneName">The name of the scene matching this reference. Should not be the full path.</param>
        public SceneReference(string sceneName)
        {
            _sceneName = sceneName;
        }

        /// <summary>
        /// The name of the scene.
        /// </summary>
        public string Name => _sceneName;

        /// <summary>
        /// Treats this scene reference as a scene name string.
        /// </summary>
        /// <param name="reference">The reference.</param>
        /// <returns>The scene name.</returns>
        public static implicit operator string(SceneReference reference)
        {
            return reference.Name;
        }

        /// <summary>
        /// Tests for equality with another object.
        /// </summary>
        /// <param name="obj">The other object.</param>
        /// <returns>True if the other object is a scene reference and has the same name.</returns>
        public override bool Equals(object obj) => obj is SceneReference reference && Name == reference.Name;

        /// <summary>
        /// Tests for equality against another <see cref="SceneReference" />.
        /// </summary>
        /// <param name="other">The other scene reference.</param>
        /// <returns>True if the other scene reference has the same name.</returns>
        protected bool Equals(SceneReference other) => _sceneName == other._sceneName;

        /// <summary>
        /// Gets a hashcode for this reference.
        /// </summary>
        /// <returns>The hash code.</returns>
        // ReSharper disable once NonReadonlyMemberInGetHashCode
        public override int GetHashCode() => _sceneName?.GetHashCode() ?? 0;

        /// <summary>
        /// Converts this reference to its scene name.
        /// </summary>
        /// <returns>The scene name.</returns>
        public override string ToString() => _sceneName ?? "Missing";
    }
}

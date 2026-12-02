using UnityEngine;

namespace RadTadDev.SceneTransactions.Tests
{
    [CreateAssetMenu(fileName = "SceneMap", menuName = "SceneTransactions/SceneMap", order = 0)]
    internal class SceneMap : ScriptableObject
    {
        public SceneReference One;
        public SceneReference Two;
        public SceneReference Three;
        public SceneReference Four;
        public SceneReference Five;
    }
}
